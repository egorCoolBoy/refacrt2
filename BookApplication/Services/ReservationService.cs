using BookApplication.Models;
using BookApplication.Models.DTO;
using BookApplication.Repositories;

namespace BookApplication.Services
{
    public interface IReservationService
    {
        Task<(object? body, int status)> CreateAsync(Guid userId, CreateReservationRequest req, CancellationToken ct = default);
        Task<(object? body, int status)> CancelAsync(Guid callerId, bool isLibrarian, Guid reservationId, CancellationToken ct = default);
    }

    public class ReservationService : IReservationService
    {
        private readonly IReservationRepository _reservations;
        private readonly IBookRepository _books;
        private readonly ILoanRepository _loans;
        private readonly IReservationQueueService _queue;

        public ReservationService(
            IReservationRepository reservations,
            IBookRepository books,
            ILoanRepository loans,
            IReservationQueueService queue)
        {
            _reservations = reservations;
            _books = books;
            _loans = loans;
            _queue = queue;
        }

        public async Task<(object? body, int status)> CreateAsync(Guid userId, CreateReservationRequest req, CancellationToken ct = default)
        {
            await _queue.MaterializeAsync(ct);

            var book = await _books.GetByIdAsync(req.BookId, ct);
            if (book is null) return (new { error = "book_not_found" }, 404);

            if (book.AvailableCopies > 0)
                return (new { error = "book_is_available" }, 409);

            var now = DateTime.UtcNow;
            if (await _loans.HasOverdueAsync(userId, now, ct))
                return (new { error = "has_overdue_loans" }, 409);

            if (await _reservations.GetActiveForUserAndBookAsync(userId, book.Id, ct) is not null)
                return (new { error = "already_reserved" }, 409);

            var res = new Reservation
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                BookId = book.Id,
                CreatedAt = now,
                ExpiresAt = null,
                Status = ReservationStatus.WAITING
            };
            await _reservations.AddAsync(res, ct);
            await _reservations.SaveChangesAsync(ct);

            return (Map(res), 200);
        }

        public async Task<(object? body, int status)> CancelAsync(
            Guid callerId, bool isLibrarian, Guid reservationId, CancellationToken ct = default)
        {
            var res = await _reservations.GetByIdAsync(reservationId, ct);
            if (res is null) return (new { error = "not_found" }, 404);

            if (!isLibrarian && res.UserId != callerId)
                return (new { error = "forbidden" }, 403);

            if (res.Status == ReservationStatus.FULFILLED)
                return (new { error = "already_fulfilled" }, 409);

            if (res.Status is ReservationStatus.CANCELLED or ReservationStatus.EXPIRED)
                return (new { error = "not_active" }, 409);

            var wasReady = res.Status == ReservationStatus.READY;

            res.Status = ReservationStatus.CANCELLED;
            _reservations.Update(res);

            //освобождение удержанной копии — только если она была READY
            if (wasReady)
                await _queue.AdvanceQueueForBookAsync(res.BookId, ct);

            await _reservations.SaveChangesAsync(ct);
            return (new { ok = true }, 200);
        }

        public static ReservationDto Map(Reservation r) => new(
            r.Id, r.BookId, r.UserId, r.CreatedAt, r.ExpiresAt, r.Status.ToString());
    }
}
