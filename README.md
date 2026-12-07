# PowerShell.WSLC

A .NET 10 binary PowerShell module for the `Microsoft.WSL.Containers` SDK.
It requires Windows and PowerShell 7.6 or newer.

## Build

```powershell
dotnet publish .\Source\Source.csproj
```

The module is published to `Artifacts\Output`.

## Use

```powershell
Import-Module .\Artifacts\Output\PowerShell.WSLC.psd1

#This step is optional, the first command will auto-connect
$session = Connect-WSLC -PassThru

Import-WSLImage 'library/alpine:latest'
$container = New-WSLContainer 'docker.io/library/alpine:latest' -Name demo
$container | Start-WSLContainer
$container | Stop-WSLContainer

# Pull an image, create a container, and start it in one step
$container = Start-WSLContainer 'docker.io/library/alpine:latest' -Name demo -PassThru

# Import a local archive or shorthand image name
Import-WSLImage '.\alpine.tar' -Name alpine
Import-WSLImage 'library/alpine:latest'

Disconnect-WSLC
```

`Connect-WSLC` selects an automatic name and storage directory from `pwsh`,
`pwsh-2`, and so on. Commands use that default session unless `-Session` is
specified. If no default session exists, it is created automatically.
Use `Get-WSLCSession` to list sessions connected in the current PowerShell process.

The SDK cannot enumerate containers globally. `Get-WSLContainer` returns
containers created and tracked by the current PowerShell process; it can also
open an existing container by name or ID.
