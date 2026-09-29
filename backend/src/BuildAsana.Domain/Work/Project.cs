using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class Project : Entity
{
    private readonly List<ProjectSection> _sections = [];

    public Project(string name, string description, Guid ownerId)
    {
        Name = Require(name, nameof(name));
        Description = description.Trim();
        OwnerId = ownerId;
        _sections.Add(new ProjectSection("Backlog", 0));
        _sections.Add(new ProjectSection("Doing", 1));
        _sections.Add(new ProjectSection("Review", 2));
        _sections.Add(new ProjectSection("Done", 3));
    }

    public string Name { get; private set; }
    public string Description { get; private set; }
    public Guid OwnerId { get; private set; }
    public IReadOnlyCollection<ProjectSection> Sections => _sections;

    public void Rename(string name, string description)
    {
        Name = Require(name, nameof(name));
        Description = description.Trim();
        Touch();
    }

    private static string Require(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Value is required.", name) : value.Trim();
}
