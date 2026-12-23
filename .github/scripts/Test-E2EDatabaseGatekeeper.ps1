param(
    [string]$NeedsJson = $env:NEEDS_JSON,
    [string]$MatrixJson = $env:MATRIX_JSON,
    [string]$GitHubToken = $env:GITHUB_TOKEN,
    [string]$SummaryFile = $env:GITHUB_STEP_SUMMARY,
    [string]$JobsJson = ''
)

if ([string]::IsNullOrWhiteSpace($NeedsJson)) {
    Write-Error "No Needs JSON context provided!"
    exit 1
}

function ConvertTo-UtcDateTimeOffset($Value) {
    if ($null -eq $Value) { return $null }
    if ($Value -is [DateTimeOffset]) { return $Value.ToUniversalTime() }
    if ($Value -is [DateTime]) {
        $utc = if ($Value.Kind -eq [DateTimeKind]::Unspecified) {
            [DateTime]::SpecifyKind($Value, [DateTimeKind]::Utc)
        }
        else {
            $Value.ToUniversalTime()
        }
        return [DateTimeOffset]$utc
    }
    $text = [string]$Value
    if ([string]::IsNullOrWhiteSpace($text)) { return $null }
    return [DateTimeOffset]::Parse(
        $text,
        [System.Globalization.CultureInfo]::InvariantCulture,
        [System.Globalization.DateTimeStyles]::AssumeUniversal).ToUniversalTime()
}

function Format-Duration($StartedAt, $CompletedAt) {
    $start = ConvertTo-UtcDateTimeOffset $StartedAt
    $end = ConvertTo-UtcDateTimeOffset $CompletedAt
    if ($null -eq $start -or $null -eq $end) { return '—' }

    $span = $end - $start
    if ($span.TotalSeconds -lt 0) { return '—' }
    if ($span.TotalSeconds -lt 1) { return 'less than 1s' }
    if ($span.TotalSeconds -lt 60) { return "$([int][Math]::Round($span.TotalSeconds))s" }
    return "$([int][Math]::Floor($span.TotalMinutes))m $($span.Seconds.ToString('00'))s"
}

function Format-StepConclusion($Step) {
    if ($null -eq $Step) { return '—' }
    switch ([string]$Step.conclusion) {
        'success'   { return '✅ Passed' }
        'failure'   { return '❌ Failed' }
        'cancelled' { return '🚫 Cancelled' }
        'skipped'   { return '⏭️ Skipped' }
        default     { return "⏳ $($Step.status)" }
    }
}

function Format-JobConclusion($Job, [bool]$HasTests = $true) {
    if (-not $HasTests) { return '⏭️ Skipped (no E2E tests)' }
    if ($null -eq $Job) { return '—' }

    $bootStep = @($Job.steps) | Where-Object { $_.name -like 'Boot Database*' } | Select-Object -First 1
    $bootFailed = ($null -ne $bootStep) -and ($bootStep.conclusion -eq 'failure')

    switch ([string]$Job.conclusion) {
        'success'   { return '✅ Succeeded' }
        'failure'   { return $(if ($bootFailed) { '❌ Failed (DB boot)' } else { '❌ Failed' }) }
        'cancelled' { return '🚫 Cancelled' }
        'timed_out' { return '⏱️ Timed out' }
        'skipped'   { return '⏭️ Skipped' }
        default     { return "⏳ $($Job.status)" }
    }
}

function Get-WorkflowRunJobs([string]$Token, [string]$InlineJobsJson) {
    if (-not [string]::IsNullOrWhiteSpace($InlineJobsJson)) {
        $parsed = $InlineJobsJson | ConvertFrom-Json
        return @($parsed.jobs)
    }

    if ([string]::IsNullOrWhiteSpace($Token) -or
        [string]::IsNullOrWhiteSpace($env:GITHUB_API_URL) -or
        [string]::IsNullOrWhiteSpace($env:GITHUB_REPOSITORY) -or
        [string]::IsNullOrWhiteSpace($env:GITHUB_RUN_ID)) {
        return @()
    }

    $uri = "$($env:GITHUB_API_URL.TrimEnd('/'))/repos/$($env:GITHUB_REPOSITORY)/actions/runs/$($env:GITHUB_RUN_ID)/jobs?filter=latest&per_page=100"
    $headers = @{
        Accept                 = 'application/vnd.github+json'
        Authorization          = "Bearer $Token"
        'X-GitHub-Api-Version' = '2022-11-28'
    }

    try {
        $response = Invoke-RestMethod -Uri $uri -Headers $headers -Method Get -TimeoutSec 15
        $jobs = @($response.jobs)

        # Retry once briefly if a completed dependency job has not yet populated its conclusion
        $pendingRunnerJob = $jobs | Where-Object {
            $_.name -notin @('Prepare Test Matrix', 'E2E Gatekeeper') -and
            $_.status -ne 'completed'
        }
        if ($pendingRunnerJob) {
            Start-Sleep -Seconds 2
            $response = Invoke-RestMethod -Uri $uri -Headers $headers -Method Get -TimeoutSec 15
            $jobs = @($response.jobs)
        }

        return $jobs
    }
    catch {
        Write-Warning "Could not fetch per-dialect job details from GitHub API: $($_.Exception.Message)"
        return @()
    }
}

function Find-DialectJob([object[]]$Jobs, [string]$Dialect) {
    $escaped = [regex]::Escape($Dialect)
    return $Jobs |
        Where-Object {
            $_.name -notin @('Prepare Test Matrix', 'E2E Gatekeeper') -and (
                $_.name -ieq "$Dialect / Run" -or
                $_.name -ieq $Dialect -or
                $_.name -imatch "^$escaped\s*/" -or
                $_.name -imatch "\($escaped\)"
            )
        } |
        Select-Object -First 1
}

$needsResults = $NeedsJson | ConvertFrom-Json
$matrixItems = @()
if (-not [string]::IsNullOrWhiteSpace($MatrixJson)) {
    try {
        $itemList = [System.Collections.Generic.List[object]]::new()
        foreach ($entry in @($MatrixJson | ConvertFrom-Json)) {
            if ($null -ne $entry -and -not [string]::IsNullOrWhiteSpace($entry.dialect)) {
                $itemList.Add($entry)
            }
        }
        $itemList.Sort([System.Comparison[object]]{
            param($a, $b)
            [System.StringComparer]::OrdinalIgnoreCase.Compare([string]$a.dialect, [string]$b.dialect)
        })
        $matrixItems = $itemList.ToArray()
    }
    catch {
        Write-Warning "Could not parse MATRIX_JSON: $($_.Exception.Message)"
    }
}

$runJobs = Get-WorkflowRunJobs -Token $GitHubToken -InlineJobsJson $JobsJson
$failedJobs = @($needsResults.PSObject.Properties | Where-Object {
    $_.Value.result -in @('failure', 'cancelled')
})

$failedDialectNames = [System.Collections.Generic.List[string]]::new()

if (-not [string]::IsNullOrWhiteSpace($SummaryFile)) {
    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add('### E2E Test Results Summary')
    $lines.Add('')

    if ($matrixItems.Count -gt 0 -and $runJobs.Count -gt 0) {
        $succeededCount = 0
        $failedCount = 0
        $skippedCount = 0
        $rows = [System.Collections.Generic.List[string]]::new()

        foreach ($item in $matrixItems) {
            $dialect = [string]$item.dialect
            $hasTests = [bool]$item.hasTests
            $job = Find-DialectJob -Jobs $runJobs -Dialect $dialect

            $dialectLabel = if ($null -ne $job -and -not [string]::IsNullOrWhiteSpace($job.html_url)) {
                "[**$dialect**]($($job.html_url))"
            }
            else {
                "**$dialect**"
            }

            if (-not $hasTests) {
                $skippedCount++
                $rows.Add("| $dialectLabel | ⏭️ Skipped | ⏭️ Skipped | ⏭️ Skipped | ⏭️ Skipped (no E2E tests) | — |")
                continue
            }

            $steps = if ($null -ne $job -and $null -ne $job.steps) { @($job.steps) } else { @() }
            $coreStep   = $steps | Where-Object { $_.name -eq 'Run Core E2E Tests' } | Select-Object -First 1
            $dapperStep = $steps | Where-Object { $_.name -eq 'Run Dapper E2E Tests' } | Select-Object -First 1
            $efStep     = $steps | Where-Object { $_.name -eq 'Run EF Core E2E Tests' } | Select-Object -First 1

            $coreCell   = Format-StepConclusion $coreStep
            $dapperCell = Format-StepConclusion $dapperStep
            $efCell     = Format-StepConclusion $efStep
            $jobCell    = Format-JobConclusion -Job $job -HasTests $hasTests
            $duration   = if ($null -ne $job) { Format-Duration $job.started_at $job.completed_at } else { '—' }

            $conclusion = if ($null -ne $job) { [string]$job.conclusion } else { '' }
            switch ($conclusion) {
                'success' { $succeededCount++ }
                'skipped' { $skippedCount++ }
                default {
                    $failedCount++
                    $failedDialectNames.Add($dialect)
                }
            }

            $rows.Add("| $dialectLabel | $coreCell | $dapperCell | $efCell | $jobCell | $duration |")
        }

        $overall = if ($failedCount -eq 0 -and $failedJobs.Count -eq 0) {
            "✅ **$succeededCount succeeded**, $failedCount failed, $skippedCount skipped"
        }
        else {
            "❌ **$succeededCount succeeded, $failedCount failed**, $skippedCount skipped"
        }

        $lines.Add($overall)
        $lines.Add('')
        $lines.Add('| Dialect | Core E2E | Dapper E2E | EF Core E2E | Job Status | Duration |')
        $lines.Add('| :--- | :--- | :--- | :--- | :--- | :--- |')
        foreach ($row in $rows) { $lines.Add($row) }
    }
    else {
        # Fallback summary when matrix preparation failed or GitHub API details are unavailable
        $lines.Add('| Stage | Result |')
        $lines.Add('| :--- | :--- |')
        foreach ($prop in $needsResults.PSObject.Properties) {
            $res = [string]$prop.Value.result
            $badge = switch ($res) {
                'success'   { '✅ Succeeded' }
                'failure'   { '❌ Failed' }
                'cancelled' { '🚫 Cancelled' }
                'skipped'   { '⏭️ Skipped' }
                default     { $res }
            }
            $lines.Add("| **$($prop.Name)** | $badge |")
        }
    }

    $lines.Add('')
    $lines | Out-File -FilePath $SummaryFile -Encoding utf8 -Append
}

if ($failedJobs.Count -gt 0) {
    $detail = if ($failedDialectNames.Count -gt 0) {
        $failedDialectNames -join ', '
    }
    else {
        ($failedJobs | ForEach-Object { $_.Name }) -join ', '
    }
    Write-Error "One or more database E2E tests failed or were cancelled: $detail"
    exit 1
}

Write-Host "All requested E2E database tests completed successfully."
