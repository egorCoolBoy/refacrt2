using BookApplication.Extensions;
using BookApplication.Models.DTO;
using BookApplication.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookApplication.Controllers
{
    [ApiController]
    [Route("api/reservations")]
    [Authorize]
    public class ReservationsController : ControllerBase
    {
        private readonly IReservationService _reservations;
        public ReservationsController(IReservationService reservations) => _reservations = reservations;

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReservationRequest req, CancellationToken ct)
        {
            var (body, status) = await _reservations.CreateAsync(User.GetUserId(), req, ct);
            return StatusCode(status, body);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        {
            var (body, status) = await _reservations.CancelAsync(User.GetUserId(), User.IsLibrarian(), id, ct);
            return StatusCode(status, body);
        }
    }
}
