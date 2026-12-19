$ErrorActionPreference = 'Stop'
. (Join-Path (Split-Path -Parent $PSScriptRoot) 'Runner/xyt-run.ps1')
. (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'Routing/Planning/xyt-routes.ps1')

function Assert-Run($Condition, [string]$Name) {
    if (-not $Condition) { throw "FAIL | $Name" }
    Write-Host "PASS | $Name"
}

function Invoke-Fixture([string]$Method, [switch]$Blocked) {
    $plan = [pscustomobject]@{
        Status = 'READY'; Full = $false; Base = 'fixture'; Head = 'fixture'
        PartitionedJobs = @([pscustomobject]@{ Project = 'Integration'; Group = 'CPU'; Requirements = @(); Filter = "FullyQualifiedName=Fixture.Contract.$Method" })
    }
    if ($Blocked) {
        $plan.PartitionedJobs = @([pscustomobject]@{ Project = 'Integration'; Group = 'UnsupportedFixture'; Requirements = @('UnsupportedFixture'); Filter = 'FullyQualifiedName=Fixture.Contract.Pass' }) + $plan.PartitionedJobs
    }
    Invoke-XytExecution -Root $fixture -Plan $plan
}

$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
$fixture = Join-Path $root ('artifacts/XYT/execution-selftest-' + [guid]::NewGuid().ToString('N'))
$projectDir = Join-Path $fixture 'tests/XuanYu.Integration.Tests'
New-Item -ItemType Directory -Path $projectDir -Force | Out-Null
$project = Join-Path $projectDir 'XuanYu.Integration.Tests.csproj'
$source = Join-Path $projectDir 'Contract.cs'
@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><IsPackable>false</IsPackable><IsTestProject>true</IsTestProject></PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit" />
    <PackageReference Include="xunit.runner.visualstudio" />
  </ItemGroup>
</Project>
'@ | Set-Content -Encoding utf8 -LiteralPath $project
@'
using Xunit;
namespace Fixture;
public sealed class Contract
{
    [Fact] public void Pass()
    {
        var temp = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetTempPath());
        Assert.Equal(System.Environment.GetEnvironmentVariable("TEMP"), temp);
        Assert.Equal(System.Environment.GetEnvironmentVariable("TMP"), temp);
        Assert.Equal(System.Environment.GetEnvironmentVariable("TMPDIR"), temp);
        var parent = System.IO.Directory.GetParent(temp)!;
        Assert.Equal(System.OperatingSystem.IsWindows() ? "case-sensitive" : "normal", parent.Name);
        Assert.Equal("temp", parent.Parent!.Name);
        Assert.Equal("XYT", parent.Parent.Parent!.Name);
        Assert.Equal("artifacts", parent.Parent.Parent.Parent!.Name);
        System.IO.File.WriteAllText(System.IO.Path.Combine(temp, "CaseProbe"), "A");
        Assert.False(System.IO.File.Exists(System.IO.Path.Combine(temp, "caseprobe")));
    }
    [Fact] public void Fail() => throw new System.InvalidOperationException("fixture failure");
    [Fact(Skip = "fixture")] public void Skip() { }
}
'@ | Set-Content -Encoding utf8 -LiteralPath $source
$change = [pscustomobject]@{ Files = @('XYT/Execution/Runner/xyt-run.ps1'); Deleted = @(); Base = 'fixture'; Head = 'fixture' }
$plan = Get-XytPlan $change
Assert-Run ($plan.Status -eq 'TOOL_SELFTEST_REQUIRED') 'Execution source routes to tool selftest'
$code = Invoke-XytDotnet @('new', 'sln', '--name', 'XuanYuEngine', '--format', 'sln', '--output', $fixture) (Join-Path $fixture 'new.log')
if ($code -ne 0) { throw 'Fixture solution creation failed.' }
$code = Invoke-XytDotnet @('sln', (Join-Path $fixture 'XuanYuEngine.sln'), 'add', $project) (Join-Path $fixture 'add.log')
if ($code -ne 0) { throw 'Fixture solution add failed.' }
$previous = @{ TEMP = $env:TEMP; TMP = $env:TMP; TMPDIR = $env:TMPDIR }
$pass = Invoke-Fixture 'Pass'
Assert-Run ($pass.Status -eq 'PASS' -and $pass.Jobs[0].Trx.Counters.passed -eq 1) 'Real passing test'
$fail = Invoke-Fixture 'Fail'
Assert-Run ($fail.Status -eq 'FAIL' -and $fail.Jobs[0].ExitCode -ne 0 -and $fail.Jobs[0].Trx.Counters.failed -eq 1) 'Real failing test'
$skip = Invoke-Fixture 'Skip'
$skipTrx = $skip.Jobs[0].Trx
Write-Host ("Skip evidence: status={0}; total={1}; notExecuted={2}; skippedRows={3}; reason={4}" -f
    $skip.Status, $skipTrx.Counters.total, $skipTrx.Counters.notExecuted, $skipTrx.Skipped, $skip.Reason)
Assert-Run ($skip.Status -eq 'FAIL' -and $skip.BuildExitCode -eq 0 -and $skip.Jobs.Count -eq 1 -and
    $null -ne $skipTrx -and -not $skipTrx.Valid -and $skipTrx.Counters.total -eq 1 -and
    $skipTrx.Counters.passed -eq 0 -and $skipTrx.Counters.failed -eq 0 -and
    $skipTrx.ResultRows -eq 1 -and $skipTrx.Skipped -eq 1) 'Real skipped test'
$empty = Invoke-Fixture 'Missing'
Assert-Run ($empty.Status -eq 'FAIL' -and $empty.BuildExitCode -eq 0 -and $empty.Jobs.Count -eq 1 -and $empty.Jobs[0].Status -eq 'FAIL') 'No matching test'
$blocked = Invoke-Fixture 'Pass' -Blocked
Assert-Run ($blocked.Status -eq 'BLOCKED' -and $blocked.Jobs[0].Status -eq 'BLOCKED' -and $blocked.Jobs[1].Status -eq 'PASS') 'Blocked does not stop CPU'
$mixed = Invoke-Fixture 'Fail' -Blocked
Assert-Run ($mixed.Status -eq 'FAIL' -and $mixed.Jobs[0].Status -eq 'BLOCKED' -and $mixed.Jobs[1].Status -eq 'FAIL') 'FAIL outranks BLOCKED'
Add-Content -Encoding utf8 -LiteralPath $source -Value 'this is not valid C#;'
$broken = Invoke-Fixture 'Pass'
Assert-Run ($broken.Status -eq 'FAIL' -and $broken.BuildExitCode -ne 0 -and $broken.Jobs.Count -eq 0) 'Build failure stops tests'
foreach ($name in $previous.Keys) {
    Assert-Run ([Environment]::GetEnvironmentVariable($name) -eq $previous[$name]) "Restored $name"
}
Write-Host "[XYT-D02] 11/11 PASS | Evidence: $fixture"