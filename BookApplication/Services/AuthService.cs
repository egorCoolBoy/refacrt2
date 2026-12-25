using BookApplication.Models;
using BookApplication.Models.DTO;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Services
{

    public interface IAuthService
    {
        Task<(object? body, int status)> RegisterAsync(RegisterRequest req);
        Task<(object? body, int status)> LoginAsync(LoginRequest req);
        public IEnumerable<User> ShowUsers();
    }

    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher<User> _hasher;
        private readonly ITokenService _tokens;

        public AuthService(AppDbContext db, IPasswordHasher<User> hasher, ITokenService tokens)
        {
            _db = db;
            _hasher = hasher;
            _tokens = tokens;
        }

        public IEnumerable<User> ShowUsers() => _db.Users.ToArray();

        public async Task<(object? body, int status)> RegisterAsync(RegisterRequest req)
        {
            var email = req.Email.Trim().ToLowerInvariant();

            if (await _db.Users.AnyAsync(u => u.Email == email))
                return (new { error = "email_taken" }, 409);

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                Name = req.Name.Trim(),
                Role = UserRole.READER,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = _hasher.HashPassword(user, req.Password);

            await _db.Users.AddAsync(user);
            await _db.SaveChangesAsync();

            return (new UserPublicDto(
                user.Id, user.Email, user.Name,
                user.Role.ToString(), user.IsActive, user.CreatedAt), 200);
        }

        public async Task<(object? body, int status)> LoginAsync(LoginRequest req)
        {
            var email = req.Email.Trim().ToLowerInvariant();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user is null || !user.IsActive)
                return (new { error = "invalid_credentials" }, 401);

            var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password);
            if (verify == PasswordVerificationResult.Failed)
                return (new { error = "invalid_credentials" }, 401);

            if (verify == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, req.Password);
                _db.Users.Update(user);
                await _db.SaveChangesAsync();
            }

            var token = _tokens.CreateToken(user);
            var dto = new LoginResponse(token,
                new UserShortDto(user.Id, user.Email, user.Name, user.Role.ToString()));
            return (dto, 200);
        }
    }
}
