using Microsoft.EntityFrameworkCore;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class UserAccessRepository : IUserAccessRepository
{
    private readonly TomatoDbContext _db;

    public UserAccessRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<UserAuthSnapshot?> GetUserAuthSnapshotAsync(int userId, CancellationToken ct = default)
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserAuthSnapshot(u.Id, u.Role, u.Status))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<int?> GetMerchantRestaurantIdAsync(int ownerId, CancellationToken ct = default)
    {
        return await _db.Restaurants
            .AsNoTracking()
            .Where(r => r.OwnerId == ownerId)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(ct);
    }
}
