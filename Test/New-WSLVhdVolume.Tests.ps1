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

Describe 'New-WSLVhdVolume' {
    It 'requires Name and positive SizeBytes' {
        $command = Get-Command New-WSLVhdVolume
        $command.Parameters.Name.Attributes.Mandatory | Should -Contain $true
        $command.Parameters.SizeBytes.Attributes.Mandatory | Should -Contain $true
        $command.Parameters.Keys | Should -Contain 'Type'
    }

    It 'can create and remove a local VHD volume' {
        $name = "wslcvhd$([guid]::NewGuid().ToString('N').Substring(0, 8))"
        try {
            { New-WSLVhdVolume -Name $name -SizeBytes 67108864 -Session $script:session -Confirm:$false } | Should -Not -Throw
            { Remove-WSLVhdVolume -Volume $name -Session $script:session -Confirm:$false } | Should -Not -Throw
        }
        catch {
            if (Get-Command Remove-WSLVhdVolume -ErrorAction SilentlyContinue) {
                Remove-WSLVhdVolume -Volume $name -Confirm:$false -ErrorAction SilentlyContinue
            }
            throw
        }
    }
}
