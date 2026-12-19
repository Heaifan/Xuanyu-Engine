function Test-XytEmptyPartition {
    param([string]$Project, [string]$Filter, [string]$Folder)
    $log = Join-Path $Folder 'discovery.log'
    $saved = $env:DOTNET_CLI_UI_LANGUAGE
    try {
        $env:DOTNET_CLI_UI_LANGUAGE = 'en-US'
        $code = Invoke-XytDotnet @('test', $Project, '-c', 'Release', '--no-build', '--no-restore', '--list-tests', '--disable-build-servers', '--filter', $Filter) $log
        if ($code -ne 0) { throw 'Partition discovery failed.' }
        $lines = @(Get-Content -LiteralPath $log)
        $headers = @($lines | Where-Object { $_ -match '^\s*The following Tests are available:\s*$' })
        if ($headers.Count -ne 1) { throw 'Unrecognized discovery output.' }
        $started = $false
        foreach ($line in $lines) {
            if ($line -match '^\s*The following Tests are available:\s*$') { $started = $true; continue }
            if ($started -and $line -match '^\s+\S') { return $false }
        }
        return $true
    } finally { $env:DOTNET_CLI_UI_LANGUAGE = $saved }
}

function Invoke-XytJob {
    param($Job, [string]$Folder, [switch]$Gpu, [switch]$CheckEmpty)
    $name = $Job.Project
    $record = [pscustomobject]@{ Project = $name; Group = $Job.Group; Filter = $Job.Filter
        Requirements = @($Job.Requirements); Issues = @(); Reason = ''; ExitCode = $null; Trx = $null; Status = 'FAIL' }
    try {
        New-Item -ItemType Directory -Path $Folder | Out-Null
        $record.Issues = @(Get-XytPrerequisiteIssues -Requirements $Job.Requirements -Gpu:$Gpu)
        if ($record.Issues.Count -gt 0) { $record.Status = 'BLOCKED'; return $record }
        $project = "tests/XuanYu.$name.Tests/XuanYu.$name.Tests.csproj"
        if ($CheckEmpty -and (Test-XytEmptyPartition $project $Job.Filter $Folder)) {
            $record.Status = 'EMPTY'; return $record
        }
        $arguments = @('test', $project, '-c', 'Release', '--no-build', '--no-restore', '--disable-build-servers',
            '--results-directory', $Folder, '--logger', 'trx;LogFileName=result.trx')
        if ($Job.Filter) { $arguments += @('--filter', $Job.Filter) }
        if ($name -eq 'Render') { $arguments += @('--', 'xUnit.ParallelizeTestCollections=false') }
        $record.ExitCode = Invoke-XytDotnet $arguments (Join-Path $Folder 'test.log') -CaseSensitive:($name -eq 'Integration')
        $record.Trx = Read-XytTrx (Join-Path $Folder 'result.trx')
        if ($record.ExitCode -ne 0 -or -not $record.Trx.Valid) { throw "Test evidence failed: $name" }
        $record.Status = 'PASS'
    } catch { $record.Reason = $_.Exception.Message }
    $record
}
