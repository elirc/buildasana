using BuildAsana.Application.Abstractions;
using BuildAsana.Application.Security;
using BuildAsana.Domain.Common;
using BuildAsana.Domain.Work;
using TaskStatus = BuildAsana.Domain.Work.TaskStatus;

namespace BuildAsana.Application.Work;

public sealed class WorkManagementService(IWorkManagementRepository repository, IAccessPolicy accessPolicy) : IWorkManagementService
{
    public async Task<IReadOnlyCollection<MemberDto>> ListMembersAsync(CancellationToken cancellationToken)
    {
        var members = await repository.ListMembersAsync(cancellationToken);
        return members.Select(member => member.ToDto()).ToArray();
    }

    public async Task<IReadOnlyCollection<ProjectDto>> ListProjectsAsync(CancellationToken cancellationToken)
    {
        var projects = await repository.ListProjectsAsync(cancellationToken);
        return projects.OrderByDescending(project => project.UpdatedAt).Select(project => project.ToDto()).ToArray();
    }

    public async Task<Result<ProjectDto>> CreateProjectAsync(CurrentUser user, CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var access = accessPolicy.RequireWorkspaceManagement(user);
        if (!access.IsSuccess)
        {
            return Result<ProjectDto>.Failure(access.Error!);
        }

        if (await repository.GetMemberAsync(request.OwnerId, cancellationToken) is null)
        {
            return Result<ProjectDto>.Failure("Project owner was not found.");
        }

        var project = new Project(request.Name, request.Description, request.OwnerId);
        await repository.SaveProjectAsync(project, cancellationToken);
        await AuditAsync(user, "project.created", nameof(Project), project.Id, project.Name, cancellationToken);
        return Result<ProjectDto>.Success(project.ToDto());
    }

    public async Task<IReadOnlyCollection<WorkTaskDto>> ListTasksAsync(Guid? projectId, CancellationToken cancellationToken)
    {
        var tasks = await repository.ListTasksAsync(projectId, cancellationToken);
        return tasks.OrderBy(task => task.Status).ThenBy(task => task.DueDate).Select(task => task.ToDto()).ToArray();
    }

    public async Task<Result<WorkTaskDto>> CreateTaskAsync(CurrentUser user, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var access = accessPolicy.RequireTaskWrite(user);
        if (!access.IsSuccess)
        {
            return Result<WorkTaskDto>.Failure(access.Error!);
        }

        var planError = ValidateTaskPlan(request.Priority, request.EstimateHours, request.Tags);
        if (planError is not null)
        {
            return Result<WorkTaskDto>.Failure(planError);
        }

        if (await repository.GetProjectAsync(request.ProjectId, cancellationToken) is null)
        {
            return Result<WorkTaskDto>.Failure("Project was not found.");
        }

        if (await repository.GetMemberAsync(request.AssigneeId, cancellationToken) is null)
        {
            return Result<WorkTaskDto>.Failure("Assignee was not found.");
        }

        var task = new WorkTask(request.ProjectId, request.Title, request.Description, request.AssigneeId, user.Id);
        task.Plan(request.Priority, request.DueDate, request.EstimateHours, request.Tags);
        await repository.SaveTaskAsync(task, cancellationToken);
        await AuditAsync(user, "task.created", nameof(WorkTask), task.Id, task.Title, cancellationToken);
        await RunAutomationsAsync(user, task, AutomationTrigger.TaskCreated, cancellationToken);
        return Result<WorkTaskDto>.Success(task.ToDto());
    }

    public async Task<Result<WorkTaskDto>> UpdateTaskStatusAsync(CurrentUser user, Guid taskId, UpdateTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var access = accessPolicy.RequireTaskWrite(user);
        if (!access.IsSuccess)
        {
            return Result<WorkTaskDto>.Failure(access.Error!);
        }

        if (!Enum.IsDefined(request.Status))
        {
            return Result<WorkTaskDto>.Failure("Task status is invalid.");
        }

        var task = await repository.GetTaskAsync(taskId, cancellationToken);
        if (task is null)
        {
            return Result<WorkTaskDto>.Failure("Task was not found.");
        }

        task.ChangeStatus(request.Status);
        await repository.SaveTaskAsync(task, cancellationToken);
        await AuditAsync(user, "task.status_changed", nameof(WorkTask), task.Id, request.Status.ToString(), cancellationToken);
        await RunAutomationsAsync(user, task, AutomationTrigger.StatusChanged, cancellationToken);
        return Result<WorkTaskDto>.Success(task.ToDto());
    }

    public async Task<Result<WorkTaskDto>> AddCommentAsync(CurrentUser user, Guid taskId, AddCommentRequest request, CancellationToken cancellationToken)
    {
        var access = accessPolicy.RequireTaskWrite(user);
        if (!access.IsSuccess)
        {
            return Result<WorkTaskDto>.Failure(access.Error!);
        }

        var task = await repository.GetTaskAsync(taskId, cancellationToken);
        if (task is null)
        {
            return Result<WorkTaskDto>.Failure("Task was not found.");
        }

        task.AddComment(user.Id, request.Body);
        await repository.SaveTaskAsync(task, cancellationToken);
        await AuditAsync(user, "task.comment_added", nameof(WorkTask), task.Id, request.Body, cancellationToken);
        await RunAutomationsAsync(user, task, AutomationTrigger.CommentAdded, cancellationToken);
        return Result<WorkTaskDto>.Success(task.ToDto());
    }

    public async Task<IReadOnlyCollection<GoalDto>> ListGoalsAsync(CancellationToken cancellationToken)
    {
        var goals = await repository.ListGoalsAsync(cancellationToken);
        return goals.OrderByDescending(goal => goal.Progress).Select(goal => goal.ToDto()).ToArray();
    }

    public async Task<Result<GoalDto>> CreateGoalAsync(CurrentUser user, CreateGoalRequest request, CancellationToken cancellationToken)
    {
        var access = accessPolicy.RequireWorkspaceManagement(user);
        if (!access.IsSuccess)
        {
            return Result<GoalDto>.Failure(access.Error!);
        }

        if (await repository.GetMemberAsync(request.OwnerId, cancellationToken) is null)
        {
            return Result<GoalDto>.Failure("Goal owner was not found.");
        }

        var goal = new Goal(request.Title, request.MetricName, request.TargetValue, request.OwnerId);
        await repository.SaveGoalAsync(goal, cancellationToken);
        await AuditAsync(user, "goal.created", nameof(Goal), goal.Id, goal.Title, cancellationToken);
        return Result<GoalDto>.Success(goal.ToDto());
    }

    public async Task<Result<GoalDto>> UpdateGoalProgressAsync(CurrentUser user, Guid goalId, UpdateGoalProgressRequest request, CancellationToken cancellationToken)
    {
        var access = accessPolicy.RequireWorkspaceManagement(user);
        if (!access.IsSuccess)
        {
            return Result<GoalDto>.Failure(access.Error!);
        }

        var goals = await repository.ListGoalsAsync(cancellationToken);
        var goal = goals.FirstOrDefault(candidate => candidate.Id == goalId);
        if (goal is null)
        {
            return Result<GoalDto>.Failure("Goal was not found.");
        }

        goal.RecordProgress(request.CurrentValue);
        await repository.SaveGoalAsync(goal, cancellationToken);
        await AuditAsync(user, "goal.progress_updated", nameof(Goal), goal.Id, request.CurrentValue.ToString("F2"), cancellationToken);
        return Result<GoalDto>.Success(goal.ToDto());
    }

    public async Task<IReadOnlyCollection<AutomationRuleDto>> ListAutomationRulesAsync(Guid? projectId, CancellationToken cancellationToken)
    {
        var rules = await repository.ListAutomationRulesAsync(projectId, cancellationToken);
        return rules.Select(rule => rule.ToDto()).ToArray();
    }

    public async Task<Result<AutomationRuleDto>> CreateAutomationRuleAsync(CurrentUser user, CreateAutomationRuleRequest request, CancellationToken cancellationToken)
    {
        var access = accessPolicy.RequireWorkspaceManagement(user);
        if (!access.IsSuccess)
        {
            return Result<AutomationRuleDto>.Failure(access.Error!);
        }

        var automationError = ValidateAutomationRule(request);
        if (automationError is not null)
        {
            return Result<AutomationRuleDto>.Failure(automationError);
        }

        if (await repository.GetProjectAsync(request.ProjectId, cancellationToken) is null)
        {
            return Result<AutomationRuleDto>.Failure("Automation project was not found.");
        }

        var rule = new AutomationRule(request.Name, request.ProjectId, request.Trigger, request.Action, request.ActionValue);
        await repository.SaveAutomationRuleAsync(rule, cancellationToken);
        await AuditAsync(user, "automation.created", nameof(AutomationRule), rule.Id, rule.Name, cancellationToken);
        return Result<AutomationRuleDto>.Success(rule.ToDto());
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var tasks = await repository.ListTasksAsync(null, cancellationToken);
        var members = await repository.ListMembersAsync(cancellationToken);
        var projects = await repository.ListProjectsAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var total = tasks.Count;
        var done = tasks.Count(task => task.Status is TaskStatus.Done);
        var blocked = tasks.Count(task => task.Status is TaskStatus.Blocked);
        var atRisk = tasks.Count(task => task.Status is TaskStatus.Blocked || IsOverdue(task, today));

        var workload = members.Select(member =>
        {
            var estimate = tasks.Where(task => task.AssigneeId == member.Id && task.Status is not TaskStatus.Done).Sum(task => task.EstimateHours);
            var utilization = member.WeeklyCapacityHours == 0 ? 0 : estimate / member.WeeklyCapacityHours;
            return new WorkloadDto(member.Id, member.DisplayName, estimate, member.WeeklyCapacityHours, Math.Round(utilization, 2));
        }).ToArray();

        var health = projects.Select(project =>
        {
            var projectTasks = tasks.Where(task => task.ProjectId == project.Id).ToArray();
            return new ProjectHealthDto(
                project.Id,
                project.Name,
                projectTasks.Count(task => task.Status is not TaskStatus.Done),
                projectTasks.Count(task => task.Status is TaskStatus.Blocked),
                projectTasks.Count(task => IsOverdue(task, today)));
        }).ToArray();

        return new DashboardDto(total, atRisk, blocked, total == 0 ? 0 : Math.Round((decimal)done / total, 2), workload, health);
    }

    public async Task<IReadOnlyCollection<AuditEventDto>> ListAuditEventsAsync(CancellationToken cancellationToken)
    {
        var events = await repository.ListAuditEventsAsync(cancellationToken);
        return events.OrderByDescending(auditEvent => auditEvent.CreatedAt).Select(auditEvent => auditEvent.ToDto()).ToArray();
    }

    private async Task AuditAsync(CurrentUser user, string action, string entityType, Guid entityId, string metadata, CancellationToken cancellationToken) =>
        await repository.AppendAuditEventAsync(new AuditEvent(user.Id, action, entityType, entityId, metadata), cancellationToken);

    private static bool IsOverdue(WorkTask task, DateOnly today) =>
        task.DueDate is { } dueDate && dueDate < today && task.Status is not TaskStatus.Done;

    private async Task RunAutomationsAsync(CurrentUser user, WorkTask task, AutomationTrigger trigger, CancellationToken cancellationToken)
    {
        var rules = await repository.ListAutomationRulesAsync(task.ProjectId, cancellationToken);
        foreach (var rule in rules.Where(rule => rule.IsEnabled && rule.Trigger == trigger))
        {
            var executed = false;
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

    private static string? ValidateTaskPlan(TaskPriority priority, decimal estimateHours, IReadOnlyCollection<string>? tags)
    {
        if (!Enum.IsDefined(priority))
        {
            return "Task priority is invalid.";
        }

        if (estimateHours < 0)
        {
            return "Estimate cannot be negative.";
        }

        if (tags is null || tags.Any(tag => string.IsNullOrWhiteSpace(tag)))
        {
            return "Tags cannot be null or blank.";
        }

        return null;
    }

    private static string? ValidateAutomationRule(CreateAutomationRuleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.ActionValue))
        {
            return "Automation name and action value are required.";
        }

        if (!Enum.IsDefined(request.Trigger))
        {
            return "Automation trigger is invalid.";
        }

        if (!Enum.IsDefined(request.Action))
        {
            return "Automation action is invalid.";
        }

        if (request.Action is not AutomationAction.CreateApproval and not AutomationAction.MoveToStatus)
        {
            return "Automation action is not supported yet.";
        }

        if (request.Action == AutomationAction.MoveToStatus &&
            (!Enum.TryParse<TaskStatus>(request.ActionValue, true, out var status) || !Enum.IsDefined(status)))
        {
            return "Automation status action value is invalid.";
        }

        return null;
    }
}
