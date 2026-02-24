using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Application.Common;
using QuitSmoking.Application.QuitPlans;
using QuitSmoking.Infrastructure.AI;
using QuitSmoking.Infrastructure.Persistence;
using QuitSmoking.Infrastructure.Security;

namespace QuitSmoking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        // Connection string is validated at startup time in Program.cs.
        // A meaningful error is thrown there before the host starts accepting requests.
        services.AddDbContext<QuitSmokingDbContext>(options =>
        {
            options.UseNpgsql(connectionString ?? string.Empty);
        });

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ISmokingEventRepository, SmokingEventRepository>();
        services.AddScoped<ICollectionWindowRepository, CollectionWindowRepository>();
        services.AddScoped<IQuitWindowRepository, QuitWindowRepository>();
        services.AddScoped<IQuitPlanRepository, QuitPlanRepository>();
        services.AddScoped<IRelapseEventRepository, RelapseEventRepository>();
        services.AddScoped<IPlanAdjustmentRepository, PlanAdjustmentRepository>();
        services.AddScoped<IPasswordHasherService, PasswordHasherService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IQuitPlanGenerator, DeterministicQuitPlanGenerator>();

        return services;
    }
}
