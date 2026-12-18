param([string]$ApiPath)
. (Join-Path $PSScriptRoot 'TestHelpers.ps1')
. $ApiPath

$f = New-GovernanceFixture
try {
    foreach ($n in 1..6) { Set-GovernanceSource $f.Root "Module/Group$n/One.cs" 'class C {}' }
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (-not (@($r.Findings | Where-Object Rule -eq 'G004').Count)) '一级目录允许六个源码子目录'
    Set-GovernanceSource $f.Root 'run.bat' '@echo off'
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (-not (@($r.Findings | Where-Object Rule -eq 'G001').Count)) '登记的工程入口允许位于根目录'

    Set-GovernanceSource $f.Root 'stray.cs' ('//' + "`n" * 101)
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.Findings | Where-Object Rule -in @('G001','G005')).Count -eq 2 -and $r.AffectedFileCount -eq 1) '同一文件多规则分别记录且影响文件去重'

    Set-GovernanceSource $f.Root 'Module/direct.cs' 'class Direct {}'
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.Findings | Where-Object { $_.Rule -eq 'G002' -and $_.Path -eq 'Module' }).Count -eq 1) '一级目录直接源码拒绝'

    $f2 = New-GovernanceFixture
    foreach ($n in 1..5) { Set-GovernanceSource $f2.Root "Module/Group/child$n/One.cs" 'class C {}' }
    foreach ($n in 1..5) { Set-GovernanceSource $f2.Root "Module/Group/File$n.cs" 'class C {}' }
    $r = Invoke-GovernanceFixture $f2
    Assert-Governance (-not $r.Findings.Count) '二级目录五文件五源码子目录允许'

    foreach ($n in 1..1) { Set-GovernanceSource $f2.Root "Module/Group/Extra$n.cs" 'class C {}' }
    Set-GovernanceSource $f2.Root 'Module/Group/child6/One.cs' 'class C {}'
    $r = Invoke-GovernanceFixture $f2
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G003').Count -eq 1) '二级目录六文件拒绝'
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G004').Count -eq 1) '二级目录六源码子目录拒绝'

    $deep = New-GovernanceFixture
    foreach ($n in 1..6) { Set-GovernanceSource $deep.Root "Module/Group/Nested/Deep$n/File.cs" 'class C {}' }
    $r = Invoke-GovernanceFixture $deep
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G004').Count -eq 1) '更深层级继承目录限制'
    Write-Host 'LayoutRules PASS'
} finally { foreach ($path in @($f.Root,$f2.Root,$deep.Root)) { if ($path) { Remove-GovernanceFixture $path } } }
