using BookApplication.Models;
using BookApplication.Models.DTO;
using BookApplication.Repositories;

namespace BookApplication.Services
{
    public interface ILoanService
    {
        Task<(object? body, int status)> CreateAsync(Guid userId, CreateLoanRequest req, CancellationToken ct = default);
        Task<(object? body, int status)> ReturnAsync(Guid callerId, bool isLibrarian, Guid loanId, CancellationToken ct = default);
        Task<(object? body, int status)> GetUserLoansAsync(Guid callerId, bool isLibrarian, Guid targetUserId, string? filter, CancellationToken ct = default);
        //Task<User?> Disactive_User(int id);
    }

    public class LoanService : ILoanService
    {
        private const int MaxActiveLoans = 5;
        private const int LoanDays = 14;

        private readonly ILoanRepository _loans;
        private readonly IBookRepository _books;
        private readonly IReservationRepository _reservations;
        private readonly IReservationQueueService _queue;
        //private readonly IRepository<Loan> _loanRepo;
        private readonly IUserRepository _users;

        public LoanService(
            ILoanRepository loans,
            IBookRepository books,
            IReservationRepository reservations,
            IReservationQueueService queue,
            IUserRepository users)
        {
            _loans = loans;
            _books = books;
            _reservations = reservations;
            _queue = queue;
            _users = users;
        }

        public async Task<(object? body, int status)> CreateAsync(Guid userId, CreateLoanRequest req, CancellationToken ct = default)
        {
            await _queue.MaterializeAsync(ct);

            var book = await _books.GetWithAuthorsAndCategoriesAsync(req.BookId, ct);
            if (book is null) return (new { error = "book_not_found" }, 404);

            // филиал
            var branch = await ResolveBranchAsync(req.BranchId, ct);
            if (branch is null) return (new { error = "branch_not_found" }, 404);

            var now = DateTime.UtcNow;
            if (await _loans.HasOverdueAsync(userId, now, ct))
                return (new { error = "has_overdue_loans" }, 409);

            if (await _loans.CountActiveByUserAsync(userId, ct) >= MaxActiveLoans)
                return (new { error = "loan_limit_reached" }, 409);

            var stock = await _books.GetOrCreateStockAsync(book.Id, branch.Id, ct);

            var ready = await _reservations.GetReadyForUserAndBookAsync(userId, book.Id, branch.Id, ct);
            if (ready is not null)
            {
                ready.Status = ReservationStatus.FULFILLED;
                _reservations.Update(ready);
            }
            else
            {
                if (stock.AvailableCopies <= 0)
                    return (new { error = "no_available_copies" }, 409);
                stock.AvailableCopies -= 1;
            }

            var loan = new Loan
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                BookId = book.Id,
                BranchId = branch.Id,
                BorrowedAt = now,
                DueAt = now.AddDays(LoanDays),
                Status = LoanStatus.ACTIVE
            };
            await _loans.AddAsync(loan, ct);
            await _loans.SaveChangesAsync(ct);
            return (Map(loan), 200);
        }

        private async Task<Branch?> ResolveBranchAsync(Guid? branchId, CancellationToken ct)
        {
            if (branchId is { } id) return await _branches.GetByIdAsync(id, ct);
            return await _branches.GetByCodeAsync("CENTRAL", ct);
        }

        public async Task<(object? body, int status)> ReturnAsync(
            Guid callerId, bool isLibrarian, Guid loanId, CancellationToken ct = default)
        {
            var loan = await _loans.GetWithBookAsync(loanId, ct);
            if (loan is null) return (new { error = "loan_not_found" }, 404);

            if (!isLibrarian && loan.UserId != callerId)
                return (new { error = "forbidden" }, 403);

            if (loan.Status == LoanStatus.RETURNED)
                return (new { error = "already_returned" }, 409);

            loan.Status = LoanStatus.RETURNED;
            loan.ReturnedAt = DateTime.UtcNow;
            _loans.Update(loan);

            //каскадный сдвиг очереди (внутри без SaveChanges)
            await _queue.AdvanceQueueForBookAsync(loan.BookId, ct);

            await _loans.SaveChangesAsync(ct);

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

            //Есть ли мальчик (Пользователь)
            if (await _users.GetByIdAsync(targetUserId, ct) is null)
                return (new { error = "user_not_found" }, 404);

            var parsed = ParseFilter(filter);
            if (parsed is null)
                return (new { error = "invalid_filter" }, 400);

            var now = DateTime.UtcNow;
            var loans = await _loans.GetByUserAsync(targetUserId, parsed.Value, now, ct);

            var result = loans.Select(l => new LoanWithBookDto(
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

        private static LoanFilter? ParseFilter(string? f)
        {
            if (string.IsNullOrWhiteSpace(f)) return LoanFilter.Active;  //по умолчанию — active
            return f.Trim().ToLowerInvariant() switch
            {
                "active" => LoanFilter.Active,
                "overdue" => LoanFilter.Overdue,
                "history" => LoanFilter.History,
                _ => null
            };
        }

        public User? Disactive_User(int id)
        {
            var user = _users.GetById(id);

            if (user == null)
            {
                return null;
            }

            return user;
        }

    }
}
