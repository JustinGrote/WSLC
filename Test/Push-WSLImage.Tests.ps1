BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Push-WSLImage' {
    It 'requires Image and RegistryAuth' {
        $command = Get-Command Push-WSLImage
        foreach ($name in 'Image','RegistryAuth') {
            $command.Parameters.$name.Attributes.Mandatory | Should -Contain $true
        }
    }

    It 'honors WhatIf and does not push' {
        { Push-WSLImage -Image 'local/image:test' -RegistryAuth 'not-a-real-token' -WhatIf } |
            Should -Not -Throw
    }
}
