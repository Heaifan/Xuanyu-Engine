. (Join-Path $PSScriptRoot 'xyt-trx.ps1')
. (Join-Path $PSScriptRoot 'xyt-temp.ps1')
. (Join-Path $PSScriptRoot 'xyt-job.ps1')
. (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'Routing/Planning/xyt-requirements.ps1')

function Invoke-XytDotnet {
    param([string[]]$Arguments, [string]$Log, [switch]$CaseSensitive)
    Get-Command dotnet -ErrorAction Stop | Out-Null
    Invoke-XytTemp -CaseSensitive:$CaseSensitive -Action {
        $ErrorActionPreference = 'Continue'
        $PSNativeCommandUseErrorActionPreference = $false
        & dotnet @Arguments 2>&1 | Tee-Object -FilePath $Log -ErrorAction Stop | Out-Host
        [int]$LASTEXITCODE
    }
}

function Invoke-XytExecution {
    param([string]$Root, $Plan, [switch]$Gpu)
    if ($Plan.Status -ne 'READY' -or $Plan.PartitionedJobs.Count -eq 0) {
        throw 'Execution requires a nonempty READY plan.'
    }
    $folder = Join-Path $Root ('artifacts/XYT/run-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
    $Plan | ConvertTo-Json -Depth 8 | Set-Content -Encoding utf8 -LiteralPath (Join-Path $folder 'plan.json')
    $result = [pscustomobject]@{
        Status = 'FAIL'; Reason = ''; Base = $Plan.Base; Head = $Plan.Head
        Directory = $folder; BuildExitCode = $null; Jobs = @()
    }
    Push-Location -LiteralPath $Root
    try {
        $result.BuildExitCode = Invoke-XytDotnet @('build', 'XuanYuEngine.sln', '-c', 'Release', '-warnaserror', '--disable-build-servers') (Join-Path $folder 'build.log')
        if ($result.BuildExitCode -ne 0) { throw 'Release build failed; tests not started.' }
        foreach ($job in $Plan.PartitionedJobs) {
            $jobFolder = Join-Path $folder (('{0:D2}-' -f ($result.Jobs.Count + 1)) + $job.Project + '-' + $job.Group)
            $hasSpecial = @($Plan.PartitionedJobs | Where-Object { $_.Project -eq $job.Project -and $_.Group -ne 'CPU' }).Count -gt 0
            $result.Jobs += Invoke-XytJob -Job $job -Folder $jobFolder -Gpu:$Gpu -CheckEmpty:($hasSpecial -and $job.Group -eq 'CPU' -and $job.Project -in @('World','Render'))
        }
        if ($result.Jobs.Status -contains 'FAIL') { $result.Reason = 'Test evidence failed.' }
        elseif ($result.Jobs.Status -contains 'BLOCKED') { $result.Status = 'BLOCKED'; $result.Reason = 'Specialist prerequisites.' }
        elseif ($result.Jobs.Status -contains 'PASS') { $result.Status = 'PASS' }
        else { $result.Reason = 'No executed passing jobs.' }
    } catch {
        $result.Reason = $_.Exception.Message
    } finally {
        Pop-Location
        $result | ConvertTo-Json -Depth 8 | Set-Content -Encoding utf8 -LiteralPath (Join-Path $folder 'result.json')
    }
    $result
}
