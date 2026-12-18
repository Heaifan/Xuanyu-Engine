param([string]$ApiPath)
$ErrorActionPreference = 'Stop'
foreach ($name in @('test_LayoutRules.ps1','test_SourceRules.ps1','test_ReviewAndDiff.ps1')) {
    & (Join-Path $PSScriptRoot $name) -ApiPath $ApiPath
}
Write-Host '工程治理专项测试全部通过'
