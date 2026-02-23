using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.CollectionWindows;

public sealed class GetCurrentCollectionWindowService
{
    private readonly ICollectionWindowRepository collectionWindowRepository;

    public GetCurrentCollectionWindowService(ICollectionWindowRepository collectionWindowRepository)
    {
        this.collectionWindowRepository = collectionWindowRepository;
    }

    public async Task<CollectionWindowDto?> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var collectionWindow = await collectionWindowRepository.FindCurrentByUserIdAsync(userId, cancellationToken);

        if (collectionWindow is null)
        {
            return null;
        }

        return new CollectionWindowDto(
            collectionWindow.Id,
            collectionWindow.UserId,
            collectionWindow.StartDate,
            collectionWindow.EndDate,
            collectionWindow.CreatedAtUtc);
    }
}
