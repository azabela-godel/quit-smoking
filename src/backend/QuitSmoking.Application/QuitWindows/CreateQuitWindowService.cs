using QuitSmoking.Application.Common;
using QuitSmoking.Domain.QuitWindows;

namespace QuitSmoking.Application.QuitWindows;

public sealed class CreateQuitWindowService
{
    private readonly IQuitWindowRepository quitWindowRepository;

    public CreateQuitWindowService(IQuitWindowRepository quitWindowRepository)
    {
        this.quitWindowRepository = quitWindowRepository;
    }

    public async Task<CreateQuitWindowResult> ExecuteAsync(CreateQuitWindowCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var quitWindow = QuitWindow.Create(command.UserId, command.StartDate, command.EndDate);
            await quitWindowRepository.AddAsync(quitWindow, cancellationToken);
            await quitWindowRepository.SaveChangesAsync(cancellationToken);

            return new CreateQuitWindowResult.Success(
                quitWindow.Id,
                quitWindow.UserId,
                quitWindow.StartDate,
                quitWindow.EndDate,
                quitWindow.CreatedAtUtc);
        }
        catch (ArgumentException ex)
        {
            return new CreateQuitWindowResult.Failure(ex.Message);
        }
    }
}
