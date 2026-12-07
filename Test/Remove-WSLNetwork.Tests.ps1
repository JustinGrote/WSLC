BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Remove-WSLNetwork' {
    It 'requires Network and exposes aliases' {
        $command = Get-Command Remove-WSLNetwork
        $command.Parameters.Network.Attributes.Mandatory | Should -Contain $true
        foreach ($alias in 'Identity','Name') {
            $command.Parameters.Network.Aliases | Should -Contain $alias
        }
    }

    It 'honors WhatIf for a missing network' {
        { Remove-WSLNetwork -Network 'wslc/nonexistent-network' -WhatIf } | Should -Not -Throw
    }
}
