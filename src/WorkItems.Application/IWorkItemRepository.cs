using WorkItems.Domain;

namespace WorkItems.Application;

/// <summary>
/// Persistence abstraction. Implemented in WorkItems.Infrastructure.
/// </summary>
public interface IWorkItemRepository
{
    Task AddAsync(WorkItem workItem, CancellationToken cancellationToken);

    Task<WorkItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<WorkItem>> ListAsync(CancellationToken cancellationToken);
}
