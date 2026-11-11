using System.Net;
using System.Net.Http.Json;
using WorkItems.Application;

namespace WorkItems.IntegrationTests;

public sealed class WorkItemEndpointsTests(WorkItemsApiFactory factory)
    : IClassFixture<WorkItemsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Cancel =>
        TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_returns_200_when_the_database_is_reachable()
    {
        var response = await _client.GetAsync(
            new Uri("/health", UriKind.Relative), Cancel);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Created_item_can_be_read_back_unchanged()
    {
        var createResponse = await _client.PostAsJsonAsync(
            new Uri("/work-items", UriKind.Relative),
            new CreateWorkItemRequest("Write the outline"),
            Cancel);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);
        Assert.NotNull(created);
        Assert.Equal(
            $"/work-items/{created.Id}",
            createResponse.Headers.Location?.OriginalString);

        var fetched = await _client.GetFromJsonAsync<WorkItemResponse>(
            new Uri($"/work-items/{created.Id}", UriKind.Relative), Cancel);

        Assert.Equal(created, fetched);
        Assert.Equal("Open", fetched!.Status);
        Assert.Null(fetched.CompletedAtUtc);
    }

    [Fact]
    public async Task Create_with_a_blank_title_returns_400()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/work-items", UriKind.Relative),
            new CreateWorkItemRequest("  "),
            Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Create_with_malformed_json_returns_400()
    {
        using var content = new StringContent(
            "{\"title\":",
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync(
            new Uri("/work-items", UriKind.Relative), content, Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_with_an_unknown_id_returns_404()
    {
        var response = await _client.GetAsync(
            new Uri($"/work-items/{Guid.NewGuid()}", UriKind.Relative), Cancel);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_with_a_title_over_200_characters_returns_400()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/work-items", UriKind.Relative),
            new CreateWorkItemRequest(new string('a', 201)),
            Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_trims_the_title()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/work-items", UriKind.Relative),
            new CreateWorkItemRequest("  Padded title  "),
            Cancel);

        var created = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);
        Assert.Equal("Padded title", created!.Title);
    }

    [Fact]
    public async Task Get_with_an_unknown_id_returns_a_problem_response()
    {
        var response = await _client.GetAsync(
            new Uri($"/work-items/{Guid.NewGuid()}", UriKind.Relative), Cancel);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_with_an_id_that_is_not_a_guid_returns_404()
    {
        var response = await _client.GetAsync(
            new Uri("/work-items/not-a-guid", UriKind.Relative), Cancel);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task List_returns_items_oldest_first()
    {
        var first = await CreateAsync("Older item");
        var second = await CreateAsync("Newer item");

        var items = await _client.GetFromJsonAsync<List<WorkItemResponse>>(
            new Uri("/work-items", UriKind.Relative), Cancel);

        var ids = items!.Select(item => item.Id).ToList();
        Assert.True(ids.IndexOf(first.Id) < ids.IndexOf(second.Id));
    }

    [Fact]
    public async Task OpenApi_document_lists_the_work_item_routes()
    {
        var document = await _client.GetStringAsync(
            new Uri("/openapi/v1.json", UriKind.Relative), Cancel);

        Assert.Contains("\"/work-items\"", document, StringComparison.Ordinal);
        Assert.Contains(
            "\"/work-items/{id}\"", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task List_includes_a_created_item()
    {
        var createResponse = await _client.PostAsJsonAsync(
            new Uri("/work-items", UriKind.Relative),
            new CreateWorkItemRequest("Review the draft"),
            Cancel);
        var created = await createResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);

        var items = await _client.GetFromJsonAsync<List<WorkItemResponse>>(
            new Uri("/work-items", UriKind.Relative), Cancel);

        Assert.Contains(items!, item => item.Id == created!.Id);
    }

    [Fact]
    public async Task Complete_an_open_item_returns_200_with_the_completed_item()
    {
        var created = await CreateAsync("Finish the draft");
        var earliest = TimeProvider.System.GetUtcNow().AddMinutes(-1);

        var response = await CompleteAsync(created.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var completed = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);
        Assert.NotNull(completed);
        Assert.Equal(created.Id, completed.Id);
        Assert.Equal(created.Title, completed.Title);
        Assert.Equal(created.CreatedAtUtc, completed.CreatedAtUtc);
        Assert.Equal("Completed", completed.Status);
        Assert.NotNull(completed.CompletedAtUtc);
        Assert.Equal(TimeSpan.Zero, completed.CompletedAtUtc.Value.Offset);
        Assert.InRange(
            completed.CompletedAtUtc.Value,
            earliest,
            TimeProvider.System.GetUtcNow().AddMinutes(1));
    }

    [Fact]
    public async Task Completed_item_can_be_read_back_unchanged()
    {
        var created = await CreateAsync("Persist the completion");
        var response = await CompleteAsync(created.Id);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var completed = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);

        var fetched = await _client.GetFromJsonAsync<WorkItemResponse>(
            new Uri($"/work-items/{created.Id}", UriKind.Relative), Cancel);

        Assert.Equal(completed, fetched);
        Assert.Equal("Completed", fetched!.Status);
        Assert.NotNull(fetched.CompletedAtUtc);
    }

    [Fact]
    public async Task Complete_an_already_completed_item_returns_200_and_keeps_the_first_timestamp()
    {
        var created = await CreateAsync("Complete me twice");
        var firstResponse = await CompleteAsync(created.Id);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var first = await firstResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);

        var secondResponse = await CompleteAsync(created.Id);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var second = await secondResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);
        Assert.Equal(first, second);
        Assert.NotNull(second!.CompletedAtUtc);
    }

    [Fact]
    public async Task Complete_with_an_unknown_id_returns_a_404_problem_response()
    {
        var response = await CompleteAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Complete_with_an_id_that_is_not_a_guid_returns_404()
    {
        var response = await _client.PostAsync(
            new Uri("/work-items/not-a-guid/complete", UriKind.Relative),
            content: null,
            Cancel);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_document_lists_the_complete_route()
    {
        var document = await _client.GetStringAsync(
            new Uri("/openapi/v1.json", UriKind.Relative), Cancel);

        Assert.Contains(
            "\"/work-items/{id}/complete\"", document, StringComparison.Ordinal);
    }

    private async Task<WorkItemResponse> CreateAsync(string title)
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/work-items", UriKind.Relative),
            new CreateWorkItemRequest(title),
            Cancel);
        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel))!;
    }

    private Task<HttpResponseMessage> CompleteAsync(Guid id) =>
        _client.PostAsync(
            new Uri($"/work-items/{id}/complete", UriKind.Relative),
            content: null,
            Cancel);
}
