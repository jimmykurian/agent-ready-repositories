---
name: add-tests
description: Add unit, integration or architecture tests to the Work Items API. Use when asked to test a change, cover a missing case, reproduce a bug with a test, or enforce a new architecture rule.
---

# Add tests

## Pick the project

| You are testing | Project | Needs Docker |
| --- | --- | --- |
| A rule on `WorkItem` or logic in `WorkItemService` | `tests/WorkItems.UnitTests` | no |
| An HTTP status code, response body, or database round trip | `tests/WorkItems.IntegrationTests` | yes |
| Which project or namespace may depend on which | `tests/WorkItems.ArchitectureTests` | no |

## Steps

1. Name the behavior in one sentence. That sentence, with underscores, is
   the test name: `Create_rejects_a_missing_title`.
2. Write the test.
   - **Unit:** build inputs directly. For time, pass a fixed
     `DateTimeOffset` or the `FixedTimeProvider` in
     `WorkItemServiceTests.cs`. No database, no HTTP.
   - **Integration:** add to a class that takes `WorkItemsApiFactory` as
     an `IClassFixture`. Call the API through `factory.CreateClient()`.
     Assert the status code first, then the body. Each test creates the
     data it needs; do not depend on another test's rows.
   - **Architecture:** add a `[Fact]` to `LayerDependencyTests.cs` using
     ArchUnitNET. Build the rule with `Types().That()...Should()...` and
     end with `rule.Check(Architecture)`; a failure lists the offending
     types.
3. Pass `TestContext.Current.CancellationToken` to async calls.
4. Run the one project, and see the new test **fail** for the right
   reason before the production code exists or with the code reverted:

   ```bash
   dotnet test --project tests/WorkItems.UnitTests
   ```

5. Make it pass, then run everything:

   ```bash
   dotnet build
   dotnet format --verify-no-changes
   dotnet test
   ```

## Done when

- Each new behavior has a test that failed before the change and passes
  after it.
- Error paths are covered, not only the success path.
- `dotnet test` passes with zero failed and zero skipped, and you quote
  the summary line.
- No existing test was deleted, skipped or loosened to get there.
