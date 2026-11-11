using WorkItems.Api.Endpoints;
using WorkItems.Application;
using WorkItems.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the only place the API wires up Infrastructure.
var connectionString =
    builder.Configuration.GetConnectionString("WorkItems")
    ?? throw new InvalidOperationException(
        "Connection string 'WorkItems' is not configured. " +
        "See README.md, 'Set up the database'.");

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IWorkItemService, WorkItemService>();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapWorkItemEndpoints();

app.Run();
