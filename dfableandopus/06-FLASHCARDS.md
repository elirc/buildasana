# Flashcards: BuildAsana

36 pairs. Cover the right column and answer out loud.

| Question | Answer |
|---|---|
| Solution file and project layout? | `backend/BuildAsana.sln`: Domain, Application, Infrastructure, Api under `backend/src/`, xUnit project under `backend/tests/` |
| Six declared `TaskStatus` values, in order? | Backlog, Planned, InProgress, InReview, Blocked, Done (`backend/src/BuildAsana.Domain/Work/Enums.cs:11-19`) |
| Four `TaskPriority` values? | Low, Medium, High, Critical (`backend/src/BuildAsana.Domain/Work/Enums.cs:21-27`) |
| Five `AutomationAction` values, and which two execute? | AssignOwner, MoveToStatus, AddFollower, CreateApproval, SendWebhook (`backend/src/BuildAsana.Domain/Work/Enums.cs:37-44`); only `CreateApproval` and `MoveToStatus` have branches (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:256-268`) |
| Error string for an action with no branch? | "Automation action is not supported yet." (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:317`) |
| Error string for a numeric task status? | "Task status is invalid." (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:90`) |
| Error string for a goal with a missing owner? | "Goal owner was not found." (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:143`) |
| What status code does every `Result` failure become? | 400 Problem Details, from `Results.Problem(..., StatusCodes.Status400BadRequest)` in `backend/src/BuildAsana.Api/HttpExtensions.cs:24` |
| What does a missing task id return? | 400, not 404, with "Task was not found." (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:96`) |
| Definition of `Result<T>`? | `public sealed record Result<T>(T? Value, string? Error)` with `IsSuccess => Error is null` (`backend/src/BuildAsana.Domain/Common/Result.cs:3-8`) |
| When is `Result<T>` the wrong tool? | For bugs and infrastructure failures; those stay exceptions and reach `app.UseExceptionHandler()` (`backend/src/BuildAsana.Api/Program.cs:39`) |
| Which line makes `WorkTask.Plan` all-or-nothing? | The terminal `.ToArray()` at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:53` |
| Why is `.Where(tag => tag.Length > 0)` at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:51` dead? | The `Select` above throws on null or whitespace, so every survivor of `Trim()` is longer than zero |
| What was the pre-fix `Plan` ordering? | Scalars assigned, `_tags.Clear()`, then the deferred `Select` ran inside `AddRange` (`astraupskill/snapshots/WorkTask-before.cs.txt:41-45`) |
| Test name for the partial-mutation fix? | `InvalidTaskPlan_PreservesAllExistingFields` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:105`) |
| What does `InvalidTags()` do? | Yields `"new-tag"` then throws `ArgumentException("invalid late tag")` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:156-160`) |
| Why is `Enum.TryParse` insufficient? | `TryParse<TaskStatus>("999")` succeeds and yields an undefined value; `Enum.IsDefined` is the real check (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:261-262`) |
| What does the `executed` flag protect? | The `automation.executed` audit event, written only inside `if (executed)` (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:271-274`) |
| Where must `var executed = false` live? | First line inside the `foreach`, `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:253`; hoisting it latches the flag across rules |
| Test name for the automation audit rule? | `CaseInsensitiveStatusAutomation_ExecutesAndAuditsOnlyWhenRun` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:84`) |
| How many invalid rule shapes does one test drive? | Five: missing project, undefined action, undefined trigger, bad status value, unsupported action (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:64-70`) |
| What does that test assert afterwards? | Rule count and audit count unchanged (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:79-80`) |
| Check order in `CreateTaskAsync`? | Policy, plan validation, project lookup, assignee lookup, construct, plan, save, audit, automations (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:50-76`) |
| Save or audit first? | Save, then audit, everywhere: `:74-75`, `:100-101`, `:121-122`, `:147-148` |
| What does `X-Role` do when it does not parse? | Defaults the caller to `WorkspaceRole.Admin` (`backend/src/BuildAsana.Api/HttpExtensions.cs:16`) |
| Which roles can write tasks? | Admin, Manager, Contributor (`backend/src/BuildAsana.Application/Security/CurrentUser.cs:8`) |
| Which roles can manage the workspace? | Admin and Manager (`backend/src/BuildAsana.Application/Security/CurrentUser.cs:7`) |
| Denied-write error string? | "You do not have permission to change tasks." (`backend/src/BuildAsana.Application/Security/AccessPolicy.cs:8`) |
| What does the repository lock protect? | One call at a time (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:9`), not the read-modify-write sequence at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:93-100` |
| What does the seed create? | 4 members, 2 projects, 5 tasks, 2 goals, 1 `CreateApproval` rule on the launch project (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:148-180`) |
| Default member capacity? | 32 weekly hours (`backend/src/BuildAsana.Domain/Work/Member.cs:17`) |
| How is `Goal.Progress` computed? | `TargetValue <= 0 ? 0 : Math.Clamp(CurrentValue / TargetValue, 0, 1)` (`backend/src/BuildAsana.Domain/Work/Goal.cs:20`) |
| Which three HTTP facts exist? | Invalid status is 400 with the message, a rejected PATCH leaves task and count unchanged, `/health` is 200 (`backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:23-71`) |
| What two things does `WebApplicationFactory<Program>` require here? | `public partial class Program { }` (`backend/src/BuildAsana.Api/Program.cs:97`) and the Mvc.Testing package plus API project reference (`BuildAsana.Application.Tests.csproj:7,13`) |
| Why does the test project target `net10.0`? | A `net8.0` host under `DOTNET_ROLL_FORWARD=Major` fails with `PipeWriter 'ResponseBodyPipeWriter' does not implement PipeWriter.UnflushedBytes` (`backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj:3`, `astraupskill/VERIFICATION.md`) |
| Current suite result? | `Passed! - Failed: 0, Passed: 11, Skipped: 0, Total: 11` (`astraupskill/VERIFICATION.md`) |
| Read fallback versus write fallback? | A read may degrade to labelled mock data (`frontend/src/lib/api.ts:22-24`, badge at `frontend/src/App.tsx:114`); a write returns `StatusChangeResult` and rolls back (`frontend/src/lib/api.ts:31-33`, `frontend/src/App.tsx:62-63`) |
| What is not tested at all? | Anything in `frontend/`: `frontend/package.json` has no test script, so the rollback is type-checked only |
