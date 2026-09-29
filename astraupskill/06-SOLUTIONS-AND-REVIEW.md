# 6. Solutions and review

The following snippets are placed in `WorkManagementServiceTests.cs`, where the existing `using` directives and fixture helpers are available. Each fenced block is a method-body excerpt unless it includes a `[Fact]` wrapper; copy the imports and helper setup from the checked-in test file.

## Solutions 1–2: domain candidate safety

```csharp
var task = new WorkTask(Guid.NewGuid(), "Original", "Description", Guid.NewGuid(), Guid.NewGuid());
task.Plan(TaskPriority.High, new DateOnly(2026, 9, 20), 4, new[] { "alpha", "beta" });
var tagsBefore = task.Tags.ToArray();
Assert.Throws<ArgumentException>(() => task.Plan(TaskPriority.Low, null, 0, InvalidTags()));
Assert.Equal(TaskPriority.High, task.Priority);
Assert.Equal(new DateOnly(2026, 9, 20), task.DueDate);
Assert.Equal(4, task.EstimateHours);
Assert.Equal(tagsBefore, task.Tags);

static IEnumerable<string> InvalidTags()
{
    yield return "new-tag";
    throw new ArgumentException("late input");
}
```

The iterator fails while materializing `normalizedTags`; no assignment has happened. The status guard is analogous: `Assert.Throws<ArgumentOutOfRangeException>(() => task.ChangeStatus((DomainTaskStatus)999));` leaves Backlog unchanged. The real test imports `using DomainTaskStatus = BuildAsana.Domain.Work.TaskStatus;`, which avoids confusing the domain enum with similarly named API concepts.

## Solutions 3–4: invalid rules

```csharp
var repository = new InMemoryWorkManagementRepository();
var service = new WorkManagementService(repository, new AccessPolicy());
var project = (await service.ListProjectsAsync(default)).First();
var rulesBefore = (await service.ListAutomationRulesAsync(null, default)).Count;
var auditsBefore = (await service.ListAuditEventsAsync(default)).Count;
var result = await service.CreateAutomationRuleAsync(Admin,
    new CreateAutomationRuleRequest("Bad", project.Id, AutomationTrigger.StatusChanged,
        AutomationAction.MoveToStatus, "999"), default);
Assert.False(result.IsSuccess);
Assert.Equal(rulesBefore, (await service.ListAutomationRulesAsync(null, default)).Count);
Assert.Equal(auditsBefore, (await service.ListAuditEventsAsync(default)).Count);
```

Change the action to `AutomationAction.SendWebhook` and use a URL value for exercise 4. The service returns “Automation action is not supported yet.” This is clearer than saving a rule that the loop can never execute.

## Solutions 5–7: positive action, reference, permission

The existing positive test creates `MoveToStatus` with `done`, updates a task, and asserts `nameof(DomainTaskStatus.Done)`. The comment test is the CreateApproval positive. The following complete method bodies show the goal and permission assertions with every value defined; place them in `WorkManagementServiceTests` alongside the repository and policy helpers used by the checked-in tests:

```csharp
[Fact]
public async Task GoalOwnerMustBeAnExistingMember()
{
    var repository = new InMemoryWorkManagementRepository();
    var service = new WorkManagementService(repository, new AccessPolicy());
    var beforeGoals = (await service.ListGoalsAsync(CancellationToken.None)).Count;
    var beforeAudits = (await service.ListAuditEventsAsync(CancellationToken.None)).Count;

    var result = await service.CreateGoalAsync(Admin,
        new CreateGoalRequest("Unowned", "Metric", 10, Guid.NewGuid()), CancellationToken.None);

    Assert.False(result.IsSuccess);
    Assert.Equal(beforeGoals, (await service.ListGoalsAsync(CancellationToken.None)).Count);
    Assert.Equal(beforeAudits, (await service.ListAuditEventsAsync(CancellationToken.None)).Count);
}

[Fact]
public async Task ViewerCannotCreateTask()
{
    var repository = new InMemoryWorkManagementRepository();
    var service = new WorkManagementService(repository, new AccessPolicy());
    var project = (await service.ListProjectsAsync(CancellationToken.None)).First();
    var member = (await service.ListMembersAsync(CancellationToken.None)).First();
    var validRequest = new CreateTaskRequest(
        project.Id, "Read-only attempt", "Must be rejected", member.Id,
        TaskPriority.Medium, null, 2, new[] { "safe" });
    var beforeTasks = (await service.ListTasksAsync(null, CancellationToken.None)).Count;
    var beforeAudits = (await service.ListAuditEventsAsync(CancellationToken.None)).Count;

    var result = await service.CreateTaskAsync(
        new CurrentUser(Guid.NewGuid(), WorkspaceRole.Viewer), validRequest, CancellationToken.None);

    Assert.False(result.IsSuccess);
    Assert.Equal(beforeTasks, (await service.ListTasksAsync(null, CancellationToken.None)).Count);
    Assert.Equal(beforeAudits, (await service.ListAuditEventsAsync(CancellationToken.None)).Count);
}
```

The checked-in tests use these contracts. The existing positive MoveToStatus test asserts the returned DTO and presence of the rule-specific audit; it does not reload the task or count exactly one audit. Reloading and exact-count assertions are useful extensions, not claims about current coverage.

## Solution 8: HTTP reasoning

The loopback test gets `/api/work/tasks`, then calls `PatchAsJsonAsync` with `{ status = 999 }`. The JSON converter binds the number; the service's `Enum.IsDefined` returns a failure result; `ToHttpResult` emits Problem Details with 400; the child process is killed in `finally`. This proves route and serialization wiring. It still does not prove a database because the API registers the in-memory repository.

## Solution 9: review

`LucideIcon` matches the imported forward-ref icon components, `vite-env.d.ts` supplies `import.meta.env`, and bundler resolution resolves Vite's Rollup subpath. The client sends a demo `X-Role` header; that is not authentication or tenant authorization. A reviewer should keep that limitation in the README and avoid describing the frontend as production-secure.

For a stronger review, mutate one line at a time. Replace the candidate array with direct assignment and the late iterator test should fail. Remove both the service and domain enum guards (or change the domain guard) and the numeric HTTP test should fail; removing only the service guard may still be caught by `WorkTask.ChangeStatus`. Move `AuditAsync` outside the `executed` guard and add an invalid legacy rule; the audit assertion should expose the false event. Remove the goal owner lookup and the goal count test should expose the save. These mutations demonstrate that each assertion protects a different boundary.

The positive paths matter as much as rejection paths. The approval action is not disabled merely because several other enum values are unsupported. The case-insensitive `done` action proves normalization remains useful. The seeded dashboard and frontend build prove existing behavior remains connected. A bounded change should leave these working paths intact while making invalid state impossible to create through the service.

When reviewing the tests, check that every failure assertion has a side-effect assertion. Invalid automation compares rule and audit counts; invalid goal compares goal and audit counts; denied task creation compares task and audit counts; late planning compares every mutable field; HTTP status checks the actual response status and problem text. This pattern prevents a service from returning an error after it has already mutated a shared in-memory object.

The source also keeps the existing `CreateApproval` contract. The action value is stored and returned, but the execution branch uses the action kind to call `RequireApproval`; it does not claim that the value is a URL or a database id. Future action implementations should add a domain contract, service validation, execution branch, and a positive audit assertion as one change. Until then, rejecting unsupported actions is the honest boundary.

## Exact tested solutions to compare

The following two methods are copied from the passing test file. Place them inside WorkManagementServiceTests, retain its using directives, DomainTaskStatus alias, Admin fixture and InvalidTags helper, and add the existing [Fact] attribute above each method. Do not add duplicate method names: compare these with the existing methods or rename a practice copy. The first method covers the failed-plan field snapshots and invalid-status rejection; the second is the complete positive automation example.

```csharp
public void InvalidTaskPlan_PreservesAllExistingFields()
    {
        var task = new WorkTask(Guid.NewGuid(), "Original", "Description", Guid.NewGuid(), Guid.NewGuid());
        task.Plan(TaskPriority.High, new DateOnly(2026, 9, 20), 4, new[] { "alpha", "beta" });
        task.ChangeStatus(DomainTaskStatus.InReview);
        var before = (task.Priority, task.DueDate, task.EstimateHours, task.Status, Tags: task.Tags.ToArray());

        Assert.Throws<ArgumentException>(() => task.Plan(TaskPriority.Low, null, 0, InvalidTags()));
        Assert.Equal(before.Priority, task.Priority);
        Assert.Equal(before.DueDate, task.DueDate);
        Assert.Equal(before.EstimateHours, task.EstimateHours);
        Assert.Equal(before.Status, task.Status);
        Assert.Equal(before.Tags, task.Tags);
        Assert.Throws<ArgumentOutOfRangeException>(() => task.ChangeStatus((DomainTaskStatus)999));
        Assert.Equal(before.Status, task.Status);
        Assert.Throws<ArgumentException>(() => new AutomationRule("Invalid move", Guid.NewGuid(), AutomationTrigger.TaskCreated, AutomationAction.MoveToStatus, "999"));
    }
```

```csharp
public async Task CaseInsensitiveStatusAutomation_ExecutesAndAuditsOnlyWhenRun()
    {
        var repository = new InMemoryWorkManagementRepository();
        var service = new WorkManagementService(repository, new AccessPolicy());
        var project = (await service.ListProjectsAsync(CancellationToken.None)).First();
        var task = (await service.ListTasksAsync(project.Id, CancellationToken.None)).First();

        var created = await service.CreateAutomationRuleAsync(Admin,
            new CreateAutomationRuleRequest("Move to done", project.Id, AutomationTrigger.StatusChanged, AutomationAction.MoveToStatus, "done"),
            CancellationToken.None);
        Assert.True(created.IsSuccess);

        var moved = await service.UpdateTaskStatusAsync(Admin, task.Id, new UpdateTaskStatusRequest(DomainTaskStatus.InProgress), CancellationToken.None);

        Assert.True(moved.IsSuccess);
        Assert.Equal(nameof(DomainTaskStatus.Done), moved.Value!.Status);
        var audits = await service.ListAuditEventsAsync(CancellationToken.None);
        Assert.Contains(audits, audit => audit.Action == "automation.executed" && audit.EntityId == created.Value!.Id);
    }
```

For exercise 6, the negative owner case above is tested. The positive continuation below is a proposed learner extension and was not added to the nine-test suite. It uses the same seeded repository and request contract. Insert it after the negative assertions in GoalOwnerMustBeAnExistingMember, where service and the before-count variables are already defined.

```csharp
var member = (await service.ListMembersAsync(CancellationToken.None)).First();
var created = await service.CreateGoalAsync(Admin,
    new CreateGoalRequest("Owned", "Metric", 10, member.Id), CancellationToken.None);
Assert.True(created.IsSuccess);
Assert.Equal(beforeGoals + 1, (await service.ListGoalsAsync(CancellationToken.None)).Count);
Assert.Equal(beforeAudits + 1, (await service.ListAuditEventsAsync(CancellationToken.None)).Count);
```

For the fresh-task Backlog assertion in exercise 1, use the same DomainTaskStatus alias and assert task.Status before changing it. The copied regression starts from InReview to prove preservation of an existing nondefault status, which exercises the stronger failure case.
