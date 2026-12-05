using BookApplication.Models;
using BookApplication.Models.DTO;
using BookApplication.Repositories;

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
        private readonly IBookRepository _books;
        private readonly IOpenLibraryClient _ol;
        private readonly IReservationQueueService _queue;

        public BookService(IBookRepository books, IOpenLibraryClient ol, IReservationQueueService queue)
        {
            _books = books;
            _ol = ol;
            _queue = queue;
        }

        public async Task<(object? body, int status)> GetCatalogAsync(BookQuery q, CancellationToken ct = default)
        {
            await _queue.MaterializeAsync(ct);
            var (items, total) = await _books.QueryAsync(q, ct);
            var page = Math.Max(1, q.Page);
            var limit = Math.Clamp(q.Limit, 1, 100);
            var dto = new PagedResult<BookDto>(items.Select(Map).ToList(), total, page, limit);
            return (dto, 200);
        }

        public async Task<(object? body, int status)> CreateAsync(CreateBookRequest req, CancellationToken ct = default)
        {
            if (req.TotalCopies < 1)
                return (new { error = "total_copies must be >= 1" }, 400);

            // ISBN путь
            if (!string.IsNullOrWhiteSpace(req.Isbn))
            {
                var isbn = req.Isbn.Trim();
                if (await _books.GetByIsbnAsync(isbn, ct) is not null)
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

                //авторы: найти или создать ***API немного другой, нужно проверить
                foreach (var name in ol.Authors.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct())
                {
                    var existing = await _books.FindAuthorByNameAsync(name, ct);
                    if (existing is null)
                    {
                        existing = new Author { Id = Guid.NewGuid(), Name = name };
                        await _books.AddAuthorAsync(existing, ct);
                    }
                    book.Authors.Add(existing);
                }

                //категории из тела
                if (req.CategoryIds is { Count: > 0 })
                    book.Categories = await _books.GetCategoriesByIdsAsync(req.CategoryIds, ct);

                await _books.AddAsync(book, ct);
                await _books.SaveChangesAsync(ct);

                //перечитать с навигацией для маппинга
                var fresh = await _books.GetWithAuthorsAndCategoriesAsync(book.Id, ct) ?? book;
                return (Map(fresh), 200);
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
                manual.Authors = await _books.GetAuthorsByIdsAsync(req.AuthorIds, ct);
            if (req.CategoryIds is { Count: > 0 })
                manual.Categories = await _books.GetCategoriesByIdsAsync(req.CategoryIds, ct);

            await _books.AddAsync(manual, ct);
            await _books.SaveChangesAsync(ct);

            var fresh2 = await _books.GetWithAuthorsAndCategoriesAsync(manual.Id, ct) ?? manual;
            return (Map(fresh2), 200);
        }

        public async Task<(object? body, int status)> UpdateAsync(Guid id, UpdateBookRequest req, CancellationToken ct = default)
        {
            var book = await _books.GetWithAuthorsAndCategoriesAsync(id, ct);
            if (book is null) return (new { error = "not_found" }, 404);

            var activeLoans = await _books.CountActiveLoansAsync(id, ct);
            var readyRes = await _books.CountReadyReservationsAsync(id, ct);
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
                foreach (var a in await _books.GetAuthorsByIdsAsync(req.AuthorIds, ct)) book.Authors.Add(a);

            book.Categories.Clear();
            if (req.CategoryIds is { Count: > 0 })
                foreach (var c in await _books.GetCategoriesByIdsAsync(req.CategoryIds, ct)) book.Categories.Add(c);

            _books.Update(book);
            await _books.SaveChangesAsync(ct);

            return (Map(book), 200);
        }


        private static BookDto Map(Book b) => new(
             b.Id, b.Title, b.Isbn, b.Description, b.PublicationYear,
             b.Stocks.Sum(s => s.TotalCopies),
             b.Stocks.Sum(s => s.AvailableCopies),
             b.Authors.Select(a => new AuthorShortDto(a.Id, a.Name)).ToList(),
             b.Categories.Select(c => new CategoryShortDto(c.Id, c.Name)).ToList(),
             b.Stocks.Select(s => new BranchShortDto(s.BranchId, s.TotalCopies, s.AvailableCopies)).ToList());
    }
}
