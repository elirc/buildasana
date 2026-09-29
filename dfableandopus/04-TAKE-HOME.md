# Take-home: task dependencies endpoint

Time budget: 3 to 4 hours. Work in this repository. Do not add a database, a container or a new framework.

## Background

`WorkTask` already carries a dependency list: `_dependencyIds` (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:8`), the `AddDependency` method with its self-reference guard (`:86-98`), and `DependencyIds` on the wire contract (`backend/src/BuildAsana.Application/Work/Contracts.cs:27`). Nothing in the service or the API can set one. `RunAutomationsAsync` moves tasks to `Done` (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:261-267`) with no idea whether anything is blocking them.

## The assignment

Add the ability to declare that one task depends on another, and make the rule mean something.

### Part A: the endpoint

Add `POST /api/work/tasks/{taskId:guid}/dependencies` with body `{ "dependsOnTaskId": "<guid>" }`, following the shape of the existing task routes at `backend/src/BuildAsana.Api/Program.cs:68-72`. Add `AddDependencyRequest` to `backend/src/BuildAsana.Application/Work/Contracts.cs`, `AddTaskDependencyAsync` to `IWorkManagementService` (`backend/src/BuildAsana.Application/Work/IWorkManagementService.cs`) and its implementation in `WorkManagementService`. Return `Result<WorkTaskDto>` so the existing `ToHttpResult` mapping applies (`backend/src/BuildAsana.Api/HttpExtensions.cs:21-24`).

### Part B: the rule

A task may not move to `TaskStatus.Done` while any task in its `DependencyIds` is not itself `Done`. Enforce it in `UpdateTaskStatusAsync` (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:80-104`) and also in the `MoveToStatus` automation branch, so an automation rule cannot do what a user is forbidden to do.

## Acceptance criteria

1. Adding a dependency requires `RequireTaskWrite`, like every other task mutation (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:82-86`). A `WorkspaceRole.Viewer` gets "You do not have permission to change tasks." and no state changes.
2. A missing `taskId` and a missing `dependsOnTaskId` each return a `Result` failure with a distinct message. Look both up before calling `AddDependency`, because the domain method does not validate existence.
3. Self-dependency returns a `Result` failure rather than letting `WorkTask.AddDependency` throw `InvalidOperationException` (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:88-91`). The domain guard stays as the last line of defence, exactly as `ChangeStatus` (`:63-68`) sits behind `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:88-91`.
4. Adding the same dependency twice is not an error and does not duplicate the entry. `AddDependency` already dedupes at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:93-97`; state whether you also skip the `Touch()` and the audit event.
5. A successful add appends one audit event with a new action string, for example `task.dependency_added`, through `AuditAsync` (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:242-243`) and only after `SaveTaskAsync`, matching the existing save-then-audit order at `:74-75`.
6. `PATCH /api/work/tasks/{id}/status` with `{"status": "Done"}` on a task with an unfinished dependency returns 400 and leaves the task status unchanged.
7. The `MoveToStatus` automation branch skips a blocked task, and because it did not run, `executed` stays false and no `automation.executed` audit event is written (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:253`, `:271-274`).
8. Existing behavior is untouched: all 11 current tests still pass.

## Tests to write

Add service tests to `backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs` using the existing `CreateService()` helper (`:162-163`) or a local `new InMemoryWorkManagementRepository()` when you need before/after counts, the pattern used at `:124-137`. Add at least one HTTP test to `backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs`, following `RejectedStatusPatch_LeavesTheTaskUnchanged` (`:43-61`): it asserts the status code, reloads the list and compares both the reloaded field and the collection length.

Minimum set:

- `SelfDependency_IsRejectedWithoutThrowing`
- `BlockedTask_CannotMoveToDone`
- `BlockedTask_AutomationSkipsAndWritesNoExecutedAudit`
- `DuplicateDependency_AddsNothingTwice`
- an endpoint test for the 400 on the blocked `Done` transition

Command:

```
dotnet test backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj -c Release
```

The test project targets `net10.0` while the application projects target `net8.0` (`backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj:3`). That is deliberate and recorded in `astraupskill/VERIFICATION.md`; do not "fix" it without reading the reason.

## What to submit

A branch or patch with the source change and the tests, plus a `NOTES.md` of at most one page containing: the pasted `dotnet test` summary line, the ordering you chose inside `AddTaskDependencyAsync` and why, what you decided about the duplicate case in criterion 4, and any behavior you did not implement. The frontend is optional; if you touch it, say that `frontend/package.json` has no test runner so your change is type-checked only.

## Grading rubric

| Criterion | Strong | Weak |
|---|---|---|
| Check ordering | Policy, then request validation, then both lookups, then mutate, save, audit, matching `CreateTaskAsync` at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:50-76`, and `NOTES.md` says why | Mutates first and validates after, or audits before `SaveTaskAsync` |
| Failure typing | Expected failures return `Result<WorkTaskDto>.Failure` with distinct messages; the domain `InvalidOperationException` at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:90` is treated as a last-resort guard, not the API's error path | Lets the domain throw and calls the resulting 500 "validation" |
| Rule placement | The dependency rule is enforced in both `UpdateTaskStatusAsync` and the `MoveToStatus` branch, so automation cannot bypass it | Enforced only on the user-facing path, leaving the automation loop able to force `Done` |
| Audit truthfulness | Exactly one audit event per real state change; the blocked automation leaves `executed` false and writes nothing | A `task.dependency_added` event on a duplicate no-op, or an `automation.executed` event for a skipped rule |
| Test quality | Asserts saved state and collection counts before and after, in the style of `backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:124-137`, plus one real HTTP assertion | Asserts only `IsSuccess` or only the error string |
| Honesty about limits | `NOTES.md` names what is not proven: no transaction across the save and the audit, no concurrency protection on the read-modify-write at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:93-100` | Claims the change is "atomic" or "thread-safe" because the repository has a `lock` |
| Scope discipline | Touches the service, contracts, one route and the test project only | Adds a database, a mediator, a mapper library or a new abstraction layer |

## Reviewer's notes

The reviewer opens the tests first. If the new tests only assert `Assert.True(result.IsSuccess)` the submission is capped low no matter how clean the production code reads, because every real defect in this codebase lived on the rejection path.

Second, the error path. The reviewer sends `dependsOnTaskId` equal to `taskId` and expects a 400 with a readable message, not a 500. Then a `dependsOnTaskId` that does not exist, expecting a different message than the missing-task one.

Third, the audit list. `GET /api/work/audit` is checked after each rejected call; the count must be unchanged, the same property `InvalidAutomationInputs_DoNotSaveRulesOrAudits` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:56-81`) already protects.

Fourth, migration safety, in the form this repository has it: the seeded tasks in `InMemoryWorkManagementRepository.Seed` (`:148-180`) carry no dependencies, and the reviewer will check that the new rule cannot break `Dashboard_IncludesSeededPortfolioHealth` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:15-24`) or the seeded `Done` task created at `backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:169`. A rule that retroactively invalidates seeded data is the take-home version of a migration that fails on production rows.
