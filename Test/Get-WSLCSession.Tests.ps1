BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Get-WSLCSession' {
    It 'has no custom parameters beyond common parameters' {
        $command = Get-Command Get-WSLCSession
        $command.Parameters.Keys | Where-Object { $_ -notin [System.Management.Automation.PSCmdlet]::CommonParameters } |
            Should -BeNullOrEmpty
    }

    It 'returns connected local sessions' {
        $name = "wslctest$([guid]::NewGuid().ToString('N').Substring(0, 8))"
        $path = Join-Path $env:TEMP $name
        try {
            $session = Connect-WSLC -Name $name -StoragePath $path -PassThru
            @(Get-WSLCSession).Name | Should -Contain $name
        }
        finally {
            if ($session) { Disconnect-WSLC -Session $session }
            Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}
