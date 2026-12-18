function Invoke-XytTemp {
    param([switch]$CaseSensitive, [scriptblock]$Action)
    $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
    $windows = [Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT
    $kind = if ($CaseSensitive -and $windows) { 'case-sensitive' } else { 'normal' }
    $base = Join-Path $root "artifacts/XYT/temp/$kind"
    if ($kind -eq 'case-sensitive' -and -not (Test-Path -LiteralPath $base -PathType Container)) {
        throw 'XYT 大小写敏感目录尚未初始化，请按本机环境初始化流程处理。'
    }
    New-Item -ItemType Directory -Path $base -Force | Out-Null
    $temp = Join-Path $base ('run-' + [guid]::NewGuid().ToString('N'))
    $previous = @{ TEMP = $env:TEMP; TMP = $env:TMP; TMPDIR = $env:TMPDIR }
    try {
        New-Item -ItemType Directory -Path $temp | Out-Null
        if ($CaseSensitive) {
            $probe = Join-Path $temp 'CaseProbe'
            [IO.File]::WriteAllText($probe, 'A')
            if ([IO.File]::Exists((Join-Path $temp 'caseprobe'))) {
                throw 'XYT 临时目录不区分大小写，停止验收。'
            }
            [IO.File]::Delete($probe)
        }
        $env:TEMP = $temp
        $env:TMP = $temp
        $env:TMPDIR = $temp
        Write-Host "[XYT/TEMP] $temp"
        & $Action
    } finally {
        $env:TEMP = $previous.TEMP
        $env:TMP = $previous.TMP
        $env:TMPDIR = $previous.TMPDIR
        if (Test-Path -LiteralPath $temp) {
            Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction Stop
        }
    }
}