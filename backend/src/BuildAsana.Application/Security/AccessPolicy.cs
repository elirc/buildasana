using BuildAsana.Domain.Common;

namespace BuildAsana.Application.Security;

public sealed class AccessPolicy : IAccessPolicy
{
    public Result<bool> RequireTaskWrite(CurrentUser user) =>
        user.CanWriteTasks ? Result<bool>.Success(true) : Result<bool>.Failure("You do not have permission to change tasks.");

    public Result<bool> RequireWorkspaceManagement(CurrentUser user) =>
        user.CanManageWorkspace ? Result<bool>.Success(true) : Result<bool>.Failure("Workspace manager permissions are required.");
}
