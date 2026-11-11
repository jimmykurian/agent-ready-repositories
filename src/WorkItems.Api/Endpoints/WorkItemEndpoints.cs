using Microsoft.AspNetCore.Http.HttpResults;
using WorkItems.Application;
using WorkItems.Infrastructure.Persistence;

namespace WorkItems.Api.Endpoints;

internal static class WorkItemEndpoints
{
    public static IEndpointRouteBuilder MapWorkItemEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/work-items").WithTags("Work items");

        group.MapPost("/", CreateAsync)
            .WithName("CreateWorkItem")
            .WithSummary("Creates an open work item.");

        group.MapGet("/{id:guid}", GetAsync)
            .WithName("GetWorkItem")
            .WithSummary("Returns one work item by ID.");

        group.MapGet("/", ListAsync)
            .WithName("ListWorkItems")
            .WithSummary("Lists work items, oldest first.");

        // Violation: reads the database directly from the endpoint.
        group.MapGet("/count", (WorkItemsDbContext dbContext) =>
            TypedResults.Ok(dbContext.WorkItems.Count()));

        return app;
    }

    private static async Task<Results<Created<WorkItemResponse>, ValidationProblem>>
        CreateAsync(
            CreateWorkItemRequest request,
            IWorkItemService service,
            CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["title"] = [result.Error!.Message],
                });
        }

        var workItem = result.Value!;
        return TypedResults.Created($"/work-items/{workItem.Id}", workItem);
    }

    private static async Task<Results<Ok<WorkItemResponse>, ProblemHttpResult>>
        GetAsync(
            Guid id,
            IWorkItemService service,
            CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(result.Value!)
            : TypedResults.Problem(
                detail: result.Error!.Message,
                statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<IReadOnlyList<WorkItemResponse>>> ListAsync(
        IWorkItemService service,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.ListAsync(cancellationToken));
}
