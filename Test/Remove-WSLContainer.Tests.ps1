BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'Remove-WSLContainer' {
    It 'requires a pipeline Container and exposes Force' {
        $command = Get-Command Remove-WSLContainer
        $command.Parameters.Container.Attributes.Mandatory | Should -Contain $true
        $command.Parameters.Container.Attributes.ValueFromPipeline | Should -Contain $true
        $command.Parameters.Keys | Should -Contain 'Force'
    }
}
