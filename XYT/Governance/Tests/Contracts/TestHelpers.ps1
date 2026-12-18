$script:governanceFixtureParent=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))

function New-GovernanceFixture {
    $root = Join-Path $script:governanceFixtureParent ('xye-governance-' + [guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $root)
    $config = [ordered]@{
        SourceExtensions = @('.cs', '.ps1', '.bat')
        EngineeringRoots = @(@{ Path = '.'; Name = 'fixture'; Kind='fixture'; RootEntries = @('run.bat') })
        ExtensionOwners = @{ '.cs'=@('fixture'); '.ps1'=@('fixture'); '.bat'=@('fixture') }
        Exclusions = @()
    }
    $configPath = Join-Path $root 'governance.json'
    $config | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $configPath -Encoding utf8
    @{ Root = $root; Config = $configPath }
}

function Set-GovernanceSource([string]$Root, [string]$Relative, [string]$Text) {
    $path = Join-Path $Root $Relative
    [void](New-Item -ItemType Directory -Path (Split-Path -Parent $path) -Force)
    [IO.File]::WriteAllText($path, $Text, [Text.UTF8Encoding]::new($false))
}

function Invoke-GovernanceFixture($Fixture) {
    Invoke-GovernanceScan -Root $Fixture.Root -ConfigPath $Fixture.Config
}

function Assert-Governance([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw "专项测试失败：$Message" }
}

function Save-GovernanceFixtureTree([string]$Root, [string]$Message) {
    git -C $Root add -- .
    if ($LASTEXITCODE -ne 0) { throw '夹具暂存失败' }
    $script:fixtureTree=git -C $Root write-tree
    if ($LASTEXITCODE -ne 0) { throw '临时 Git fixture 提交失败' }
}


function Remove-GovernanceFixture($Path) {
    if (!$Path) { return }
    $target=(Resolve-Path -LiteralPath $Path).Path
    if ([IO.Path]::GetDirectoryName($target) -ne $script:governanceFixtureParent -or
        [IO.Path]::GetFileName($target) -notmatch '^xye-governance-[a-f0-9]{32}$') {
        throw '非本次夹具路径'
    }
    Remove-Item -LiteralPath $target -Recurse -Force
}