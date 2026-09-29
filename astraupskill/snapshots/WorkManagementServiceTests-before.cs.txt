using BuildAsana.Application.Security;
using BuildAsana.Application.Work;
using BuildAsana.Domain.Work;
using BuildAsana.Infrastructure;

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

    private static WorkManagementService CreateService() =>
        new(new InMemoryWorkManagementRepository(), new AccessPolicy());
}
