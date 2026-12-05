using System.Management.Automation;
using Microsoft.WSL.Containers;
using Windows.Security.Cryptography;
using System.Runtime.InteropServices.WindowsRuntime;
using WinRT;
using Windows.Storage.Streams;

namespace WSLC.PowerShell;

public static class ImageInfoExtensions
{
    public static string? GetSha256String(this ImageInfo image)
    {
        return image.Sha256 is null
            ? null
            : CryptographicBuffer.EncodeToHexString(image.Sha256.As<IBuffer>()).ToLowerInvariant();
    }
}

[Cmdlet(VerbsCommon.Get, "WSLImage")]
[OutputType(typeof(ImageInfo))]
public sealed class GetWslImageCommand : WslcCommand
{
    [Parameter(Position = 0)]
    [SupportsWildcards]
    public string[] Name { get; set; } = [];

    protected override void ProcessRecord()
    {
        var images = ResolveSession().GetImages();
        if (Name.Length == 0)
        {
            WriteObject(images, true);
            return;
        }

        var patterns = Name.Select(pattern => new WildcardPattern(pattern, WildcardOptions.IgnoreCase)).ToArray();
        WriteObject(images.Where(image => patterns.Any(pattern => pattern.IsMatch(image.Name))), true);
    }
}

[Cmdlet("Push", "WSLImage", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.Medium)]
public sealed class PushWslImageCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [ValidateNotNullOrEmpty]
    public string Image { get; set; } = string.Empty;

    [Parameter(Mandatory = true)]
    [ValidateNotNullOrEmpty]
    public string RegistryAuth { get; set; } = string.Empty;

    protected override void ProcessRecord()
    {
        if (ShouldProcess(Image, "Push WSL image"))
        {
            ResolveSession().PushImage(new PushImageOptions(Image, RegistryAuth));
        }
    }
}

[Cmdlet(VerbsCommon.Remove, "WSLImage", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.High)]
public sealed class RemoveWslImageCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [Alias("Identity", "Image", "Name")]
    [ValidateNotNullOrEmpty]
    public string ImageName { get; set; } = string.Empty;

    protected override void ProcessRecord()
    {
        if (ShouldProcess(ImageName, "Delete WSL image"))
        {
            ResolveSession().DeleteImage(ImageName);
        }
    }
}

[Cmdlet(
    VerbsData.Import,
    "WSLImage",
    SupportsShouldProcess = true,
    ConfirmImpact = ConfirmImpact.Medium)]
public sealed class ImportWslImageCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ParameterSetName = "Path", ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [ValidateNotNullOrEmpty]
    public string Path { get; set; } = string.Empty;

    [Parameter(Mandatory = true, Position = 0, ParameterSetName = "URL", ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [Alias("Uri")]
    [ValidateNotNullOrEmpty]
    public string Url { get; set; } = string.Empty;

    [Parameter(Position = 1, ParameterSetName = "Path")]
    [ValidateNotNullOrEmpty]
    public string? Name { get; set; }

    [Parameter(ParameterSetName = "URL")]
    public string? RegistryAuth { get; set; }

    [Parameter]
    public SwitchParameter PassThru { get; set; }

    protected override void ProcessRecord()
    {
        if (ParameterSetName == "URL")
        {
            var wslcSession = Session ?? WslcSessionState.EnsureDefault();
            var url = ResolveRepositoryUrl(Url, wslcSession.DefaultRepositoryUrl);
            if (!ShouldProcess(url, "Pull WSL image"))
            {
                return;
            }

            wslcSession.Session.PullImage(new PullImageOptions(url)
            {
                RegistryAuth = RegistryAuth ?? string.Empty
            });

            if (PassThru)
            {
                WriteObject(url);
            }
            return;
        }

        var fullPath = System.IO.Path.GetFullPath(GetUnresolvedProviderPathFromPSPath(Path));
        if (!ShouldProcess(fullPath, Name is null ? "Load WSL images" : $"Import WSL image as {Name}"))
        {
            return;
        }

        var session = ResolveSession();
        if (Name is null)
        {
            session.LoadImage(fullPath);
        }
        else
        {
            session.ImportImage(fullPath, Name);
        }
    }

    private static string ResolveRepositoryUrl(string url, string defaultRepositoryUrl)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out _))
        {
            return url;
        }

        var slashCount = url.Count(character => character == '/');
        if (slashCount > 1)
        {
            return url;
        }

        var firstComponent = url.Split('/', 2)[0];
        if (firstComponent.Contains('.') || firstComponent.Contains(':') || firstComponent.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            return url;
        }

        return $"{defaultRepositoryUrl.TrimEnd('/')}/{url.TrimStart('/')}";
    }
}

[Cmdlet(VerbsCommon.Set, "WSLImageTag", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.Medium)]
public sealed class SetWslImageTagCommand : WslcCommand
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [ValidateNotNullOrEmpty]
    public string Image { get; set; } = string.Empty;

    [Parameter(Mandatory = true, Position = 1)]
    [ValidateNotNullOrEmpty]
    public string Repository { get; set; } = string.Empty;

    [Parameter(Mandatory = true, Position = 2)]
    [ValidateNotNullOrEmpty]
    public string Tag { get; set; } = string.Empty;

    protected override void ProcessRecord()
    {
        var target = $"{Repository}:{Tag}";
        if (ShouldProcess(target, $"Tag WSL image {Image}"))
        {
            ResolveSession().TagImage(new TagImageOptions(Image, Repository, Tag));
        }
    }
}
