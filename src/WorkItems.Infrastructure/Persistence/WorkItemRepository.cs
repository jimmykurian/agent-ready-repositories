using Microsoft.EntityFrameworkCore;
using WorkItems.Application;
using WorkItems.Domain;

namespace WorkItems.Infrastructure.Persistence;

internal sealed class WorkItemRepository(WorkItemsDbContext dbContext)
    : IWorkItemRepository
{
    public async Task AddAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        dbContext.WorkItems.Add(workItem);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<WorkItem?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        dbContext.WorkItems
            .SingleOrDefaultAsync(workItem => workItem.Id == id, cancellationToken);

    public async Task<IReadOnlyList<WorkItem>> ListAsync(
        CancellationToken cancellationToken) =>
        await dbContext.WorkItems
            .AsNoTracking()
            .OrderBy(workItem => workItem.CreatedAtUtc)
            .ThenBy(workItem => workItem.Id)
            .ToListAsync(cancellationToken);
}
