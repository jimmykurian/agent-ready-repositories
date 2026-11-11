using WorkItems.Application;
using WorkItems.Domain;

namespace WorkItems.UnitTests;

public sealed class WorkItemServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly InMemoryWorkItemRepository _repository = new();
    private readonly FixedTimeProvider _timeProvider = new(Now);
    private readonly WorkItemService _service;

    public WorkItemServiceTests()
    {
        _service = new WorkItemService(_repository, _timeProvider);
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

    [Fact]
    public async Task CompleteAsync_completes_an_open_item_and_saves_it()
    {
        var created = await _service.CreateAsync(
            new CreateWorkItemRequest("Write the outline"),
            TestContext.Current.CancellationToken);
        _timeProvider.Now = Now.AddHours(2);

        var result = await _service.CompleteAsync(
            created.Value!.Id,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Completed", result.Value!.Status);
        Assert.Equal(Now.AddHours(2), result.Value.CompletedAtUtc);
        Assert.Equal(Now, result.Value.CreatedAtUtc);
        Assert.Equal(1, _repository.UpdateCount);
        Assert.Equal(WorkItemStatus.Completed, _repository.Items.Single().Status);
    }

    [Fact]
    public async Task CompleteAsync_on_a_completed_item_returns_it_unchanged_without_saving_again()
    {
        var created = await _service.CreateAsync(
            new CreateWorkItemRequest("Write the outline"),
            TestContext.Current.CancellationToken);
        _timeProvider.Now = Now.AddHours(2);
        var first = await _service.CompleteAsync(
            created.Value!.Id,
            TestContext.Current.CancellationToken);
        _timeProvider.Now = Now.AddHours(5);

        var second = await _service.CompleteAsync(
            created.Value.Id,
            TestContext.Current.CancellationToken);

        Assert.True(second.IsSuccess);
        Assert.Equal(first.Value, second.Value);
        Assert.Equal(Now.AddHours(2), second.Value!.CompletedAtUtc);
        Assert.Equal(1, _repository.UpdateCount);
    }

    [Fact]
    public async Task CompleteAsync_returns_not_found_for_an_unknown_id()
    {
        var result = await _service.CompleteAsync(
            Guid.NewGuid(),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.NotFound, result.Error!.Kind);
        Assert.Equal(0, _repository.UpdateCount);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class InMemoryWorkItemRepository : IWorkItemRepository
    {
        public List<WorkItem> Items { get; } = [];

        public Task AddAsync(WorkItem workItem, CancellationToken cancellationToken)
        {
            Items.Add(workItem);
            return Task.CompletedTask;
        }

        public int UpdateCount { get; private set; }

        public Task UpdateAsync(WorkItem workItem, CancellationToken cancellationToken)
        {
            Assert.Contains(workItem, Items);
            UpdateCount++;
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
