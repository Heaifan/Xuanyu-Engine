param([string]$ApiPath,[string]$CliPath)
. (Join-Path (Split-Path $PSScriptRoot -Parent) 'Contracts/TestHelpers.ps1')
. $ApiPath
. (Join-Path (Split-Path $ApiPath -Parent) '../History/History.ps1')

$move=New-GovernanceFixture; $level=New-GovernanceFixture
try {
    git -C $move.Root init -q
    foreach ($n in 1..5) { Set-GovernanceSource $move.Root "Module/Area1/File$n.cs" 'class C {}' }
    Set-GovernanceSource $move.Root 'Module/Area2/Move.cs' 'class C {}'
    Save-GovernanceFixtureTree $move.Root 'baseline'
    Move-Item (Join-Path $move.Root 'Module/Area2/Move.cs') (Join-Path $move.Root 'Module/Area1/Move.cs')
    $delta=Invoke-GovernanceDiff $move.Root $script:fixtureTree $move.Config
    Assert-Governance (@($delta.NewOrWorse | Where-Object { $_.Rule -eq 'G003' -and $_.Path -eq 'Module/Area1' }).Count -eq 1) '移动源码重新检查源目录与目标目录'

    git -C $level.Root init -q
    foreach ($n in 1..6) { Set-GovernanceSource $level.Root "Module/Area/File$n.cs" 'class C {}' }
    Save-GovernanceFixtureTree $level.Root 'existing violation'
    Set-GovernanceSource $level.Root 'Module/Area/File7.cs' 'class C {}'
    $delta=Invoke-GovernanceDiff $level.Root $script:fixtureTree $level.Config
    Assert-Governance (@($delta.NewOrWorse | Where-Object Status -eq '程度加重').Count -eq 1) '既有违规程度加重被拦截'
    Save-GovernanceFixtureTree $level.Root 'second baseline'
    Remove-Item -LiteralPath (Join-Path $level.Root 'Module/Area/File7.cs')
    $delta=Invoke-GovernanceDiff $level.Root $script:fixtureTree $level.Config
    Assert-Governance (@($delta.Delta | Where-Object Status -eq '程度减轻').Count -eq 1) '违规程度减轻正确识别'

    Set-GovernanceSource $level.Root 'Module/Area/History.cs' ('//' + "`n" * 101)
    Save-GovernanceFixtureTree $level.Root 'historical content'
    Set-GovernanceSource $level.Root 'Module/Area/History.cs' 'class C {}'
    $historical=Invoke-GovAtCommit $level.Root $script:fixtureTree $level.Config
    Assert-Governance (@($historical.Findings | Where-Object { $_.Rule -eq 'G005' -and $_.Path -eq 'Module/Area/History.cs' }).Count -eq 1) '历史内容独立于工作区'
    $empty=New-GovernanceFixture
    $exe=(Get-Process -Id $PID).Path
    $arguments=@('-NoProfile','-ExecutionPolicy','Bypass','-File',$CliPath,'-Root',$empty.Root,'-ConfigPath',$empty.Config,'-Mode','Full','-Json')
    & $exe @arguments | Out-Null; $success=$LASTEXITCODE
    Set-GovernanceSource $empty.Root 'Module/direct.cs' 'class C {}'
    & $exe @arguments | Out-Null; $failure=$LASTEXITCODE
    Assert-Governance ($success -eq 0 -and $failure -eq 1) '成功与失败退出码明确'
    Write-Host 'HistoryAndCli PASS'
} finally { foreach ($path in @($move.Root,$level.Root,$empty.Root)) { if ($path) { Remove-GovernanceFixture $path } } }