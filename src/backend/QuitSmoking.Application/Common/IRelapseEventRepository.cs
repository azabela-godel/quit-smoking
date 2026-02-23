using QuitSmoking.Domain.Relapses;

namespace QuitSmoking.Application.Common;

public interface IRelapseEventRepository
{
    Task<RelapseEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<RelapseEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(RelapseEvent relapseEvent, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
