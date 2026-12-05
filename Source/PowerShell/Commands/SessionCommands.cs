using System.Collections;
using System.Management.Automation;
using System.Management.Automation.Language;
using Microsoft.WSL.Containers;

namespace WSLC.PowerShell;

public sealed class DefaultRepositoryUriCompleter : IArgumentCompleter
{
    public IEnumerable<CompletionResult> CompleteArgument(
        string commandName,
        string parameterName,
        string wordToComplete,
        CommandAst commandAst,
        IDictionary fakeBoundParameters)
    {
        foreach (var value in new[] { "docker.io", "mcr.microsoft.com", "ghcr.io" })
        {
            if (value.StartsWith(wordToComplete, StringComparison.OrdinalIgnoreCase))
            {
                yield return new CompletionResult(value);
            }
        }
    }
}

[Cmdlet(VerbsCommunications.Connect, "WSLC", DefaultParameterSetName = "Default")]
[OutputType(typeof(WslcSession))]
public sealed class ConnectCommand : PSCmdlet
{
    [Parameter(Position = 0, ParameterSetName = "Default")]
    [ValidateNotNullOrEmpty]
    public string? Name { get; set; }

    [Parameter(ParameterSetName = "Default")]
    [ValidateNotNullOrEmpty]
    public string? StoragePath { get; set; }

    [Parameter(Mandatory = true, ParameterSetName = "UserCLI")]
    public SwitchParameter UserCLI { get; set; }

    [Parameter]
    [ValidateNotNullOrEmpty]
    [ArgumentCompleter(typeof(DefaultRepositoryUriCompleter))]
    public string DefaultRepositoryUri { get; set; } = "docker.io";

    [Parameter]
    public SwitchParameter PassThru { get; set; }

    protected override void ProcessRecord()
    {
        WslcSession session;
        if (UserCLI)
        {
            WriteWarning("Interacting with the User CLI at the same time as the WSLC command line tool is unsupported.");
            var storagePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "wslc",
                "sessions");
            session = WslcSessionState.Connect(
                $"wslc-cli-admin-{Environment.UserName}",
                storagePath,
                DefaultRepositoryUri);
        }
        else
        {
            session = WslcSessionState.Connect(Name, StoragePath, DefaultRepositoryUri);
        }

        if (PassThru)
        {
            WriteObject(session);
        }
    }
}

[Cmdlet(VerbsCommunications.Disconnect, "WSLC")]
public sealed class DisconnectCommand : PSCmdlet
{
    [Parameter(Position = 0)]
    public WslcSession? Session { get; set; }

    protected override void ProcessRecord()
    {
        var session = Session ?? WslcSessionState.Default;
        if (session is not null)
        {
            WslcSessionState.Disconnect(session);
        }
    }
}
