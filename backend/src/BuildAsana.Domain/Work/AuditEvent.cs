using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class AuditEvent : Entity
{
    public AuditEvent(Guid actorId, string action, string entityType, Guid entityId, string metadata)
    {
        ActorId = actorId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Metadata = metadata;
    }

    public Guid ActorId { get; private set; }
    public string Action { get; private set; }
    public string EntityType { get; private set; }
    public Guid EntityId { get; private set; }
    public string Metadata { get; private set; }
}
