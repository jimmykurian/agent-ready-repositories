using WorkItems.Application;
using WorkItems.Domain;

namespace WorkItems.UnitTests;

public sealed class WorkItemServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly InMemoryWorkItemRepository _repository = new();
    private readonly WorkItemService _service;

    public WorkItemServiceTests()
    {
        _service = new WorkItemService(_repository, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task CreateAsync_saves_and_returns_the_new_item()
    {
        var result = await _service.CreateAsync(
            new CreateWorkItemRequest("Write the outline"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Open", result.Value!.Status);
        Assert.Equal(Now, result.Value.CreatedAtUtc);
        Assert.Single(_repository.Items);
    }

    [Fact]
    public async Task CreateAsync_returns_a_validation_error_for_a_blank_title()
    {
        var result = await _service.CreateAsync(
            new CreateWorkItemRequest(" "),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.Validation, result.Error!.Kind);
        Assert.Empty(_repository.Items);
    }

    [Fact]
    public async Task GetAsync_returns_an_existing_item()
    {
        var created = await _service.CreateAsync(
            new CreateWorkItemRequest("Write the outline"),
            TestContext.Current.CancellationToken);

        var result = await _service.GetAsync(
            created.Value!.Id,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(created.Value, result.Value);
    }

    [Fact]
    public async Task ListAsync_returns_every_saved_item()
    {
        await _service.CreateAsync(
            new CreateWorkItemRequest("First"),
            TestContext.Current.CancellationToken);
        await _service.CreateAsync(
            new CreateWorkItemRequest("Second"),
            TestContext.Current.CancellationToken);

        var items = await _service.ListAsync(
            TestContext.Current.CancellationToken);

        Assert.Equal(["First", "Second"], items.Select(item => item.Title));
    }

    [Fact]
    public async Task GetAsync_returns_not_found_for_an_unknown_id()
    {
        var result = await _service.GetAsync(
            Guid.NewGuid(),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.NotFound, result.Error!.Kind);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryWorkItemRepository : IWorkItemRepository
    {
        public List<WorkItem> Items { get; } = [];

        public Task AddAsync(WorkItem workItem, CancellationToken cancellationToken)
        {
            Items.Add(workItem);
            return Task.CompletedTask;
        }

        public Task<WorkItem?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id));

        public Task<IReadOnlyList<WorkItem>> ListAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<WorkItem>>(Items);
    }
}
