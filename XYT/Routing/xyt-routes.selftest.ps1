$ErrorActionPreference = 'Stop'
. (Join-Path (Split-Path -Parent $PSScriptRoot) 'xyt-routes.ps1')

function Assert-Route($Condition, [string]$Name) {
    if (-not $Condition) { throw "FAIL | $Name" }
    Write-Host "PASS | $Name"
}
function New-RoutePlan([string[]]$Paths, [string[]]$Deleted = @(), [switch]$Full) {
    Get-XytPlan ([pscustomobject]@{ Files = $Paths; Deleted = $Deleted; Base = 'fixture'; Head = 'fixture' }) -Full:$Full
}
$plan = New-RoutePlan @('src/XuanYu.Editor.Core/Vector/XyvDocument.cs')
Assert-Route ($plan.Jobs.Count -eq 1 -and $plan.Jobs[0].Filter -eq 'FullyQualifiedName~test_XYV' -and $plan.Requirements.Count -eq 0) 'XYV scoped without specialists'
$plan = New-RoutePlan @('src/XuanYu.Editor.Core/Preview/Terrain/Sculpt/Local.cs')
Assert-Route ($plan.Jobs.Count -eq 2 -and $plan.Jobs[0].Filter -eq 'FullyQualifiedName~test_E5' -and $plan.Requirements.Count -eq 0) 'Local sculpt scoped'
$plan = New-RoutePlan @('src/XuanYu.Core/Geodesy/Wgs84.cs')
Assert-Route ($plan.Jobs.Count -eq 6 -and $plan.Requirements -contains 'XYE_EGM96_GRID') 'Shared Core fanout'
$plan = New-RoutePlan @('src/XuanYu.World/Ecs/EntityRegistry.cs')
Assert-Route ($plan.Jobs.Count -eq 5 -and $plan.Jobs.Project -contains 'Ecs' -and $plan.Jobs.Project -contains 'Simulation') 'ECS consumers'
$plan = New-RoutePlan @('src/XuanYu.Render.Vulkan/Vulkan/Terrain/Shaders/terrain.vert')
Assert-Route ($plan.Jobs.Count -eq 3 -and $plan.Requirements -contains 'GPU' -and $plan.Requirements -contains 'G07_NORTH_FILE') 'Vulkan consumers and prerequisites'
$plan = New-RoutePlan @('src/XuanYu.Editor.Core/Vector/XyvDocument.cs', 'src/XuanYu.Editor.Core/Pages/Workbench.cs')
Assert-Route (($plan.Jobs | Where-Object Project -eq 'Integration').Filter -eq '' -and $plan.Jobs.Count -eq 3) 'Union broad scope wins'
$plan = New-RoutePlan @('tests/XuanYu.World.Tests/Maps/Tiling/G02BHgtFixture.cs')
Assert-Route ($plan.Jobs.Count -eq 2 -and $plan.Jobs.Project -contains 'Integration') 'Linked HGT fixture'
$plan = New-RoutePlan @('tests/XuanYu.World.Tests/Maps/Tiling/Unified/Sampling/G07DataFactAttribute.cs')
Assert-Route ($plan.Jobs.Count -eq 2 -and $plan.Jobs.Project -contains 'Render') 'Linked render fixture'
$retired = @(Get-XytRetiredPaths)
Assert-Route ($retired.Count -eq 55 -and @($retired | Sort-Object -Unique).Count -eq 55) 'Approved T02 inventory'
$plan = New-RoutePlan @($retired[0]) @($retired[0])
Assert-Route ($plan.Status -eq 'READY' -and $plan.ApprovedRetirements.Count -eq 1 -and $plan.Jobs[0].Project -eq 'World') 'Approved deletion still validates consumer'
$path = 'tests/XuanYu.World.Tests/Maps/test_Unreviewed.cs'
$plan = New-RoutePlan @($path) @($path) -Full
Assert-Route ($plan.Status -eq 'BLOCKED' -and $plan.RetirementsToReview.Count -eq 1) 'Unreviewed deletion blocks full'
$plan = New-RoutePlan @('Directory.Build.props')
Assert-Route ($plan.Status -eq 'BLOCKED' -and $plan.Unmapped.Count -eq 1) 'Shared configuration needs explicit scope'
$plan = New-RoutePlan @('Directory.Build.props') -Full
Assert-Route ($plan.Status -eq 'READY' -and $plan.Jobs.Count -eq 6 -and $plan.Requirements.Count -eq 6) 'Explicit full plan'
Assert-Route (@(Get-XytPrerequisiteIssues @('GPU')).Count -eq 1 -and @(Get-XytPrerequisiteIssues @('GPU') -Gpu).Count -eq 0) 'Explicit GPU permission'
$envName = 'XYE_EGM96_GRID'
$previous = [Environment]::GetEnvironmentVariable($envName)
try {
    [Environment]::SetEnvironmentVariable($envName, $null)
    Assert-Route (@(Get-XytPrerequisiteIssues @($envName)).Count -eq 1) 'Missing real-data path blocks'
} finally { [Environment]::SetEnvironmentVariable($envName, $previous) }
Write-Host '[XYT-D03] 15/15 PASS'