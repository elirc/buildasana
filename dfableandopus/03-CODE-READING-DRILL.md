# Code reading drill: BuildAsana

Six drills for a screen-share round. Read the excerpt, say your answer out loud, then open the `<details>`.

## Drill 1: explain this function

From `backend/src/BuildAsana.Domain/Work/WorkTask.cs:34-61`.

```csharp
public void Plan(TaskPriority priority, DateOnly? dueDate, decimal estimateHours, IEnumerable<string> tags)
{
    if (!Enum.IsDefined(priority))
    {
        throw new ArgumentOutOfRangeException(nameof(priority), "Task priority is invalid.");
    }

    if (estimateHours < 0)
    {
        throw new ArgumentOutOfRangeException(nameof(estimateHours), "Estimate cannot be negative.");
    }

    ArgumentNullException.ThrowIfNull(tags);
    var normalizedTags = tags.Select(tag =>
            string.IsNullOrWhiteSpace(tag)
                ? throw new ArgumentException("Tags cannot contain null or blank values.", nameof(tags))
                : tag.Trim())
        .Where(tag => tag.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    Priority = priority;
    DueDate = dueDate;
    EstimateHours = estimateHours;
    _tags.Clear();
    _tags.AddRange(normalizedTags);
    Touch();
}
```

Questions: what is the invariant, which line enforces it, and which line is dead?

<details><summary>Answer</summary>

The invariant is all-or-nothing: a rejected `Plan` leaves every field as it was. The enforcing line is `.ToArray()` at `backend/src/BuildAsana.Domain/Work/WorkTask.cs:53`. `tags` is an `IEnumerable<string>`, so the `Select` is deferred and would otherwise run inside `_tags.AddRange` at `:59`, after `Priority`, `DueDate` and `EstimateHours` were assigned and `_tags` was cleared. `.ToArray()` forces every fallible item through the throwing `Select` while the entity is still untouched.

The dead line is `.Where(tag => tag.Length > 0)` at `:51`. The `Select` above it throws on null, empty or whitespace, and `Trim()` of a survivor is always longer than zero characters, so the filter never removes anything. It is kept as a statement of intent, and it must be deleted if the `Select` ever stops throwing, because then it would start silently discarding blank tags instead of rejecting them.

Also note `Enum.IsDefined(priority)` at `:36`. `(TaskPriority)999` is a legal C# cast, so without that check an undefined priority would be stored. `Touch()` at `:60` updates `UpdatedAt` from `backend/src/BuildAsana.Domain/Common/Entity.cs:9`.
</details>

## Drill 2: spot the bug

The excerpt below is a mutated copy of `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:248-276`. One thing is wrong. Find it and say what a user would observe.

```csharp
private async Task RunAutomationsAsync(CurrentUser user, WorkTask task, AutomationTrigger trigger, CancellationToken cancellationToken)
{
    var rules = await repository.ListAutomationRulesAsync(task.ProjectId, cancellationToken);
    var executed = false;
    foreach (var rule in rules.Where(rule => rule.IsEnabled && rule.Trigger == trigger))
    {
        switch (rule.Action)
        {
            case AutomationAction.CreateApproval:
                task.RequireApproval();
                await repository.SaveTaskAsync(task, cancellationToken);
                executed = true;
                break;
            case AutomationAction.MoveToStatus when Enum.TryParse<TaskStatus>(rule.ActionValue, true, out var status):
                if (Enum.IsDefined(status))
                {
                    task.ChangeStatus(status);
                    await repository.SaveTaskAsync(task, cancellationToken);
                    executed = true;
                }
                break;
        }

        if (executed)
        {
            await AuditAsync(user, "automation.executed", nameof(AutomationRule), rule.Id, rule.Name, cancellationToken);
        }
    }
}
```

<details><summary>Answer</summary>

`var executed = false;` was hoisted out of the loop. In the real code it is the first line inside the `foreach` (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:253`), so it resets for every rule. Hoisted, the flag latches: once any rule executes, every later rule in the same trigger pass gets an `automation.executed` audit event whether or not its branch ran.

What a user observes: a project with a working `CreateApproval` rule and a second rule the engine cannot run produces two "executed" entries in the audit list rendered by `frontend/src/App.tsx:188-212`, so the trail claims work that never happened. This is the same class as the delivered bug, where the audit call sat outside the `switch` entirely (`astraupskill/snapshots/WorkManagementService-before.cs.txt:226-238`). Note it is order-dependent, so a test whose rules happen to run in the lucky order stays green.
</details>

## Drill 3: predict the status code and body

The API is running with the seeded repository. Predict the outcome of each call, and say which line decides it.

1. `PATCH /api/work/tasks/{seededId}/status` with body `{"status": 999}`
2. `PATCH /api/work/tasks/{seededId}/status` with body `{"status": "Done"}` and no headers at all
3. `PATCH /api/work/tasks/{randomGuid}/status` with body `{"status": "Done"}`
4. `POST /api/work/automations` with a valid project and `{"action": "SendWebhook", "actionValue": "https://example.invalid", "trigger": "TaskCreated", "name": "Notify"}`

<details><summary>Answers</summary>

1. **400**, Problem Details with detail "Task status is invalid.". JSON `999` binds happily to `TaskStatus`; `Enum.IsDefined(request.Status)` at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:88-91` returns the failure and `backend/src/BuildAsana.Api/HttpExtensions.cs:21-24` maps it to `StatusCodes.Status400BadRequest`. This is exactly `WorkApiEndpointTests.InvalidStatus_IsAClientFailure` (`backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:23-41`).
2. **200** with the updated `WorkTaskDto`. With no `X-Role` header, `Enum.TryParse<WorkspaceRole>(null, ...)` fails and `backend/src/BuildAsana.Api/HttpExtensions.cs:16` defaults the caller to `WorkspaceRole.Admin`, which passes `RequireTaskWrite`. The string binds because `JsonStringEnumConverter` is registered at `backend/src/BuildAsana.Api/Program.cs:11-14`. Saying "and that default is a security hole in anything but a demo" is the strong version of this answer.
3. **400**, not 404, with detail "Task was not found." from `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:96`. Every `Result` failure is a 400 at `backend/src/BuildAsana.Api/HttpExtensions.cs:21-24`, because `Result<T>` (`backend/src/BuildAsana.Domain/Common/Result.cs:3-8`) carries a message and no failure kind.
4. **400**, detail "Automation action is not supported yet." `SendWebhook` is a declared member of `AutomationAction` (`backend/src/BuildAsana.Domain/Work/Enums.cs:43`), so `Enum.IsDefined` passes, and the next guard at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:315-318` rejects it because `RunAutomationsAsync` has no webhook branch. Covered by the fifth request shape in `backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:56-81`.
</details>

## Drill 4: review this diff

A teammate proposes this change to add task reassignment. Find the defects.

```diff
--- a/backend/src/BuildAsana.Application/Work/WorkManagementService.cs
+++ b/backend/src/BuildAsana.Application/Work/WorkManagementService.cs
@@
+    public async Task<Result<WorkTaskDto>> ReassignTaskAsync(CurrentUser user, Guid taskId, ReassignTaskRequest request, CancellationToken cancellationToken)
+    {
+        var task = await repository.GetTaskAsync(taskId, cancellationToken);
+        if (task is null)
+        {
+            return Result<WorkTaskDto>.Failure("Task was not found.");
+        }
+
+        task.Reassign(request.AssigneeId);
+        await AuditAsync(user, "task.reassigned", nameof(WorkTask), task.Id, request.AssigneeId.ToString(), cancellationToken);
+        await repository.SaveTaskAsync(task, cancellationToken);
+        return Result<WorkTaskDto>.Success(task.ToDto());
+    }
--- a/backend/src/BuildAsana.Api/Program.cs
+++ b/backend/src/BuildAsana.Api/Program.cs
@@
+work.MapPatch("/tasks/{taskId}/assignee", async (HttpContext context, Guid taskId, IWorkManagementService service, ReassignTaskRequest request, CancellationToken cancellationToken) =>
+    (await service.ReassignTaskAsync(context.ToCurrentUser(), taskId, request, cancellationToken)).ToHttpResult());
```

<details><summary>Three defects</summary>

1. **No access policy call.** Every other mutating method opens with `accessPolicy.RequireTaskWrite(user)` or `RequireWorkspaceManagement(user)`: see `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:50-54`, `:82-86`, `:108-112`, `:135-139`, `:181-185`. Without it a `WorkspaceRole.Viewer` can reassign, and `DeniedTaskWrite_AddsNoTaskOrAudit` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:139-154`) has no counterpart for this path.
2. **No assignee existence check.** `CreateTaskAsync` looks the assignee up before constructing (`:67-70`) and returns "Assignee was not found."; `WorkTask.Reassign` (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:74-78`) takes any `Guid` without validation, so this endpoint writes an orphan assignee that `BoardView` renders as "Unassigned" (`frontend/src/features/tasks/BoardView.tsx:50`).
3. **Audit before save.** The audit event is appended at the line above `SaveTaskAsync`. Every existing method saves first and audits after (`:74-75`, `:100-101`, `:121-122`, `:147-148`), because the repository is not transactional (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:136-144` appends independently of `:81-89`), so a failing save would leave an audit record for work that did not persist.

Bonus: the route constraint is missing. Every other task route uses `{taskId:guid}` (`backend/src/BuildAsana.Api/Program.cs:68`, `:71`), so a non-Guid segment there produces a binding failure rather than a clean 404 route miss.
</details>

## Drill 5: explain this component behavior

From `frontend/src/App.tsx:44-64`.

```tsx
async function handleStatusChange(taskId: string, status: TaskStatus) {
  if (!workspace) {
    return;
  }

  const previous = workspace;
  setWriteError(null);
  setWorkspace(applyLocalStatusChange(workspace, taskId, status));

  const result = await changeTaskStatus(taskId, status);
  if (result.ok) {
    setWorkspace(current => current ? applyLocalStatusChange(current, result.task.id, result.task.status) : current);
    return;
  }

  setWorkspace(previous);
  setWriteError(`Status change was not saved: ${result.error}`);
}
```

Questions: why capture `previous`, what is `result.error` on a rejected PATCH, and what is not covered by a test?

<details><summary>Answer</summary>

`previous` is captured before the optimistic `setWorkspace` at `frontend/src/App.tsx:52` so the failure branch at `:62` can restore the exact workspace the user saw, including the recomputed dashboard that `applyLocalStatusChange` produces (`frontend/src/lib/api.ts:47-50`).

On a rejected PATCH, `request` throws `new Error(\`Request failed: ${response.status}\`)` (`frontend/src/lib/api.ts:66-68`) and `changeTaskStatus` converts it to `{ ok: false, error }` (`frontend/src/lib/api.ts:42-44`), so the banner at `frontend/src/App.tsx:119-124` reads "Status change was not saved: Request failed: 400". Honest weakness: the server's Problem Details detail, for example "Task status is invalid.", is discarded, because `request` never reads the body on the error path. Reading `response.json()` for the `detail` field would be the improvement.

Not covered by a test: any of it. `frontend/package.json` has no test script and no test runner, so this behavior is type-checked with `tsc` and source-reviewed only. `astraupskill/VERIFICATION.md` states that limit.
</details>

## Drill 6: spot the bug

A mutated copy of `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:133-150`.

```csharp
public async Task<Result<GoalDto>> CreateGoalAsync(CurrentUser user, CreateGoalRequest request, CancellationToken cancellationToken)
{
    var access = accessPolicy.RequireWorkspaceManagement(user);
    if (!access.IsSuccess)
    {
        return Result<GoalDto>.Failure(access.Error!);
    }

    var goal = new Goal(request.Title, request.MetricName, request.TargetValue, request.OwnerId);

    if (await repository.GetMemberAsync(request.OwnerId, cancellationToken) is null)
    {
        return Result<GoalDto>.Failure("Goal owner was not found.");
    }

    await repository.SaveGoalAsync(goal, cancellationToken);
    await AuditAsync(user, "goal.created", nameof(Goal), goal.Id, goal.Title, cancellationToken);
    return Result<GoalDto>.Success(goal.ToDto());
}
```

<details><summary>Answer</summary>

The owner lookup was moved after construction. In the real code the lookup is at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:141-144` and `new Goal(...)` is at `:146`. The `Goal` constructor throws `ArgumentException` on a blank title or metric name (`backend/src/BuildAsana.Domain/Work/Goal.cs:9-10`), so with this ordering a request that has both a blank title and a missing owner produces an unhandled exception and a 500 instead of the 400 with "Goal owner was not found." that the caller can act on. Reference checks belong before constructing an entity whose constructor can throw.

`MissingGoalOwner_DoesNotSaveGoalOrAudit` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:124-137`) still passes here, because it sends a valid title. That is the useful lesson: the mutation is invisible to the existing suite, and the review catches it, not the tests. The delivered defect in this method was worse still, with no owner lookup at all (`astraupskill/snapshots/WorkManagementService-before.cs.txt:130-132`).
</details>
