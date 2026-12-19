. (Join-Path $PSScriptRoot 'xyt-special-methods.ps1')

function Get-XytPartitionedJobs {
    param($Jobs)
    $methods = @(Get-XytSpecialMethods)
    foreach ($job in $Jobs) {
        $entries = @($methods | Where-Object Project -eq $job.Project)
        if ($entries.Count -eq 0) {
            [pscustomobject]@{ Project = $job.Project; Filter = $job.Filter
                Reason = $job.Reason; Group = 'CPU'; Requirements = @() }
            continue
        }
        if ($job.Filter) {
            $terms = @($job.Filter -split '\|' | ForEach-Object { $_.Substring('FullyQualifiedName~'.Length) })
            $entries = @($entries | Where-Object {
                $method = $_.Method
                @($terms | Where-Object { $method.IndexOf($_, [StringComparison]::OrdinalIgnoreCase) -ge 0 }).Count -gt 0
            })
        }
        $cpu = ($entries | ForEach-Object { 'FullyQualifiedName!=' + $_.Method }) -join '&'
        if ($job.Filter) {
            $cpu = if ($cpu) { '(' + $job.Filter + ')&(' + $cpu + ')' } else { $job.Filter }
        }
        [pscustomobject]@{ Project = $job.Project; Reason = $job.Reason
            Group = 'CPU'; Requirements = @()
            Filter = $cpu }
        foreach ($group in ($entries | Group-Object Group)) {
            $requirements = switch ($group.Name) {
                'G06' { 'XYE_G06_R04_HGT' }
                'G07' { 'XYE_G07_WEST'; 'XYE_G07_EAST' }
                'G07-North' { 'XYE_G07_WEST'; 'XYE_G07_EAST'; 'G07_NORTH_FILE' }
                'GPU' { 'GPU' }
                'G07+GPU' { 'XYE_G07_WEST'; 'XYE_G07_EAST'; 'GPU' }
                default { throw "Unknown specialist group: $($group.Name)" }
            }
            [pscustomobject]@{ Project = $job.Project; Reason = $job.Reason
                Group = $group.Name; Requirements = @($requirements)
                Filter = (($group.Group | ForEach-Object { 'FullyQualifiedName=' + $_.Method }) -join '|') }
        }
    }
}
