namespace WorkItems.Application;

/// <summary>
/// Entry point for work item use cases. API endpoints call this interface.
/// </summary>
public interface IWorkItemService
{
    Task<ServiceResult<WorkItemResponse>> CreateAsync(
        CreateWorkItemRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<WorkItemResponse>> GetAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>
    /// Completes a work item. Idempotent: an already completed item is
    /// returned unchanged.
    /// </summary>
    Task<ServiceResult<WorkItemResponse>> CompleteAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<WorkItemResponse>> ListAsync(
        CancellationToken cancellationToken);
}
