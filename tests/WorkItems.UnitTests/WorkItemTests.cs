using WorkItems.Domain;

namespace WorkItems.UnitTests;

public sealed class WorkItemTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 11, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Create_returns_an_open_item_with_no_completion_time()
    {
        var workItem = WorkItem.Create("Write the outline", Now);

        Assert.NotEqual(Guid.Empty, workItem.Id);
        Assert.Equal("Write the outline", workItem.Title);
        Assert.Equal(WorkItemStatus.Open, workItem.Status);
        Assert.Equal(Now, workItem.CreatedAtUtc);
        Assert.Null(workItem.CompletedAtUtc);
    }

    [Fact]
    public void Create_trims_the_title()
    {
        var workItem = WorkItem.Create("  Write the outline  ", Now);

        Assert.Equal("Write the outline", workItem.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_a_missing_title(string? title)
    {
        var exception = Assert.Throws<DomainException>(
            () => WorkItem.Create(title, Now));

        Assert.Equal("Title is required.", exception.Message);
    }

    [Fact]
    public void Create_accepts_a_title_at_the_maximum_length()
    {
        var title = new string('a', WorkItem.MaxTitleLength);

        var workItem = WorkItem.Create(title, Now);

        Assert.Equal(WorkItem.MaxTitleLength, workItem.Title.Length);
    }

    [Fact]
    public void Create_rejects_a_title_over_the_maximum_length()
    {
        var title = new string('a', WorkItem.MaxTitleLength + 1);

        Assert.Throws<DomainException>(() => WorkItem.Create(title, Now));
    }

    [Fact]
    public void Create_stores_the_creation_time_in_utc()
    {
        var local = new DateTimeOffset(
            2026, 11, 11, 4, 30, 0, TimeSpan.FromHours(-5));

        var workItem = WorkItem.Create("Write the outline", local);

        Assert.Equal(TimeSpan.Zero, workItem.CreatedAtUtc.Offset);
        Assert.Equal(local, workItem.CreatedAtUtc);
    }

    [Fact]
    public void Complete_marks_an_open_item_completed_at_the_given_time()
    {
        var workItem = WorkItem.Create("Write the outline", Now);
        var completedAt = Now.AddHours(2);

        var changed = workItem.Complete(completedAt);

        Assert.True(changed);
        Assert.Equal(WorkItemStatus.Completed, workItem.Status);
        Assert.Equal(completedAt, workItem.CompletedAtUtc);
        Assert.Equal(Now, workItem.CreatedAtUtc);
    }

    [Fact]
    public void Complete_stores_the_completion_time_in_utc()
    {
        var workItem = WorkItem.Create("Write the outline", Now);
        var local = new DateTimeOffset(
            2026, 11, 11, 6, 30, 0, TimeSpan.FromHours(-5));

        workItem.Complete(local);

        Assert.Equal(TimeSpan.Zero, workItem.CompletedAtUtc!.Value.Offset);
        Assert.Equal(local, workItem.CompletedAtUtc);
    }

    [Fact]
    public void Complete_truncates_the_completion_time_to_microseconds()
    {
        var workItem = WorkItem.Create("Write the outline", Now);

        workItem.Complete(Now.AddTicks(15));

        Assert.Equal(Now.AddTicks(10), workItem.CompletedAtUtc);
    }

    [Fact]
    public void Complete_keeps_the_first_completion_time_when_repeated()
    {
        var workItem = WorkItem.Create("Write the outline", Now);
        var firstCompletedAt = Now.AddHours(1);
        workItem.Complete(firstCompletedAt);

        var changed = workItem.Complete(Now.AddHours(5));

        Assert.False(changed);
        Assert.Equal(WorkItemStatus.Completed, workItem.Status);
        Assert.Equal(firstCompletedAt, workItem.CompletedAtUtc);
    }
}
