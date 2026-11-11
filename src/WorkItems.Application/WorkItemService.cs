using WorkItems.Domain;

namespace WorkItems.Application;

public sealed class WorkItemService(
    IWorkItemRepository repository,
    TimeProvider timeProvider) : IWorkItemService
{
    public async Task<ServiceResult<WorkItemResponse>> CreateAsync(
        CreateWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        WorkItem workItem;
        try
        {
            workItem = WorkItem.Create(request.Title, timeProvider.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return ServiceResult.Validation<WorkItemResponse>(ex.Message);
        }

        await repository.AddAsync(workItem, cancellationToken);

        return ServiceResult.Success(WorkItemResponse.From(workItem));
    }

    public async Task<ServiceResult<WorkItemResponse>> GetAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var workItem = await repository.GetByIdAsync(id, cancellationToken);

        return workItem is null
            ? ServiceResult.NotFound<WorkItemResponse>(
                $"Work item '{id}' was not found.")
            : ServiceResult.Success(WorkItemResponse.From(workItem));
    }

    public async Task<ServiceResult<WorkItemResponse>> CompleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var workItem = await repository.GetByIdAsync(id, cancellationToken);

        if (workItem is null)
        {
            return ServiceResult.NotFound<WorkItemResponse>(
                $"Work item '{id}' was not found.");
        }

        if (workItem.Complete(timeProvider.GetUtcNow()))
        {
            await repository.UpdateAsync(workItem, cancellationToken);
        }

        return ServiceResult.Success(WorkItemResponse.From(workItem));
    }

    public async Task<IReadOnlyList<WorkItemResponse>> ListAsync(
        CancellationToken cancellationToken)
    {
        var workItems = await repository.ListAsync(cancellationToken);

        return [.. workItems.Select(WorkItemResponse.From)];
    }
}
