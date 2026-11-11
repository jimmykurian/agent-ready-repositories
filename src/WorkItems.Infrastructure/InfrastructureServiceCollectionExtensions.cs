using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Application;
using WorkItems.Infrastructure.Persistence;

namespace WorkItems.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers PostgreSQL persistence and its health check.
    /// Called once from the API composition root.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<WorkItemsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IWorkItemRepository, WorkItemRepository>();

        services.AddHealthChecks()
            .AddDbContextCheck<WorkItemsDbContext>("database");

        return services;
    }
}
