using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class ProjectSection : Entity
{
    public ProjectSection(string name, int sortOrder)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Section name is required.", nameof(name)) : name.Trim();
        SortOrder = sortOrder;
    }

    public string Name { get; private set; }
    public int SortOrder { get; private set; }
}
