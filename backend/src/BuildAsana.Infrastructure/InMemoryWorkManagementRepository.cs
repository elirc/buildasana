using BuildAsana.Application.Abstractions;
using BuildAsana.Domain.Work;
using TaskStatus = BuildAsana.Domain.Work.TaskStatus;

namespace BuildAsana.Infrastructure;

public sealed class InMemoryWorkManagementRepository : IWorkManagementRepository
{
    private readonly object _lock = new();
    private readonly Dictionary<Guid, Member> _members = [];
    private readonly Dictionary<Guid, Project> _projects = [];
    private readonly Dictionary<Guid, WorkTask> _tasks = [];
    private readonly Dictionary<Guid, Goal> _goals = [];
    private readonly Dictionary<Guid, AutomationRule> _automationRules = [];
    private readonly List<AuditEvent> _auditEvents = [];

    public InMemoryWorkManagementRepository()
    {
        Seed();
    }

    public Task<IReadOnlyCollection<Member>> ListMembersAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyCollection<Member>>(Snapshot(_members.Values));
        }
    }

    public Task<Member?> GetMemberAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_members.GetValueOrDefault(id));
        }
    }

    public Task<IReadOnlyCollection<Project>> ListProjectsAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyCollection<Project>>(Snapshot(_projects.Values));
        }
    }

    public Task<Project?> GetProjectAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_projects.GetValueOrDefault(id));
        }
    }

    public Task SaveProjectAsync(Project project, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _projects[project.Id] = project;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<WorkTask>> ListTasksAsync(Guid? projectId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var tasks = _tasks.Values.Where(task => projectId is null || task.ProjectId == projectId).ToArray();
            return Task.FromResult<IReadOnlyCollection<WorkTask>>(tasks);
        }
    }

    public Task<WorkTask?> GetTaskAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_tasks.GetValueOrDefault(id));
        }
    }

    public Task SaveTaskAsync(WorkTask task, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _tasks[task.Id] = task;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<Goal>> ListGoalsAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyCollection<Goal>>(Snapshot(_goals.Values));
        }
    }

    public Task SaveGoalAsync(Goal goal, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _goals[goal.Id] = goal;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<AutomationRule>> ListAutomationRulesAsync(Guid? projectId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var rules = _automationRules.Values.Where(rule => projectId is null || rule.ProjectId == projectId).ToArray();
            return Task.FromResult<IReadOnlyCollection<AutomationRule>>(rules);
        }
    }

    public Task SaveAutomationRuleAsync(AutomationRule rule, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _automationRules[rule.Id] = rule;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<AuditEvent>> ListAuditEventsAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyCollection<AuditEvent>>(Snapshot(_auditEvents));
        }
    }

    public Task AppendAuditEventAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _auditEvents.Add(auditEvent);
        }

        return Task.CompletedTask;
    }

    private static T[] Snapshot<T>(IEnumerable<T> values) => values.ToArray();

    private void Seed()
    {
        var maya = new Member("Maya Chen", "maya@buildasana.local", WorkspaceRole.Admin);
        var theo = new Member("Theo Brooks", "theo@buildasana.local", WorkspaceRole.Manager);
        var priya = new Member("Priya Shah", "priya@buildasana.local", WorkspaceRole.Contributor);
        var jordan = new Member("Jordan Lee", "jordan@buildasana.local", WorkspaceRole.Contributor);

        foreach (var member in new[] { maya, theo, priya, jordan })
        {
            _members[member.Id] = member;
        }

        var launch = new Project("Enterprise Launch Command Center", "Cross-functional launch plan for a regulated enterprise rollout.", theo.Id);
        var platform = new Project("Workflow Intelligence Platform", "Automation, capacity, and executive reporting improvements.", maya.Id);
        _projects[launch.Id] = launch;
        _projects[platform.Id] = platform;

        AddTask(launch.Id, "Finalize SOC 2 customer evidence room", "Collect security artifacts and publish customer-facing trust packet.", priya.Id, maya.Id, TaskPriority.Critical, TaskStatus.InProgress, 18, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), "security", "launch");
        AddTask(launch.Id, "Legal review for enterprise MSA redlines", "Complete approval workflow with finance and legal stakeholders.", theo.Id, maya.Id, TaskPriority.High, TaskStatus.Blocked, 10, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)), "legal", "approval");
        AddTask(platform.Id, "Ship workload heatmap API", "Expose capacity utilization by member and project health.", jordan.Id, maya.Id, TaskPriority.High, TaskStatus.InReview, 14, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)), "analytics", "api");
        AddTask(platform.Id, "Design rule builder UX", "Let managers author common automation recipes without code.", priya.Id, theo.Id, TaskPriority.Medium, TaskStatus.Planned, 22, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(12)), "automation", "ux");
        AddTask(platform.Id, "Create executive OKR dashboard", "Show goal progress, risk, and portfolio health in one screen.", maya.Id, maya.Id, TaskPriority.High, TaskStatus.Done, 16, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)), "goals", "reporting");

        var retention = new Goal("Raise enterprise launch readiness", "Readiness score", 95, theo.Id);
        retention.RecordProgress(72);
        var automation = new Goal("Reduce manual status chasing", "Automated updates", 120, maya.Id);
        automation.RecordProgress(46);
        _goals[retention.Id] = retention;
        _goals[automation.Id] = automation;

        var rule = new AutomationRule("Create approval when launch task is commented", launch.Id, AutomationTrigger.CommentAdded, AutomationAction.CreateApproval, "approval-required");
        _automationRules[rule.Id] = rule;
    }

    private void AddTask(Guid projectId, string title, string description, Guid assigneeId, Guid createdById, TaskPriority priority, TaskStatus status, decimal estimate, DateOnly dueDate, params string[] tags)
    {
        var task = new WorkTask(projectId, title, description, assigneeId, createdById);
        task.Plan(priority, dueDate, estimate, tags);
        task.ChangeStatus(status);
        _tasks[task.Id] = task;
    }
}
