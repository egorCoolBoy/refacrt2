using BookApplication.Models;
using BookApplication.Repositories;

namespace BookApplication.Services
{
    public interface IUserService
    {
        Task<(object? body, int status)> SetStatusAsync(Guid userId, bool isActive, CancellationToken ct = default);
    }

    public class UserService : IUserService
    {
        private readonly IUserRepository _users;
        private readonly IReservationRepository _reservations;
        private readonly IReservationQueueService _queue;

        public UserService(IUserRepository users, IReservationRepository reservations, IReservationQueueService queue)
        { _users = users; _reservations = reservations; _queue = queue; }

        public async Task<(object? body, int status)> SetStatusAsync(Guid userId, bool isActive, CancellationToken ct = default)
        {
            var user = await _users.GetByIdAsync(userId, ct);
            if (user is null) return (new { error = "user_not_found" }, 404);
            if (user.Role != UserRole.READER)
                return (new { error = "wrong_role" }, 403);

            user.IsActive = isActive;
            _users.Update(user);

            if (!isActive)
            {
                var active = await _reservations.GetActiveByUserAsync(userId, ct);
                foreach (var r in active)
                {
                    var wasReady = r.Status == ReservationStatus.READY;
                    r.Status = ReservationStatus.CANCELLED;
                    _reservations.Update(r);
                    if (wasReady)
                        await _queue.AdvanceQueueForBookInBranchAsync(r.BookId, r.BranchId, ct);
                }
            }

            await _users.SaveChangesAsync(ct);
            return (new { id = user.Id, is_active = user.IsActive }, 200);
        }
    }
}
