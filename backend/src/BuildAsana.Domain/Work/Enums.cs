namespace BuildAsana.Domain.Work;

public enum WorkspaceRole
{
    Viewer,
    Contributor,
    Manager,
    Admin
}

public enum TaskStatus
{
    Backlog,
    Planned,
    InProgress,
    InReview,
    Blocked,
    Done
}

public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum AutomationTrigger
{
    TaskCreated,
    StatusChanged,
    DueDateChanged,
    CommentAdded
}

public enum AutomationAction
{
    AssignOwner,
    MoveToStatus,
    AddFollower,
    CreateApproval,
    SendWebhook
}
