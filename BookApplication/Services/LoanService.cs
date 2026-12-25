using BookApplication.Models;
using BookApplication.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Services
{
    public interface ILoanService
    {
        Task<(object? body, int status)> CreateAsync(Guid userId, CreateLoanRequest req, CancellationToken ct = default);
        Task<(object? body, int status)> ReturnAsync(Guid callerId, bool isLibrarian, Guid loanId, CancellationToken ct = default);
        Task<(object? body, int status)> GetUserLoansAsync(Guid callerId, bool isLibrarian, Guid targetUserId, string? filter, CancellationToken ct = default);
    }

    public class LoanService : ILoanService
    {
        private const int MaxActiveLoans = 5;
        private const int LoanDays = 14;

        private readonly AppDbContext _db;
        private readonly IReservationQueueService _queue;

        public LoanService(AppDbContext db, IReservationQueueService queue)
        {
            _db = db;
            _queue = queue;
        }

        public async Task<(object? body, int status)> CreateAsync(Guid userId, CreateLoanRequest req, CancellationToken ct = default)
        {
            await _queue.MaterializeAsync(ct);

            var book = await _db.Books
                .Include(b => b.Authors)
                .Include(b => b.Categories)
                .FirstOrDefaultAsync(b => b.Id == req.BookId, ct);
            if (book is null)
                return (new { error = "book_not_found" }, 404);

            var now = DateTime.UtcNow;

            var (error, ready) = await CheckLoanEligibilityAsync(userId, book, now, ct);
            if (error is not null)
                return (new { error }, 409);

            if (ready is not null)
            {
                // у пользователя READY — он забирает удержанную копию
                ready.Status = ReservationStatus.FULFILLED;
                _db.Reservations.Update(ready);
                // available_copies не трогаем: копия была удержана под READY
            }
            else
            {
                book.AvailableCopies -= 1;
                _db.Books.Update(book);
            }

            var loan = new Loan
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                BookId = book.Id,
                BorrowedAt = now,
                DueAt = now.AddDays(LoanDays),
                Status = LoanStatus.ACTIVE
            };
            await _db.Loans.AddAsync(loan, ct);

            //одной транзакцией всё: материализация + изменение book + ready + loan
            await _db.SaveChangesAsync(ct);

            return (Map(loan), 200);
        }

        private async Task<(string? Error, Reservation? Ready)> CheckLoanEligibilityAsync(
            Guid userId, Book book, DateTime now, CancellationToken ct)
        {
            if (await _db.Loans.AnyAsync(l => l.UserId == userId && l.ReturnedAt == null && l.DueAt < now, ct))
                return ("has_overdue_loans", null);

            if (await _db.Loans.CountAsync(l => l.UserId == userId && l.Status == LoanStatus.ACTIVE, ct) >= MaxActiveLoans)
                return ("loan_limit_reached", null);

            var ready = await _db.Reservations.FirstOrDefaultAsync(r =>
                r.UserId == userId && r.BookId == book.Id && r.Status == ReservationStatus.READY, ct);
            if (ready is null && book.AvailableCopies <= 0)
                return ("no_available_copies", null);

            return (null, ready);
        }

        public async Task<(object? body, int status)> ReturnAsync(
            Guid callerId, bool isLibrarian, Guid loanId, CancellationToken ct = default)
        {
            var loan = await _db.Loans.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == loanId, ct);
            if (loan is null) return (new { error = "loan_not_found" }, 404);

            if (!isLibrarian && loan.UserId != callerId)
                return (new { error = "forbidden" }, 403);

            if (loan.Status == LoanStatus.RETURNED)
                return (new { error = "already_returned" }, 409);

            loan.Status = LoanStatus.RETURNED;
            loan.ReturnedAt = DateTime.UtcNow;
            _db.Loans.Update(loan);

            //каскадный сдвиг очереди (внутри без SaveChanges)
            await _queue.AdvanceQueueForBookAsync(loan.BookId, ct);

            await _db.SaveChangesAsync(ct);

            return (new ReturnLoanDto(loan.Id, loan.BookId, loan.UserId,
                                      loan.Status.ToString(), loan.ReturnedAt), 200);
        }

        public static LoanDto Map(Loan l) => new(
            l.Id, l.BookId, l.UserId, l.BorrowedAt, l.DueAt, l.ReturnedAt, l.Status.ToString());

        public async Task<(object? body, int status)> GetUserLoansAsync(
            Guid callerId, bool isLibrarian, Guid targetUserId,
            string? filter, CancellationToken ct = default)
        {
            //доступ: сам или библиотекарь
            if (!isLibrarian && callerId != targetUserId)
                return (new { error = "forbidden" }, 403);

            if (await _db.Users.FindAsync([targetUserId], ct) is null)
                return (new { error = "user_not_found" }, 404);

            var now = DateTime.UtcNow;
            var loans = _db.Loans.Where(l => l.UserId == targetUserId);
            var query = filter?.Trim().ToLowerInvariant() switch
            {
                null or "" or "active" => loans.Where(l => l.Status == LoanStatus.ACTIVE),
                "overdue" => loans.Where(l => l.ReturnedAt == null && l.DueAt < now),
                "history" => loans.Where(l => l.Status == LoanStatus.RETURNED),
                _ => null
            };
            if (query is null)
                return (new { error = "invalid_filter" }, 400);

            var items = await query.Include(l => l.Book)
                .OrderByDescending(l => l.BorrowedAt)
                .ToListAsync(ct);

            var result = items.Select(l => new LoanWithBookDto(
                l.Id,
                new BookShortDto(l.Book.Id, l.Book.Title),
                l.BorrowedAt,
                l.DueAt,
                l.ReturnedAt,
                l.Status.ToString(),
                l.Status == LoanStatus.ACTIVE && l.DueAt < now
            )).ToList();

            return (result, 200);
        }
    }
}
