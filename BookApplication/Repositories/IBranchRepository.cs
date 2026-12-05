using BookApplication.Models;
using Microsoft.EntityFrameworkCore;
namespace BookApplication.Repositories;

public interface IBranchRepository : IRepository<Branch>
{
    Task<Branch?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
}

public class BranchRepository : EfRepository<Branch>, IBranchRepository
{
    public BranchRepository(AppDbContext db) : base(db) { }
    public Task<Branch?> GetByCodeAsync(string code, CancellationToken ct = default)
        => Db.Branches.FirstOrDefaultAsync(b => b.Code == code, ct);
    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default)
        => Db.Branches.AnyAsync(b => b.Code == code, ct);
}