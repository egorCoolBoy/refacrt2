using BookApplication.Models;
using BookApplication.Models.DTO;
using BookApplication.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BookApplication.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : Controller
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth) => _auth = auth;

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var (body, status) = await _auth.RegisterAsync(req);
            return StatusCode(status, body);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var (body, status) = await _auth.LoginAsync(req);
            return StatusCode(status, body);
        }

        [HttpGet("test")]
        [Authorize(Roles = "LIBRARIAN")]
        public IEnumerable<User> Test()
        {
            return _auth.ShowUsers();
        }
    }
}
