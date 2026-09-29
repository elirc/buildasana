using BuildAsana.Domain.Work;

namespace BuildAsana.Application.Work;

public sealed record MemberDto(Guid Id, string DisplayName, string Email, string Role, int WeeklyCapacityHours);

public sealed record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    Guid OwnerId,
    IReadOnlyCollection<string> Sections,
    DateTimeOffset UpdatedAt);

public sealed record WorkTaskDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string Description,
    Guid AssigneeId,
    string Status,
    string Priority,
    DateOnly? DueDate,
    decimal EstimateHours,
    bool RequiresApproval,
    IReadOnlyCollection<string> Tags,
    IReadOnlyCollection<Guid> DependencyIds,
    int CommentCount,
    DateTimeOffset UpdatedAt);

public sealed record GoalDto(Guid Id, string Title, string MetricName, decimal CurrentValue, decimal TargetValue, decimal Progress, Guid OwnerId);

public sealed record AutomationRuleDto(Guid Id, string Name, Guid ProjectId, string Trigger, string Action, string ActionValue, bool IsEnabled);

public sealed record AuditEventDto(Guid Id, Guid ActorId, string Action, string EntityType, Guid EntityId, string Metadata, DateTimeOffset CreatedAt);

public sealed record CreateProjectRequest(string Name, string Description, Guid OwnerId);

public sealed record CreateTaskRequest(
    Guid ProjectId,
    string Title,
    string Description,
    Guid AssigneeId,
    TaskPriority Priority,
    DateOnly? DueDate,
    decimal EstimateHours,
    IReadOnlyCollection<string> Tags);

public sealed record UpdateTaskStatusRequest(BuildAsana.Domain.Work.TaskStatus Status);

public sealed record AddCommentRequest(string Body);

public sealed record CreateGoalRequest(string Title, string MetricName, decimal TargetValue, Guid OwnerId);

public sealed record UpdateGoalProgressRequest(decimal CurrentValue);

public sealed record CreateAutomationRuleRequest(
    string Name,
    Guid ProjectId,
    AutomationTrigger Trigger,
    AutomationAction Action,
    string ActionValue);

public sealed record DashboardDto(
    int TotalTasks,
    int AtRiskTasks,
    int BlockedTasks,
    decimal CompletionRate,
    IReadOnlyCollection<WorkloadDto> Workload,
    IReadOnlyCollection<ProjectHealthDto> ProjectHealth);

public sealed record WorkloadDto(Guid MemberId, string DisplayName, decimal AssignedEstimateHours, int WeeklyCapacityHours, decimal Utilization);

public sealed record ProjectHealthDto(Guid ProjectId, string ProjectName, int OpenTasks, int BlockedTasks, int OverdueTasks);
