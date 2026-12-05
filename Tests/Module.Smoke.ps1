param(
    [string]$ModulePath = (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
)

$ErrorActionPreference = 'Stop'
$manifest = Test-ModuleManifest $ModulePath
if ($manifest.PowerShellVersion -ne [version]'7.6') {
    throw "Expected PowerShell 7.6, got $($manifest.PowerShellVersion)."
}

Import-Module $ModulePath -Force
$module = Get-Module | Where-Object { $_.Name -in 'PowerShell.WSLC', 'WSLC' }
if ($module.ExportedCmdlets.Count -ne 17) {
    throw "Expected 17 exported cmdlets, got $($module.ExportedCmdlets.Count)."
}

$withoutSession = @(
    Get-Command -Module PowerShell.WSLC |
        Where-Object { $_.Name -notin 'Connect-WSLSession', 'Disconnect-WSLC' -and -not $_.Parameters.ContainsKey('Session') }
).Name
if ($withoutSession) {
    throw "Cmdlets missing -Session: $($withoutSession -join ', ')."
}

$connectCommand = Get-Command Connect-WSLC
if (-not $connectCommand.Parameters.ContainsKey('UserCLI')) {
    throw 'Connect-WSLC is missing -UserCLI.'
}
$userCLISet = $connectCommand.ParameterSets | Where-Object Name -eq 'UserCLI'
if (-not $userCLISet -or $userCLISet.Parameters.Name -contains 'Name' -or $userCLISet.Parameters.Name -contains 'StoragePath') {
    throw 'The UserCLI parameter set does not select the correct session parameters.'
}

foreach ($commandName in 'Start-WSLContainer', 'Stop-WSLContainer', 'Remove-WSLContainer') {
    $parameter = (Get-Command $commandName).Parameters.Container
    if (-not $parameter.Attributes.ValueFromPipeline) {
        throw "$commandName does not accept a container from the pipeline."
    }

    foreach ($commandName in 'Import-WSLImage') {
        if (-not (Get-Command $commandName -ErrorAction SilentlyContinue)) {
            throw "Missing renamed command: $commandName."
        }
    }

    $importCommand = Get-Command Import-WSLImage
    if (-not ($importCommand.ParameterSets | Where-Object { $_.Name -eq 'Path' -and $_.Parameters.Where({ $_.Name -eq 'Path' -and $_.IsMandatory }) })) {
        throw 'Import-WSLImage does not support the Path parameter set.'
    }
    if (-not ($importCommand.ParameterSets | Where-Object { $_.Name -eq 'URL' -and $_.Parameters.Where({ $_.Name -eq 'Url' -and $_.IsMandatory }) })) {
        throw 'Import-WSLImage does not support the URL parameter set.'
    }
    if (Get-Command Add-WSLImage -ErrorAction SilentlyContinue) {
        throw 'Add-WSLImage is still exported.'
    }

    foreach ($removedCommand in 'Pull-WSLImage', 'Load-WSLImage') {
        if (Get-Command $removedCommand -ErrorAction SilentlyContinue) {
            throw "Removed command is still exported: $removedCommand."
        }
    }

    foreach ($typeName in 'Microsoft.WSL.Containers.Container', 'Microsoft.WSL.Containers.ImageInfo', 'Microsoft.WSL.Containers.NetworkInfo') {
        if (-not (Get-FormatData $typeName -PowerShellVersion $PSVersionTable.PSVersion)) {
            throw "Missing table formatting for $typeName."
        }
    }
}

$assembly = [WSLC.PowerShell.WslcSessionState].Assembly
if ($assembly.GetName().Name -ne 'WSLC.PowerShell') {
    throw "Unexpected assembly name: $($assembly.GetName().Name)."
}

$framework = $assembly.GetCustomAttributes([System.Runtime.Versioning.TargetFrameworkAttribute], $false)[0].FrameworkName
if ($framework -notlike '.NETCoreApp,Version=v10.0*') {
    throw "Unexpected target framework: $framework."
}

foreach ($customProperty in 'ContainerId', 'ContainerInfo', 'Id', 'Image', 'Tag', 'FormattedSize', 'NetworkId', 'FormattedIPv4Subnet') {
    $typeName = switch ($customProperty) {
        'ContainerId' { 'Microsoft.WSL.Containers.Container' }
        'ContainerInfo' { 'Microsoft.WSL.Containers.Container' }
        'Id' { 'Microsoft.WSL.Containers.ImageInfo' }
        'Image' { 'Microsoft.WSL.Containers.ImageInfo' }
        'Tag' { 'Microsoft.WSL.Containers.ImageInfo' }
        'FormattedSize' { 'Microsoft.WSL.Containers.ImageInfo' }
        'NetworkId' { 'Microsoft.WSL.Containers.NetworkInfo' }
        'FormattedIPv4Subnet' { 'Microsoft.WSL.Containers.NetworkInfo' }
    }
    if (-not (Get-TypeData $typeName | Select-Object -ExpandProperty Members -ErrorAction SilentlyContinue | Where-Object { $_.Key -eq $customProperty })) {
        throw "Missing custom property: $customProperty."
    }
}

foreach ($dependency in 'wslcsdkcs.dll', 'wslcsdk.dll', 'WinRT.Runtime.dll') {
    if (-not (Test-Path (Join-Path (Split-Path $ModulePath) $dependency))) {
        throw "Missing publish dependency: $dependency."
    }
}

'PowerShell.WSLC smoke test passed.'
