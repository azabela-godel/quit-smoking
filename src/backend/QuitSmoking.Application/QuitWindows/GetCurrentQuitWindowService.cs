using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.QuitWindows;

public sealed class GetCurrentQuitWindowService
{
    private readonly IQuitWindowRepository quitWindowRepository;

    public GetCurrentQuitWindowService(IQuitWindowRepository quitWindowRepository)
    {
        this.quitWindowRepository = quitWindowRepository;
    }

    public async Task<QuitWindowDto?> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var quitWindow = await quitWindowRepository.FindCurrentByUserIdAsync(userId, cancellationToken);

        if (quitWindow is null)
        {
            return null;
        }

        return new QuitWindowDto(
            quitWindow.Id,
            quitWindow.UserId,
            quitWindow.StartDate,
            quitWindow.EndDate,
            quitWindow.CreatedAtUtc);
    }
}
