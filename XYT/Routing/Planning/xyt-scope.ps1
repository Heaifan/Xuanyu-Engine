function Get-XytIntegrationTestType {
    param([string]$Path)
    $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
    $file = Join-Path $root $Path
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { return }
    $source = [IO.File]::ReadAllText($file)
    $namespaces = [regex]::Matches($source, '(?m)^namespace\s+([A-Za-z_][A-Za-z0-9_.]*)\s*;[ \t]*\r?$')
    $types = [regex]::Matches($source, '(?m)^(?:(?:public|internal|private|protected|sealed|abstract|static|partial|readonly|file|unsafe|new)\s+)*(?:class|struct|record|interface|enum|delegate)\s+[^\r\n]+')
    if ($namespaces.Count -ne 1 -or $types.Count -ne 1) { return }
    $type = [regex]::Match($types[0].Value, '^public sealed (?:partial )?class (test_[A-Za-z0-9_]+)\s*$')
    if (-not $type.Success) { return }
    $name = $type.Groups[1].Value
    $leaf = [IO.Path]::GetFileName($Path)
    if ($leaf -notmatch ('^' + [regex]::Escape($name) + '(?:\.[A-Za-z0-9_]+)*\.cs$')) { return }
    if ($source -notmatch '(?m)^\s*\[(?:Fact|Theory|XyaCaseSensitiveFileSystemFact|XyaCaseSensitiveFileSystemTheory)(?:\s*\(|\s*\])') { return }
    $namespaces[0].Groups[1].Value + '.' + $name
}
function Get-XytScope {
    param([string]$Path)
    switch -Regex ($Path) {
        '^src/XuanYu\.Editor\.Core/Vector/.+\.cs$|^src/(?:XYUI/)?XuanYu\.Editor\.UI/Viewport/Integration/Vector/.+\.cs$|^tests/XuanYu\.Integration\.Tests/Editing/Vector/(?:.*/)?test_XYV[^/]*\.cs$' {
            'Integration:test_XYV'; return
        }
        '^src/XuanYu\.Editor\.Core/Preview/Terrain/Sculpt/.+\.cs$' {
            'World:test_E5'; 'Integration'; return
        }
        '^tests/XuanYu\.World\.Tests/Maps/Tiling/Unified/(Sampling/G07DataFactAttribute|Seams3D/G07SeamCoverage)\.cs$' {
            'World'; 'Render'; return
        }
        '^tests/XuanYu\.World\.Tests/Maps/Tiling/G02BHgtFixture\.cs$' {
            'World'; 'Integration'; return
        }
        '^tests/XuanYu\.(Core|Ecs|World|Render|Simulation|Integration)\.Tests/[^/]+\.csproj$' {
            $Matches[1]; 'Integration'; return
        }
        '^tests/XuanYu\.(Core|Ecs|World|Render|Simulation|Integration)\.Tests/.+\.cs$' {
            $project = $Matches[1]
            if ($project -eq 'Integration') {
                $type = Get-XytIntegrationTestType $Path
                if ($type) { "${project}:$type."; return }
            }
            $project; return
        }
        '^src/XuanYu\.Editor\.Core/Project/Catalog/.+\.cs$|^src/XuanYu\.Editor\.Core/Project/Resources/Operations/ProjectResources\.Xys\.cs$|^src/(?:XYUI/)?XuanYu\.Editor\.UI/Viewport/Integration/Xys/.+\.cs$' {
            'World'; 'Render'
            'Integration:test_XYA'; 'Integration:test_XYL'; 'Integration:test_XYR'
            'Integration:test_XYS'; 'Integration:test_XYV'; return
        }
        '^src/XuanYu\.Core/' {
            'Core'; 'Ecs'; 'World'; 'Render'; 'Simulation'; 'Integration'; return
        }
        '^src/XuanYu\.(World|Map)/' {
            'Ecs'; 'World'; 'Render'; 'Simulation'; 'Integration'; return
        }
        '^src/XuanYu\.(Runtime|Platform)/' {
            'World'; 'Render'; 'Simulation'; 'Integration'; return
        }
        '^src/XuanYu\.(Render|Render\.Vulkan|Editor|Editor\.Core|Editor\.UI)/|^src/XYUI/XuanYu\.(UI|Editor\.UI)/|^assets/vector/' {
            'World'; 'Render'; 'Integration'; return
        }
    }
}