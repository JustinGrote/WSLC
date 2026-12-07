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

Describe 'New-WSLNetwork' {
    It 'requires Name and exposes network settings' {
        $command = Get-Command New-WSLNetwork
        $command.Parameters.Name.Attributes.Mandatory | Should -Contain $true
        foreach ($name in 'Flags','Subnet','SubnetPrefixLength','Gateway','Session') {
            $command.Parameters.Keys | Should -Contain $name
        }
    }

    It 'rejects incomplete subnet configuration' {
        { New-WSLNetwork -Name 'wslc-invalid-network' -Subnet '10.77.0.0' } |
            Should -Throw '*specified together*'
    }

    It 'can create and remove a local network' {
        $name = "wslcnet$([guid]::NewGuid().ToString('N').Substring(0, 8))"
        try {
            $network = New-WSLNetwork -Name $name -Session $script:session
            $network | Should -Not -BeNullOrEmpty
            Get-WSLNetwork | Where-Object Name -EQ $name | Should -Not -BeNullOrEmpty
        }
        finally {
            if (Get-WSLNetwork | Where-Object Name -EQ $name) {
                Remove-WSLNetwork -Network $name -Confirm:$false
            }
        }
    }
}
