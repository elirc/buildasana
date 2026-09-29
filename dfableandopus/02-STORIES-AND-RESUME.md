# Stories and resume: BuildAsana

## Story 1: the audit log that lied

**Situation.** BuildAsana runs automation rules after every task write (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:248-276`, called from `:76`, `:102`, `:123`) and records an `automation.executed` audit event, the only evidence of what the engine did.

**Task.** Confirm that trail was accurate before anyone built reporting on it.

**Action.** The delivered loop called `AuditAsync(user, "automation.executed", ...)` after the `switch`, outside every branch (`astraupskill/snapshots/WorkManagementService-before.cs.txt:226-238`), so a `SendWebhook` rule with no branch, and a `MoveToStatus` rule whose `ActionValue` did not resolve to a declared `TaskStatus`, were both recorded as executed. I added a per-rule `executed` flag set only after a branch mutates and saves (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:253`, `:259`, `:266`), moved the audit inside `if (executed)` (`:271-274`), and made `ValidateAutomationRule` reject unsupported actions (`:310-318`).

**Result.** `CaseInsensitiveStatusAutomation_ExecutesAndAuditsOnlyWhenRun` asserts the task status and that the audit event carries the rule id (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:84-102`), and `InvalidAutomationInputs_DoNotSaveRulesOrAudits` drives five rejected shapes, asserting rule and audit counts unchanged (`:56-81`). Per `astraupskill/VERIFICATION.md`: `Passed! - Failed: 0, Passed: 11, Skipped: 0, Total: 11`.

## Story 2: a failed update that changed the record anyway

**Situation.** `WorkTask.Plan` sets priority, due date, estimate and tags in one call, taking `tags` as an `IEnumerable<string>` (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:34`).

**Task.** Make a rejected plan leave the task exactly as it was.

**Action.** The delivered method assigned the three scalars, cleared `_tags` and only then enumerated (`astraupskill/snapshots/WorkTask-before.cs.txt:41-45`). LINQ is deferred, so a sequence throwing on its second item throws after three fields changed and the tag list emptied. I made it candidate-first: normalize into an array with a terminal `.ToArray()` before touching any field (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:47-53`), then assign (`:55-59`), and added the missing `Enum.IsDefined(priority)` guard at `:36-39`.

**Result.** `InvalidTaskPlan_PreservesAllExistingFields` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:105-121`) plans a task, changes its status, captures five fields, replans through an iterator that yields `"new-tag"` then throws (`:156-160`), and asserts every field unchanged.

## Story 3: replacing a test that could not fail honestly

**Situation.** The only HTTP-level test spawned `dotnet run`, bound port 51937, polled `/health` up to 40 times and killed the child in a `finally`. On failure you got a timeout, not a stack trace.

**Task.** Get wire-level coverage of the 400 path without the process machinery.

**Action.** I deleted it and wrote `WorkApiEndpointTests`, an `IClassFixture<WebApplicationFactory<Program>>` class (`backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:17`) booting the app's own `backend/src/BuildAsana.Api/Program.cs` in-process, which needed `public partial class Program { }` (`backend/src/BuildAsana.Api/Program.cs:97`) plus the Mvc.Testing package and an API `ProjectReference` (`BuildAsana.Application.Tests.csproj:7,13`). The first run was red 2 of 11 with `The PipeWriter 'ResponseBodyPipeWriter' does not implement PipeWriter.UnflushedBytes`, from `DOTNET_ROLL_FORWARD=Major` pairing .NET 10's `System.Text.Json` with `TestHost` 8.0.8; I moved only the test project to `net10.0` (`backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj:3`).

**Result.** Three HTTP facts instead of one: invalid status returns 400 containing "Task status is invalid" (`backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:23-41`), a rejected PATCH leaves task status and count unchanged (`:43-61`), `/health` returns 200 (`:63-71`). 11 passed in 11 seconds, no roll-forward override.

## Resume bullets

- Fixed a partial-mutation defect in a .NET domain entity by making a multi-field update candidate-first, removing four fields of silent corruption on rejected input, covered by a five-assertion xUnit test driven by a throwing iterator.
- Corrected an automation audit trail that recorded `automation.executed` for rules with no execution branch, adding a per-branch execution flag and creation-time rejection of unsupported actions across five invalid request shapes.
- Added the missing owner reference check to goal creation, turning a silently orphaned record into a 400 with "Goal owner was not found.", proven with before/after entity and audit counts.
- Replaced a child-process HTTP test (spawned server, fixed port, 40-attempt readiness loop) with three in-process `WebApplicationFactory<Program>` endpoint tests, taking the suite from 9 to 11 passing xUnit cases, zero failures.
- Removed a false-success path in a React/TypeScript write flow by returning a discriminated result from the API client and rolling the optimistic update back into a `role="alert"` banner on rejection.

## 60-second spoken summary

BuildAsana is a work-management API, roughly a small Asana: projects, tasks, goals, automation rules, an audit log. It is .NET 8, layered into Domain, Application, Infrastructure and a minimal-API host, with a React and Vite front end. My work was a bounded repair of three defects that shared one shape: correct on the happy path, lying on the failure path. A multi-field task update mutated three fields before validating the fourth. Goal creation saved a goal whose owner did not exist. The automation engine wrote an "executed" audit event for rules it had skipped. I fixed each at the layer that owns the rule, kept the domain and application guards distinct because they serve different callers, and wrote tests that assert side effects and counts rather than error strings. I also replaced the one HTTP test, which spawned a server on a fixed port, with in-process `WebApplicationFactory` tests. Eleven pass. The honest limit: persistence is a dictionary, so nothing proves transactions or concurrency, and `X-Role` is a demo header, not authentication.

## What I would do next

1. Give `Result<T>` a failure kind so "Task was not found." becomes a 404 instead of the blanket 400 from `backend/src/BuildAsana.Api/HttpExtensions.cs:21-24`.
2. Inject a legacy unsupported rule straight into the repository and assert it is skipped with no audit event. `astraupskill/VERIFICATION.md` names this untested: creation-time rejection is covered, the execution guard is not.
3. Add a frontend test runner; `frontend/package.json` has no test script, so `frontend/src/App.tsx:62-63` is type-checked only.
4. Swap the dictionary for EF Core so goal plus audit become one `SaveChangesAsync`, and add a `RowVersion` token for the read-modify-write at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:93-100`.
