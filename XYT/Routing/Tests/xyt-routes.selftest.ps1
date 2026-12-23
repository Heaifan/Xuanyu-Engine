$ErrorActionPreference = 'Stop'
. (Join-Path (Split-Path -Parent $PSScriptRoot) 'Planning/xyt-routes.ps1')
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
Assert-Route ($plan.Jobs.Count -eq 6 -and $plan.Requirements.Count -eq 0) 'Shared Core fanout'
$plan = New-RoutePlan @('src/XuanYu.World/Ecs/EntityRegistry.cs')
Assert-Route ($plan.Jobs.Count -eq 5 -and $plan.Jobs.Project -contains 'Ecs' -and $plan.Jobs.Project -contains 'Simulation') 'ECS consumers'
$plan = New-RoutePlan @('src/XuanYu.Render.Vulkan/Vulkan/Terrain/Shaders/terrain.vert')
Assert-Route ($plan.Jobs.Count -eq 3 -and $plan.Requirements.Count -eq 0) 'Vulkan consumers without retired prerequisites'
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
Assert-Route ($plan.Status -eq 'READY' -and $plan.Jobs.Count -eq 6 -and $plan.Requirements.Count -eq 0) 'Explicit full plan'
Assert-Route (@(Get-XytPrerequisiteIssues @()).Count -eq 0) 'No prerequisites for active jobs'
Assert-Route (@(Get-XytPrerequisiteIssues @('UnsupportedFixture')).Count -eq 1) 'Unknown requirement blocks'
$cases = @{
    'Persistence/Project/Resources/Access/Scope/test_XYA02D01R01Scope.cs' = 'test_XYA02D01R01Scope'
    'Persistence/Project/Resources/Initialization/test_XYA02D02BXysStorage.cs' = 'test_XYA02D02BXysStorage'
    'Simulation/Protocol/Presentation/test_XYR02S03B04C.cs' = 'test_XYR02S03B04C'
    'Simulation/Protocol/Presentation/test_XYR02S03B04C.Catalog.cs' = 'test_XYR02S03B04C'
}
foreach ($case in ($cases.Keys | Sort-Object)) {
    $plan = New-RoutePlan @("tests/XuanYu.Integration.Tests/$case")
    $want = 'FullyQualifiedName~XuanYu.World.Tests.' + $cases[$case] + '.'
    Assert-Route ($plan.Jobs.Count -eq 1 -and $plan.Jobs[0].Project -eq 'Integration' -and $plan.Jobs[0].Filter -eq $want) "Integration type: $case"
}
$pair = @($cases.Keys | Where-Object { $_ -like '*test_XYR02S03B04C*' } | ForEach-Object { "tests/XuanYu.Integration.Tests/$_" })
$plan = New-RoutePlan $pair
Assert-Route ($plan.Jobs.Count -eq 1 -and $plan.Jobs[0].Filter -eq 'FullyQualifiedName~XuanYu.World.Tests.test_XYR02S03B04C.') 'Partial type deduplication'
$plan = New-RoutePlan @('tests/XuanYu.Integration.Tests/UnknownFixture.cs')
Assert-Route ($plan.Jobs.Count -eq 1 -and $plan.Jobs[0].Project -eq 'Integration' -and $plan.Jobs[0].Filter -eq '') 'Unknown test file fallback'
$plan = New-RoutePlan @('tests/XuanYu.World.Tests/Maps/Tiling/Unified/Seams3D/G07SeamCoverage.cs')
Assert-Route ($plan.Jobs.Count -eq 2 -and $plan.Jobs.Project -contains 'Render') 'Linked seam fixture'
$catalogPaths = @(
    'src/XuanYu.Editor.Core/Project/Catalog/ProjectCatalog.cs'
    'src/XuanYu.Editor.Core/Project/Catalog/ProjectFileNode.cs'
    'src/XuanYu.Editor.Core/Project/Catalog/Scope/ProjectWorkspaceScope.cs'
    'src/XuanYu.Editor.Core/Project/Catalog/Search/ProjectResourceSearch.cs'
)
$want = 'FullyQualifiedName~test_XYA|FullyQualifiedName~test_XYL|FullyQualifiedName~test_XYR|FullyQualifiedName~test_XYS|FullyQualifiedName~test_XYV'
foreach ($path in $catalogPaths) {
    $plan = New-RoutePlan @($path)
    $integration = $plan.Jobs | Where-Object Project -eq 'Integration'
    Assert-Route ($plan.Status -eq 'READY' -and $plan.Jobs.Count -eq 3 -and $integration.Filter -eq $want -and $plan.Jobs[0].Filter -eq '' -and $plan.Jobs[1].Filter -eq '' -and $plan.Requirements.Count -eq 0) "XYA catalog consumers: $path"
}
$plan = New-RoutePlan @($catalogPaths[0], 'src/XuanYu.Editor.Core/Pages/Workbench.cs')
Assert-Route (($plan.Jobs | Where-Object Project -eq 'Integration').Filter -eq '') 'Catalog plus broad scope wins'
$plan = New-RoutePlan @($catalogPaths[0]) -Full
Assert-Route ($plan.Jobs.Count -eq 6 -and @($plan.Jobs | Where-Object Filter).Count -eq 0) 'Catalog explicit full unchanged'
$plan = New-RoutePlan @('src/XuanYu.Editor.Core/Project/Resources/Operations/ProjectResources.Files.cs')
Assert-Route ($plan.Jobs.Count -eq 3 -and ($plan.Jobs | Where-Object Project -eq 'Integration').Filter -eq '') 'Other project resources conservative fallback'
$xysPaths = @(
    'src/XuanYu.Editor.Core/Project/Resources/Operations/ProjectResources.Xys.cs'
    'src/XYUI/XuanYu.Editor.UI/Viewport/Integration/Xys/Shell/Workspace/EditorWindow.XysWorkspace.cs'
    'src/XYUI/XuanYu.Editor.UI/Viewport/Integration/Xys/XysPanel.Source.cs'
)
$want = 'FullyQualifiedName~test_XYA|FullyQualifiedName~test_XYL|FullyQualifiedName~test_XYR|FullyQualifiedName~test_XYS|FullyQualifiedName~test_XYV'
foreach ($path in $xysPaths) {
    $plan = New-RoutePlan @($path)
    Assert-Route ($plan.Status -eq 'READY' -and $plan.Jobs.Count -eq 3 -and ($plan.Jobs | Where-Object Project -eq 'Integration').Filter -eq $want -and ($plan.Jobs | Where-Object Project -eq 'World').Filter -eq '' -and ($plan.Jobs | Where-Object Project -eq 'Render').Filter -eq '' -and $plan.Requirements.Count -eq 0) "XYS consumers: $path"
}
$plan = New-RoutePlan @($xysPaths[0], $catalogPaths[0])
Assert-Route (($plan.Jobs | Where-Object Project -eq 'Integration').Filter -eq $want) 'XYS catalog union'
$plan = New-RoutePlan @($xysPaths[1], 'src/XuanYu.Editor.Core/Pages/Workbench.cs')
Assert-Route (($plan.Jobs | Where-Object Project -eq 'Integration').Filter -eq '') 'XYS broad scope wins'
$plan = New-RoutePlan @($xysPaths[1]) -Full
Assert-Route ($plan.Jobs.Count -eq 6 -and @($plan.Jobs | Where-Object Filter).Count -eq 0) 'XYS full unchanged'
foreach ($full in @($false, $true)) {
    $plan = New-RoutePlan @('src/XuanYu.Core/Geodesy/Wgs84.cs') -Full:$full
    Assert-Route ($plan.PartitionedJobs.Count -eq 6 -and @($plan.PartitionedJobs | Where-Object { $_.Group -ne 'CPU' -or $_.Requirements.Count -ne 0 }).Count -eq 0 -and $plan.Requirements.Count -eq 0) "Active jobs only: Full=$full"
    foreach ($entry in @(Get-XytSpecialMethods)) {
        $job = $plan.PartitionedJobs | Where-Object Project -eq $entry.Project
        if (($job.Filter -split '&') -cnotcontains ('FullyQualifiedName!=' + $entry.Method)) { throw "Retired method not excluded: $($entry.Method)" }
    }
    Write-Host "PASS | Retired methods excluded: Full=$full"
}
Write-Host '[XYT-D03] Route assertions completed'