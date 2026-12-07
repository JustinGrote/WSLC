BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Remove-WSLImage' {
    It 'requires ImageName and exposes image aliases' {
        $command = Get-Command Remove-WSLImage
        $command.Parameters.ImageName.Attributes.Mandatory | Should -Contain $true
        foreach ($alias in 'Identity','Image','Name') {
            $command.Parameters.ImageName.Aliases | Should -Contain $alias
        }
    }

    It 'honors WhatIf for an image name' {
        { Remove-WSLImage -ImageName 'wslc/nonexistent:test' -WhatIf } | Should -Not -Throw
    }
}
