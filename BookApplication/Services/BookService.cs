using BookApplication.Models;
using BookApplication.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Services
{
    public interface IBookService
    {
        Task<(object? body, int status)> GetCatalogAsync(BookQuery q, CancellationToken ct = default);
        Task<(object? body, int status)> CreateAsync(CreateBookRequest req, CancellationToken ct = default);
        Task<(object? body, int status)> UpdateAsync(Guid id, UpdateBookRequest req, CancellationToken ct = default);
    }

    public class BookService : IBookService
    {
        private readonly AppDbContext _db;
        private readonly IOpenLibraryClient _ol;
        private readonly IReservationQueueService _queue;

        public BookService(AppDbContext db, IOpenLibraryClient ol, IReservationQueueService queue)
        {
            _db = db;
            _ol = ol;
            _queue = queue;
        }

        public async Task<(object? body, int status)> GetCatalogAsync(BookQuery q, CancellationToken ct = default)
        {
            await _queue.MaterializeAsync(ct);

            var query = FilterBooks(q);
            var total = await query.CountAsync(ct);
            var page = Math.Max(1, q.Page);
            var limit = Math.Clamp(q.Limit, 1, 100);
            var items = await query
                .Include(b => b.Authors)
                .Include(b => b.Categories)
                .OrderBy(b => b.Title)
                .Skip((page - 1) * limit)
                .Take(limit)
                .ToListAsync(ct);

            var dto = new PagedResult<BookDto>(items.Select(Map).ToList(), total, page, limit);
            return (dto, 200);
        }

        private IQueryable<Book> FilterBooks(BookQuery q)
        {
            var query = _db.Books.AsNoTracking();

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

            return query;
        }

        public async Task<(object? body, int status)> CreateAsync(CreateBookRequest req, CancellationToken ct = default)
        {
            if (req.TotalCopies < 1)
                return (new { error = "total_copies must be >= 1" }, 400);

            // ISBN путь
            if (!string.IsNullOrWhiteSpace(req.Isbn))
            {
                var isbn = req.Isbn.Trim();
                if (await _db.Books.FirstOrDefaultAsync(b => b.Isbn == isbn, ct) is not null)
                    return (new { error = "isbn_exists" }, 409);

                OpenLibraryBook? ol;
                try
                {
                    ol = await _ol.GetByIsbnAsync(isbn, ct);
                }
                catch (Exception)
                {
                    // сеть/таймаут/5xx
                    return (new { error = "external_api_unavailable" }, 503);
                }

                if (ol is null) return (new { error = "isbn_not_found" }, 404);

                var book = new Book
                {
                    Id = Guid.NewGuid(),
                    Isbn = isbn,
                    Title = ol.Title,
                    Description = ol.NumberOfPages?.ToString(),
                    PublicationYear = null,
                    TotalCopies = req.TotalCopies,
                    AvailableCopies = req.TotalCopies,
                    CreatedAt = DateTime.UtcNow
                };

                foreach (var name in ol.Authors.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct())
                {
                    var existing = await _db.Authors.FirstOrDefaultAsync(a => a.Name == name, ct);
                    if (existing is null)
                    {
                        existing = new Author { Id = Guid.NewGuid(), Name = name };
                        await _db.Authors.AddAsync(existing, ct);
                    }
                    book.Authors.Add(existing);
                }

                return await SaveNewBookAsync(book, req.CategoryIds, ct);
            }

            //путь без ISBN
            if (string.IsNullOrWhiteSpace(req.Title))
                return (new { error = "title_required_when_no_isbn" }, 400);

            var manual = new Book
            {
                Id = Guid.NewGuid(),
                Isbn = null,
                Title = req.Title.Trim(),
                Description = req.Description,
                PublicationYear = req.PublicationYear,
                TotalCopies = req.TotalCopies,
                AvailableCopies = req.TotalCopies,
                CreatedAt = DateTime.UtcNow
            };

            if (req.AuthorIds is { Count: > 0 })
                manual.Authors = await _db.Authors.Where(a => req.AuthorIds.Contains(a.Id)).ToListAsync(ct);

            return await SaveNewBookAsync(manual, req.CategoryIds, ct);
        }

        private async Task<(object? body, int status)> SaveNewBookAsync(
            Book book, List<Guid>? categoryIds, CancellationToken ct)
        {
            if (categoryIds is { Count: > 0 })
                book.Categories = await _db.Categories.Where(c => categoryIds.Contains(c.Id)).ToListAsync(ct);

            await _db.Books.AddAsync(book, ct);
            await _db.SaveChangesAsync(ct);

            var fresh = await _db.Books
                .Include(b => b.Authors)
                .Include(b => b.Categories)
                .FirstOrDefaultAsync(b => b.Id == book.Id, ct);
            return (Map(fresh ?? book), 200);
        }

        public async Task<(object? body, int status)> UpdateAsync(Guid id, UpdateBookRequest req, CancellationToken ct = default)
        {
            var book = await _db.Books
                .Include(b => b.Authors)
                .Include(b => b.Categories)
                .FirstOrDefaultAsync(b => b.Id == id, ct);
            if (book is null) return (new { error = "not_found" }, 404);

            var activeLoans = await _db.Loans.CountAsync(l =>
                l.BookId == id && l.Status == LoanStatus.ACTIVE, ct);
            var readyRes = await _db.Reservations.CountAsync(r =>
                r.BookId == id && r.Status == ReservationStatus.READY, ct);
            var held = activeLoans + readyRes;

            if (req.TotalCopies < held)
                return (new { error = "total_copies_below_held", held }, 409);

            book.Title = req.Title.Trim();
            book.Description = req.Description;
            book.PublicationYear = req.PublicationYear;
            book.TotalCopies = req.TotalCopies;
            book.AvailableCopies = req.TotalCopies - held;

            book.Authors.Clear();
            if (req.AuthorIds is { Count: > 0 })
            {
                var authors = await _db.Authors.Where(a => req.AuthorIds.Contains(a.Id)).ToListAsync(ct);
                foreach (var author in authors)
                    book.Authors.Add(author);
            }

            book.Categories.Clear();
            if (req.CategoryIds is { Count: > 0 })
            {
                var categories = await _db.Categories.Where(c => req.CategoryIds.Contains(c.Id)).ToListAsync(ct);
                foreach (var category in categories)
                    book.Categories.Add(category);
            }

            _db.Books.Update(book);
            await _db.SaveChangesAsync(ct);
            return (Map(book), 200);
        }

        private static BookDto Map(Book b) => new(
            b.Id, b.Title, b.Isbn, b.Description, b.PublicationYear,
            b.TotalCopies, b.AvailableCopies,
            b.Authors.Select(a => new AuthorShortDto(a.Id, a.Name)).ToList(),
            b.Categories.Select(c => new CategoryShortDto(c.Id, c.Name)).ToList());
    }
}
