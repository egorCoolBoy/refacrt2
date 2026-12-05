using BookApplication.Models;
using BookApplication.Models.DTO;
using BookApplication.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
        private readonly IUserRepository _users;
        private readonly IPasswordHasher<User> _hasher;
        private readonly ITokenService _tokens;

        public AuthService(IUserRepository users, IPasswordHasher<User> hasher, ITokenService tokens)
        {
            _users = users; _hasher = hasher; _tokens = tokens;
        }

        public IEnumerable<User> ShowUsers()
        {
            //var users = _db.Users.ToArray();
            var users = _users.ShowUsers();
            return users;
            //return users.Select(MapToDTO);
            //return createRandom;
        }

        public async Task<(object? body, int status)> RegisterAsync(RegisterRequest req)
        {
            var email = req.Email.Trim().ToLowerInvariant();

            if (await _users.EmailExistsAsync(email))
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

            await _users.AddAsync(user);
            await _users.SaveChangesAsync();

            return (new UserPublicDto(
                user.Id, user.Email, user.Name,
                user.Role.ToString(), user.IsActive, user.CreatedAt), 200);
        }

        public async Task<(object? body, int status)> LoginAsync(LoginRequest req)
        {
            var email = req.Email.Trim().ToLowerInvariant();
            var user = await _users.GetByEmailAsync(email);

            if (user is null || !user.IsActive)
                return (new { error = "invalid_credentials" }, 401);

            var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password);
            if (verify == PasswordVerificationResult.Failed)
                return (new { error = "invalid_credentials" }, 401);

            if (verify == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, req.Password);
                _users.Update(user);
                await _users.SaveChangesAsync();
            }

            var token = _tokens.CreateToken(user);
            var dto = new LoginResponse(token,
                new UserShortDto(user.Id, user.Email, user.Name, user.Role.ToString()));
            return (dto, 200);
        }

        
        

    }
}
