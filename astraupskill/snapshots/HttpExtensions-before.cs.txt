using BuildAsana.Application.Security;
using BuildAsana.Domain.Common;
using BuildAsana.Domain.Work;

namespace BuildAsana.Api;

public static class HttpExtensions
{
    private static readonly Guid DefaultActorId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public static CurrentUser ToCurrentUser(this HttpContext context)
    {
        var idHeader = context.Request.Headers["X-Actor-Id"].FirstOrDefault();
        var roleHeader = context.Request.Headers["X-Role"].FirstOrDefault();
        var actorId = Guid.TryParse(idHeader, out var parsedId) ? parsedId : DefaultActorId;
        var role = Enum.TryParse<WorkspaceRole>(roleHeader, true, out var parsedRole) ? parsedRole : WorkspaceRole.Admin;

        return new CurrentUser(actorId, role);
    }

    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.Problem(title: "Request failed", detail: result.Error, statusCode: StatusCodes.Status400BadRequest);
}
