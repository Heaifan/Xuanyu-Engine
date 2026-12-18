function Read-XytTrx {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Missing TRX: $Path" }
    [xml]$xml = Get-Content -Raw -Encoding UTF8 -LiteralPath $Path
    $summary = $xml.SelectSingleNode("/*[local-name()='TestRun']/*[local-name()='ResultSummary']")
    if ($null -eq $summary) { throw "Missing result summary: $Path" }
    $counters = $summary.SelectSingleNode("*[local-name()='Counters']")
    if ($null -eq $counters) { throw "Missing counters: $Path" }
    $values = [ordered]@{}
    foreach ($name in @('total', 'executed', 'passed', 'failed', 'error', 'notExecuted')) {
        [int]$value = 0
        if (-not [int]::TryParse($counters.GetAttribute($name), [ref]$value) -or $value -lt 0) {
            throw "Invalid TRX counter: $name"
        }
        $values[$name] = $value
    }
    $rows = @($xml.SelectNodes("/*[local-name()='TestRun']/*[local-name()='Results']/*[local-name()='UnitTestResult']"))
    $notPassed = @($rows | Where-Object { $_.GetAttribute('outcome') -ne 'Passed' }).Count
    # VSTest can leave the summary notExecuted counter at zero for skipped results.
    $skipped = @($rows | Where-Object { $_.GetAttribute('outcome') -in @('NotExecuted', 'Skipped') }).Count
    $valid = $summary.GetAttribute('outcome') -in @('Completed', 'Passed') -and
        $values.total -gt 0 -and $values.executed -eq $values.total -and
        $values.passed -eq $values.total -and $values.failed -eq 0 -and
        $values.error -eq 0 -and $values.notExecuted -eq 0 -and
        $rows.Count -eq $values.total -and $notPassed -eq 0
    [pscustomobject]@{ Valid = $valid; Counters = [pscustomobject]$values; ResultRows = $rows.Count; Skipped = $skipped; Outcome = $summary.GetAttribute('outcome') }
}