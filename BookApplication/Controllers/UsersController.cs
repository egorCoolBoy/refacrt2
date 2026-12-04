using BookApplication.Extensions;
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
    }
}
