using WorkItems.Domain;

namespace WorkItems.Application;

/// <summary>
/// Persistence abstraction. Implemented in WorkItems.Infrastructure.
/// </summary>
public interface IWorkItemRepository
{
    Task AddAsync(WorkItem workItem, CancellationToken cancellationToken);

    /// <summary>
    /// Saves changes made to a work item that already exists.
    /// </summary>
    Task UpdateAsync(WorkItem workItem, CancellationToken cancellationToken);

    Task<WorkItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<WorkItem>> ListAsync(CancellationToken cancellationToken);
}
