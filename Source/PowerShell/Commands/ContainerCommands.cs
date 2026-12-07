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
    [Parameter(Mandatory = true, Position = 0, ParameterSetName = "Container", ValueFromPipeline = true)]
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

[Cmdlet(VerbsLifecycle.Start, "WSLContainer", SupportsShouldProcess = true, DefaultParameterSetName = "Container")]
public sealed class StartWslContainerCommand : ContainerPipelineCommand
{
    [Parameter]
    public SwitchParameter AsJob { get; set; }

    [Parameter(Mandatory = true, Position = 0, ParameterSetName = "Image", ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [ValidateNotNullOrEmpty]
    [ArgumentCompleter(typeof(InstalledImageCompleter))]
    public string Image { get; set; } = string.Empty;

    [Parameter(Position = 1, ParameterSetName = "Image")]
    [ValidateNotNullOrEmpty]
    [ArgumentCompleter(typeof(InstalledImageCompleter))]
    public string? Name { get; set; }

    [Parameter(ParameterSetName = "Image")]
    public string? RegistryAuth { get; set; }

    protected override void ProcessRecord()
    {
        var wslcSession = Session ?? WslcSessionState.EnsureDefault();
        var session = wslcSession.Session;

        if (ParameterSetName == "Container")
        {
            if (!ShouldProcess(Container.Id, "Start WSL container"))
            {
                return;
            }

            if (AsJob)
            {
                var eventContainer = session.OpenContainer(Container.Id, ProcessOutputMode.Event);
                var job = new ContainerJob(eventContainer);
                JobRepository.Add(job);
                job.StartJobAsync();
                WriteObject(job);
            }
            else
            {
                Container.Start();
                WriteContainer();
            }
            return;
        }

        string imageName = string.Empty;
        string target;

        var localPath = GetExistingLocalFilePath(Image);

        if (localPath is null)
        {
            imageName = ImportWslImageCommand.ResolveRepositoryUrl(Image, wslcSession.DefaultRepositoryUrl);
            target = imageName;
        }
        else
        {
            target = localPath;
        }

        if (!ShouldProcess(target, $"Pull/import WSL image and create/start WSL container{(Name is null ? string.Empty : $" named {Name}")}"))
        {
            return;
        }

        if (localPath is null)
        {
            session.PullImage(new PullImageOptions(imageName)
            {
                RegistryAuth = RegistryAuth ?? string.Empty
            });
        }
        else
        {
            if (Name is null)
            {
                imageName = ResolveImportedImageName(session, localPath);
            }
            else
            {
                session.ImportImage(localPath, Name);
                imageName = Name;
            }
        }

        var settings = new ContainerSettings(imageName);
        if (AsJob)
        {
            settings.InitProcess = new ProcessSettings
            {
                OutputMode = ProcessOutputMode.Event
            };
        }
        if (Name is not null)
        {
            settings.Name = Name;
        }

        var container = session.CreateContainer(settings);
        ContainerState.Add(session, Name, container);
        if (AsJob)
        {
            var job = new ContainerJob(container);
            JobRepository.Add(job);
            job.StartJobAsync();
            WriteObject(job);
        }
        else
        {
            container.Start();
            if (PassThru)
            {
                WriteObject(container);
            }
        }
    }

    private string? GetExistingLocalFilePath(string image)
    {
        if (System.IO.File.Exists(image))
        {
            return System.IO.Path.GetFullPath(image);
        }

        if (image.Contains(':') && !System.IO.Path.IsPathFullyQualified(image))
        {
            return null;
        }

        try
        {
            var fullPath = System.IO.Path.GetFullPath(GetUnresolvedProviderPathFromPSPath(image));
            return System.IO.File.Exists(fullPath) ? fullPath : null;
        }
        catch (Exception exception) when (
            exception is ArgumentException
            or NotSupportedException
            or System.IO.PathTooLongException
            or System.Security.SecurityException)
        {
            return null;
        }
    }

    private static string ResolveImportedImageName(Session session, string fullPath)
    {
        var existingNames = session.GetImages()
            .Select(image => image.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        session.LoadImage(fullPath);

        var loadedImages = session.GetImages()
            .Where(image => !existingNames.Contains(image.Name))
            .ToArray();

        if (loadedImages.Length == 1)
        {
            return loadedImages[0].Name;
        }

        throw new InvalidOperationException(
            "Could not determine the image name after loading the archive. Specify -Name to import it under an explicit name.");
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
