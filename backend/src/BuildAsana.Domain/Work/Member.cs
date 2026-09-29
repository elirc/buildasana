using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class Member : Entity
{
    public Member(string displayName, string email, WorkspaceRole role)
    {
        DisplayName = Require(displayName, nameof(displayName));
        Email = Require(email, nameof(email));
        Role = role;
    }

    public string DisplayName { get; private set; }
    public string Email { get; private set; }
    public WorkspaceRole Role { get; private set; }
    public int WeeklyCapacityHours { get; private set; } = 32;

    public void UpdateCapacity(int hours)
    {
        if (hours is < 0 or > 80)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), "Capacity must be between 0 and 80 hours.");
        }

        WeeklyCapacityHours = hours;
        Touch();
    }

    private static string Require(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Value is required.", name) : value.Trim();
}
