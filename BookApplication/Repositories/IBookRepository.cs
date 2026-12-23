using BookApplication.Models;
using BookApplication.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Repositories
{
    public interface IBookRepository : IRepository<Book>
    {
        Task<Book?> GetWithAuthorsAndCategoriesAsync(Guid id, CancellationToken ct = default);
        Task<(IReadOnlyList<Book> items, int total)> QueryAsync(BookQuery q, CancellationToken ct = default);
        Task<Book?> GetByIsbnAsync(string isbn, CancellationToken ct = default);
        Task<int> CountActiveLoansAndReadyReservationsAsync(Guid bookId, CancellationToken ct = default);
        Task<Author?> FindAuthorByNameAsync(string name, CancellationToken ct = default);
        Task<List<Author>> GetAuthorsByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
        Task<List<Category>> GetCategoriesByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
        Task AddAuthorAsync(Author author, CancellationToken ct = default);

        Task<int> CountActiveLoansAsync(Guid bookId, CancellationToken ct = default);
        Task<int> CountReadyReservationsAsync(Guid bookId, CancellationToken ct = default);
    }

    public class BookRepository : EfRepository<Book>, IBookRepository
    {
        public BookRepository(AppDbContext db) : base(db) { }

        public Task<Book?> GetWithAuthorsAndCategoriesAsync(Guid id, CancellationToken ct = default)
            => Db.Books
                 .Include(b => b.Authors)
                 .Include(b => b.Categories)
                 .FirstOrDefaultAsync(b => b.Id == id, ct);

        public async Task<(IReadOnlyList<Book> items, int total)> QueryAsync(BookQuery q, CancellationToken ct = default)
        {
            IQueryable<Book> query = Db.Books
                .Include(b => b.Authors)
                .Include(b => b.Categories)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim();
                query = query.Where(b => b.Title.Contains(s) || (b.Description != null && b.Description.Contains(s)));
            }
            if (!string.IsNullOrWhiteSpace(q.Isbn))
                query = query.Where(b => b.Isbn == q.Isbn);
            if (q.Available == true)
                query = query.Where(b => b.AvailableCopies > 0);
            if (q.CategoryId is { } cid)
                query = query.Where(b => b.Categories.Any(c => c.Id == cid));
            if (q.AuthorId is { } aid)
                query = query.Where(b => b.Authors.Any(a => a.Id == aid));

            var total = await query.CountAsync(ct);

            var page = Math.Max(1, q.Page);
            var limit = Math.Clamp(q.Limit, 1, 100);

            var items = await query
                .OrderBy(b => b.Title)
                .Skip((page - 1) * limit)
                .Take(limit)
                .ToListAsync(ct);

            return (items, total);
        }

        public Task<Book?> GetByIsbnAsync(string isbn, CancellationToken ct = default)
            => Db.Books.FirstOrDefaultAsync(b => b.Isbn == isbn, ct);

        public async Task<int> CountActiveLoansAndReadyReservationsAsync(Guid bookId, CancellationToken ct = default)
        {
            var activeLoans = await Db.Loans.CountAsync(l => l.BookId == bookId && l.Status == LoanStatus.ACTIVE, ct);
            var readyRes = await Db.Reservations.CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.READY, ct);
            return activeLoans + readyRes;
        }

        public Task<Author?> FindAuthorByNameAsync(string name, CancellationToken ct = default)
            => Db.Authors.FirstOrDefaultAsync(a => a.Name == name, ct);

        public Task<List<Author>> GetAuthorsByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
            => Db.Authors.Where(a => ids.Contains(a.Id)).ToListAsync(ct);

        public Task<List<Category>> GetCategoriesByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
            => Db.Categories.Where(c => ids.Contains(c.Id)).ToListAsync(ct);

        public async Task AddAuthorAsync(Author author, CancellationToken ct = default)
            => await Db.Authors.AddAsync(author, ct);

        public Task<int> CountActiveLoansAsync(Guid bookId, CancellationToken ct = default)
            => Db.Loans.CountAsync(l => l.BookId == bookId && l.Status == LoanStatus.ACTIVE, ct);

        public Task<int> CountReadyReservationsAsync(Guid bookId, CancellationToken ct = default)
            => Db.Reservations.CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.READY, ct);
    }
}
