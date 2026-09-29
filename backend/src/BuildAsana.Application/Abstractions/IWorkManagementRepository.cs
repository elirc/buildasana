using BuildAsana.Domain.Work;

namespace BuildAsana.Application.Abstractions;

public interface IWorkManagementRepository
{
    Task<IReadOnlyCollection<Member>> ListMembersAsync(CancellationToken cancellationToken);
    Task<Member?> GetMemberAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Project>> ListProjectsAsync(CancellationToken cancellationToken);
    Task<Project?> GetProjectAsync(Guid id, CancellationToken cancellationToken);
    Task SaveProjectAsync(Project project, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<WorkTask>> ListTasksAsync(Guid? projectId, CancellationToken cancellationToken);
    Task<WorkTask?> GetTaskAsync(Guid id, CancellationToken cancellationToken);
    Task SaveTaskAsync(WorkTask task, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Goal>> ListGoalsAsync(CancellationToken cancellationToken);
    Task SaveGoalAsync(Goal goal, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AutomationRule>> ListAutomationRulesAsync(Guid? projectId, CancellationToken cancellationToken);
    Task SaveAutomationRuleAsync(AutomationRule rule, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AuditEvent>> ListAuditEventsAsync(CancellationToken cancellationToken);
    Task AppendAuditEventAsync(AuditEvent auditEvent, CancellationToken cancellationToken);
}
