using BookApplication.Models;
using BookApplication.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Services
{
    public interface IReservationService
    {
        Task<(object? body, int status)> CreateAsync(Guid userId, CreateReservationRequest req, CancellationToken ct = default);
        Task<(object? body, int status)> CancelAsync(Guid callerId, bool isLibrarian, Guid reservationId, CancellationToken ct = default);
    }

    public class ReservationService : IReservationService
    {
        private readonly AppDbContext _db;
        private readonly IReservationQueueService _queue;

        public ReservationService(AppDbContext db, IReservationQueueService queue)
        {
            _db = db;
            _queue = queue;
        }

        public async Task<(object? body, int status)> CreateAsync(Guid userId, CreateReservationRequest req, CancellationToken ct = default)
        {
            await _queue.MaterializeAsync(ct);

            var book = await _db.Books.FindAsync([req.BookId], ct);
            if (book is null) return (new { error = "book_not_found" }, 404);

            if (book.AvailableCopies > 0)
                return (new { error = "book_is_available" }, 409);

            var now = DateTime.UtcNow;
            if (await _db.Loans.AnyAsync(l => l.UserId == userId && l.ReturnedAt == null && l.DueAt < now, ct))
                return (new { error = "has_overdue_loans" }, 409);

            var active = await _db.Reservations.FirstOrDefaultAsync(r =>
                r.UserId == userId && r.BookId == book.Id
                && (r.Status == ReservationStatus.WAITING || r.Status == ReservationStatus.READY), ct);
            if (active is not null)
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
            await _db.Reservations.AddAsync(res, ct);
            await _db.SaveChangesAsync(ct);

            return (Map(res), 200);
        }

        public async Task<(object? body, int status)> CancelAsync(
            Guid callerId, bool isLibrarian, Guid reservationId, CancellationToken ct = default)
        {
            var res = await _db.Reservations.FindAsync([reservationId], ct);
            if (res is null) return (new { error = "not_found" }, 404);

            if (!isLibrarian && res.UserId != callerId)
                return (new { error = "forbidden" }, 403);

            var result = res.Cancel();

            if (result == CancellationResult.AlreadyFulfilled)
                return (new { error = "already_fulfilled" }, 409);

            if (result == CancellationResult.NotActive)
                return (new { error = "not_active" }, 409);

            _db.Reservations.Update(res);

            if (result == CancellationResult.CopyReleased)
                await _queue.AdvanceQueueForBookAsync(res.BookId, ct);

            await _db.SaveChangesAsync(ct);
            return (new { ok = true }, 200);
        }

        public static ReservationDto Map(Reservation r) => new(
            r.Id, r.BookId, r.UserId, r.CreatedAt, r.ExpiresAt, r.Status.ToString());
    }
}
