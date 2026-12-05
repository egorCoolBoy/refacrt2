using BookApplication.Models;
using BookApplication.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Repositories
{
    public interface IBookRepository : IRepository<Book>
    {
        Task<BookStock?> GetStockAsync(Guid bookId, Guid branchId, CancellationToken ct = default);
        Task<BookStock> GetOrCreateStockAsync(Guid bookId, Guid branchId, CancellationToken ct = default);
        Task<List<BookStock>> GetStocksWithBranchAsync(Guid bookId, CancellationToken ct = default);
        Task<int> CountActiveLoansInBranchAsync(Guid bookId, Guid branchId, CancellationToken ct = default);
        Task<int> CountReadyInBranchAsync(Guid bookId, Guid branchId, CancellationToken ct = default);
    }

    public class BookRepository : EfRepository<Book>, IBookRepository
    {
        public BookRepository(AppDbContext db) : base(db) { }



        public Task<BookStock?> GetStockAsync(Guid bookId, Guid branchId, CancellationToken ct = default)
    => Db.BookStocks.FirstOrDefaultAsync(s => s.BookId == bookId && s.BranchId == branchId, ct);

        public async Task<BookStock> GetOrCreateStockAsync(Guid bookId, Guid branchId, CancellationToken ct = default)
        {
            var s = await GetStockAsync(bookId, branchId, ct);
            if (s is not null) return s;
            s = new BookStock { BookId = bookId, BranchId = branchId, TotalCopies = 0, AvailableCopies = 0 };
            await Db.BookStocks.AddAsync(s, ct);
            return s;
        }

        public Task<List<BookStock>> GetStocksWithBranchAsync(Guid bookId, CancellationToken ct = default)
            => Db.BookStocks.Where(s => s.BookId == bookId).ToListAsync(ct);

        public Task<int> CountActiveLoansInBranchAsync(Guid bookId, Guid branchId, CancellationToken ct = default)
            => Db.Loans.CountAsync(l => l.BookId == bookId && l.BranchId == branchId && l.Status == LoanStatus.ACTIVE, ct);

        public Task<int> CountReadyInBranchAsync(Guid bookId, Guid branchId, CancellationToken ct = default)
            => Db.Reservations.CountAsync(r => r.BookId == bookId && r.BranchId == branchId
                                             && r.Status == ReservationStatus.READY, ct);

    }
}

