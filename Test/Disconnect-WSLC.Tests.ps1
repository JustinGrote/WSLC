BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Disconnect-WSLC' {
    It 'is exported with Session and common parameters' {
        $command = Get-Command Disconnect-WSLC
        $command.Parameters.Keys | Should -Contain 'Session'
    }

    It 'disconnects a local session' {
        $name = "wslctest$([guid]::NewGuid().ToString('N').Substring(0, 8))"
        $path = Join-Path $env:TEMP $name
        try {
            $session = Connect-WSLC -Name $name -StoragePath $path -PassThru
            { Disconnect-WSLC -Session $session } | Should -Not -Throw
            Get-WSLCSession | Should -Not -Contain $session
        }
        finally {
            Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}
