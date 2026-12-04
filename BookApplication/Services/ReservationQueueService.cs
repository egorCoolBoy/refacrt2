using BookApplication.Models;
using BookApplication.Repositories;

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
        private readonly IReservationRepository _reservations;
        private readonly IBookRepository _books;

        public ReservationQueueService(IReservationRepository reservations, IBookRepository books)
        {
            _reservations = reservations;
            _books = books;
        }

        public async Task MaterializeAsync(CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;

            //Внешний цикл — на случай, если после сдвига новая READY тоже окажется истёкшей
            //(теоретически возможно при ручной правке данных / тестовом времени).
            while (true)
            {
                var expired = await _reservations.GetExpiredReadyAsync(now, ct);
                if (expired.Count == 0) break;

                foreach (var r in expired)
                {
                    r.Status = ReservationStatus.EXPIRED;
                    _reservations.Update(r);
                }

                //сдвиг очереди для каждой затронутой книги
                foreach (var bookId in expired.Select(r => r.BookId).Distinct())
                    await AdvanceQueueForBookAsync(bookId, ct);

                //если после сдвига появились новые истёкшие — цикл продолжит
            }
        }

        public async Task AdvanceQueueForBookAsync(Guid bookId, CancellationToken ct = default)
        {
            var book = await _books.GetByIdAsync(bookId, ct);
            if (book is null) return;

            var next = await _reservations.GetFirstWaitingAsync(bookId, ct);
            if (next is not null)
            {
                next.Status = ReservationStatus.READY;
                next.ExpiresAt = DateTime.UtcNow.AddHours(48);
                _reservations.Update(next);
                //available_copies не увеличивается — копия удержана под READY
            }
            else
            {
                book.AvailableCopies += 1;
                _books.Update(book);
            }
        }
    }
}
