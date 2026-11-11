using System.Reflection;
using NetArchTest.Rules;
using WorkItems.Application;
using WorkItems.Domain;

namespace WorkItems.ArchitectureTests;

/// <summary>
/// Enforces the dependency direction described in AGENTS.md.
/// </summary>
public sealed class LayerDependencyTests
{
    private const string Application = "WorkItems.Application";
    private const string Infrastructure = "WorkItems.Infrastructure";
    private const string Api = "WorkItems.Api";

    private static readonly Assembly DomainAssembly =
        typeof(WorkItem).Assembly;

    private static readonly Assembly ApplicationAssembly =
        typeof(IWorkItemService).Assembly;

    [Fact]
    public void Domain_does_not_depend_on_other_layers()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(Application, Infrastructure, Api)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Application_does_not_depend_on_Infrastructure_or_Api()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(Infrastructure, Api)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Domain_and_Application_do_not_depend_on_EF_Core()
    {
        var result = Types.InAssemblies([DomainAssembly, ApplicationAssembly])
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    private static string Describe(NetArchTest.Rules.TestResult result) =>
        result.IsSuccessful
            ? string.Empty
            : "Offending types: " +
              string.Join(", ", result.FailingTypeNames ?? []);
}
