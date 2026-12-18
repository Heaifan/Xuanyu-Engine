function Get-XytScope {
    param([string]$Path)
    switch -Regex ($Path) {
        '^src/XuanYu\.Editor\.Core/Vector/.+\.cs$|^src/XuanYu\.Editor\.UI/Viewport/Integration/Vector/.+\.cs$|^tests/XuanYu\.Integration\.Tests/Editing/Vector/(?:.*/)?test_XYV[^/]*\.cs$' {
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
            $Matches[1]; return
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
        '^src/XuanYu\.(Render|Render\.Vulkan|Editor|Editor\.Core|Editor\.UI)/|^assets/vector/' {
            'World'; 'Render'; 'Integration'; return
        }
    }
}