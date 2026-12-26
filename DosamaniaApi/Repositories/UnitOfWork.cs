using DosamaniaApi.Data;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly DosamaniaDbContext _db;

    public UnitOfWork(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}
