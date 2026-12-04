using System.Management.Automation;
using Microsoft.WSL.Containers;
using Windows.Networking;

namespace WSLC.PowerShell;

[Cmdlet(VerbsCommon.Get, "WSLNetwork")]
[OutputType(typeof(NetworkInfo))]
public sealed class GetNetworkCommand : WslcCommand
{
    protected override void ProcessRecord()
    {
        WriteObject(ResolveSession().GetNetworks(), true);
    }
}

[Cmdlet(VerbsCommon.New, "WSLNetwork", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.Medium)]
[OutputType(typeof(NetworkInfo))]
public sealed class NewNetworkCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0)]
    [ValidateNotNullOrEmpty]
    public string Name { get; set; } = string.Empty;

    [Parameter]
    public NetworkFlags Flags { get; set; }

    [Parameter]
    public string? Subnet { get; set; }

    [Parameter]
    [ValidateRange(0, 128)]
    public byte? SubnetPrefixLength { get; set; }

    [Parameter]
    public string? Gateway { get; set; }

    protected override void ProcessRecord()
    {
        if (!ShouldProcess(Name, "Create WSL network"))
        {
            return;
        }

        if ((Subnet is not null) != SubnetPrefixLength.HasValue)
        {
            throw new ArgumentException($"{nameof(Subnet)} and {nameof(SubnetPrefixLength)} must be specified together.");
        }

        var settings = new NetworkSettings(Name) { Flags = Flags };
        if (Subnet is not null)
        {
            settings.Subnet = new HostName(Subnet);
            settings.SubnetPrefixLength = SubnetPrefixLength!.Value;
        }

        if (Gateway is not null)
        {
            settings.Gateway = new HostName(Gateway);
        }

        WriteObject(ResolveSession().CreateNetwork(settings));
    }
}

[Cmdlet(VerbsCommon.Remove, "WSLNetwork", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.High)]
public sealed class RemoveNetworkCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [Alias("Identity", "Name")]
    [ValidateNotNullOrEmpty]
    public string Network { get; set; } = string.Empty;

    protected override void ProcessRecord()
    {
        if (ShouldProcess(Network, "Delete WSL network"))
        {
            ResolveSession().DeleteNetwork(Network);
        }
    }
}

[Cmdlet(VerbsCommon.New, "WSLVhdVolume", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.Medium)]
public sealed class NewWslVhdVolumeCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0)]
    [ValidateNotNullOrEmpty]
    public string Name { get; set; } = string.Empty;

    [Parameter(Mandatory = true, Position = 1)]
    [ValidateRange(1, long.MaxValue)]
    public long SizeBytes { get; set; }

    [Parameter]
    public VhdType Type { get; set; } = VhdType.Dynamic;

    protected override void ProcessRecord()
    {
        if (ShouldProcess(Name, "Create WSL VHD volume"))
        {
            ResolveSession().CreateVhdVolume(new VhdOptions(Name, (ulong)SizeBytes, Type));
        }
    }
}

[Cmdlet(VerbsCommon.Remove, "WSLVhdVolume", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.High)]
public sealed class RemoveWslVhdVolumeCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [Alias("Identity", "Name")]
    [ValidateNotNullOrEmpty]
    public string Volume { get; set; } = string.Empty;

    protected override void ProcessRecord()
    {
        if (ShouldProcess(Volume, "Delete WSL VHD volume"))
        {
            ResolveSession().DeleteVhdVolume(Volume);
        }
    }
}
