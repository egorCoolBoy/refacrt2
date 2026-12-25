using BookApplication.Models;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Services
{
    public interface IReservationQueueService
    {
        //Переводит истёкшие READY в EXPIRED и каскадно сдвигает очередь
        Task MaterializeAsync(CancellationToken ct = default);

        //Сдвигает очередь для книги: следующая WAITING → READY, иначе available_copies += 1
        Task AdvanceQueueForBookAsync(Guid bookId, CancellationToken ct = default);
    }

    public class ReservationQueueService : IReservationQueueService
    {
        private readonly AppDbContext _db;

        public ReservationQueueService(AppDbContext db)
        {
            _db = db;
        }

        public async Task MaterializeAsync(CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;

            while (true)
            {
                var expired = await _db.Reservations
                    .Where(r => r.Status == ReservationStatus.READY && r.ExpiresAt != null && r.ExpiresAt < now)
                    .ToListAsync(ct);
                if (expired.Count == 0) break;

                foreach (var reservation in expired)
                {
                    reservation.Status = ReservationStatus.EXPIRED;
                    _db.Reservations.Update(reservation);
                }

                foreach (var bookId in expired.Select(r => r.BookId).Distinct())
                    await AdvanceQueueForBookAsync(bookId, ct);
            }
        }

        public async Task AdvanceQueueForBookAsync(Guid bookId, CancellationToken ct = default)
        {
            var book = await _db.Books.FindAsync([bookId], ct);
            if (book is null) return;

            var next = await _db.Reservations
                .Where(r => r.BookId == bookId && r.Status == ReservationStatus.WAITING)
                .OrderBy(r => r.CreatedAt)
                .FirstOrDefaultAsync(ct);
            if (next is not null)
            {
                next.Status = ReservationStatus.READY;
                next.ExpiresAt = DateTime.UtcNow.AddHours(48);
                _db.Reservations.Update(next);
                //available_copies не увеличивается — копия удержана под READY
            }
            else
            {
                book.AvailableCopies += 1;
                _db.Books.Update(book);
            }
        }
    }
}
