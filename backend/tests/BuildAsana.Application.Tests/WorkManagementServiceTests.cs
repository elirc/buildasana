using BuildAsana.Application.Security;
using BuildAsana.Application.Work;
using BuildAsana.Domain.Work;
using BuildAsana.Infrastructure;
using Xunit;
using DomainTaskStatus = BuildAsana.Domain.Work.TaskStatus;

namespace BuildAsana.Application.Tests;

public sealed class WorkManagementServiceTests
{
    private static readonly CurrentUser Admin = new(Guid.Parse("00000000-0000-0000-0000-000000000001"), WorkspaceRole.Admin);

    [Fact]
    public async Task Dashboard_IncludesSeededPortfolioHealth()
    {
        var service = CreateService();

        var dashboard = await service.GetDashboardAsync(CancellationToken.None);

        Assert.True(dashboard.TotalTasks >= 5);
        Assert.Contains(dashboard.ProjectHealth, project => project.BlockedTasks > 0);
        Assert.Contains(dashboard.Workload, member => member.Utilization > 0);
    }

    [Fact]
    public async Task Contributor_CannotCreateAutomationRule()
    {
        var service = CreateService();
        var project = (await service.ListProjectsAsync(CancellationToken.None)).First();
        var contributor = new CurrentUser(Guid.NewGuid(), WorkspaceRole.Contributor);

        var result = await service.CreateAutomationRuleAsync(
            contributor,
            new CreateAutomationRuleRequest("Move done tasks", project.Id, AutomationTrigger.StatusChanged, AutomationAction.MoveToStatus, "Done"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("manager", result.Error ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CommentAutomation_CanRequireApproval()
    {
        var service = CreateService();
        var project = (await service.ListProjectsAsync(CancellationToken.None)).First(project => project.Name.Contains("Launch", StringComparison.OrdinalIgnoreCase));
        var task = (await service.ListTasksAsync(project.Id, CancellationToken.None)).First();

        var result = await service.AddCommentAsync(Admin, task.Id, new AddCommentRequest("Customer requested explicit approval trail."), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.RequiresApproval);
    }

    [Fact]
    public async Task InvalidAutomationInputs_DoNotSaveRulesOrAudits()
    {
        var repository = new InMemoryWorkManagementRepository();
        var service = new WorkManagementService(repository, new AccessPolicy());
        var project = (await service.ListProjectsAsync(CancellationToken.None)).First();
        var beforeRules = await service.ListAutomationRulesAsync(null, CancellationToken.None);
        var beforeAudits = await service.ListAuditEventsAsync(CancellationToken.None);

        var requests = new[]
        {
            new CreateAutomationRuleRequest("Missing project", Guid.NewGuid(), AutomationTrigger.TaskCreated, AutomationAction.CreateApproval, "approval"),
            new CreateAutomationRuleRequest("Bad action", project.Id, AutomationTrigger.TaskCreated, (AutomationAction)999, "approval"),
            new CreateAutomationRuleRequest("Bad trigger", project.Id, (AutomationTrigger)999, AutomationAction.CreateApproval, "approval"),
            new CreateAutomationRuleRequest("Bad status", project.Id, AutomationTrigger.StatusChanged, AutomationAction.MoveToStatus, "999"),
            new CreateAutomationRuleRequest("Unsupported", project.Id, AutomationTrigger.TaskCreated, AutomationAction.SendWebhook, "https://example.invalid")
        };

        foreach (var request in requests)
        {
            var result = await service.CreateAutomationRuleAsync(Admin, request, CancellationToken.None);
            Assert.False(result.IsSuccess);
        }

        Assert.Equal(beforeRules.Count, (await service.ListAutomationRulesAsync(null, CancellationToken.None)).Count);
        Assert.Equal(beforeAudits.Count, (await service.ListAuditEventsAsync(CancellationToken.None)).Count);
    }

    [Fact]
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

    [Fact]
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

    [Fact]
    public async Task MissingGoalOwner_DoesNotSaveGoalOrAudit()
    {
        var repository = new InMemoryWorkManagementRepository();
        var service = new WorkManagementService(repository, new AccessPolicy());
        var beforeGoals = (await service.ListGoalsAsync(CancellationToken.None)).Count;
        var beforeAudits = (await service.ListAuditEventsAsync(CancellationToken.None)).Count;

        var result = await service.CreateGoalAsync(Admin, new CreateGoalRequest("Unowned", "Metric", 10, Guid.NewGuid()), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(beforeGoals, (await service.ListGoalsAsync(CancellationToken.None)).Count);
        Assert.Equal(beforeAudits, (await service.ListAuditEventsAsync(CancellationToken.None)).Count);
    }

    [Fact]
    public async Task DeniedTaskWrite_AddsNoTaskOrAudit()
    {
        var repository = new InMemoryWorkManagementRepository();
        var service = new WorkManagementService(repository, new AccessPolicy());
        var project = (await service.ListProjectsAsync(CancellationToken.None)).First();
        var member = (await service.ListMembersAsync(CancellationToken.None)).First();
        var beforeTasks = (await service.ListTasksAsync(null, CancellationToken.None)).Count;
        var beforeAudits = (await service.ListAuditEventsAsync(CancellationToken.None)).Count;

        var result = await service.CreateTaskAsync(new CurrentUser(Guid.NewGuid(), WorkspaceRole.Viewer),
            new CreateTaskRequest(project.Id, "Denied", "No write", member.Id, TaskPriority.Low, null, 1, new[] { "safe" }), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(beforeTasks, (await service.ListTasksAsync(null, CancellationToken.None)).Count);
        Assert.Equal(beforeAudits, (await service.ListAuditEventsAsync(CancellationToken.None)).Count);
    }

    private static IEnumerable<string> InvalidTags()
    {
        yield return "new-tag";
        throw new ArgumentException("invalid late tag");
    }

    private static WorkManagementService CreateService() =>
        new(new InMemoryWorkManagementRepository(), new AccessPolicy());
}
