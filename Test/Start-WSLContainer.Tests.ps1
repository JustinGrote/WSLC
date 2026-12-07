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

Describe 'Start-WSLContainer' {
    It 'exposes Container and Image parameter sets' {
        $command = Get-Command Start-WSLContainer
        $command.ParameterSets.Name | Should -Contain 'Container'
        $command.ParameterSets.Name | Should -Contain 'Image'
        foreach ($name in 'NoJob','PassThru','RegistryAuth','Name','Session','Command','Entrypoint','Arguments','WorkingDirectory','Environment','CapAdd','CapDrop','CidFile','HostName','DomainName','NetworkingMode','EnableGpu','Privileged','AutoRemove','PortMappings','Volumes','NamedVolumes','Networks','EnvFile','Pull','Interactive') {
            $command.Parameters.Keys | Should -Contain $name
        }
    }

    It 'honors WhatIf for image-to-container creation' {
        { Start-WSLContainer -Image 'docker.io/library/alpine:3.21.3' -Name 'wslc-no-start' -Session $script:session -WhatIf } |
            Should -Not -Throw
    }
}
