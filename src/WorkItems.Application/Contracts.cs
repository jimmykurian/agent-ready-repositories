using WorkItems.Domain;

namespace WorkItems.Application;

public sealed record CreateWorkItemRequest(string? Title);

public sealed record WorkItemResponse(
    Guid Id,
    string Title,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc)
{
    public static WorkItemResponse From(WorkItem workItem)
    {
        ArgumentNullException.ThrowIfNull(workItem);

        return new WorkItemResponse(
            workItem.Id,
            workItem.Title,
            workItem.Status.ToString(),
            workItem.CreatedAtUtc,
            workItem.CompletedAtUtc);
    }
}
