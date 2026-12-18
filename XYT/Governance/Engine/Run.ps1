param([string]$Root='', [string]$ConfigPath='', [ValidateSet('Scan','Full','Diff')][string]$Mode='Scan', [string]$Base='', [string]$Snapshot='', [switch]$Partial, [switch]$Json, [switch]$SelfTest)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) -Parent
if (-not $Root) { $Root=$repo }
if (-not $ConfigPath) { $ConfigPath=Join-Path $repo 'XYT/Governance/Config/governance.json' }
$scanDir=Join-Path $PSScriptRoot 'Scan'; . (Join-Path $scanDir 'Api.ps1'); . (Join-Path $PSScriptRoot 'History/History.ps1')
if ($SelfTest) {
    $cli=$PSCommandPath
    & (Join-Path $repo 'XYT/Governance/Tests/Contracts/Run-Tests.ps1') -ApiPath (Join-Path $scanDir 'Api.ps1')
    & (Join-Path $repo 'XYT/Governance/Tests/History/Run-Tests.ps1') -ApiPath (Join-Path $scanDir 'Api.ps1') -CliPath $cli
    exit 0
}
if ($Mode -eq "Diff" -and (!$Base -or $Snapshot)) { Write-Host "差分参数错误"; exit 2 }
if ($Snapshot) { $result=Invoke-GovAtCommit $Root $Snapshot $ConfigPath -Partial:$Partial; $result | Add-Member NoteProperty Snapshot $Snapshot }
elseif ($Mode -eq 'Diff') {
    if (-not $Base) { Write-Error '差分模式必须提供 -Base <Git提交>'; exit 2 }
    $result=Invoke-GovernanceDiff $Root $Base $ConfigPath
} else { $result=Invoke-GovernanceScan $Root $ConfigPath }
if ($Partial -and -not $Snapshot) { $result | Add-Member NoteProperty PartialAudit @(Get-GovernancePartialTypes $Root $ConfigPath) -Force }
if ($Json) { $result | ConvertTo-Json -Depth 12 }
else {
    $result.Summary | Format-Table
    foreach ($finding in $result.Findings) { "[$($finding.Rule)] $($finding.Path) 实际=$($finding.Actual) 限制=$($finding.Limit) $($finding.Message)" }
    "源码文件=$($result.SourceFiles.Count) 违规记录=$($result.Findings.Count) 影响文件=$($result.AffectedFileCount)"
    if ($result.Delta) { $result.Delta | Format-Table Status,Rule,Path,Before,After -AutoSize }
    if ($result.PartialAudit) { $result.PartialAudit | Format-Table Type,Files,PhysicalLines,Directories -AutoSize }
}
$failed=if ($Mode -eq 'Diff') { $result.NewOrWorse.Count -gt 0 } else { $result.Findings.Count -gt 0 }
if ($failed) { exit 1 }; exit 0
