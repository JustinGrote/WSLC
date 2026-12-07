@{
    RootModule = 'WSLC.PowerShell.dll'
    ModuleVersion = '0.0.0'
    GUID = 'c6ed3bf9-f9d0-4de5-94cf-5e09c7fc2c33'
    Author = 'Justin Grote'
    CompanyName = 'Unknown'
    Copyright = '(c) 2026 Justin Grote'
    Description = 'PowerShell cmdlets for Microsoft WSL Containers.'
    PowerShellVersion = '7.6'
    CompatiblePSEditions = @('Core')
    CmdletsToExport = @(
        'Connect-WSLC'
        'Disconnect-WSLC'
        'Get-WSLCSession'
        'New-WSLContainer'
        'Get-WSLContainer'
        'Start-WSLContainer'
        'Stop-WSLContainer'
        'Remove-WSLContainer'
        'Get-WSLImage'
        'Push-WSLImage'
        'Remove-WSLImage'
        'Import-WSLImage'
        'Set-WSLImageTag'
        'Get-WSLNetwork'
        'New-WSLNetwork'
        'Remove-WSLNetwork'
        'New-WSLVhdVolume'
        'Remove-WSLVhdVolume'
    )
    FunctionsToExport = @()
    AliasesToExport = @()
    FormatsToProcess = @('WSLC.format.ps1xml')
    TypesToProcess = @('WSLC.types.ps1xml')
    PrivateData = @{
        PSData = @{
            Tags = @('WSL', 'Containers', 'Windows')
            LicenseUri = 'https://opensource.org/license/mit'
            ProjectUri = 'https://github.com/JustinGrote/WSLC'
            Prerelease = 'Source'
        }
    }
}
