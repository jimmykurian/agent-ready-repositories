using Microsoft.EntityFrameworkCore;
using WorkItems.Domain;

namespace WorkItems.Infrastructure.Persistence;

public sealed class WorkItemsDbContext(
    DbContextOptions<WorkItemsDbContext> options) : DbContext(options)
{
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(WorkItemsDbContext).Assembly);
    }
}
