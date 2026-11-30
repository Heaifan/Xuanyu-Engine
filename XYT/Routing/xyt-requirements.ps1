function Get-XytRequirements {
    param($Jobs)
    $needed = @()
    foreach ($job in $Jobs) {
        if ($job.Project -eq 'Core') { $needed += 'XYE_EGM96_GRID' }
        if ($job.Project -eq 'World' -and -not $job.Filter) {
            $needed += @('XYE_G07_WEST', 'XYE_G07_EAST', 'XYE_G06_R04_HGT', 'XYE_EGM96_GRID', 'G07_NORTH_FILE')
        }
        if ($job.Project -eq 'Render') {
            $needed += @('XYE_G07_WEST', 'XYE_G07_EAST', 'XYE_EGM96_GRID', 'GPU')
        }
    }
    $needed | Sort-Object -Unique
}

function Get-XytPrerequisiteIssues {
    param([string[]]$Requirements, [switch]$Gpu)
    foreach ($requirement in $Requirements) {
        if ($requirement -eq 'GPU') {
            if (-not $Gpu) { 'GPU: explicit -Gpu required; real Vulkan tests verify the device.' }
            continue
        }
        if ($requirement -eq 'G07_NORTH_FILE') {
            $west = [Environment]::GetEnvironmentVariable('XYE_G07_WEST')
            if ($west -and [IO.Path]::IsPathRooted($west)) {
                $north = Join-Path (Split-Path -Parent $west) 'NASADEM_HGT_n24e120.zip'
                if (-not (Test-Path -LiteralPath $north -PathType Leaf)) { "Missing north HGT: $north" }
            }
            continue
        }
        $path = [Environment]::GetEnvironmentVariable($requirement)
        if (-not $path -or -not [IO.Path]::IsPathRooted($path) -or
            -not (Test-Path -LiteralPath $path -PathType Leaf)) {
            "Missing absolute file path: $requirement"
        }
    }
}