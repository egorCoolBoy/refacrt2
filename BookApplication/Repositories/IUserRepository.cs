using BookApplication.Models;
using Microsoft.EntityFrameworkCore;

namespace BookApplication.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
        IEnumerable<User> ShowUsers();

        User? GetById(int id);
    }

    public class UserRepository : EfRepository<User>, IUserRepository
    {
        public UserRepository(AppDbContext db) : base(db) { }

        public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
            => Db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
            => Db.Users.AnyAsync(u => u.Email == email, ct);

        public IEnumerable<User> ShowUsers()
        {
            return Db.Users.ToArray();
        }

        public User? GetById(int id)
        {
           return Db.Users.Find(id);
        }
        

    }
}
