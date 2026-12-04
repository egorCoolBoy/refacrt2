using BookApplication.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace BookApplication.Repositories
{
    public class EfRepository<T> : IRepository<T> where T : class
    {
        protected readonly AppDbContext Db;
        protected readonly DbSet<T> Set;

        public EfRepository(AppDbContext db)
        {
            Db = db;
            Set = db.Set<T>();
        }

        public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
            => Set.FindAsync(new object[] { id }, ct).AsTask();

        public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
            => await Set.ToListAsync(ct);

        public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
            => await Set.Where(predicate).ToListAsync(ct);

        public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
            => Set.AnyAsync(predicate, ct);

        public async Task<T> AddAsync(T entity, CancellationToken ct = default)
        {
            await Set.AddAsync(entity, ct);
            return entity;
        }

        public void Update(T entity) => Set.Update(entity);

        public void Remove(T entity) => Set.Remove(entity);

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Db.SaveChangesAsync(ct);
    }
}
