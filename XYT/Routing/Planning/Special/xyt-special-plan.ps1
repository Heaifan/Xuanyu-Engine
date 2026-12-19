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
    }
}