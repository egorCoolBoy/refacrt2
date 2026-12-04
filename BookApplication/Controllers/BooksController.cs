using BookApplication.Models.DTO;
using BookApplication.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookApplication.Controllers
{
    [ApiController]
    [Route("api/books")]
    public class BooksController : ControllerBase
    {
        private readonly IBookService _books;
        public BooksController(IBookService books) => _books = books;

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] BookQuery q, CancellationToken ct)
        {
            var (body, status) = await _books.GetCatalogAsync(q, ct);
            return StatusCode(status, body);
        }

        [HttpPost]
        [Authorize(Roles = "LIBRARIAN")]
        public async Task<IActionResult> Create([FromBody] CreateBookRequest req, CancellationToken ct)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var (body, status) = await _books.CreateAsync(req, ct);
            return StatusCode(status, body);
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "LIBRARIAN")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBookRequest req, CancellationToken ct)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var (body, status) = await _books.UpdateAsync(id, req, ct);
            return StatusCode(status, body);
        }
    }
}
