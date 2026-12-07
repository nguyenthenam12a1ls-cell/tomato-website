namespace Tomato.Application.Interfaces.Repositories;

public interface IUserAccessRepository
{
    Task<UserAuthSnapshot?> GetUserAuthSnapshotAsync(int userId, CancellationToken ct = default);
    Task<int?> GetMerchantRestaurantIdAsync(int ownerId, CancellationToken ct = default);
}

public sealed record UserAuthSnapshot(int Id, string Role, string Status);
