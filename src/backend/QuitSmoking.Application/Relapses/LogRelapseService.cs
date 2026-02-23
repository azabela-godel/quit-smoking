using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Relapses;

namespace QuitSmoking.Application.Relapses;

public sealed class LogRelapseService
{
    private readonly IRelapseEventRepository relapseEventRepository;

    public LogRelapseService(IRelapseEventRepository relapseEventRepository)
    {
        this.relapseEventRepository = relapseEventRepository;
    }

    public async Task<LogRelapseResult> LogAsync(
        LogRelapseCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var relapseEvent = RelapseEvent.Create(
                command.UserId,
                command.RelapseTimeUtc,
                command.Note);

            await relapseEventRepository.AddAsync(relapseEvent, cancellationToken);
            await relapseEventRepository.SaveChangesAsync(cancellationToken);

            return LogRelapseResult.Success(
                relapseEvent.Id, 
                relapseEvent.RelapseTimeUtc, 
                relapseEvent.Note);
        }
        catch (ArgumentException ex)
        {
            return LogRelapseResult.Failure(ex.Message);
        }
    }
}
