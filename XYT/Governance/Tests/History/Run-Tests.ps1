param([string]$ApiPath,[string]$CliPath)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'test_HistoryAndCli.ps1') -ApiPath $ApiPath -CliPath $CliPath
