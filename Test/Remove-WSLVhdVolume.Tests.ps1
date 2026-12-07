BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Remove-WSLVhdVolume' {
    It 'requires Volume and exposes aliases' {
        $command = Get-Command Remove-WSLVhdVolume
        $command.Parameters.Volume.Attributes.Mandatory | Should -Contain $true
        foreach ($alias in 'Identity','Name') {
            $command.Parameters.Volume.Aliases | Should -Contain $alias
        }
    }

    It 'honors WhatIf for a missing volume' {
        { Remove-WSLVhdVolume -Volume 'wslc/nonexistent-volume' -WhatIf } | Should -Not -Throw
    }
}
