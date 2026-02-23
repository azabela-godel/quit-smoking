using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.SmokingEvents;

public sealed class DeleteSmokingEventService
{
    private readonly ISmokingEventRepository smokingEventRepository;

    public DeleteSmokingEventService(ISmokingEventRepository smokingEventRepository)
    {
        this.smokingEventRepository = smokingEventRepository;
    }

    public async Task<DeleteSmokingEventResult> DeleteAsync(
        DeleteSmokingEventCommand command,
        CancellationToken cancellationToken = default)
    {
        var smokingEvent = await smokingEventRepository.FindByIdAsync(command.EventId, cancellationToken);

        if (smokingEvent == null || smokingEvent.UserId != command.UserId)
        {
            return DeleteSmokingEventResult.NotFound();
        }

        smokingEventRepository.Delete(smokingEvent);
        await smokingEventRepository.SaveChangesAsync(cancellationToken);

        return DeleteSmokingEventResult.Success();
    }
}
