param([string]$ApiPath)
. (Join-Path $PSScriptRoot 'TestHelpers.ps1')
. $ApiPath

$f = New-GovernanceFixture
try {
    $cfg = Get-Content $f.Config -Raw | ConvertFrom-Json
    $cfg.Exclusions = @(@{ Path='Module/Group/generated.cs'; Category='generated'; Source='tool'; Evidence='tool fixture'; Generation='command'; Reason='test output'; ApprovalId='P04-test'; ApprovedBy='荷艾' })
    $cfg | ConvertTo-Json -Depth 8 | Set-Content $f.Config -Encoding utf8
    Set-GovernanceSource $f.Root 'Module/Group/generated.cs' (("//generated"+[char]10) * 101)
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (-not $r.Findings.Count) '登记的生成源码排除'

    $cfg.Exclusions[0].Source = ''
    $cfg | ConvertTo-Json -Depth 8 | Set-Content $f.Config -Encoding utf8
    $r = Invoke-GovernanceFixture $f
    Assert-Governance (@($r.Findings | Where-Object Rule -eq 'G007').Count -eq 1) '缺依据的伪排除拒绝'

    $other = New-GovernanceFixture
    Set-GovernanceSource $other.Root 'Module/Group/Same.cs' 'namespace First; partial class Same {}'
    Set-GovernanceSource $other.Root 'Module/Group/Other.cs' 'namespace Second; partial class Same {}'
    Set-GovernanceSource $other.Root 'Module/Group/Again.cs' 'namespace First; partial class Same {}'
    $types = @(Get-GovernancePartialTypes -Root $other.Root -ConfigPath $other.Config)
    Assert-Governance ($types.Count -eq 2 -and $types[0].Files -eq 2 -and $types[0].Type -eq 'First.Same') '按完整命名空间聚合同名 partial'

    $base = Invoke-GovernanceFixture $other
    Set-GovernanceSource $other.Root 'Module/direct.cs' 'class Direct {}'
    $current = Invoke-GovernanceFixture $other
    $delta = Compare-GovernanceFindings -Before $base -After $current
    Assert-Governance (@($delta | Where-Object Status -eq '新增').Count -eq 1) '新增违规差分识别'
    $resolved=Compare-GovernanceFindings $current $base
    Assert-Governance ($resolved.Status -eq '已消除') '反向差分识别消除'
    $cfg.Exclusions[0].Source='tool'
    $cfg.Exclusions[0].ApprovalId=''
    $cfg | ConvertTo-Json -Depth 8 | Set-Content $f.Config
    $invalid=Invoke-GovernanceFixture $f
    Assert-Governance ($invalid.Findings.Rule -contains 'G007' -and
        $invalid.Findings.Rule -contains 'G005') '缺审批不得排除超限源码'
    Write-Host 'ReviewAndDiff PASS'
} finally { foreach ($path in @($f.Root,$other.Root)) { if ($path) { Remove-GovernanceFixture $path } } }
