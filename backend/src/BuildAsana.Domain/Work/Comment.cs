using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class Comment : Entity
{
    public Comment(Guid authorId, string body)
    {
        AuthorId = authorId;
        Body = string.IsNullOrWhiteSpace(body) ? throw new ArgumentException("Comment body is required.", nameof(body)) : body.Trim();
    }

    public Guid AuthorId { get; private set; }
    public string Body { get; private set; }
}
