using QuitSmoking.Application.Common;
using QuitSmoking.Domain.CollectionWindows;

namespace QuitSmoking.Application.CollectionWindows;

public sealed class CreateCollectionWindowService
{
    private readonly ICollectionWindowRepository collectionWindowRepository;

    public CreateCollectionWindowService(ICollectionWindowRepository collectionWindowRepository)
    {
        this.collectionWindowRepository = collectionWindowRepository;
    }

    public async Task<CreateCollectionWindowResult> ExecuteAsync(CreateCollectionWindowCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var collectionWindow = CollectionWindow.Create(command.UserId, command.StartDate, command.EndDate);
            await collectionWindowRepository.AddAsync(collectionWindow, cancellationToken);
            await collectionWindowRepository.SaveChangesAsync(cancellationToken);

            return new CreateCollectionWindowResult.Success(
                collectionWindow.Id,
                collectionWindow.UserId,
                collectionWindow.StartDate,
                collectionWindow.EndDate,
                collectionWindow.CreatedAtUtc);
        }
        catch (ArgumentException ex)
        {
            return new CreateCollectionWindowResult.Failure(ex.Message);
        }
    }
}
