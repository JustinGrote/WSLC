using System.Management.Automation;
using System.Collections;
using System.Management.Automation.Language;
using Microsoft.WSL.Containers;
using Windows.Security.Cryptography;
using System.Runtime.InteropServices.WindowsRuntime;
using WinRT;
using Windows.Storage.Streams;

namespace WSLC.PowerShell;

public sealed class InstalledImageCompleter : IArgumentCompleter
{
    public IEnumerable<CompletionResult> CompleteArgument(
        string commandName,
        string parameterName,
        string wordToComplete,
        CommandAst commandAst,
        IDictionary fakeBoundParameters)
    {
        WslcSession? wslcSession = fakeBoundParameters.Contains("Session")
            ? fakeBoundParameters["Session"] as WslcSession
            : null;

        wslcSession ??= WslcSessionState.Default;
        if (wslcSession is null)
        {
            yield break;
        }

        IEnumerable<string> names;
        try
        {
            names = wslcSession.Session.GetImages()
                .Select(image => image.Name)
                .Where(name => !string.IsNullOrEmpty(name))
                .Distinct(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            yield break;
        }

        foreach (var name in names)
        {
            if (name.StartsWith(wordToComplete, StringComparison.OrdinalIgnoreCase))
            {
                yield return new CompletionResult(name, name, CompletionResultType.ParameterValue, name);
            }
        }
    }
}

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
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    [ValidateNotNullOrEmpty]
    [ArgumentCompleter(typeof(InstalledImageCompleter))]
    public string Image { get; set; } = string.Empty;

    [Parameter(Position = 1)]
    [ValidateNotNullOrEmpty]
    public string? Name { get; set; }

    [Parameter]
    public string? RegistryAuth { get; set; }

    [Parameter]
    public SwitchParameter PassThru { get; set; }

    protected override void ProcessRecord()
    {
        var wslcSession = Session ?? WslcSessionState.EnsureDefault();
        var localPath = GetExistingLocalFilePath(Image);

        if (localPath is null)
        {
            var url = ResolveRepositoryUrl(Image, wslcSession.DefaultRepositoryUrl);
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

        if (!ShouldProcess(localPath, Name is null ? "Load WSL images" : $"Import WSL image as {Name}"))
        {
            return;
        }

        var session = ResolveSession();
        if (Name is null)
        {
            session.LoadImage(localPath);
        }
        else
        {
            session.ImportImage(localPath, Name);
        }
    }

    private string? GetExistingLocalFilePath(string image)
    {
        if (File.Exists(image))
        {
            return Path.GetFullPath(image);
        }

        if (image.Contains(':') && !Path.IsPathFullyQualified(image))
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

    internal static string ResolveRepositoryUrl(string url, string defaultRepositoryUrl)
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
