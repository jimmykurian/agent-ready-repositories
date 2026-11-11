---
name: implement-feature
description: Implement or change Work Items API behavior across the Domain, Application, Infrastructure and Api layers. Use when asked to add an endpoint, add a business rule, or change what an existing endpoint does.
---

# Implement a feature

Work inward-out: domain rule first, HTTP last. Read `AGENTS.md` for the
rules this procedure assumes.

## Steps

1. **State the contract.** Before editing, write down the route, request,
   success response, and each error case with its status code. If
   `docs/DECISIONS.md` already decides any of these, follow it. If a case
   is undecided, ask.
2. **Domain.** Put the business rule on the entity in
   `src/WorkItems.Domain` (for example a method on `WorkItem`). Throw
   `DomainException` for a broken rule. Take the current time as a
   parameter.
3. **Application.** Add a method to `IWorkItemService` and
   `WorkItemService`. Return `ServiceResult<T>`; map a missing item to
   `ServiceResult.NotFound`. If persistence needs a new operation, add it
   to `IWorkItemRepository`.
4. **Infrastructure.** Implement any new repository method in
   `Persistence/WorkItemRepository.cs`. If the EF Core model changed, add
   a migration (command in `AGENTS.md`). Never edit an existing migration.
5. **Api.** Map the endpoint in
   `src/WorkItems.Api/Endpoints/WorkItemEndpoints.cs`. Call
   `IWorkItemService` only. Return `TypedResults`, with a problem response
   for each error case. Add `.WithName` and `.WithSummary`.
6. **Tests.** Follow `.agents/skills/add-tests/SKILL.md`: unit tests for the domain rule
   and service, integration tests for every status code in step 1.
7. **Docs.** Update the endpoint table in `README.md` and the sample
   requests in `src/WorkItems.Api/WorkItems.Api.http`.
8. **Verify.**

   ```bash
   dotnet build
   dotnet format --verify-no-changes
   dotnet test
   ```

## Done when

- All three verify commands pass, and you quote their results.
- Every status code from step 1 has an integration test.
- No Api file other than `Program.cs` references `WorkItems.Infrastructure`.
- `README.md` and `WorkItems.Api.http` match the new behavior.
