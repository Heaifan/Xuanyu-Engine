param([string]$Base = 'HEAD', [switch]$Full, [switch]$Run, [switch]$Gpu)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Routing/Changes/xyt-changes.ps1')
. (Join-Path $PSScriptRoot 'Routing/Planning/xyt-routes.ps1')
$root = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path -LiteralPath (Join-Path $root 'XuanYuEngine.sln'))) {
    throw 'XYT must be located in the XuanYuEngine repository.'
}
if ($Run) {
    Write-Host '========== XYE 工程治理门禁 ==========' -ForegroundColor Cyan
    & (Join-Path $PSScriptRoot 'Governance/Engine/Run.ps1') -Root $root -Mode Full
    if ($LASTEXITCODE -ne 0) {
        Write-Host '[FAIL] 治理门禁未通过，停止验收' -ForegroundColor Red
        exit 1
    }
    Write-Host '[PASS] 工程治理检查通过' -ForegroundColor Green
}
$changes = Get-XytChanges -Root $root -Base $Base
$plan = Get-XytPlan -Changes $changes -Full:$Full
if (-not $Run -or $plan.Status -eq 'BLOCKED') {
    $plan | ConvertTo-Json -Depth 8
    if ($plan.Status -eq 'BLOCKED') { exit 2 }
    exit 0
}
$issues = @(Get-XytPrerequisiteIssues -Requirements $plan.Requirements -Gpu:$Gpu)
if ($issues.Count -gt 0) {
    [pscustomobject]@{ Status = 'BLOCKED'; Reason = 'Specialist prerequisites'; Issues = $issues; Plan = $plan } |
        ConvertTo-Json -Depth 8
    exit 2
}
if ($plan.SelfTestRequired) {
    try {
        & (Join-Path $PSScriptRoot 'xyt.selftest.ps1')
        & (Join-Path $PSScriptRoot 'Routing/Tests/xyt-routes.selftest.ps1')
        & (Join-Path $PSScriptRoot 'Execution/Tests/xyt-run.selftest.ps1')
    } catch {
        [pscustomobject]@{ Status = 'FAIL'; Reason = $_.Exception.Message; Plan = $plan } | ConvertTo-Json -Depth 8
        exit 1
    }
}
if ($plan.Jobs.Count -eq 0) {
    $status = if ($plan.SelfTestRequired) { 'TOOL_SELFTEST_PASSED' } else { 'NO_ENGINE_TESTS' }
    [pscustomobject]@{ Status = $status; Plan = $plan } | ConvertTo-Json -Depth 8
    exit 0
}
. (Join-Path $PSScriptRoot 'Execution/Runner/xyt-run.ps1')
$result = Invoke-XytExecution -Root $root -Plan $plan
$result | ConvertTo-Json -Depth 8
if ($result.Status -ne 'PASS') { exit 1 }
exit 0