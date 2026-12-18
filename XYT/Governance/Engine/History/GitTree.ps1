function Read-GovGitText([string]$Repository,[string]$Arguments) {
    $info=[Diagnostics.ProcessStartInfo]::new()
    $info.FileName='git'
    $info.WorkingDirectory=$Repository
    $info.Arguments=$Arguments
    $info.UseShellExecute=$false
    $info.RedirectStandardOutput=$true
    $info.StandardOutputEncoding=[Text.Encoding]::UTF8
    $process=[Diagnostics.Process]::Start($info)
    try {
        $reader=[IO.StreamReader]::new($process.StandardOutput.BaseStream,[Text.Encoding]::UTF8,$true)
        try { $text=$reader.ReadToEnd() } finally { $reader.Dispose() }
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw "Git读取失败：$Arguments" }
        $text
    } finally { $process.Dispose() }
}

function Get-GovGitTree([string]$Repository,[string]$Tree) {
    $entries=Read-GovGitText $Repository "ls-tree -r -z $Tree"
    $snapshot=@{}
    foreach ($entry in $entries.Split([char[]]@([char]0),[StringSplitOptions]::RemoveEmptyEntries)) {
        if ($entry -match '^100[0-7]{3} blob ([a-f0-9]+)	([\s\S]+)$') {
            $snapshot[$Matches[2]]=$Matches[1]
        }
    }
    return ,$snapshot
}