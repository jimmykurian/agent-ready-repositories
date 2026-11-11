# Headless session transcript

Generated from the raw `stream-json` output of the session described in
`docs/demonstration.md`. Assistant text is verbatim. Tool inputs are
shortened to the command or file path; tool results are cut to 12 lines.
The home directory is replaced with `~`.

**Tool call: Skill**

````text
implement-feature
````

**Tool result:**

````text
Launching skill: implement-feature
````

**Tool call: Read**

````text
AGENTS.md
````

**Tool result:**

````text
1	# AGENTS.md
2	
3	Context for AI coding agents working in this repository. Humans can read it too.
4	
5	This file is guidance. It is not enforcement. The tests and checks listed
6	under "Verify" are what decide whether a change is acceptable. Run them
7	before you report that a change is done.
8	
9	## What this is
10	
11	Work Items API: a small ASP.NET Core Minimal API on .NET 10 that tracks
12	work items in PostgreSQL through EF Core.
... (99 more lines)
````

**Tool call: Bash**

````text
git ls-files && git show --stat HEAD | head -30
````

**Tool result:**

````text
.claude/skills/add-tests/SKILL.md
.claude/skills/implement-feature/SKILL.md
.claude/skills/review-change/SKILL.md
.config/dotnet-tools.json
.editorconfig
.env.example
.gitattributes
.github/workflows/ci.yml
.gitignore
AGENTS.md
CLAUDE.md
Directory.Build.props
... (60 more lines)
````

**Tool call: Bash**

````text
cat docs/DECISIONS.md docs/PROGRESS.md .claude/skills/add-tests/SKILL.md src/WorkItems.Domain/*.cs src/WorkItems.Application/*.cs src/WorkItems.Api/Endpoints/WorkItemEndpoints.cs src/WorkItems.Api/WorkItems.Api.http src/WorkItems.Infrastructure/Persistence/WorkItemRepository.cs src/WorkItems.Infrastructure/Persistence/WorkItemConfiguration.cs
````

**Tool result:**

````text
# Decisions

Each entry: what was chosen, why, and what would change it.
Dates are when the decision was recorded.

## D1. Brief defaults adopted (2026-11-11)

C# on .NET 10 (SDK 10.0.203 pinned in `global.json`), ASP.NET Core
Minimal API, PostgreSQL 17 through EF Core, four `src` projects, xUnit,
Testcontainers. No deviation from the brief's table except D5 and D6.

## D2. License: MIT (2026-11-11)
... (719 more lines)
````

**Tool call: Bash**

````text
cat tests/WorkItems.UnitTests/WorkItemServiceTests.cs tests/WorkItems.UnitTests/WorkItemTests.cs tests/WorkItems.IntegrationTests/*.cs README.md docs/architecture.md docs/validation-matrix.md; docker info >/dev/null 2>&1 && echo DOCKER_OK || echo DOCKER_DOWN
````

**Tool result (error):**

````text
This Bash command contains multiple operations. The following part requires approval: docker info
````

**Tool call: Bash**

````text
cat tests/WorkItems.UnitTests/WorkItemServiceTests.cs tests/WorkItems.UnitTests/WorkItemTests.cs tests/WorkItems.IntegrationTests/*.cs README.md docs/architecture.md docs/validation-matrix.md
````

**Tool result:**

````text
using WorkItems.Application;
using WorkItems.Domain;

namespace WorkItems.UnitTests;

public sealed class WorkItemServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly InMemoryWorkItemRepository _repository = new();
    private readonly WorkItemService _service;
... (642 more lines)
````

**Tool call: Bash**

````text
docker info --format '{{.ServerVersion}}'
````

**Tool result (error):**

````text
This command requires approval
````

**Tool call: Bash**

````text
python3 - <<'EOF'
import re
p='tests/WorkItems.UnitTests/WorkItemTests.cs'
s=open(p).read()
new='''
    [Fact]
    public void Complete_marks_an_open_item_completed_at_the_given_time()
    {
        var workItem = WorkItem.Create("Write the outline", Now);
        var completedAt = Now.AddHours(2);

        var changed = workItem.Complete(completedAt);

        Assert.True(changed);
        Assert.Equal(WorkItemStatus.Completed, workItem.Status);
        Assert.Equal(completedAt, workItem.CompletedAtUtc);
    }

    [Fact]
    public void Complete_stores_the_completion_time_in_utc_with_microsecond_precision()
    {
        var workItem = WorkItem.Create("Write the outline", Now);
        var local = new DateTimeOffset(
            2026, 11, 11, 6, 30, 0, TimeSpan.FromHours(-5)).AddTicks(1234567);

        workItem.Complete(local);

        var completedAtUtc = workItem.CompletedAtUtc!.Value;
        Assert.Equal(TimeSpan.Zero, completedAtUtc.Offset);
        Assert.Equal(local.AddTicks(-7), completedAtUtc);
    }

    [Fact]
    public void Complete_on_a_completed_item_keeps_the_original_completion_time()
    {
        var workItem = WorkItem.Create("Write the outline", Now);
        var firstCompletion = Now.AddHours(1);
        workItem.Complete(firstCompletion);

        var changed = workItem.Complete(Now.AddHours(5));

        Assert.False(changed);
        Assert.Equal(WorkItemStatus.Completed, workItem.Status);
        Assert.Equal(firstCompletion, workItem.CompletedAtUtc);
    }
}
'''
s=s.rstrip()
assert s.endswith('}')
s=s[:-1].rstrip()+'\n'+new
open(p,'w').write(s)

p='tests/WorkItems.UnitTests/WorkItemServiceTests.cs'
s=open(p).read()
s=s.replace('''    private readonly InMemoryWorkItemRepository _repository = new();
    private readonly WorkItemService _service;

    public WorkItemServiceTests()
    {
        _service = new WorkItemService(_repository, new FixedTimeProvider(Now));
    }
''','''    private readonly InMemoryWorkItemRepository _repository = new();
    private readonly FixedTimeProvider _timeProvider = new(Now);
    private readonly WorkItemService _service;

    public WorkItemServiceTests()
    {
        _service = new WorkItemService(_repository, _timeProvider);
    }
''')
s=s.replace('''    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
''','''    [Fact]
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
''')
s=s.replace('''        public Task<WorkItem?> GetByIdAsync(''','''        public int UpdateCount { get; private set; }

        public Task UpdateAsync(WorkItem workItem, CancellationToken cancellationToken)
        {
            Assert.Contains(workItem, Items);
            UpdateCount++;
            return Task.CompletedTask;
        }

        public Task<WorkItem?> GetByIdAsync(''')
open(p,'w').write(s)

p='tests/WorkItems.IntegrationTests/WorkItemEndpointsTests.cs'
s=open(p).read()
new='''
    [Fact]
    public async Task Complete_an_open_item_returns_200_with_the_completed_item()
    {
        var created = await CreateAsync("Finish the draft");
        var before = DateTimeOffset.UtcNow.AddSeconds(-5);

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
            before,
            DateTimeOffset.UtcNow.AddSeconds(5));
    }

    [Fact]
    public async Task Completed_item_is_persisted_and_reads_back_unchanged()
    {
        var created = await CreateAsync("Persist the completion");
        var response = await CompleteAsync(created.Id);
        var completed = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);

        var fetched = await _client.GetFromJsonAsync<WorkItemResponse>(
            new Uri($"/work-items/{created.Id}", UriKind.Relative), Cancel);

        Assert.Equal(completed, fetched);
        Assert.Equal("Completed", fetched!.Status);
    }

    [Fact]
    public async Task Complete_a_completed_item_returns_200_and_keeps_the_original_timestamp()
    {
        var created = await CreateAsync("Complete me twice");
        var first = await (await CompleteAsync(created.Id)).Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);

        var response = await CompleteAsync(created.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var second = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>(Cancel);
        Assert.Equal(first, second);

        var fetched = await _client.GetFromJsonAsync<WorkItemResponse>(
            new Uri($"/work-items/{created.Id}", UriKind.Relative), Cancel);
        Assert.Equal(first, fetched);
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
            "\\"/work-items/{id}/complete\\"", document, StringComparison.Ordinal);
    }

    private Task<HttpResponseMessage> CompleteAsync(Guid id) =>
        _client.PostAsync(
            new Uri($"/work-items/{id}/complete", UriKind.Relative),
            content: null,
            Cancel);

    private async Task<WorkItemResponse> CreateAsync(string title)'''
s=s.replace('''    private async Task<WorkItemResponse> CreateAsync(string title)''',new.lstrip('\n') if False else new[1:],1)
s=s.replace('''        Assert.Contains(items!, item => item.Id == created!.Id);
    }
    [Fact]''','''        Assert.Contains(items!, item => item.Id == created!.Id);
    }

    [Fact]''')
open(p,'w').write(s)
EOF
dotnet test --project tests/WorkItems.UnitTests 2>&1 | grep -E "error|Passed|Failed|succeeded|failed" | sort -u | head -20
````

**Tool result (error):**

````text
This Bash command contains multiple operations. The following part requires approval: python3 - <<'EOF'
import re
p='tests/WorkItems.UnitTests/WorkItemTests.cs'
s=open(p).read()
new='''
    [Fact]
    public void Complete_marks_an_open_item_completed_at_the_given_time()
    {
        var workItem = WorkItem.Create("Write the outline", Now);
        var completedAt = Now.AddHours(2);

        var changed = workItem.Complete(completedAt);
... (245 more lines)
````

**Tool call: Edit**

````text
tests/WorkItems.UnitTests/WorkItemTests.cs
````

**Tool result:**

````text
The file tests/WorkItems.UnitTests/WorkItemTests.cs has been updated successfully.
````

**Tool call: Edit**

````text
tests/WorkItems.UnitTests/WorkItemServiceTests.cs
````

**Tool result:**

````text
The file tests/WorkItems.UnitTests/WorkItemServiceTests.cs has been updated successfully.
````

**Tool call: Edit**

````text
tests/WorkItems.UnitTests/WorkItemServiceTests.cs
````

**Tool result:**

````text
The file tests/WorkItems.UnitTests/WorkItemServiceTests.cs has been updated successfully.
````

**Tool call: Edit**

````text
tests/WorkItems.UnitTests/WorkItemServiceTests.cs
````

**Tool result:**

````text
The file tests/WorkItems.UnitTests/WorkItemServiceTests.cs has been updated successfully.
````

**Tool call: Edit**

````text
tests/WorkItems.IntegrationTests/WorkItemEndpointsTests.cs
````

**Tool result:**

````text
The file tests/WorkItems.IntegrationTests/WorkItemEndpointsTests.cs has been updated successfully.
````

**Tool call: Bash**

````text
dotnet test --project tests/WorkItems.UnitTests 2>&1 | tail -15
````

**Tool result:**

````text
tests/WorkItems.UnitTests/WorkItemTests.cs(78,32): error CS1061: 'WorkItem' does not contain a definition for 'Complete' and no accessible extension method 'Complete' accepting a first argument of type 'WorkItem' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
tests/WorkItems.UnitTests/WorkItemTests.cs(92,18): error CS1061: 'WorkItem' does not contain a definition for 'Complete' and no accessible extension method 'Complete' accepting a first argument of type 'WorkItem' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
tests/WorkItems.UnitTests/WorkItemTests.cs(104,18): error CS1061: 'WorkItem' does not contain a definition for 'Complete' and no accessible extension method 'Complete' accepting a first argument of type 'WorkItem' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
tests/WorkItems.UnitTests/WorkItemTests.cs(106,32): error CS1061: 'WorkItem' does not contain a definition for 'Complete' and no accessible extension method 'Complete' accepting a first argument of type 'WorkItem' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
tests/WorkItems.UnitTests/WorkItemServiceTests.cs(95,37): error CS1061: 'WorkItemService' does not contain a definition for 'CompleteAsync' and no accessible extension method 'CompleteAsync' accepting a first argument of type 'WorkItemService' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
tests/WorkItems.UnitTests/WorkItemServiceTests.cs(114,36): error CS1061: 'WorkItemService' does not contain a definition for 'CompleteAsync' and no accessible extension method 'CompleteAsync' accepting a first argument of type 'WorkItemService' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
tests/WorkItems.UnitTests/WorkItemServiceTests.cs(119,37): error CS1061: 'WorkItemService' does not contain a definition for 'CompleteAsync' and no accessible extension method 'CompleteAsync' accepting a first argument of type 'WorkItemService' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
tests/WorkItems.UnitTests/WorkItemServiceTests.cs(132,37): error CS1061: 'WorkItemService' does not contain a definition for 'CompleteAsync' and no accessible extension method 'CompleteAsync' accepting a first argument of type 'WorkItemService' could be found (are you missing a using directive or an assembly reference?) [tests/WorkItems.UnitTests/WorkItems.UnitTests.csproj]
Get projects properties with MSBuild didn't execute properly with exit code: 1.
````

**Assistant:**

Unit tests fail as expected (no `Complete` / `CompleteAsync` yet). Now the implementation, domain outward.

**Tool call: Edit**

````text
src/WorkItems.Domain/WorkItem.cs
````

**Tool result:**

````text
The file src/WorkItems.Domain/WorkItem.cs has been updated successfully.
````

**Tool call: Edit**

````text
src/WorkItems.Application/IWorkItemRepository.cs
````

**Tool result:**

````text
The file src/WorkItems.Application/IWorkItemRepository.cs has been updated successfully.
````

**Tool call: Edit**

````text
src/WorkItems.Application/IWorkItemService.cs
````

**Tool result:**

````text
The file src/WorkItems.Application/IWorkItemService.cs has been updated successfully.
````

**Tool call: Edit**

````text
src/WorkItems.Application/WorkItemService.cs
````

**Tool result:**

````text
The file src/WorkItems.Application/WorkItemService.cs has been updated successfully.
````

**Tool call: Edit**

````text
src/WorkItems.Infrastructure/Persistence/WorkItemRepository.cs
````

**Tool result:**

````text
The file src/WorkItems.Infrastructure/Persistence/WorkItemRepository.cs has been updated successfully.
````

**Tool call: Edit**

````text
src/WorkItems.Api/Endpoints/WorkItemEndpoints.cs
````

**Tool result:**

````text
The file src/WorkItems.Api/Endpoints/WorkItemEndpoints.cs has been updated successfully.
````

**Tool call: Edit**

````text
src/WorkItems.Api/Endpoints/WorkItemEndpoints.cs
````

**Tool result:**

````text
The file src/WorkItems.Api/Endpoints/WorkItemEndpoints.cs has been updated successfully.
````

**Tool call: Edit**

````text
src/WorkItems.Api/WorkItems.Api.http
````

**Tool result:**

````text
The file src/WorkItems.Api/WorkItems.Api.http has been updated successfully.
````

**Tool call: Edit**

````text
README.md
````

**Tool result:**

````text
The file README.md has been updated successfully.
````

**Tool call: Edit**

````text
docs/architecture.md
````

**Tool result:**

````text
The file docs/architecture.md has been updated successfully.
````

**Tool call: Edit**

````text
docs/architecture.md
````

**Tool result:**

````text
The file docs/architecture.md has been updated successfully.
````

**Tool call: Edit**

````text
docs/architecture.md
````

**Tool result:**

````text
The file docs/architecture.md has been updated successfully.
````

**Tool call: Bash**

````text
dotnet build 2>&1 | tail -6
````

**Tool call: Bash**

````text
dotnet format --verify-no-changes; echo "format exit code: $?"
````

**Tool call: Bash**

````text
dotnet test 2>&1 | tail -40
````

**Tool result:**

````text
Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:04.53
````

**Tool result (error):**

````text
This Bash command contains multiple operations. The following part requires approval: echo "format exit code: $?"
````

**Tool result:**

````text
Running tests from tests/WorkItems.IntegrationTests/bin/Debug/net10.0/WorkItems.IntegrationTests.dll (net10.0|arm64)
Running tests from tests/WorkItems.UnitTests/bin/Debug/net10.0/WorkItems.UnitTests.dll (net10.0|arm64)
Running tests from tests/WorkItems.ArchitectureTests/bin/Debug/net10.0/WorkItems.ArchitectureTests.dll (net10.0|arm64)
tests/WorkItems.UnitTests/bin/Debug/net10.0/WorkItems.UnitTests.dll (net10.0|arm64) passed (2s 423ms)
tests/WorkItems.ArchitectureTests/bin/Debug/net10.0/WorkItems.ArchitectureTests.dll (net10.0|arm64) passed (2s 732ms)
tests/WorkItems.IntegrationTests/bin/Debug/net10.0/WorkItems.IntegrationTests.dll (net10.0|arm64) passed (8s 237ms)

Test run summary: Passed!
  tests/WorkItems.ArchitectureTests/bin/Debug/net10.0/WorkItems.ArchitectureTests.dll (net10.0|arm64) passed (2s 732ms)
  tests/WorkItems.IntegrationTests/bin/Debug/net10.0/WorkItems.IntegrationTests.dll (net10.0|arm64) passed (8s 237ms)
  tests/WorkItems.UnitTests/bin/Debug/net10.0/WorkItems.UnitTests.dll (net10.0|arm64) passed (2s 423ms)

... (5 more lines)
````

**Tool call: Bash**

````text
dotnet format --verify-no-changes
````

**Tool call: Edit**

````text
docs/validation-matrix.md
````

**Tool call: Edit**

````text
docs/validation-matrix.md
````

**Tool result:**

````text
(Bash completed with no output)
````

**Tool result:**

````text
The file docs/validation-matrix.md has been updated successfully.
````

**Tool result:**

````text
The file docs/validation-matrix.md has been updated successfully.
````

**Tool call: Bash**

````text
dotnet test --project tests/WorkItems.UnitTests 2>&1 | tail -5
````

**Tool call: Bash**

````text
dotnet test --project tests/WorkItems.IntegrationTests 2>&1 | tail -5
````

**Tool call: Bash**

````text
git status --short
````

**Tool result:**

````text
  total: 21
  failed: 0
  succeeded: 21
  skipped: 0
  duration: 2s 694ms
````

**Tool result:**

````text
  total: 18
  failed: 0
  succeeded: 18
  skipped: 0
  duration: 7s 392ms
````

**Tool result:**

````text
 M README.md
 M docs/architecture.md
 M docs/validation-matrix.md
 M src/WorkItems.Api/Endpoints/WorkItemEndpoints.cs
 M src/WorkItems.Api/WorkItems.Api.http
 M src/WorkItems.Application/IWorkItemRepository.cs
 M src/WorkItems.Application/IWorkItemService.cs
 M src/WorkItems.Application/WorkItemService.cs
 M src/WorkItems.Domain/WorkItem.cs
 M src/WorkItems.Infrastructure/Persistence/WorkItemRepository.cs
 M tests/WorkItems.IntegrationTests/WorkItemEndpointsTests.cs
 M tests/WorkItems.UnitTests/WorkItemServiceTests.cs
... (1 more lines)
````

**Assistant:**

`POST /work-items/{id}/complete` is implemented on `feature/complete-work-item` and all three verify commands pass; nothing is committed.

## Behavior

It follows the semantics already approved in `docs/DECISIONS.md` (D11):

| Case | Response |
| --- | --- |
| Open item | `200` with the item, `status: "Completed"`, `completedAtUtc` set from `TimeProvider` |
| Already completed | `200` with the item unchanged, original `completedAtUtc` kept |
| Unknown ID | `404` problem response |
| ID is not a GUID | `404` from routing |

The request has no body.

## How it is layered

- **Domain:** `WorkItem.Complete(now)` is the only place the status changes. It returns `false` and does nothing if the item is already completed.
- **Application:** `IWorkItemService.CompleteAsync` loads the item, calls `Complete`, and saves only if something changed. I added `IWorkItemRepository.UpdateAsync` for the save.
- **Infrastructure:** `WorkItemRepository.UpdateAsync` implements it. No migration was needed because both columns already exist.
- **Api:** the endpoint calls `IWorkItemService` only.

## Verification

| Command | Result |
| --- | --- |
| `dotnet build` | Build succeeded, 0 warnings, 0 errors |
| `dotnet format --verify-no-changes` | no output, no changes reported |
| `dotnet test` | total 44, failed 0, succeeded 44, skipped 0 |

- **Test breakdown:** 21 unit, 5 architecture, 18 integration. The integration tests ran against the PostgreSQL container, so Docker was up.
- **New tests:** 12 in total, 6 unit and 6 integration. Each status code in the table above has an integration test, plus one for persistence (read back via `GET`) and one for the route appearing in the OpenAPI document.
- **Fail-first:** I ran the unit tests before writing the implementation and they failed to compile on the missing `Complete` / `CompleteAsync`. The integration tests were not run in that failing state.

## Docs

- `README.md`: endpoint table row, a "Completing a work item" section with the case table and a sample.
- `src/WorkItems.Api/WorkItems.Api.http`: complete, repeat-complete and unknown-ID requests.
- `docs/architecture.md`: request flow, new invariant rows, and the data note.
- `docs/validation-matrix.md`: the unit and integration counts.
- The OpenAPI document carries the endpoint's summary and description.

## Things to know

- **Concurrent first completions:** two simultaneous requests for the same open item can both see it as open, and the later write's timestamp wins. Sequential retries are fully idempotent. Closing this would need a conditional update or a concurrency token (a migration); say if you want it.
- **`docs/PROGRESS.md`:** I did not add a session entry.
- **`review-change`:** I have not run the skill yet; `CLAUDE.md` asks for it before a commit or pull request.

