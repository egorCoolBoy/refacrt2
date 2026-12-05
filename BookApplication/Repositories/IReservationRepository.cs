using BookApplication.Models;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Repositories
{
    public interface IReservationRepository : IRepository<Reservation>
    {
        Task<Reservation?> GetFirstWaitingAsync(Guid bookId, Guid branchId, CancellationToken ct = default);
        Task<Reservation?> GetReadyForUserAndBookAsync(Guid userId, Guid bookId, Guid branchId, CancellationToken ct = default);
        Task<int> CountActiveByUserAsync(Guid userId, CancellationToken ct = default);
        Task<List<Reservation>> GetActiveByUserAsync(Guid userId, CancellationToken ct = default);
        Task<List<Reservation>> GetExpiredReadyAsync(DateTime now, CancellationToken ct = default);
    }

    public class ReservationRepository : EfRepository<Reservation>, IReservationRepository
    {
        public ReservationRepository(AppDbContext db) : base(db) { }

        public Task<Reservation?> GetActiveForUserAndBookAsync(Guid userId, Guid bookId, CancellationToken ct = default)
            => Db.Reservations.FirstOrDefaultAsync(r =>
                    r.UserId == userId && r.BookId == bookId
                    && (r.Status == ReservationStatus.WAITING || r.Status == ReservationStatus.READY), ct);

        public Task<Reservation?> GetReadyForUserAndBookAsync(Guid userId, Guid bookId, CancellationToken ct = default)
            => Db.Reservations.FirstOrDefaultAsync(r =>
                    r.UserId == userId && r.BookId == bookId
                    && r.Status == ReservationStatus.READY, ct);

        public Task<Reservation?> GetFirstWaitingAsync(Guid bookId, CancellationToken ct = default)
            => Db.Reservations
                 .Where(r => r.BookId == bookId && r.Status == ReservationStatus.WAITING)
                 .OrderBy(r => r.CreatedAt)
                 .FirstOrDefaultAsync(ct);

        public Task<List<Reservation>> GetExpiredReadyAsync(DateTime now, CancellationToken ct = default)
            => Db.Reservations
                 .Where(r => r.Status == ReservationStatus.READY && r.ExpiresAt != null && r.ExpiresAt < now)
                 .ToListAsync(ct);

        public Task<int> CountReadyByBookAsync(Guid bookId, CancellationToken ct = default)
            => Db.Reservations.CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.READY, ct);
    }
}
