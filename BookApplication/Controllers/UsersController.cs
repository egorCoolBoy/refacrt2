using BookApplication.Extensions;
using BookApplication.Models;
using BookApplication.Models.DTO;
using BookApplication.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookApplication.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly ILoanService _loans;
        public UsersController(ILoanService loans) => _loans = loans;

        [HttpGet("{id:guid}/loans")]
        public async Task<IActionResult> GetLoans(
            Guid id,
            [FromQuery] string? filter,
            CancellationToken ct)
        {
            var (body, status) = await _loans.GetUserLoansAsync(
                User.GetUserId(), User.IsLibrarian(), id, filter, ct);
            return StatusCode(status, body);
        }

        //PATCH /api/users/{id}/status
        [HttpPatch("{id:guid}/status")]
        [Authorize(Roles = "LIBRARIAN")]
        public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusRequest req, CancellationToken ct)
        {
            var (body, status) = await _users.SetStatusAsync(id, req.IsActive, ct);
            return StatusCode(status, body);
        }

    }
}
