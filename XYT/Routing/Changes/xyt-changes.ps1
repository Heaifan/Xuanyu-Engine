function Invoke-XytGit {
    param([string]$Root, [string[]]$Arguments)
    $result = @(git -C $Root @Arguments)
    if ($LASTEXITCODE -ne 0) { throw "Git failed: $($Arguments -join ' ')" }
    $result
}

function Get-XytChanges {
    param([string]$Root, [string]$Base = 'HEAD')
    $commit = Invoke-XytGit $Root @('rev-parse', '--verify', '--end-of-options', "$Base^{commit}")
    $head = Invoke-XytGit $Root @('rev-parse', '--verify', 'HEAD')
    $paths = @(
        Invoke-XytGit $Root @('-c', 'core.quotepath=false', 'diff', '--name-only', '--no-renames', $commit, '--')
        Invoke-XytGit $Root @('-c', 'core.quotepath=false', 'diff', '--cached', '--name-only', '--no-renames', $commit, '--')
        Invoke-XytGit $Root @('-c', 'core.quotepath=false', 'ls-files', '--others', '--exclude-standard')
    ) | Sort-Object -Unique
    [pscustomobject]@{
        Base = [string]$commit
        Head = [string]$head
        Files = @($paths | Where-Object { $_ })
        Deleted = @($paths | Where-Object { $_ -and -not (Test-Path -LiteralPath (Join-Path $Root $_)) })
    }
}