param([string]$ApiPath)
. (Join-Path $PSScriptRoot 'TestHelpers.ps1')
. $ApiPath

$f = New-GovernanceFixture
try {
    Set-GovernanceSource $f.Root 'Module/Group/code.cs' ('//' + "`n" * 100)
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (-not (@($r.Findings | Where-Object Rule -eq 'G005').Count)) '100物理行通过'
    Set-GovernanceSource $f.Root 'Module/Group/code.cs' ('//' + "`n" * 101)
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G005').Count -eq 1) '101物理行失败'

    Set-GovernanceSource $f.Root 'Module/Group/crlf.ps1' (('# comment' + "`r`n") * 101)
    Set-GovernanceSource $f.Root 'Module/Group/lf.ps1' (('# comment' + "`n") * 101)
    Set-GovernanceSource $f.Root 'Module/Group/preprocessor.cs' ('#if SAMPLE' + "`n" * 101)
    Set-GovernanceSource $f.Root 'Module/Group/empty.cs' ''
    Set-GovernanceSource $f.Root 'Module/Group/no-final-newline.cs' 'single line'
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G005').Count -eq 4) '空行注释预处理及换行风格按物理行一致计数'

    Set-GovernanceSource $f.Root 'Module/Group/resource.png' 'bytes'
    Set-GovernanceSource $f.Root 'Module/Group/assets/note.txt' 'resource'
    foreach ($n in 1..5) { Set-GovernanceSource $f.Root "Module/Group/sub$n/source.cs" 'class C {}' }
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (-not (@($r.Findings | Where-Object { $_.Rule -eq 'G004' -and $_.Path -eq 'Module/Group' }).Count)) '纯资源子目录不计数'
    Set-GovernanceSource $f.Root 'Module/Group/mixed/entry.ps1' 'Write-Output ok'
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.Findings | Where-Object { $_.Rule -eq 'G004' -and $_.Path -eq 'Module/Group' }).Count -eq 1) '混合源码子目录计数'
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G004').Count -eq 1) '混合目录的源码子目录计数'

    Set-GovernanceSource $f.Root 'tests/test_sample.cs' ('// sample')
    Set-GovernanceSource $f.Root 'tools/tool.ps1' ('# sample')
    Set-GovernanceSource $f.Root 'tools/unclassified.rs' 'fn main() {}'
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.SourceFiles | Where-Object Extension -in @('.cs','.ps1')).Count -eq 14) '测试及工具源码纳入扫描'
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G006').Count -eq 1) '未知程序语言必须显式分类'
    Write-Host 'SourceRules PASS'
} finally { Remove-GovernanceFixture $f.Root }
