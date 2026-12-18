. (Join-Path $PSScriptRoot 'xyt-trx.ps1')
. (Join-Path $PSScriptRoot 'xyt-temp.ps1')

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
    param([string]$Root, $Plan)
    if ($Plan.Status -ne 'READY' -or $Plan.Jobs.Count -eq 0) {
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
        foreach ($job in $Plan.Jobs) {
            $name = $job.Project
            $project = "tests/XuanYu.$name.Tests/XuanYu.$name.Tests.csproj"
            $jobFolder = Join-Path $folder (('{0:D2}-' -f ($result.Jobs.Count + 1)) + $name)
            New-Item -ItemType Directory -Path $jobFolder | Out-Null
            $arguments = @('test', $project, '-c', 'Release', '--no-build', '--no-restore', '--disable-build-servers',
                '--results-directory', $jobFolder, '--logger', 'trx;LogFileName=result.trx')
            if ($job.Filter) { $arguments += @('--filter', $job.Filter) }
            if ($name -eq 'Render') { $arguments += @('--', 'xUnit.ParallelizeTestCollections=false') }
            $record = [pscustomobject]@{ Project = $name; Filter = $job.Filter; ExitCode = $null; Trx = $null; Status = 'FAIL' }
            $result.Jobs += $record
            $record.ExitCode = Invoke-XytDotnet $arguments (Join-Path $jobFolder 'test.log') -CaseSensitive:($name -eq 'Integration')
            $record.Trx = Read-XytTrx (Join-Path $jobFolder 'result.trx')
            if ($record.ExitCode -ne 0 -or -not $record.Trx.Valid) { throw "Test evidence failed: $name" }
            $record.Status = 'PASS'
        }
        $result.Status = 'PASS'
    } catch {
        $result.Reason = $_.Exception.Message
    } finally {
        Pop-Location
        $result | ConvertTo-Json -Depth 8 | Set-Content -Encoding utf8 -LiteralPath (Join-Path $folder 'result.json')
    }
    $result
}