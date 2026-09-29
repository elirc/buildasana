using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class AutomationRule : Entity
{
    public AutomationRule(string name, Guid projectId, AutomationTrigger trigger, AutomationAction action, string actionValue)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Automation name is required.", nameof(name)) : name.Trim();
        if (!Enum.IsDefined(trigger))
        {
            throw new ArgumentOutOfRangeException(nameof(trigger), "Automation trigger is invalid.");
        }

        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), "Automation action is invalid.");
        }

        if (action == AutomationAction.MoveToStatus &&
            (!Enum.TryParse<TaskStatus>(actionValue, true, out var status) || !Enum.IsDefined(status)))
        {
            throw new ArgumentException("MoveToStatus requires a supported task status.", nameof(actionValue));
        }

        ProjectId = projectId;
        Trigger = trigger;
        Action = action;
        ActionValue = string.IsNullOrWhiteSpace(actionValue) ? throw new ArgumentException("Automation action value is required.", nameof(actionValue)) : actionValue.Trim();
    }

    public string Name { get; private set; }
    public Guid ProjectId { get; private set; }
    public AutomationTrigger Trigger { get; private set; }
    public AutomationAction Action { get; private set; }
    public string ActionValue { get; private set; }
    public bool IsEnabled { get; private set; } = true;

    public void Disable()
    {
        IsEnabled = false;
        Touch();
    }
}
