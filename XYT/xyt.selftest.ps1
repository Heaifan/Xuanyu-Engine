$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Routing/Changes/xyt-changes.ps1')
. (Join-Path $PSScriptRoot 'Routing/Planning/xyt-routes.ps1')

function Assert-Xyt($Condition, [string]$Name) {
    if (-not $Condition) { throw "FAIL | $Name" }
    Write-Host "PASS | $Name"
}

function Set-FixtureFile([string]$Path, [string]$Value) {
    $file = Join-Path $fixture $Path
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $file) | Out-Null
    Set-Content -LiteralPath $file -Value $Value -Encoding utf8
}

$root = Split-Path -Parent $PSScriptRoot
$fixture = Join-Path $root ("artifacts/XYT/selftest-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture -Force | Out-Null
try {
    Invoke-XytGit $fixture @('init', '-q') | Out-Null
    $source = 'src/XuanYu.Editor.Core/Vector/XyvDocument.cs'
    $test = 'tests/XuanYu.Integration.Tests/Editing/Vector/test_XYVFixture.cs'
    $doc = 'docs/fixture.md'
    Set-FixtureFile $source 'original'
    Set-FixtureFile $test 'original'
    Set-FixtureFile $doc 'original'
    Set-FixtureFile '.gitignore' 'ignored/'
    Invoke-XytGit $fixture @('add', '--', '.') | Out-Null
    Invoke-XytGit $fixture @('-c', 'user.name=XYT', '-c', 'user.email=xyt@example.invalid',
        '-c', 'commit.gpgsign=false', 'commit', '-qm', 'fixture') | Out-Null
    $base = Invoke-XytGit $fixture @('rev-parse', 'HEAD')
    $plan = Get-XytPlan (Get-XytChanges $fixture)
    Assert-Xyt ($plan.Status -eq 'NO_ENGINE_TESTS' -and $plan.Files.Count -eq 0) 'Clean tree'
    Set-FixtureFile $doc 'changed'
    Set-FixtureFile 'ignored/fixture.txt' 'ignored'
    $plan = Get-XytPlan (Get-XytChanges $fixture)
    Assert-Xyt ($plan.Status -eq 'NO_ENGINE_TESTS' -and $plan.Files.Count -eq 1) 'Docs and ignored files'
    Set-FixtureFile $source 'staged'
    Invoke-XytGit $fixture @('add', '--', $source) | Out-Null
    Set-FixtureFile $source 'original'
    $plan = Get-XytPlan (Get-XytChanges $fixture)
    Assert-Xyt ($plan.Files -contains $source -and $plan.Jobs.Count -eq 1) 'Staged change despite disk reversal'
    Set-FixtureFile $source 'changed'
    $newTest = 'tests/XuanYu.Integration.Tests/Editing/Vector/Animation/test_XYVNew.cs'
    Set-FixtureFile $newTest 'new'
    $plan = Get-XytPlan (Get-XytChanges $fixture)
    Assert-Xyt ($plan.Status -eq 'READY' -and $plan.Files -contains $newTest -and
        $plan.Jobs[0].Filter -eq 'FullyQualifiedName~test_XYV') 'XYV worktree and untracked test'
    Set-FixtureFile 'src/Shared.cs' 'unknown'
    $plan = Get-XytPlan (Get-XytChanges $fixture)
    Assert-Xyt ($plan.Status -eq 'BLOCKED' -and $plan.Unmapped -contains 'src/Shared.cs') 'Unknown source blocks'
    $plan = Get-XytPlan (Get-XytChanges $fixture) -Full
    Assert-Xyt ($plan.Status -eq 'READY' -and $plan.Jobs.Count -eq 6) 'Explicit full scope'
    Remove-Item -LiteralPath (Join-Path $fixture $test)
    $plan = Get-XytPlan (Get-XytChanges $fixture) -Full
    Assert-Xyt ($plan.Status -eq 'BLOCKED' -and $plan.RetirementsToReview -contains $test) 'Deleted test requires review'
    Invoke-XytGit $fixture @('add', '--', '.') | Out-Null
    Invoke-XytGit $fixture @('-c', 'user.name=XYT', '-c', 'user.email=xyt@example.invalid',
        '-c', 'commit.gpgsign=false', 'commit', '-qm', 'changes') | Out-Null
    $plan = Get-XytPlan (Get-XytChanges $fixture)
    Assert-Xyt ($plan.Files.Count -eq 0) 'HEAD excludes committed changes'
    $plan = Get-XytPlan (Get-XytChanges $fixture $base)
    Assert-Xyt ($plan.Files -contains $source -and $plan.RetirementsToReview -contains $test) 'Explicit base includes committed changes'
    Set-FixtureFile 'XYT/xyt.ps1' 'tool'
    $plan = Get-XytPlan (Get-XytChanges $fixture)
    Assert-Xyt ($plan.Status -eq 'TOOL_SELFTEST_REQUIRED' -and $plan.SelfTestRequired) 'Tool-only change'
    Write-Host '[XYT-D01] 10/10 PASS'
}
finally {
    Remove-Item -LiteralPath $fixture -Recurse -Force
}