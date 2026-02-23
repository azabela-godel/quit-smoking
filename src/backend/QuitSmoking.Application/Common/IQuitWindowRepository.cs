using QuitSmoking.Domain.QuitWindows;

namespace QuitSmoking.Application.Common;

public interface IQuitWindowRepository
{
    Task<QuitWindow?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<QuitWindow?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<QuitWindow>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(QuitWindow quitWindow, CancellationToken cancellationToken = default);
    void Update(QuitWindow quitWindow);
    void Delete(QuitWindow quitWindow);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
