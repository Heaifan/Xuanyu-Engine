function Get-GovExclusions($Root, $Config, $Files, $Snapshot=$null) {
    $valid = @(); $findings = @()
    foreach ($entry in @($Config.Exclusions)) {
        $path = [string]$entry.Path; $category=[string]$entry.Category
        $required = @($path,$category,[string]$entry.Source,[string]$entry.Evidence,[string]$entry.Reason,[string]$entry.ApprovalId)
        $bad = ($required | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -gt 0 -or $category -notin @('generated','third-party')
        if ([string]$entry.ApprovedBy -ne '荷艾') { $bad=$true }
        if ($category -eq 'generated' -and [string]::IsNullOrWhiteSpace([string]$entry.Generation)) { $bad=$true }
        if ($path -match '(^|/)\.\.(/|$)' -or [IO.Path]::IsPathRooted($path)) { $bad=$true }
        if ($path -match '(^/|\\|//|(^|/)\.(/|$)|/$)' -or $bad) {
            $findings += New-GovFinding G007 $path 1 0 @($path) '登记无效'
            continue
        }
        $absolute = [IO.Path]::GetFullPath((Join-Path $Root $path))
        $exists=if ($null -ne $Snapshot) { $Snapshot.ContainsKey($path) } else { Test-Path -LiteralPath $absolute -PathType Leaf }
        if (-not $exists) { $bad=$true }
        if (-not $bad) { $valid += [pscustomobject]@{ Path=$path.TrimEnd('/'); FullPath=$absolute; Category=$category } }
        else { $findings += New-GovFinding 'G007' $path 0 0 @($path) '排除登记缺字段、路径无效或类别未批准' }
    }
    foreach ($item in $valid) {
        if (-not (@($Files | Where-Object { $_.Path -eq $item.Path -and $_.Classified }).Count)) {
            $findings += New-GovFinding 'G007' $item.Path 0 0 @($item.Path) '排除登记未命中源码，需复核'
        }
    }
    [pscustomobject]@{ Entries=$valid; Findings=@($findings) }
}

function Test-GovExcluded($File, $Entries) {
    foreach ($entry in $Entries) { if ($File.Classified -and $File.Path -eq $entry.Path) { return $true } }
    return $false
}

function Get-GovFileFindings($Root, $Config, $Files, $Snapshot=$null) {
    $result = Get-GovExclusions $Root $Config $Files $Snapshot
    $active = @($Files | Where-Object { -not (Test-GovExcluded $_ $result.Entries) })
    $findings = @($result.Findings)
    foreach ($file in $active | Where-Object Classified) {
        $text = Read-GovSourceText $Root $file $Snapshot
        $lines = if ($text.Length -eq 0) { 0 } else { ([regex]::Matches($text,"\n")).Count + $(if ($text.EndsWith("`n")) { 0 } else { 1 }) }
        if ($lines -gt 100) { $findings += New-GovFinding 'G005' $file.Path $lines 100 @($file.Path) '源码物理行数超过100行' }
    }
    [pscustomobject]@{ Files=$active; Findings=@($findings) }
}

function Read-GovSourceText($Root, $File, $Snapshot) {
    if ($null -eq $Snapshot) { return [IO.File]::ReadAllText($File.FullPath) }
    Read-GovGitText $Root ('cat-file blob ' + $Snapshot[$File.Path])
}