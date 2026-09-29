using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class AutomationRule : Entity
{
    public AutomationRule(string name, Guid projectId, AutomationTrigger trigger, AutomationAction action, string actionValue)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Automation name is required.", nameof(name)) : name.Trim();
        ProjectId = projectId;
        Trigger = trigger;
        Action = action;
        ActionValue = actionValue.Trim();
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
