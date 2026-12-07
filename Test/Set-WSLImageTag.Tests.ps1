BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Set-WSLImageTag' {
    It 'requires Image, Repository, and Tag' {
        $command = Get-Command Set-WSLImageTag
        foreach ($name in 'Image','Repository','Tag') {
            $command.Parameters.$name.Attributes.Mandatory | Should -Contain $true
        }
    }

    It 'honors WhatIf for missing source images' {
        { Set-WSLImageTag -Image 'wslc/nonexistent:test' -Repository 'wslc/test' -Tag 'tag' -WhatIf } |
            Should -Not -Throw
    }
}
