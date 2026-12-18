function Get-GovRelativePath([string]$Root, [string]$Path) {
    $rootFull=[IO.Path]::GetFullPath($Root).TrimEnd([char[]]@('\','/'))
    $pathFull=[IO.Path]::GetFullPath($Path)
    if ($pathFull -eq $rootFull) { return '.' }
    $prefix=$rootFull + [IO.Path]::DirectorySeparatorChar
    if (-not $pathFull.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase)) { return $pathFull }
    $pathFull.Substring($prefix.Length).Replace('\','/')
}

function Get-GovSourceFiles([string]$Root, $Config, $Snapshot=$null) {
    $extensions = @($Config.SourceExtensions | ForEach-Object { $_.ToLowerInvariant() })

    $candidates = $extensions + @('.cs','.axaml','.xaml','.js','.mjs','.cjs','.ts','.tsx','.jsx','.py','.ps1','.sh','.bash','.bat','.cmd','.glsl','.vert','.frag','.comp','.geom','.tesc','.tese','.hlsl','.fx','.metal','.rs','.c','.cpp','.h','.hpp','.java','.go','.rb','.php','.lua','.fs','.vb')
    $excludedDirs = @('.git','bin','obj')
    $all=[Collections.Generic.List[object]]::new(); $pending=[Collections.Generic.Stack[string]]::new(); $pending.Push($Root)
    if ($null -ne $Snapshot) {
        $pending.Clear()
        foreach ($path in $Snapshot.Keys | Sort-Object) {
            if ($path -notmatch '(^|/)(bin|obj|\.git)/') { $all.Add([IO.FileInfo]::new([IO.Path]::Combine($Root,$path))) }
        }
    } elseif (Test-Path (Join-Path $Root '.git')) {
        $paths=git -C $Root -c core.quotepath=false ls-files --cached --others --exclude-standard
        if ($LASTEXITCODE) { throw '无法读取工作树' }
        $pending.Clear()
        foreach ($path in ($paths | Sort-Object -Unique)) {
            if ($path.StartsWith('"')) { throw "特殊路径需复核 $path" }
            $item=[IO.FileInfo]::new([IO.Path]::Combine($Root,$path))
            if ($item.Exists -and $path -notmatch '(^|/)(bin|obj|\.git)/') { $all.Add($item) }
        }
    }
    while ($pending.Count) {
        $folder=$pending.Pop()
        foreach ($item in Get-ChildItem -LiteralPath $folder -Force -ErrorAction Stop) {
            if ($item.PSIsContainer) {
                if ($item.Name -notin $excludedDirs -and -not ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { $pending.Push($item.FullName) }
            } else { $all.Add($item) }
        }
    }
    $rootList = @($Config.EngineeringRoots | ForEach-Object {
        [pscustomobject]@{ Path = [IO.Path]::GetFullPath((Join-Path $Root $_.Path)); Name=$_.Name; Kind=$_.Kind; RootEntries=@($_.RootEntries) }
    })
    $projects=@()
    foreach ($projectFile in $all | Where-Object Extension -eq '.csproj') {
        $projects += Split-Path -Parent $projectFile.FullName
    }
    foreach ($project in ($projects | Sort-Object -Unique)) {
        $relative=Get-GovRelativePath $Root $project
        $mapping=@($Config.DotnetRootEntries | Where-Object Path -eq $relative | Select-Object -First 1)
        $entries=if($mapping.Count){@($mapping[0].RootEntries)}else{@()}
        $rootList += [pscustomobject]@{ Path=$project; Name=(Split-Path $project -Leaf); Kind='dotnet'; RootEntries=$entries }
    }
    foreach ($file in $all) {
        $ext = $file.Extension.ToLowerInvariant()
        if ($ext -notin $candidates) { continue }
        $owner = @($rootList | Where-Object { $file.FullName.StartsWith($_.Path + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or $file.FullName -eq $_.Path } | Sort-Object { $_.Path.Length } -Descending | Select-Object -First 1)
        if (-not $owner.Count) { $owner = @([pscustomobject]@{ Path=$null; Name=''; Kind=''; RootEntries=@() }) }
        $rel = Get-GovRelativePath $Root $file.FullName
        [pscustomobject]@{ Path=$rel; FullPath=$file.FullName; Extension=$ext; Classified=($ext -in $extensions); Root=$owner[0].Path; RootName=$owner[0].Name; RootKind=$owner[0].Kind; RootEntries=@($owner[0].RootEntries) }
    }
}