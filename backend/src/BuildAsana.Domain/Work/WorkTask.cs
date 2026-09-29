using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class WorkTask : Entity
{
    private readonly List<string> _tags = [];
    private readonly List<Guid> _dependencyIds = [];
    private readonly List<Comment> _comments = [];

    public WorkTask(Guid projectId, string title, string description, Guid assigneeId, Guid createdById)
    {
        ProjectId = projectId;
        Title = Require(title, nameof(title));
        Description = description.Trim();
        AssigneeId = assigneeId;
        CreatedById = createdById;
    }

    public Guid ProjectId { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public Guid AssigneeId { get; private set; }
    public Guid CreatedById { get; private set; }
    public TaskStatus Status { get; private set; } = TaskStatus.Backlog;
    public TaskPriority Priority { get; private set; } = TaskPriority.Medium;
    public DateOnly? DueDate { get; private set; }
    public decimal EstimateHours { get; private set; }
    public bool RequiresApproval { get; private set; }
    public IReadOnlyCollection<string> Tags => _tags;
    public IReadOnlyCollection<Guid> DependencyIds => _dependencyIds;
    public IReadOnlyCollection<Comment> Comments => _comments;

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

    public void ChangeStatus(TaskStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Task status is invalid.");
        }

        Status = status;
        Touch();
    }

    public void Reassign(Guid assigneeId)
    {
        AssigneeId = assigneeId;
        Touch();
    }

    public void RequireApproval()
    {
        RequiresApproval = true;
        Touch();
    }

    public void AddDependency(Guid dependencyId)
    {
        if (dependencyId == Id)
        {
            throw new InvalidOperationException("A task cannot depend on itself.");
        }

        if (!_dependencyIds.Contains(dependencyId))
        {
            _dependencyIds.Add(dependencyId);
            Touch();
        }
    }

    public void AddComment(Guid authorId, string body)
    {
        _comments.Add(new Comment(authorId, body));
        Touch();
    }

    private static string Require(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Value is required.", name) : value.Trim();
}
