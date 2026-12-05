using System.Management.Automation;
using System.Text.Json;
using Microsoft.WSL.Containers;

namespace WSLC.PowerShell;

[Cmdlet(VerbsCommon.New, "WSLContainer", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.Medium)]
[OutputType(typeof(Container))]
public sealed class NewWslContainerCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0)]
    [ValidateNotNullOrEmpty]
    public string Image { get; set; } = string.Empty;

    [Parameter(Position = 1)]
    [ValidateNotNullOrEmpty]
    public string? Name { get; set; }

    [Parameter]
    public string? HostName { get; set; }

    [Parameter]
    public string? DomainName { get; set; }

    [Parameter]
    public ContainerNetworkingMode? NetworkingMode { get; set; }

    [Parameter]
    public SwitchParameter EnableGpu { get; set; }

    [Parameter]
    public SwitchParameter Privileged { get; set; }

    [Parameter]
    public SwitchParameter AutoRemove { get; set; }

    [Parameter]
    public ContainerPortMapping[] PortMappings { get; set; } = [];

    [Parameter]
    public ContainerVolume[] Volumes { get; set; } = [];

    [Parameter]
    public ContainerNamedVolume[] NamedVolumes { get; set; } = [];

    [Parameter]
    public ContainerNetwork[] Networks { get; set; } = [];

    protected override void ProcessRecord()
    {
        if (!ShouldProcess(Name ?? Image, "Create WSL container"))
        {
            return;
        }

        var session = ResolveSession();
        var settings = new ContainerSettings(Image)
        {
            EnableGpu = EnableGpu,
            Privileged = Privileged,
            EnableAutoRemove = AutoRemove
        };

        if (Name is not null)
        {
            settings.Name = Name;
        }

        if (HostName is not null)
        {
            settings.HostName = HostName;
        }

        if (DomainName is not null)
        {
            settings.DomainName = DomainName;
        }

        if (NetworkingMode.HasValue)
        {
            settings.NetworkingMode = NetworkingMode.Value;
        }

        foreach (var mapping in PortMappings)
        {
            settings.PortMappings.Add(mapping);
        }

        foreach (var volume in Volumes)
        {
            settings.Volumes.Add(volume);
        }

        foreach (var volume in NamedVolumes)
        {
            settings.NamedVolumes.Add(volume);
        }

        foreach (var network in Networks)
        {
            settings.Networks.Add(network);
        }

        var container = session.CreateContainer(settings);
        ContainerState.Add(session, Name, container);
        WriteObject(container);
    }
}

[Cmdlet(VerbsCommon.Get, "WSLContainer")]
[OutputType(typeof(Container))]
public sealed class GetWslContainerCommand : WslcCommand
{
    [Parameter(Position = 0)]
    public string[] Identity { get; set; } = [];

    public static ContainerInfo ReadInspect(Container container)
    {
        ArgumentNullException.ThrowIfNull(container);

        var json = container.Inspect();
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new JsonException("The container inspection response was empty.");
        }

        return JsonSerializer.Deserialize<ContainerInfo>(json)
            ?? throw new JsonException("The container inspection response could not be deserialized.");
    }

    protected override void ProcessRecord()
    {
        var session = ResolveSession();
        if (Identity.Length == 0)
        {
            WriteObject(ContainerState.GetAll(session).Select(item => item.Container), true);
            return;
        }

        foreach (var value in Identity)
        {
            WriteObject(ResolveContainer(session, value));
        }
    }
}

public abstract class ContainerPipelineCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true)]
    public Container Container { get; set; } = null!;

    [Parameter]
    public SwitchParameter PassThru { get; set; }

    protected void WriteContainer()
    {
        if (PassThru)
        {
            WriteObject(Container);
        }
    }
}

[Cmdlet(VerbsLifecycle.Start, "WSLContainer", SupportsShouldProcess = true)]
public sealed class StartWslContainerCommand : ContainerPipelineCommand
{
    protected override void ProcessRecord()
    {
        _ = ResolveSession();
        if (ShouldProcess(Container.Id, "Start WSL container"))
        {
            Container.Start();
            WriteContainer();
        }
    }
}

[Cmdlet(VerbsLifecycle.Stop, "WSLContainer", SupportsShouldProcess = true)]
public sealed class StopWslContainerCommand : ContainerPipelineCommand
{
    [Parameter]
    public Signal Signal { get; set; } = Signal.SIGTERM;

    [Parameter]
    [ValidateRange(0, int.MaxValue)]
    public int TimeoutSeconds { get; set; } = 10;

    protected override void ProcessRecord()
    {
        _ = ResolveSession();
        if (ShouldProcess(Container.Id, "Stop WSL container"))
        {
            Container.Stop(Signal, TimeSpan.FromSeconds(TimeoutSeconds));
            WriteContainer();
        }
    }
}

[Cmdlet(VerbsCommon.Remove, "WSLContainer", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.High)]
public sealed class RemoveWslContainerCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true)]
    public Container Container { get; set; } = null!;

    [Parameter]
    public SwitchParameter Force { get; set; }

    protected override void ProcessRecord()
    {
        var session = ResolveSession();
        if (!ShouldProcess(Container.Id, "Delete WSL container"))
        {
            return;
        }

        Container.Delete(Force ? DeleteContainerOption.Force : DeleteContainerOption.None);
        ContainerState.Remove(session, Container);
    }
}
