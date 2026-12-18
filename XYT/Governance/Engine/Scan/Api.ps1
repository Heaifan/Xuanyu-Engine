$scanDir=$PSScriptRoot
. (Join-Path $scanDir 'Discover.ps1')
. (Join-Path $scanDir 'DirectoryRules.ps1')
. (Join-Path $scanDir 'FileRules.ps1')
. (Join-Path $scanDir 'PartialAudit.ps1')

function Invoke-GovernanceScan([string]$Root, [string]$ConfigPath, $Snapshot=$null) {
    $config=Get-Content -LiteralPath $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $files=@(Get-GovSourceFiles $Root $config $Snapshot)
    $fileScan=Get-GovFileFindings $Root $config $files $Snapshot
    $unknown=@($fileScan.Files | Where-Object { -not $_.Classified } | ForEach-Object { New-GovFinding 'G006' $_.Path 1 0 @($_.Path) '发现程序源码扩展名，但尚无批准分类' })
    foreach ($file in $fileScan.Files | Where-Object Classified) {
        $allowed=@($config.ExtensionOwners.($file.Extension))
        if (-not $allowed.Count -or ($file.RootKind -notin $allowed)) {
            $unknown += New-GovFinding 'G006' $file.Path 1 0 @($file.Path) '源码缺少工程归属或扩展名映射'
        }
    }
    $active=@($fileScan.Files | Where-Object Classified)
    $findings=@($fileScan.Findings) + $unknown + @(Get-GovDirectoryFindings @($active | Where-Object Root) $Root)
    $owners=@{}
    foreach ($file in $active | Where-Object Root) { $owners[$file.Path]=Get-GovRelativePath $Root $file.Root }
    foreach ($issue in $findings) {
        $project = $owners[$issue.ImpactPaths[0]]
        if ($null -eq $project) { $project = '登记' }
        $issue | Add-Member NoteProperty Project $project
    }
    $summary=@($findings | Group-Object Project,Rule | Select-Object Name,Count)
    [pscustomobject]@{ Summary=$summary; Root=$Root; SourceFiles=$active; Findings=$findings; AffectedFileCount=@($findings | ForEach-Object ImpactPaths | Sort-Object -Unique).Count }
}

function Compare-GovernanceFindings($Before, $After) {
    $old=@{}; foreach ($item in $Before.Findings) { $old["$($item.Rule)|$($item.Path)"]=$item }
    $new=@{}; foreach ($item in $After.Findings) { $new["$($item.Rule)|$($item.Path)"]=$item }
    $result=@()
    foreach ($key in @($old.Keys + $new.Keys | Sort-Object -Unique)) {
        if (-not $old.ContainsKey($key)) { $status='新增'; $item=$new[$key] }
        elseif (-not $new.ContainsKey($key)) { $status='已消除'; $item=$old[$key] }
        elseif ($new[$key].Severity -gt $old[$key].Severity) { $status='程度加重'; $item=$new[$key] }
        elseif ($new[$key].Severity -lt $old[$key].Severity) { $status='程度减轻'; $item=$new[$key] }
        else { $status="已存在"; $item=$new[$key] }
        $result += [pscustomobject]@{ Status=$status; Rule=$item.Rule; Path=$item.Path; Before=if($old.ContainsKey($key)){$old[$key].Actual}else{$null}; After=if($new.ContainsKey($key)){$new[$key].Actual}else{$null}; ImpactPaths=$item.ImpactPaths }
    }
    @($result)
}