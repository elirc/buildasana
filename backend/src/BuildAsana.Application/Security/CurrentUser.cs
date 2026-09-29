using BuildAsana.Domain.Work;

namespace BuildAsana.Application.Security;

public sealed record CurrentUser(Guid Id, WorkspaceRole Role)
{
    public bool CanManageWorkspace => Role is WorkspaceRole.Admin or WorkspaceRole.Manager;
    public bool CanWriteTasks => Role is WorkspaceRole.Admin or WorkspaceRole.Manager or WorkspaceRole.Contributor;
}
