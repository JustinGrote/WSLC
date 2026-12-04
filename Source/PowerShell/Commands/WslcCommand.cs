using System.Management.Automation;
using Microsoft.WSL.Containers;

namespace WSLC.PowerShell;

public abstract class WslcCommand : PSCmdlet
{
    [Parameter]
    public WslcSession? Session { get; set; }

    protected Session ResolveSession() => (Session ?? WslcSessionState.EnsureDefault()).Session;

    protected static Container ResolveContainer(Session session, string identity)
    {
        if (ContainerState.TryGet(session, identity, out var registration))
        {
            return registration!.Container;
        }

        var container = session.OpenContainer(identity, ProcessOutputMode.Discard);
        ContainerState.Add(session, identity, container);
        return container;
    }
}
