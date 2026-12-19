function Get-XytRequirements {
    param($Jobs)
    @()
}

function Get-XytPrerequisiteIssues {
    param([string[]]$Requirements, [switch]$Gpu)
    foreach ($requirement in $Requirements) {
        "Unsupported requirement: $requirement"
    }
}