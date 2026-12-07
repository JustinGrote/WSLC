BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
    $script:sessionName = "wslctest$([guid]::NewGuid().ToString('N').Substring(0, 8))"
    $script:sessionPath = Join-Path $env:TEMP $script:sessionName
    $script:session = Connect-WSLC -Name $script:sessionName -StoragePath $script:sessionPath -PassThru
}

AfterAll {
    Disconnect-WSLC -Session $script:session -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $script:sessionPath -Recurse -Force -ErrorAction SilentlyContinue
}

Describe 'Get-WSLNetwork' {
    It 'exposes Session and common parameters' {
        $command = Get-Command Get-WSLNetwork
        $command.Parameters.Keys | Should -Contain 'Session'
        $command.Parameters.Keys | Should -Contain 'Verbose'
    }

    It 'can enumerate networks against the local session' {
        { @(Get-WSLNetwork -Session $script:session) } | Should -Not -Throw
    }
}
