BeforeAll {
    $modulePaths = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    )
    $modulePath = $modulePaths | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found. Publish WSLC before running tests.' }
    Import-Module $modulePath -Force
}

Describe 'Connect-WSLC' {
    It 'is exported with its declared parameters' {
        $command = Get-Command Connect-WSLC
        $command.Parameters.Keys | Should -Contain 'Name'
        $command.Parameters.Keys | Should -Contain 'StoragePath'
        $command.Parameters.Keys | Should -Contain 'DefaultRepositoryUri'
        $command.Parameters.Keys | Should -Contain 'PassThru'
    }

    It 'creates and disconnects a local named session' {
        $name = "wslctest$([guid]::NewGuid().ToString('N').Substring(0, 8))"
        $path = Join-Path $env:TEMP $name
        try {
            $session = Connect-WSLC -Name $name -StoragePath $path -PassThru
            $session | Should -Not -BeNullOrEmpty
            Get-WSLCSession | Should -Contain $session
            { Disconnect-WSLC -Session $session } | Should -Not -Throw
        }
        finally {
            Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}
