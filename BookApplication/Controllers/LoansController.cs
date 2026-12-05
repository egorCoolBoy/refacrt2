using BookApplication.Extensions;
using BookApplication.Models.DTO;
using BookApplication.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookApplication.Controllers
{
    [ApiController]
    [Route("api/loans")]
    [Authorize]
    public class LoansController : ControllerBase
    {
        private readonly ILoanService _loans;
        public LoansController(ILoanService loans) => _loans = loans;

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateLoanRequest req, CancellationToken ct)
        {
            var (body, status) = await _loans.CreateAsync(User.GetUserId(), req, ct);
            return StatusCode(status, body);
        }

        [HttpPost("{id:guid}/return")]
        public async Task<IActionResult> Return(Guid id, CancellationToken ct)
        {
            var (body, status) = await _loans.ReturnAsync(User.GetUserId(), User.IsLibrarian(), id, ct);
            return StatusCode(status, body);
        }


        [HttpPost]
        public async Task<IActionResult> Create2([FromBody] CreateLoanRequest2 requst, CancellationToken ct)
        {
            var req = requst.BookId;
            var req2 = requst.BranchId;

            var (body, status) = await _loans.check();

        }


        [HttpPost("{id:guid}/return")]
        public async Task<IActionResult> Return(Guid id, CancellationToken ct)
        {
            var (body, status) = await _loans.ReturnAsync(User.GetUserId(), User.IsLibrarian(), id, ct);
            return StatusCode(status, body);
        }
    }
}
