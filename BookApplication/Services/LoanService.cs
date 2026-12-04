using BookApplication.Models;
using BookApplication.Models.DTO;
using BookApplication.Repositories;

namespace BookApplication.Services
{
    public interface ILoanService
    {
        Task<(object? body, int status)> CreateAsync(Guid userId, CreateLoanRequest req, CancellationToken ct = default);
        Task<(object? body, int status)> ReturnAsync(Guid callerId, bool isLibrarian, Guid loanId, CancellationToken ct = default);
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

        public LoanService(
            ILoanRepository loans,
            IBookRepository books,
            IReservationRepository reservations,
            IReservationQueueService queue)
        {
            _loans = loans;
            _books = books;
            _reservations = reservations;
            _queue = queue;
        }

        public async Task<(object? body, int status)> CreateAsync(Guid userId, CreateLoanRequest req, CancellationToken ct = default)
        {
            await _queue.MaterializeAsync(ct);

            var book = await _books.GetWithAuthorsAndCategoriesAsync(req.BookId, ct);
            if (book is null) return (new { error = "book_not_found" }, 404);

            var now = DateTime.UtcNow;

            if (await _loans.HasOverdueAsync(userId, now, ct))
                return (new { error = "has_overdue_loans" }, 409);

            if (await _loans.CountActiveByUserAsync(userId, ct) >= MaxActiveLoans)
                return (new { error = "loan_limit_reached" }, 409);

            var ready = await _reservations.GetReadyForUserAndBookAsync(userId, book.Id, ct);
            if (ready is not null)
            {
                // у пользователя READY — он забирает удержанную копию
                ready.Status = ReservationStatus.FULFILLED;
                _reservations.Update(ready);
                // available_copies не трогаем: копия была удержана под READY
            }
            else
            {
                if (book.AvailableCopies <= 0)
                    return (new { error = "no_available_copies" }, 409);
                book.AvailableCopies -= 1;
                _books.Update(book);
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
            await _loans.AddAsync(loan, ct);

            //одной транзакцией всё: материализация + изменение book + ready + loan
            await _loans.SaveChangesAsync(ct);

            return (Map(loan), 200);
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
    }
}
