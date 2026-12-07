using System.Management.Automation;
using System.Collections;
using System.Text.Json;

using Microsoft.WSL.Containers;

namespace WSLC.PowerShell;

public abstract class ContainerSettingsCommand : WslcCommand
{
  [Parameter]
  [ValidateNotNullOrEmpty]
  public string? HostName { get; set; }

  [Parameter]
  [ValidateNotNullOrEmpty]
  public string? DomainName { get; set; }

  [Parameter]
  public ContainerNetworkingMode? NetworkingMode { get; set; }

  [Parameter]
  [Alias("Gpus")]
  public SwitchParameter EnableGpu { get; set; }

  [Parameter]
  public SwitchParameter Privileged { get; set; }

  [Parameter]
  [Alias("Remove")]
  public SwitchParameter AutoRemove { get; set; }

  [Parameter]
  [ValidateNotNull]
  public string[] CapAdd { get; set; } = [];

  [Parameter]
  [ValidateNotNull]
  public string[] CapDrop { get; set; } = [];

  [Parameter]
  [ValidateNotNull]
  public ContainerPortMapping[] PortMappings { get; set; } = [];

  [Parameter]
  [ValidateNotNull]
  public ContainerVolume[] Volumes { get; set; } = [];

  [Parameter]
  [ValidateNotNull]
  public ContainerNamedVolume[] NamedVolumes { get; set; } = [];

  [Parameter]
  [ValidateNotNull]
  public ContainerNetwork[] Networks { get; set; } = [];

  protected ContainerSettings BuildContainerSettings(string imageName)
  {
    var settings = new ContainerSettings(imageName)
    {
      EnableGpu = EnableGpu,
      Privileged = Privileged,
      EnableAutoRemove = AutoRemove
    };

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

    foreach (var capability in CapAdd)
    {
      settings.CapabilityAdditions.Add(capability);
    }
    foreach (var capability in CapDrop)
    {
      settings.CapabilityDrops.Add(capability);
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

    return settings;
  }

  protected bool HasContainerSettingsOverrides =>
    HostName is not null ||
    DomainName is not null ||
    NetworkingMode.HasValue ||
    EnableGpu ||
    Privileged ||
    AutoRemove ||
    CapAdd.Length > 0 ||
    CapDrop.Length > 0 ||
    PortMappings.Length > 0 ||
    Volumes.Length > 0 ||
    NamedVolumes.Length > 0 ||
    Networks.Length > 0;
}

[Cmdlet(VerbsCommon.New, "WSLContainer", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.Medium)]
[OutputType(typeof(Container))]
public sealed class NewWslContainerCommand : ContainerSettingsCommand
{
  [Parameter(Mandatory = true, Position = 0)]
  [ValidateNotNullOrEmpty]
  public string Image { get; set; } = string.Empty;

  [Parameter(Position = 1)]
  [ValidateNotNullOrEmpty]
  public string? Name { get; set; }

  protected override void ProcessRecord()
  {
    if (!ShouldProcess(Name ?? Image, "Create WSL container"))
    {
      return;
    }

    var session = ResolveSession();
    var settings = BuildContainerSettings(Image);

    if (Name is not null)
    {
      settings.Name = Name;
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

public abstract class ContainerPipelineCommand : ContainerSettingsCommand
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
[OutputType(typeof(Job2))]
public sealed class StartWslContainerCommand : ContainerPipelineCommand
{
  [Parameter]
  public SwitchParameter NoJob { get; set; }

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

  [Parameter(ParameterSetName = "Image")]
  [ValidateNotNullOrEmpty]
  public string? CidFile { get; set; }

  [Parameter(ParameterSetName = "Image")]
  [ValidateNotNullOrEmpty]
  public string? EnvFile { get; set; }

  [Parameter(ParameterSetName = "Image")]
  [ValidateSet("always", "missing", "never")]
  public string Pull { get; set; } = "missing";

  [Parameter(ParameterSetName = "Image")]
  public SwitchParameter Interactive { get; set; }

  [Parameter(ParameterSetName = "Container")]
  [Parameter(ParameterSetName = "Image")]
  [ValidateNotNullOrEmpty]
  public string[] Command { get; set; } = [];

  [Parameter(ParameterSetName = "Container")]
  [Parameter(ParameterSetName = "Image")]
  [ValidateNotNullOrEmpty]
  public string? Entrypoint { get; set; }

  [Parameter(ParameterSetName = "Container")]
  [Parameter(ParameterSetName = "Image")]
  [ValidateNotNullOrEmpty]
  public string[] Arguments { get; set; } = [];

  [Parameter(ParameterSetName = "Container")]
  [Parameter(ParameterSetName = "Image")]
  [ValidateNotNullOrEmpty]
  [Alias("Workdir")]
  public string? WorkingDirectory { get; set; }

  [Parameter(ParameterSetName = "Container")]
  [Parameter(ParameterSetName = "Image")]
  [Alias("Env")]
  public Hashtable? Environment { get; set; }

  private static string[] GetEntrypoint(ContainerInfo info)
  {
    if (info.Config?.Entrypoint is not { } entrypoint)
    {
      return [];
    }

    if (entrypoint.ValueKind == JsonValueKind.String)
    {
      return entrypoint.GetString() is { } value ? [value] : [];
    }
    if (entrypoint.ValueKind == JsonValueKind.Array)
    {
      return entrypoint.EnumerateArray()
        .Where(item => item.ValueKind == JsonValueKind.String)
        .Select(item => item.GetString()!)
        .ToArray();
    }
    return [];
  }

  private ProcessSettings BuildProcessSettings(ProcessOutputMode outputMode)
  {
    var settings = new ProcessSettings
    {
      OutputMode = outputMode,
      EnableStandardInput = Interactive
    };

    if (Command.Length > 0)
    {
      settings.CommandLine = Command;
    }
    if (Entrypoint is not null)
    {
      settings.CommandLine = Arguments.Length == 0
        ? [Entrypoint]
        : [Entrypoint, .. Arguments];
    }
    if (WorkingDirectory is not null)
    {
      settings.WorkingDirectory = WorkingDirectory;
    }
    var variables = new Dictionary<string, string>(StringComparer.Ordinal);
    if (EnvFile is not null)
    {
      foreach (var line in File.ReadAllLines(EnvFile))
      {
        var trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#'))
        {
          continue;
        }
        var separator = trimmed.IndexOf('=');
        if (separator < 0)
        {
          variables[trimmed] = string.Empty;
        }
        else
        {
          variables[trimmed[..separator]] = trimmed[(separator + 1)..];
        }
      }
    }
    if (Environment is not null)
    {
      foreach (System.Collections.DictionaryEntry entry in Environment)
      {
        variables[entry.Key?.ToString() ?? string.Empty] = entry.Value?.ToString() ?? string.Empty;
      }
    }
    if (variables.Count > 0)
    {
      settings.EnvironmentVariables = variables;
    }

    return settings;
  }

  protected override void ProcessRecord()
  {
    var wslcSession = Session ?? WslcSessionState.EnsureDefault();
    var session = wslcSession.Session;

    if (ParameterSetName == "Container")
    {
      if (HasContainerSettingsOverrides ||
          Command.Length > 0 || Entrypoint is not null || Arguments.Length > 0 ||
          WorkingDirectory is not null || Environment is not null ||
          EnvFile is not null || Interactive || CidFile is not null)
      {
        throw new InvalidOperationException(
          "Process settings can only be changed when creating a container from an image.");
      }

      if (!ShouldProcess(Container.Id, "Start WSL container"))
      {
        return;
      }

      if (!NoJob)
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

    if (localPath is null && Pull != "never")
    {
      var shouldPull = Pull == "always" ||
        !session.GetImages().Any(image => string.Equals(image.Name, imageName, StringComparison.OrdinalIgnoreCase));
      if (shouldPull)
      {
        session.PullImage(new PullImageOptions(imageName)
        {
          RegistryAuth = RegistryAuth ?? string.Empty
        });
      }
    }
    else
    {
      if (localPath is null)
      {
        throw new InvalidOperationException("Unable to resolve the local image path.");
      }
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

    var settings = BuildContainerSettings(imageName);
    var outputMode = NoJob ? ProcessOutputMode.Discard : ProcessOutputMode.Event;
    if (Name is not null)
    {
      settings.Name = Name;
    }
    if (Entrypoint is null && Arguments.Length > 0)
    {
      var probe = session.CreateContainer(new ContainerSettings(imageName));
      try
      {
        var configuredEntrypoint = GetEntrypoint(GetWslContainerCommand.ReadInspect(probe));
        settings.InitProcess = BuildProcessSettings(outputMode);
        settings.InitProcess.CommandLine = configuredEntrypoint.Length == 0
          ? Arguments
          : [.. configuredEntrypoint, .. Arguments];
      }
      finally
      {
        probe.Delete(DeleteContainerOption.Force);
      }
    }
    else if (!NoJob || Command.Length > 0 || Entrypoint is not null ||
             WorkingDirectory is not null || Environment is not null ||
             EnvFile is not null || Interactive)
    {
      settings.InitProcess = BuildProcessSettings(outputMode);
    }
    if (Name is not null)
    {
      settings.Name = Name;
    }

    var container = session.CreateContainer(settings);
    if (CidFile is not null)
    {
      File.WriteAllText(CidFile, container.Id);
    }
    ContainerState.Add(session, Name, container);
    if (!NoJob)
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