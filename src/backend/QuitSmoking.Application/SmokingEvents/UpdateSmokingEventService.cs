using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.SmokingEvents;

public sealed class UpdateSmokingEventService
{
    private readonly ISmokingEventRepository smokingEventRepository;

    public UpdateSmokingEventService(ISmokingEventRepository smokingEventRepository)
    {
        this.smokingEventRepository = smokingEventRepository;
    }

    public async Task<UpdateSmokingEventResult> UpdateAsync(
        UpdateSmokingEventCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var smokingEvent = await smokingEventRepository.FindByIdAsync(command.EventId, cancellationToken);

            if (smokingEvent == null || smokingEvent.UserId != command.UserId)
            {
                return UpdateSmokingEventResult.NotFound();
            }

            smokingEvent.Update(command.EventTimeUtc, command.Count);
            smokingEventRepository.Update(smokingEvent);
            await smokingEventRepository.SaveChangesAsync(cancellationToken);

            return UpdateSmokingEventResult.Success();
        }
        catch (ArgumentException ex)
        {
            return UpdateSmokingEventResult.Failure(ex.Message);
        }
    }
}
