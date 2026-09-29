using BuildAsana.Domain.Work;

namespace BuildAsana.Application.Work;

internal static class Mappers
{
    public static MemberDto ToDto(this Member member) =>
        new(member.Id, member.DisplayName, member.Email, member.Role.ToString(), member.WeeklyCapacityHours);

    public static ProjectDto ToDto(this Project project) =>
        new(project.Id, project.Name, project.Description, project.OwnerId, project.Sections.OrderBy(section => section.SortOrder).Select(section => section.Name).ToArray(), project.UpdatedAt);

    public static WorkTaskDto ToDto(this WorkTask task) =>
        new(
            task.Id,
            task.ProjectId,
            task.Title,
            task.Description,
            task.AssigneeId,
            task.Status.ToString(),
            task.Priority.ToString(),
            task.DueDate,
            task.EstimateHours,
            task.RequiresApproval,
            task.Tags.ToArray(),
            task.DependencyIds.ToArray(),
            task.Comments.Count,
            task.UpdatedAt);

    public static GoalDto ToDto(this Goal goal) =>
        new(goal.Id, goal.Title, goal.MetricName, goal.CurrentValue, goal.TargetValue, goal.Progress, goal.OwnerId);

    public static AutomationRuleDto ToDto(this AutomationRule rule) =>
        new(rule.Id, rule.Name, rule.ProjectId, rule.Trigger.ToString(), rule.Action.ToString(), rule.ActionValue, rule.IsEnabled);

    public static AuditEventDto ToDto(this AuditEvent auditEvent) =>
        new(auditEvent.Id, auditEvent.ActorId, auditEvent.Action, auditEvent.EntityType, auditEvent.EntityId, auditEvent.Metadata, auditEvent.CreatedAt);
}
