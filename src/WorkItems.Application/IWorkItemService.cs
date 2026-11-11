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

    Task<IReadOnlyList<WorkItemResponse>> ListAsync(
        CancellationToken cancellationToken);
}
