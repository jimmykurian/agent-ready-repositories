using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using WorkItems.Application;
using WorkItems.Domain;
using WorkItems.Infrastructure;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace WorkItems.ArchitectureTests;

/// <summary>
/// Enforces the dependency direction described in AGENTS.md.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly System.Reflection.Assembly DomainAssembly =
        typeof(WorkItem).Assembly;

    private static readonly System.Reflection.Assembly ApplicationAssembly =
        typeof(IWorkItemService).Assembly;

    private static readonly System.Reflection.Assembly InfrastructureAssembly =
        typeof(InfrastructureServiceCollectionExtensions).Assembly;

    private static readonly System.Reflection.Assembly ApiAssembly =
        typeof(Program).Assembly;

    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            DomainAssembly,
            ApplicationAssembly,
            InfrastructureAssembly,
            ApiAssembly)
        .Build();

    private static readonly IObjectProvider<IType> DomainLayer =
        Types().That().ResideInAssembly(DomainAssembly).As("Domain");

    private static readonly IObjectProvider<IType> ApplicationLayer =
        Types().That().ResideInAssembly(ApplicationAssembly).As("Application");

    private static readonly IObjectProvider<IType> InfrastructureLayer =
        Types().That().ResideInAssembly(InfrastructureAssembly)
            .As("Infrastructure");

    private static readonly IObjectProvider<IType> ApiLayer =
        Types().That().ResideInAssembly(ApiAssembly).As("Api");

    [Fact]
    public void Domain_does_not_depend_on_other_layers()
    {
        IArchRule rule = Types().That().Are(DomainLayer)
            .Should().NotDependOnAny(ApplicationLayer)
            .AndShould().NotDependOnAny(InfrastructureLayer)
            .AndShould().NotDependOnAny(ApiLayer);

        rule.Check(Architecture);
    }

    [Fact]
    public void Application_does_not_depend_on_Infrastructure_or_Api()
    {
        IArchRule rule = Types().That().Are(ApplicationLayer)
            .Should().NotDependOnAny(InfrastructureLayer)
            .AndShould().NotDependOnAny(ApiLayer);

        rule.Check(Architecture);
    }

    [Fact]
    public void Only_Program_in_Api_depends_on_Infrastructure()
    {
        IArchRule rule = Types().That().Are(ApiLayer)
            .And().AreNot(typeof(Program))
            .Should().NotDependOnAny(InfrastructureLayer)
            .Because("endpoints must go through IWorkItemService");

        rule.Check(Architecture);
    }

    [Fact]
    public void Only_Program_in_Api_depends_on_EF_Core()
    {
        IArchRule rule = Types().That().Are(ApiLayer)
            .And().AreNot(typeof(Program))
            .Should().NotDependOnAnyTypesThat()
            .ResideInNamespaceMatching(
                @"^(Microsoft\.EntityFrameworkCore|Npgsql)")
            .Because("endpoints must not query the database directly");

        rule.Check(Architecture);
    }

    [Fact]
    public void Domain_and_Application_do_not_depend_on_EF_Core()
    {
        IArchRule rule = Types().That().Are(DomainLayer)
            .Or().Are(ApplicationLayer)
            .Should().NotDependOnAnyTypesThat()
            .ResideInNamespaceMatching(
                @"^(Microsoft\.EntityFrameworkCore|Npgsql)");

        rule.Check(Architecture);
    }
}
