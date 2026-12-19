. (Join-Path $PSScriptRoot 'xyt-scope.ps1')
. (Join-Path $PSScriptRoot 'xyt-retired.ps1')
. (Join-Path $PSScriptRoot 'xyt-requirements.ps1')
. (Join-Path $PSScriptRoot 'Special/xyt-special-plan.ps1')

function Get-XytPlan {
    param($Changes, [switch]$Full)
    $projects = @('Core', 'Ecs', 'World', 'Render', 'Simulation', 'Integration')
    $docs = @(); $tool = @(); $unknown = @(); $scopes = @(); $reasons = @()
    $approved = @(Get-XytRetiredPaths)
    $deletedTests = @($Changes.Deleted | Where-Object { $_ -match '^tests/' })
    $confirmed = @($deletedTests | Where-Object { $_ -cin $approved })
    $review = @($deletedTests | Where-Object { $_ -cnotin $approved })
    foreach ($path in $Changes.Files) {
        if ($path -match '^docs/.+\.md$') { $docs += $path; continue }
        if ($path -match '^XYT/.+\.ps1$') { $tool += $path; continue }
        $selected = @(Get-XytScope $path)
        if ($selected.Count -eq 0) { $unknown += $path; continue }
        $scopes += $selected
        $reasons += [pscustomobject]@{ Path = $path; Scopes = $selected }
    }
    $jobs = @()
    foreach ($name in $projects) {
        $entries = @($scopes | Where-Object { $_ -eq $name -or $_ -like "${name}:*" } | Sort-Object -Unique)
        if (-not $Full -and $entries.Count -eq 0) { continue }
        $filter = ''
        if (-not $Full -and $entries -notcontains $name) {
            $filter = ($entries | ForEach-Object { 'FullyQualifiedName~' + ($_ -split ':', 2)[1] }) -join '|'
        }
        $why = if ($Full) { 'Explicit full scope' } else { 'Mapped changed paths' }
        $jobs += [pscustomobject]@{ Project = $name; Filter = $filter; Reason = $why }
    }
    $status = 'NO_ENGINE_TESTS'
    if ($jobs.Count -gt 0) { $status = 'READY' }
    if ($tool.Count -gt 0 -and $jobs.Count -eq 0) { $status = 'TOOL_SELFTEST_REQUIRED' }
    if (($unknown.Count -gt 0 -and -not $Full) -or $review.Count -gt 0) { $status = 'BLOCKED' }
    [pscustomobject]@{
        Mode = 'PLAN_ONLY'; Status = $status; Full = [bool]$Full
        Base = $Changes.Base; Head = $Changes.Head; Files = @($Changes.Files)
        Jobs = $jobs; Documentation = $docs; ToolFiles = $tool
        PartitionedJobs = @(Get-XytPartitionedJobs $jobs)
        SelfTestRequired = ($tool.Count -gt 0); Unmapped = $unknown
        RetirementsToReview = $review; ApprovedRetirements = $confirmed
        Deleted = @($Changes.Deleted); Routes = $reasons
        Requirements = @(Get-XytRequirements $jobs)
    }
}