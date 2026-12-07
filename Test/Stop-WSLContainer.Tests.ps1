BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Stop-WSLContainer' {
    It 'requires a Container and exposes stop parameters' {
        $command = Get-Command Stop-WSLContainer
        $command.Parameters.Container.Attributes.Mandatory | Should -Contain $true
        foreach ($name in 'Signal','TimeoutSeconds','PassThru','Session','WhatIf') {
            $command.Parameters.Keys | Should -Contain $name
        }
    }
}
