# SPDX-License-Identifier: GPL-3.0-or-later
# Run locally with an authenticated GitHub CLI. Preview is read-only.
# -Delete also requires typing the repository name. Save any wanted logs and artifacts first.
[CmdletBinding()]
param([switch]$Delete)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repository = 'ixylon88/Descent3_Trainer'
$repositoryId = 1444481362
$api = "repos/$repository"
$workflows = @{
    '417913249' = '.github/workflows/windows10.yml'
    '417913251' = '.github/workflows/windows98.yml'
}

# The same projection is used for the inventory and the last check of each run.
$fields = '{id,run_number,run_attempt,status,event,head_branch,head_sha,display_title,workflow_id,path,
    repo:.repository.id,source:.head_repository.id,bases:[.pull_requests[]?.base.ref]} | @json'
$releaseMarker = '(^|[^a-z0-9])(releases?|pre[-_]?release|prepare|rc[0-9]*|v[0-9]+[.][0-9]+|[0-9]+[.][0-9]+[.][0-9]+)($|[^a-z0-9])'

function Invoke-EditorApi {
    param([string[]]$Arguments)

    $result = & gh api --hostname github.com @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "GitHub CLI failed (exit $LASTEXITCODE). Check gh auth status and Actions permissions."
    }
    return $result
}

function Get-TagCommits {
    $commits = @(Invoke-EditorApi @("$api/tags?per_page=100", '--paginate', '--jq', '.[].commit.sha'))
    foreach ($sha in $commits) {
        if ($sha -cnotmatch '^[0-9a-f]{40}$') { throw 'Invalid tag commit.' }
    }
    $commits | Sort-Object -Unique
}

function Get-KeepReason {
    param($Run, $Protected, $Branches)

    if ($Run.status -cne 'completed') { return 'active' }
    if ($Run.source -ne $repositoryId -or -not $Run.head_branch -or -not $Run.display_title) { return 'unknown source' }
    $workflow = [string]$Run.workflow_id
    if (-not $workflows.ContainsKey($workflow) -or $workflows[$workflow] -cne $Run.path) { return 'other workflow' }
    if ($Protected.ContainsKey($Run.head_sha)) { return $Protected[$Run.head_sha] }
    if ($Run.head_branch -in 'master','main' -or $Run.head_branch -match $releaseMarker -or
        $Run.display_title -match $releaseMarker) { return 'release marker' }

    # Only these two development triggers can enter the deletion list.
    if ($Run.event -ceq 'push' -and $Run.head_branch -ceq 'dev') { return '' }
    if ($Run.event -ceq 'pull_request' -and $Branches[$Run.head_branch] -and
        @($Run.bases | Where-Object { $_ -cne 'dev' }).Count -eq 0) { return '' }
    return 'outside development CI'
}

function Get-RunInventory {
    $identity = Invoke-EditorApi @($api, '--jq', '[.id,.full_name] | @tsv')
    if ("$identity" -cne "$repositoryId`t$repository") { throw 'Unexpected repository. Stopping.' }

    $tags = @(Get-TagCommits)
    $protected = @{}
    foreach ($sha in $tags) { $protected[$sha] = 'tag' }
    $master = Invoke-EditorApi @("$api/branches/master", '--jq', '.commit.sha')
    if ("$master" -cnotmatch '^[0-9a-f]{40}$') { throw 'Missing master commit.' }
    $protected[$master] = 'master'

    # v1.0.0 and v1.1.0 shipped builds from a different commit than the final tag.
    $releaseRuns = @{}
    $releases = Invoke-EditorApi @("$api/releases?per_page=100", '--paginate', '--jq',
        '.[] | {target_commitish,body} | @json')
    foreach ($line in $releases) {
        $release = $line | ConvertFrom-Json
        if ($release.target_commitish -match '^[0-9a-f]{40}$') {
            $protected[$release.target_commitish] = 'release target'
        }
        $pattern = "(?i)https://github\.com/$repository/actions/runs/([1-9][0-9]*)\b"
        foreach ($link in [regex]::Matches([string]$release.body, $pattern)) {
            $releaseRuns[$link.Groups[1].Value] = $true
        }
    }

    # A run's pull_requests array can be empty once the branch has been deleted.
    # Only accept known local PR branches used exclusively for ordinary PRs into dev.
    $branches = [hashtable]::new([StringComparer]::Ordinal)
    $pulls = Invoke-EditorApi @("$api/pulls?state=all&per_page=100", '--paginate', '--jq',
        '.[] | {branch:.head.ref,repo:.head.repo.id,base:.base.ref,sha:.head.sha,merge_commit_sha,title} | @json')
    foreach ($line in $pulls) {
        $pr = $line | ConvertFrom-Json
        if ($pr.repo -ne $repositoryId) { continue }
        if ($pr.base -cne 'dev' -or $pr.branch -match $releaseMarker -or $pr.title -match $releaseMarker) {
            $branches[$pr.branch] = $false
            $protected[$pr.sha] = 'release PR'
            if ($pr.merge_commit_sha) { $protected[$pr.merge_commit_sha] = 'release merge' }
        }
        elseif (-not $branches.ContainsKey($pr.branch)) {
            $branches[$pr.branch] = $true
        }
    }

    $count = Invoke-EditorApi @("$api/actions/runs", '--jq', '.total_count')
    if ("$count" -notmatch '^[0-9]+$') { throw 'Missing run count.' }
    $rows = @(Invoke-EditorApi @("$api/actions/runs?per_page=100", '--paginate', '--jq', ".workflow_runs[] | $fields"))
    if ($rows.Count -ne [long]$count) { throw 'Incomplete or changing run inventory.' }
    $seen = @{}
    $runs = foreach ($line in $rows) {
        $run = $line | ConvertFrom-Json
        $id = [string]$run.id
        if ($id -notmatch '^[1-9][0-9]*$' -or $seen.ContainsKey($id) -or
            $run.repo -ne $repositoryId -or $run.head_sha -cnotmatch '^[0-9a-f]{40}$' -or
            $run.run_attempt -notmatch '^[1-9][0-9]*$' -or -not $run.status) {
            throw 'Invalid or duplicate run record.'
        }
        $seen[$id] = $true
        $keep = if ($releaseRuns[$id]) { 'linked from a release' }
                else { Get-KeepReason $run $protected $branches }
        [pscustomobject]@{ Id = $id; Run = $run; Record = $line; Keep = $keep }
    }
    [pscustomobject]@{ Runs = @($runs | Sort-Object Id); Tags = $tags -join ',' }
}

$snapshot = Get-RunInventory
$targets = @($snapshot.Runs | Where-Object { -not $_.Keep })
$kept = @($snapshot.Runs | Where-Object Keep)
foreach ($entry in $snapshot.Runs) {
    $action = if ($entry.Keep) { "KEEP ($($entry.Keep))" } else { 'CANDIDATE' }
    $run = $entry.Run
    Write-Host "$action | $($entry.Id) | $($run.path) #$($run.run_number) | $($run.event) | $($run.head_branch)"
}
Write-Host "$repository | Runs $($snapshot.Runs.Count) | Keep $($kept.Count) | Candidates $($targets.Count)"
if (-not $Delete) { Write-Host 'Preview only. Nothing deleted.'; return }
if (-not $targets.Count) { return }
if ($snapshot.Runs.Run.status | Where-Object { $_ -cne 'completed' }) {
    throw 'Wait for all runs to finish. Nothing deleted.'
}

Write-Warning "Permanently delete $($targets.Count) candidate runs, including their logs and artifacts."
if ((Read-Host "Type $repository to confirm") -cne $repository) { throw 'Cancelled. Nothing deleted.' }

$current = Get-RunInventory
if ($current.Runs.Count -ne $snapshot.Runs.Count -or $current.Tags -cne $snapshot.Tags -or
    ($current.Runs.Record -join "`n") -cne ($snapshot.Runs.Record -join "`n") -or
    ($current.Runs.Keep -join "`n") -cne ($snapshot.Runs.Keep -join "`n")) {
    throw 'Run inventory or release protection changed. Nothing deleted. Repeat the preview.'
}

$deleted = 0
try {
    foreach ($entry in $targets) {
        $path = "$api/actions/runs/$($entry.Id)"
        # A tag can be published or a run restarted while earlier items are being deleted.
        if ((@(Get-TagCommits) -join ',') -cne $snapshot.Tags -or
            (Invoke-EditorApi @($path, '--jq', $fields)) -cne $entry.Record) {
            throw "Tags or run $($entry.Id) changed. Stopping before deletion."
        }
        Write-Host "[$($deleted + 1)/$($targets.Count)] Deleting run $($entry.Id)"
        Invoke-EditorApi @('--method', 'DELETE', $path, '--silent')
        $deleted++
    }
}
finally { Write-Host "$repository | Deleted $deleted of $($targets.Count) candidates" }

$after = Get-RunInventory
$remaining = @($after.Runs | ForEach-Object { $_.Id })
foreach ($entry in $snapshot.Runs) {
    if (($entry.Id -in $remaining) -ne [bool]$entry.Keep) {
        throw "Unexpected result for run $($entry.Id). Check the inventory."
    }
}
Write-Host "Verified all $($kept.Count) protected runs are still present."
