$script:govRoslynProject = Join-Path (Split-Path $PSScriptRoot -Parent) 'Roslyn/Governance.Roslyn.csproj'
function Get-GovernancePartialTypes([string]$Root,[string]$ConfigPath,$Snapshot=$null) {
    $scan=Invoke-GovernanceScan $Root $ConfigPath $Snapshot
    $records=@(foreach ($file in $scan.SourceFiles | Where-Object Extension -eq '.cs') {
        $text=Read-GovSourceText $Root $file $Snapshot
        if ($text -cmatch '\bpartial\b') {
            @{ Project=Get-GovRelativePath $Root $file.Root; Path=$file.Path; Text=$text }
        }
    })
    $dll=Join-Path (Split-Path $script:govRoslynProject -Parent) 'bin/Release/net10.0/Governance.Roslyn.dll'
    if (!(Test-Path -LiteralPath $dll)) { throw '请先 Release 构建 Governance.Roslyn' }
    $process=[Diagnostics.Process]::new()
    $process.StartInfo.FileName='dotnet'
    $process.StartInfo.Arguments='"'+$dll+'"'
    $process.StartInfo.UseShellExecute=$false
    $process.StartInfo.RedirectStandardInput=$true
    $process.StartInfo.RedirectStandardOutput=$true
    $process.StartInfo.StandardOutputEncoding=[Text.Encoding]::UTF8
    try {
        [void]$process.Start()
        $json=ConvertTo-Json -InputObject $records -Depth 4 -Compress
        $bytes=[Text.Encoding]::UTF8.GetBytes($json)
        $process.StandardInput.BaseStream.Write($bytes,0,$bytes.Length)
        $process.StandardInput.Close()
        $output=$process.StandardOutput.ReadToEnd()
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw 'Roslyn 分析失败' }
        foreach ($item in (ConvertFrom-Json -InputObject $output)) { $item }
    } finally { $process.Dispose() }
}