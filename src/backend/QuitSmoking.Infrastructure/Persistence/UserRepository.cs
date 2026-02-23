using Microsoft.EntityFrameworkCore;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly QuitSmokingDbContext dbContext;

    public UserRepository(QuitSmokingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        return dbContext.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public Task<User?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        return dbContext.Users.FirstOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Users.FindAsync([id], cancellationToken).AsTask();
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        return dbContext.Users.AddAsync(user, cancellationToken).AsTask();
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
