using BuildAsana.Domain.Common;

namespace BuildAsana.Application.Security;

public interface IAccessPolicy
{
    Result<bool> RequireTaskWrite(CurrentUser user);
    Result<bool> RequireWorkspaceManagement(CurrentUser user);
}
