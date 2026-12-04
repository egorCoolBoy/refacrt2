using BookApplication.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Services
{
    public class DbSeeder : IHostedService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        public DbSeeder(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var email = config["SeedLibrarian:Email"];
            var password = config["SeedLibrarian:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
            if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken)) return;

            var lib = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                Name = "Librarian",
                Role = UserRole.LIBRARIAN,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            lib.PasswordHash = hasher.HashPassword(lib, password);
            db.Users.Add(lib);
            await db.SaveChangesAsync(cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
