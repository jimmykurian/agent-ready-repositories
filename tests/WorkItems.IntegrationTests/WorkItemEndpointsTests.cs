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
}
