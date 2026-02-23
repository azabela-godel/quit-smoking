using QuitSmoking.Application.Common;
using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.Application.SmokingEvents;

public sealed class LogSmokingEventService
{
    private readonly ISmokingEventRepository smokingEventRepository;

    public LogSmokingEventService(ISmokingEventRepository smokingEventRepository)
    {
        this.smokingEventRepository = smokingEventRepository;
    }

    public async Task<LogSmokingEventResult> LogAsync(
        LogSmokingEventCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var smokingEvent = SmokingEvent.Create(
                command.UserId,
                command.EventTimeUtc,
                command.Count);

            await smokingEventRepository.AddAsync(smokingEvent, cancellationToken);
            await smokingEventRepository.SaveChangesAsync(cancellationToken);

            return LogSmokingEventResult.Success(smokingEvent.Id, smokingEvent.EventTimeUtc);
        }
        catch (ArgumentException ex)
        {
            return LogSmokingEventResult.Failure(ex.Message);
        }
    }
}
