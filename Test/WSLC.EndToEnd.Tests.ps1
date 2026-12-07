BeforeAll {
    $modulePath = @(
        (Join-Path $PSScriptRoot '..\Artifacts\Output\WSLC.psd1')
        'C:\Artifacts\Output\WSLC.psd1'
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $modulePath) { throw 'WSLC module was not found.' }
    Import-Module $modulePath -Force
}

Describe 'WSLC cmdlet interactions' {
    BeforeAll {
        $script:name = "wslce2e$([guid]::NewGuid().ToString('N').Substring(0, 8))"
        $script:path = Join-Path $env:TEMP $script:name
        $script:session = $null
        $script:container = $null
        $script:image = 'docker.io/library/alpine:3.21.3'
    }

    AfterAll {
        if ($script:container) {
            Stop-WSLContainer -Container $script:container -Confirm:$false -ErrorAction SilentlyContinue
            Remove-WSLContainer -Container $script:container -Force -Confirm:$false -ErrorAction SilentlyContinue
        }
        if ($script:session) {
            Disconnect-WSLC -Session $script:session -ErrorAction SilentlyContinue
        }
        Remove-Item -LiteralPath $script:path -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'connects, pulls an image, creates, starts, stops, and removes a container' {
        $script:session = Connect-WSLC -Name $script:name -StoragePath $script:path -PassThru
        Get-WSLCSession | Should -Contain $script:session

        Import-WSLImage -Image $script:image -Session $script:session
        Get-WSLImage -Name 'alpine*' -Session $script:session | Should -Not -BeNullOrEmpty

        $script:container = New-WSLContainer -Image $script:image -Name $script:name -Session $script:session
        $script:container | Should -Not -BeNullOrEmpty
        Get-WSLContainer -Identity $script:name -Session $script:session | Should -Not -BeNullOrEmpty

        $job = Start-WSLContainer -Container $script:container -Session $script:session
        $job | Should -BeOfType System.Management.Automation.Job
        Stop-WSLContainer -Container $script:container -TimeoutSeconds 10 -Session $script:session -Confirm:$false

        Remove-WSLContainer -Container $script:container -Force -Session $script:session -Confirm:$false
        $script:container = $null
    }
}
