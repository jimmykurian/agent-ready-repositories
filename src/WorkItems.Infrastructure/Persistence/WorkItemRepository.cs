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

    public async Task UpdateAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        // An item loaded by GetByIdAsync is already tracked, so only its
        // changed columns are written. Attach anything else as modified.
        if (dbContext.Entry(workItem).State == EntityState.Detached)
        {
            dbContext.WorkItems.Update(workItem);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
