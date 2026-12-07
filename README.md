# PowerShell.WSLC

A .NET 10 binary PowerShell module for the `Microsoft.WSL.Containers` SDK.
It requires Windows and PowerShell 7.6 or newer.

## Quickstart

Pull a cowsay image and run it, and view the results.

```powershell
Start-WSLContainer 'grycap/cowsay' | Receive-Job -Wait
```
```
 _____________________________________
/ If God had intended Man to Walk, He \
\ would have given him Feet.          /
 -------------------------------------
        \   ^__^
         \  (oo)\_______
            (__)\       )\/\
                ||----w |
                ||     ||
```

WSL Containers are run and tracked with PowerShell jobs.

NOTE: The `wslc` command line has a reserved namespace you cannot interact with via PowerShell, but you can interact with containers created in powershell with `wslc -session pwsh` (by default).

The container runs the image's default cowsay process. The
`Start-WSLContainer -Image` parameter set also accepts a local image archive or
a repository shorthand. Registry names are resolved against the session's
default repository, which is `docker.io` unless `-DefaultRepositoryUri` is
provided to `Connect-WSLC`.

`Start-WSLContainer` starts containers in event mode and returns a PowerShell
job by default:

```powershell
$job = Start-WSLContainer `
    -Image 'grycap/cowsay' `
    -Name cowsay-job
```

Use `-NoJob` to start directly. Add `-PassThru` with `-NoJob` to return the
container object:

```powershell
$container = Start-WSLContainer `
    -Image 'grycap/cowsay' `
    -Name cowsay-direct `
    -NoJob `
    -PassThru
```

## Sessions

Creating a session is optional. The first WLC command automatically creates a
default session. `Connect-WSLC -PassThru` creates or returns a session and also
makes it the default.

```powershell
$session = Connect-WSLC -Name demo -PassThru
Get-WSLCSession
```

Storage paths are selected automatically when `-StoragePath` is omitted. Names
such as `pwsh`, `pwsh-2`, and so on are used for sessions created by repeated
PowerShell processes. Commands use the default session unless `-Session` is
specified. Disconnect only the session you own when sharing a process:

```powershell
Disconnect-WSLC -Session $session
```

## Images and containers

```powershell
Import-WSLImage 'docker.io/docker/whalesay:latest'
Get-WSLImage

$container = New-WSLContainer `
    -Image 'docker.io/docker/whalesay:latest' `
    -Name cowsay-demo
$container | Start-WSLContainer -NoJob -PassThru
$container | Stop-WSLContainer
$container | Remove-WSLContainer -Force
```

`Import-WSLImage` accepts a registry image name or a local archive path. Use
`-Name` to assign a name to an imported archive, `-PassThru` to write the pulled
image name when pulling from a registry, and `-Session` to target another
session.

Use `Get-WSLContainer -Identity <name-or-id>` to open or retrieve a tracked
container. The SDK cannot enumerate containers globally: `Get-WSLContainer`
returns containers tracked by the current process and can open a container that
is known by name or ID.

## Build

```powershell
dotnet publish .\WSLC.slnx
```

The module is published to `Artifacts\Output\`.

## Autocomplete

Press <kbd>Tab</kbd> after `-Image` or `-Name` on `Start-WSLContainer`, or after
`-Image` on `Import-WSLImage`, to complete installed image names. The completer
uses `-Session` when supplied and otherwise uses the default session.
`Connect-WSLC -DefaultRepositoryUri` completes common registries such as
`docker.io`, `mcr.microsoft.com`, and `ghcr.io`.
