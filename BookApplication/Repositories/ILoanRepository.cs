using BookApplication.Models;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Repositories
{
    public interface ILoanRepository : IRepository<Loan>
    {
        Task<Loan?> GetWithBookAsync(Guid id, CancellationToken ct = default);
        Task<int> CountActiveByUserAsync(Guid userId, CancellationToken ct = default);
        Task<int> CountActiveByBookAsync(Guid bookId, CancellationToken ct = default);
        Task<bool> HasOverdueAsync(Guid userId, DateTime now, CancellationToken ct = default);
        Task<IReadOnlyList<Loan>> GetByUserAsync(Guid userId, LoanFilter filter, DateTime now, CancellationToken ct = default);
    }

    public enum LoanFilter { Active, Overdue, History }

    public class LoanRepository : EfRepository<Loan>, ILoanRepository
    {
        public LoanRepository(AppDbContext db) : base(db) { }

        public Task<Loan?> GetWithBookAsync(Guid id, CancellationToken ct = default)
            => Db.Loans
                 .Include(l => l.Book)
                 .FirstOrDefaultAsync(l => l.Id == id, ct);

        public Task<int> CountActiveByUserAsync(Guid userId, CancellationToken ct = default)
            => Db.Loans.CountAsync(l => l.UserId == userId && l.Status == LoanStatus.ACTIVE, ct);

        public Task<int> CountActiveByBookAsync(Guid bookId, CancellationToken ct = default)
            => Db.Loans.CountAsync(l => l.BookId == bookId && l.Status == LoanStatus.ACTIVE, ct);

        public Task<bool> HasOverdueAsync(Guid userId, DateTime now, CancellationToken ct = default)
            => Db.Loans.AnyAsync(l => l.UserId == userId
                                      && l.ReturnedAt == null
                                      && l.DueAt < now, ct);

        public async Task<IReadOnlyList<Loan>> GetByUserAsync(
            Guid userId, LoanFilter filter, DateTime now, CancellationToken ct = default)
        {
            IQueryable<Loan> q = Db.Loans
                .Include(l => l.Book)
                .Where(l => l.UserId == userId);

            q = filter switch
            {
                LoanFilter.Active => q.Where(l => l.Status == LoanStatus.ACTIVE),
                LoanFilter.Overdue => q.Where(l => l.ReturnedAt == null && l.DueAt < now),
                LoanFilter.History => q.Where(l => l.Status == LoanStatus.RETURNED),
                _ => q
            };

            return await q.OrderByDescending(l => l.BorrowedAt).ToListAsync(ct);
        }
    }
}
