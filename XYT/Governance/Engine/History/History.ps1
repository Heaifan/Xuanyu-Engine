. (Join-Path $PSScriptRoot 'GitTree.ps1')

function Invoke-GovAtCommit([string]$Repository, [string]$Reference, [string]$ConfigPath, [switch]$Partial) {
    $resolved=@(git -C $Repository rev-parse --verify --end-of-options "$Reference^{tree}")
    if ($LASTEXITCODE -ne 0) { throw "Git基准无法解析：$Reference" }
    $snapshot=Get-GovGitTree $Repository $resolved[0]
    $result=Invoke-GovernanceScan $Repository $ConfigPath $snapshot
    if ($Partial) { $result | Add-Member NoteProperty PartialAudit @(Get-GovernancePartialTypes $Repository $ConfigPath $snapshot) }
    $result
}

function Invoke-GovernanceDiff([string]$Repository, [string]$Reference, [string]$ConfigPath) {
    $before=Invoke-GovAtCommit $Repository $Reference $ConfigPath
    $after=Invoke-GovernanceScan $Repository $ConfigPath
    $delta=@(Compare-GovernanceFindings $before $after)
    [pscustomobject]@{ Summary=$after.Summary; SourceFiles=$after.SourceFiles; Root=$Repository; Baseline=$Reference; SourceCount=$after.SourceFiles.Count; Findings=$after.Findings; Delta=$delta; NewOrWorse=@($delta | Where-Object Status -in @('新增','程度加重')); AffectedFileCount=$after.AffectedFileCount }
}