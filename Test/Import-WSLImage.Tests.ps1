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

Describe 'Import-WSLImage' {
    It 'requires Image and exposes Name, RegistryAuth, and PassThru' {
        $command = Get-Command Import-WSLImage
        $command.Parameters.Image.Attributes.Mandatory | Should -Contain $true
        foreach ($name in 'Name','RegistryAuth','PassThru','Session') {
            $command.Parameters.Keys | Should -Contain $name
        }
    }

    It 'honors WhatIf for registry pulls' {
        { Import-WSLImage -Image 'docker.io/library/alpine:3.21.3' -Session $script:session -WhatIf } | Should -Not -Throw
    }
}
