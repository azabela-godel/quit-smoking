using QuitSmoking.Domain.CollectionWindows;

namespace QuitSmoking.Application.Common;

public interface ICollectionWindowRepository
{
    Task<CollectionWindow?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CollectionWindow?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<CollectionWindow>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(CollectionWindow collectionWindow, CancellationToken cancellationToken = default);
    void Update(CollectionWindow collectionWindow);
    void Delete(CollectionWindow collectionWindow);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
