namespace WorkItems.Domain;

/// <summary>
/// A unit of work to track. All business rules for a work item live here.
/// </summary>
public sealed class WorkItem
{
    public const int MaxTitleLength = 200;

    // Used by Create and by the persistence layer when loading rows.
    private WorkItem(
        Guid id,
        string title,
        WorkItemStatus status,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? completedAtUtc)
    {
        Id = id;
        Title = title;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        CompletedAtUtc = completedAtUtc;
    }

    public Guid Id { get; }

    public string Title { get; }

    public WorkItemStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    /// <summary>
    /// Creates an open work item. The title is trimmed and must be
    /// 1 to <see cref="MaxTitleLength"/> characters.
    /// </summary>
    public static WorkItem Create(string? title, DateTimeOffset now)
    {
        var trimmed = title?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("Title is required.");
        }

        if (trimmed.Length > MaxTitleLength)
        {
            throw new DomainException(
                $"Title must be {MaxTitleLength} characters or fewer.");
        }

        return new WorkItem(
            Guid.CreateVersion7(),
            trimmed,
            WorkItemStatus.Open,
            UtcTimestamp.From(now),
            completedAtUtc: null);
    }

    /// <summary>
    /// Completes an open work item at <paramref name="now"/>. Completing is
    /// idempotent: an already completed item keeps its original completion
    /// time. This is the only place the status changes.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if the item changed and needs saving;
    /// <see langword="false"/> if it was already completed.
    /// </returns>
    public bool Complete(DateTimeOffset now)
    {
        if (Status == WorkItemStatus.Completed)
        {
            return false;
        }

        Status = WorkItemStatus.Completed;
        CompletedAtUtc = UtcTimestamp.From(now);
        return true;
    }
}
