# Interview questions: BuildAsana

26 questions. Each is marked junior or mid. Every technical answer cites a path and line in this repository.

## Screening (7)

### S1 (junior). Walk me through the data model.

Six entities, all in `backend/src/BuildAsana.Domain/Work/`. `Member` carries a `WorkspaceRole` and a `WeeklyCapacityHours` that defaults to 32 (`backend/src/BuildAsana.Domain/Work/Member.cs:17`). `Project` owns four seeded `ProjectSection` rows created in its constructor (`backend/src/BuildAsana.Domain/Work/Project.cs:14-17`) and an `OwnerId`. `WorkTask` hangs off a `ProjectId` and an `AssigneeId` and holds status, priority, due date, estimate, tags, dependency ids and comments (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:20-32`). `Goal` has an `OwnerId`, a target and a computed `Progress` clamped to 0..1 (`backend/src/BuildAsana.Domain/Work/Goal.cs:20`). `AutomationRule` is trigger plus action plus a string `ActionValue` (`backend/src/BuildAsana.Domain/Work/AutomationRule.cs:32-37`). `AuditEvent` is actor, action string, entity type, entity id and metadata (`backend/src/BuildAsana.Domain/Work/AuditEvent.cs:16-20`). Everything derives from `Entity`, which supplies `Id`, `CreatedAt` and a `Touch()`-updated `UpdatedAt` (`backend/src/BuildAsana.Domain/Common/Entity.cs:5-9`).

### S2 (junior). Trace one request end to end.

`PATCH /api/work/tasks/{taskId:guid}/status`. The route is declared at `backend/src/BuildAsana.Api/Program.cs:68-69`. The body binds to `UpdateTaskStatusRequest(TaskStatus Status)` (`backend/src/BuildAsana.Application/Work/Contracts.cs:49`); string enum names bind because `JsonStringEnumConverter` is registered at `backend/src/BuildAsana.Api/Program.cs:11-14`. `context.ToCurrentUser()` builds the actor from headers (`backend/src/BuildAsana.Api/HttpExtensions.cs:11-19`). `WorkManagementService.UpdateTaskStatusAsync` runs policy, enum validation, lookup, mutate, save, audit, automations (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:80-104`). The returned `Result<WorkTaskDto>` goes through `ToHttpResult` (`backend/src/BuildAsana.Api/HttpExtensions.cs:21-24`).

### S3 (junior). Which layer validates, and why more than one?

Both. `WorkManagementService.UpdateTaskStatusAsync` returns `Result<WorkTaskDto>.Failure("Task status is invalid.")` at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:88-91`, and `WorkTask.ChangeStatus` throws `ArgumentOutOfRangeException` for the same condition at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:63-68`. They serve different callers: the service check turns user error into a 400 for API callers, the domain check protects the entity from a seeder or a future message consumer that bypasses the service. `InMemoryWorkManagementRepository.AddTask` is exactly such a caller (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:182-188`).

### S4 (junior). What is `Result<T>` and when do you not use it?

`public sealed record Result<T>(T? Value, string? Error)` with `IsSuccess => Error is null` (`backend/src/BuildAsana.Domain/Common/Result.cs:3-8`). It is for expected client failures. Bugs and infrastructure outages stay exceptions and reach `app.UseExceptionHandler()` (`backend/src/BuildAsana.Api/Program.cs:39`). The tell is at `backend/src/BuildAsana.Api/HttpExtensions.cs:21-24`: every `Result` failure becomes 400, so anything that is not the caller's fault must not be a `Result`.

### S5 (junior). How is the request authorized?

It is not, in any real sense. `HttpExtensions.ToCurrentUser` reads `X-Actor-Id` and `X-Role` headers and, when `X-Role` fails to parse, defaults the caller to `WorkspaceRole.Admin` (`backend/src/BuildAsana.Api/HttpExtensions.cs:16`). `AccessPolicy` then checks `CanWriteTasks` / `CanManageWorkspace` (`backend/src/BuildAsana.Application/Security/AccessPolicy.cs:7-11`, `backend/src/BuildAsana.Application/Security/CurrentUser.cs:7-8`). The role logic is real and tested (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:139` `DeniedTaskWrite_AddsNoTaskOrAudit`); the identity is a demo header anyone can send. I would say that unprompted in an interview.

### S6 (junior). Where is the data stored?

`InMemoryWorkManagementRepository` (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs`): five `Dictionary<Guid, T>` plus a `List<AuditEvent>`, all guarded by one `object _lock` (`:9-15`). It is registered as a singleton at `backend/src/BuildAsana.Api/Program.cs:35`, so state lives for the life of the process and dies with it. `Seed()` creates 4 members, 2 projects, 5 tasks, 2 goals and 1 automation rule (`:148-180`).

### S7 (mid). What is the read path for the frontend?

`loadWorkspaceData` fires seven GETs with `Promise.all` and returns `{ source: "api", data }` (`frontend/src/lib/api.ts:6-21`). On any rejection it returns `createMockWorkspaceData()` with `source: "mock"` (`frontend/src/lib/api.ts:22-24`), and `frontend/src/App.tsx:114` renders that as a visible "Mock data" badge. That is the acceptable kind of fallback because nothing is claimed to have been saved.

## Deep dive (9)

### D1 (mid). Describe the `WorkTask.Plan` bug and the fix.

Before, `Plan` assigned `Priority`, `DueDate`, `EstimateHours`, then `_tags.Clear()`, then `_tags.AddRange(tags.Select(...))` (`astraupskill/snapshots/WorkTask-before.cs.txt:41-45`). `tags` is an `IEnumerable<string>`, so enumeration is deferred to the `AddRange`. A sequence that yields one item and then throws left the task with the new priority, new due date, new estimate and an empty tag list on an operation that failed. The fix is candidate-first: build `normalizedTags` with a terminal `.ToArray()` first (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:47-53`), and only then assign (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:55-59`). The test is `backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:105` `InvalidTaskPlan_PreservesAllExistingFields`, driven by the iterator at `:156-160` that yields `"new-tag"` and then throws.

### D2 (mid). Why does `.Where(tag => tag.Length > 0)` at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:51` still exist?

It is unreachable. The `Select` above it throws `ArgumentException` on any null or whitespace tag (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:47-50`), and `Trim()` of a string that passed `IsNullOrWhiteSpace` always has length above zero. It is kept as documentation of intent, and I would delete it the moment the `Select` stops throwing, because at that point it would silently swallow blank input instead of rejecting it. Being able to say why a line cannot fire is the point.

### D3 (mid). What breaks if I delete line `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:88-91`?

The service-level `Enum.IsDefined(request.Status)` guard. JSON `{"status": 999}` still binds to a `TaskStatus` value, so the request would reach `repository.GetTaskAsync` and then `task.ChangeStatus(request.Status)` at `:99`, which throws `ArgumentOutOfRangeException` (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:65-67`). The user-visible result flips from a 400 Problem Details with "Task status is invalid." to a 500 from the exception handler. `WorkApiEndpointTests.InvalidStatus_IsAClientFailure` (`backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:23-41`) is the test that goes red.

### D4 (mid). The automation audit bug.

The delivered loop ran a `switch` and then called `AuditAsync(user, "automation.executed", ...)` unconditionally for every matching rule (`astraupskill/snapshots/WorkManagementService-before.cs.txt:226-238`). A `SendWebhook` rule has no branch, and a `MoveToStatus` rule whose `ActionValue` parsed to an undefined value did nothing, yet both were audited as executed. The repair introduces `var executed = false` per rule (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:253`), sets it only after a branch has mutated and saved (`:259`, `:266`), and moves the audit inside `if (executed)` (`:271-274`). An audit log that lies is worse than no audit log, because people make decisions from it.

### D5 (mid). Why guard at creation as well as at execution?

`ValidateAutomationRule` rejects undefined triggers and actions and rejects any action other than `CreateApproval` or `MoveToStatus` with "Automation action is not supported yet." (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:310-318`), and validates the `MoveToStatus` value at `:320-324`. That stops new bad rules entering the repository. The `executed` guard in the loop stays anyway because seeded or legacy rows never passed through the service. `AutomationRule`'s constructor repeats the `MoveToStatus` check at `backend/src/BuildAsana.Domain/Work/AutomationRule.cs:20-24`, which is what `backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:120` asserts with `Assert.Throws<ArgumentException>`.

### D6 (mid). Why does `Enum.TryParse` alone not prove a value is valid?

`Enum.TryParse<TaskStatus>("999", true, out var status)` returns true and yields `(TaskStatus)999`, which is not any of the six declared names in `backend/src/BuildAsana.Domain/Work/Enums.cs:11-19`. That is why both the pattern guard and the `Enum.IsDefined(status)` check appear together at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:261-262` and again in the creation validator at `:321`.

### D7 (mid). Is the goal creation atomic?

No, and I would not claim it is. `CreateGoalAsync` does `SaveGoalAsync` then `AuditAsync` as two separate calls (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:147-148`), each taking the repository lock independently (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:99-107`, `:136-144`). If the audit write failed, the goal would already be visible. The bug that was fixed there was different: the delivered version constructed and saved the goal with no owner lookup at all (`snapshots/WorkManagementService-before.cs.txt:130-132`); `:141-144` now returns "Goal owner was not found." first, proven by `MissingGoalOwner_DoesNotSaveGoalOrAudit` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:124-137`), which compares goal and audit counts before and after.

### D8 (mid). Why is the order of checks in `CreateTaskAsync` part of the behavior?

`CreateTaskAsync` runs policy (`:50-54`), then `ValidateTaskPlan` (`:56-60`), then the project lookup (`:62-65`), then the assignee lookup (`:67-70`), then constructs, plans, saves, audits, and runs automations (`:72-76`). Moving validation after construction would let `new WorkTask(...)` throw on a blank title instead of returning a 400. Moving the audit before the save would record work that did not happen. The happy-path response is identical under any of these orders, which is exactly why the tests assert counts and saved state rather than only the error string.

### D9 (mid). The frontend write path.

`changeTaskStatus` used to catch everything and return `null` while `handleStatusChange` had already applied `applyLocalStatusChange` optimistically, so a rejected write left the new status on screen with no error. It now returns `StatusChangeResult`, a discriminated union of `{ ok: true; task }` and `{ ok: false; error }` (`frontend/src/lib/api.ts:31-33`, thrown from `request` at `frontend/src/lib/api.ts:66-68` as `Request failed: ${response.status}`). `frontend/src/App.tsx:50` captures `previous`, `:52` applies the optimistic update, and `:62-63` restores `previous` and sets `writeError`, which renders in a `role="alert"` banner at `frontend/src/App.tsx:119-124`. Rule: a read-only view may degrade to labelled sample data, a write must never synthesize success.

## Behavioral, STAR (5)

### B1 (junior). Tell me about a bug you found that nobody reported.

Situation: BuildAsana's automation engine wrote audit events. Task: verify them before adding new rules. Action: I read `RunAutomationsAsync` and noticed the audit call sat after the `switch`, not inside any branch, so a rule with an unimplemented action was recorded as executed. I added the `executed` flag and asserted with `CaseInsensitiveStatusAutomation_ExecutesAndAuditsOnlyWhenRun` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:84-102`), which checks both the resulting task status and that the audit event carries the rule id. Result: the suite is at `Passed! - Failed: 0, Passed: 11` per `astraupskill/VERIFICATION.md`, and five rejected rule shapes now add zero rules and zero audits (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:56-81`).

### B2 (mid). Tell me about a time you deleted a test.

Situation: the HTTP test spawned `dotnet run` on port 51937 and polled `/health` up to 40 times. Task: make the boundary test trustworthy. Action: I replaced it with `WorkApiEndpointTests`, an `IClassFixture<WebApplicationFactory<Program>>` class (`backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:17`), which required adding `public partial class Program { }` at `backend/src/BuildAsana.Api/Program.cs:97`, the `Microsoft.AspNetCore.Mvc.Testing` package and an API `ProjectReference` (`BuildAsana.Application.Tests.csproj:7,13`). Result: three HTTP facts instead of one, no port, no child process, and a real stack trace on failure instead of a timeout.

### B3 (mid). Tell me about an environment problem you debugged.

Situation: after moving to the factory, 2 of 11 tests failed with `The PipeWriter 'ResponseBodyPipeWriter' does not implement PipeWriter.UnflushedBytes`. Task: decide whether the code or the host was wrong. Action: the machine had SDK 10.0.302 and no .NET 8 runtime, so `DOTNET_ROLL_FORWARD=Major` paired .NET 10's `System.Text.Json` with `TestHost` 8.0.8. I moved only the test project to `net10.0` (`backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj:3`) with Mvc.Testing 10.0.10 and left the application projects on `net8.0`. Result: 11 passed with no roll-forward override, and the reason is written down in `astraupskill/VERIFICATION.md` rather than left as folklore.

### B4 (mid). Tell me about a time you argued for an unglamorous change.

Situation: the board's status dropdown (`frontend/src/features/tasks/BoardView.tsx:53`) felt instant because the update was optimistic. Task: keep the feel, remove the lie. Action: changed `changeTaskStatus` to a discriminated result and taught `handleStatusChange` to roll back to the captured `previous` workspace and render an alert (`frontend/src/App.tsx:50`, `:62-63`). Result: a rejected PATCH now leaves the old status visible with a readable message. Honest limit: there is no frontend test runner in this repo (`frontend/package.json` has no test script), so that behavior is type-checked and source-reviewed only.

### B5 (junior). Tell me about feedback you acted on.

Situation: a reviewer asked why a filter existed that could never match. Task: justify or delete `.Where(tag => tag.Length > 0)` at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:51`. Action: I proved it unreachable from the throwing `Select` above it and wrote the reasoning plus the deletion trigger into the course rather than silently removing a line someone had added on purpose. Result: the line stays with a stated condition for removal, which is the outcome I would defend in code review.

## Follow-ups the interviewer asks next (5)

### F1. "You said the repository is a dictionary. Does the `lock` make it safe?"

It makes single operations safe. It does not make a sequence safe. `UpdateTaskStatusAsync` does a `GetTaskAsync`, then mutates the object, then `SaveTaskAsync` (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:93-100`), and the repository hands back the same object reference it stores (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:77`), so two concurrent callers interleave freely. The relational answer is a `RowVersion` concurrency token and a 409 on `DbUpdateConcurrencyException`.

### F2. "If validation is duplicated, is that not a smell?"

Only if both copies serve the same contract. Here the service copy produces a string for a 400 (`:88-91`) and the domain copy produces an exception for a programming error (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:65-67`). Deleting either one changes behavior for a real caller, which is the test I apply to any duplicate guard.

### F3. "Your tests use the real repository, not a mock. Why?"

`CreateService()` news up `InMemoryWorkManagementRepository` and `AccessPolicy` directly (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:162-163`). The assertions I care about are about ordering and side effects, for example "were zero audit events appended", and a hand-written fake would just re-implement the dictionary. The cost is that the seed is a shared fixture, so tests read a project with `.First()` rather than by id.

### F4. "What does the API return for a task id that does not exist?"

400, not 404. `UpdateTaskStatusAsync` returns `Result<WorkTaskDto>.Failure("Task was not found.")` (`:96`) and `ToHttpResult` maps every failure to `StatusCodes.Status400BadRequest` (`backend/src/BuildAsana.Api/HttpExtensions.cs:21-24`). That is a genuine weakness: `Result<T>` carries a message but no failure kind. The fix is a small failure enum or error code on `Result<T>` mapped to 400 / 403 / 404 / 409.

### F5. "What is the single biggest thing this codebase does not prove?"

Persistence. There is no database, no migration and no transaction, so nothing here establishes rollback of a multi-step service call, durability across restart or parallel-request safety. `astraupskill/VERIFICATION.md` states that limit explicitly, and I would rather say it than have it discovered.
