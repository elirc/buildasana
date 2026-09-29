using BuildAsana.Application.Security;
using BuildAsana.Domain.Common;

namespace BuildAsana.Application.Work;

public interface IWorkManagementService
{
    Task<IReadOnlyCollection<MemberDto>> ListMembersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ProjectDto>> ListProjectsAsync(CancellationToken cancellationToken);
    Task<Result<ProjectDto>> CreateProjectAsync(CurrentUser user, CreateProjectRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<WorkTaskDto>> ListTasksAsync(Guid? projectId, CancellationToken cancellationToken);
    Task<Result<WorkTaskDto>> CreateTaskAsync(CurrentUser user, CreateTaskRequest request, CancellationToken cancellationToken);
    Task<Result<WorkTaskDto>> UpdateTaskStatusAsync(CurrentUser user, Guid taskId, UpdateTaskStatusRequest request, CancellationToken cancellationToken);
    Task<Result<WorkTaskDto>> AddCommentAsync(CurrentUser user, Guid taskId, AddCommentRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<GoalDto>> ListGoalsAsync(CancellationToken cancellationToken);
    Task<Result<GoalDto>> CreateGoalAsync(CurrentUser user, CreateGoalRequest request, CancellationToken cancellationToken);
    Task<Result<GoalDto>> UpdateGoalProgressAsync(CurrentUser user, Guid goalId, UpdateGoalProgressRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AutomationRuleDto>> ListAutomationRulesAsync(Guid? projectId, CancellationToken cancellationToken);
    Task<Result<AutomationRuleDto>> CreateAutomationRuleAsync(CurrentUser user, CreateAutomationRuleRequest request, CancellationToken cancellationToken);

    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AuditEventDto>> ListAuditEventsAsync(CancellationToken cancellationToken);
}
