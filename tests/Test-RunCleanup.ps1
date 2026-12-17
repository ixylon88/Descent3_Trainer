# SPDX-License-Identifier: GPL-3.0-or-later
# Offline only. Replace gh and Read-Host in the child script's parent scope.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$cleanup = Join-Path $PSScriptRoot '../scripts/Clear-Descent3Runs.ps1'
$repoName = 'ixylon88/Descent3_Trainer'
$root = "repos/$repoName"

function New-TestRun {
    param([int]$Number, [string]$Branch = 'dev', [string]$Event = 'push')
    $legacy = ($Number % 2) -eq 0
    [ordered]@{
        id = 49000000000L + $Number
        run_number = $Number
        run_attempt = 1
        status = 'completed'
        event = $Event
        head_branch = $Branch
        head_sha = $Number.ToString('x40')
        display_title = 'Editor tests'
        workflow_id = if ($legacy) { 417913251 } else { 417913249 }
        path = if ($legacy) { '.github/workflows/windows98.yml' } else { '.github/workflows/windows10.yml' }
        repo = 1444481362
        source = 1444481362
        bases = @()
    }
}

function Read-Host {
    $state.prompts++
    if ($scenario -eq 'cancel') { return 'wrong' }
    return $repoName
}

function gh {
    $global:LASTEXITCODE = 0
    if (($args[0..2] -join ' ') -cne 'api --hostname github.com') { throw 'Wrong host' }
    $path = $args[3]
    if ($path -like '*per_page*' -and $args -notcontains '--paginate') { throw 'Missing pagination' }
    if ($path -eq $root) {
        if ($scenario -eq 'wrong repository') { return "1`t$repoName" }
        return "1444481362`t$repoName"
    }
    if ($path -eq "$root/branches/master") { return (212).ToString('x40') }
    if ($path -eq "$root/releases?per_page=100") {
        $linked = if ($scenario -eq 'new release' -and $state.reads -eq 1) { '49000000001' } else { '49000000217' }
        return (@{ target_commitish=(218).ToString('x40'); body="[CI](https://github.com/$repoName/actions/runs/$linked)" } |
            ConvertTo-Json -Compress)
    }
    if ($path -eq "$root/tags?per_page=100") {
        $state.tagReads++
        (205).ToString('x40')
        if ($scenario -eq 'new tag' -and $state.tagReads -gt 2) { (1).ToString('x40') }
        return
    }
    if ($path -eq "$root/pulls?state=all&per_page=100") {
        foreach ($branch in 'feature/ui', 'prepare/v1.2.0', 'ship-it', 'reused') {
            @{ repo=1444481362; branch=$branch; base='dev'; title='Editor'; sha=('a' * 40); merge_commit_sha=$null } |
                ConvertTo-Json -Compress
        }
        foreach ($branch in 'ship-it', 'reused') {
            @{ repo=1444481362; branch=$branch; base='master'; title='Editor'; sha=('b' * 40); merge_commit_sha=('c' * 40) } |
                ConvertTo-Json -Compress
        }
        return
    }
    if ($path -eq "$root/actions/runs") { return $state.runs.Count }
    if ($path -eq "$root/actions/runs?per_page=100") {
        $state.reads++
        if ($scenario -eq 'rerun' -and $state.reads -eq 2) { $state.runs[0].run_attempt++ }
        if ($scenario -eq 'short page') { return }
        foreach ($item in $state.runs) { $item | ConvertTo-Json -Compress }
        return
    }
    if ($path -match "^$root/actions/runs/([0-9]+)$") {
        $number = [long]$Matches[1]
        $item = $state.runs | Where-Object { $_.id -eq $number }
        if ($scenario -eq 'late restart') { $item.status = 'queued' }
        $state.checked = $number
        return ($item | ConvertTo-Json -Compress)
    }
    if ($path -ne '--method' -or $args[4] -ne 'DELETE' -or $args[6] -ne '--silent' -or
        $args[5] -notmatch "^$root/actions/runs/([0-9]+)$") { throw 'Unexpected API request' }
    $number = [long]$Matches[1]
    $state.requests++
    if ($state.prompts -ne 1 -or $state.reads -ne 2 -or $state.checked -ne $number -or
        $number -notin $state.allowed) { throw "Unexpected deletion of $number" }
    if ($scenario -eq 'denied') { $global:LASTEXITCODE = 1; return }
    if ($scenario -ne 'still present') {
        $state.runs = @($state.runs | Where-Object { $_.id -ne $number })
    }
}

$cases = 'preview','cancel','wrong repository','active','short page','duplicate','rerun',
    'new tag','new release','late restart','denied','still present','empty','protected only','mixed','many'
$savedPath = $env:PATH
try {
    $env:PATH = ''
    foreach ($scenario in $cases) {
        $state = @{ runs=@(New-TestRun 1); reads=0; tagReads=0; prompts=0; requests=0; checked=0 }
        if ($scenario -eq 'many') { $state.runs = @(1..101 | ForEach-Object { New-TestRun $_ }) }
        if ($scenario -eq 'active') { $state.runs += New-TestRun 2; $state.runs[1].status = 'in_progress' }
        if ($scenario -eq 'duplicate') { $state.runs += New-TestRun 1 }
        if ($scenario -in 'empty','protected only') { $state.runs = @() }
        if ($scenario -eq 'mixed') { $state.runs += New-TestRun 2 'feature/ui' 'pull_request' }
        $state.allowed = @($state.runs | ForEach-Object { $_.id })
        if ($scenario -in 'mixed','protected only') {
            $state.runs += @(
                New-TestRun 201 'master' 'workflow_dispatch'
                New-TestRun 202 'dev' 'workflow_dispatch'
                New-TestRun 203 'release/v1.2.0' 'pull_request'
                New-TestRun 204 'prepare/v1.2.0' 'pull_request'
                New-TestRun 205
                New-TestRun 206 'v1.1.0' 'push'
                New-TestRun 207 'ship-it' 'pull_request'
                New-TestRun 208 'reused' 'pull_request'
                New-TestRun 209 'unknown' 'pull_request'
                New-TestRun 210 'dev' 'release'
                New-TestRun 211 'master'
                New-TestRun 212
                New-TestRun 217
                New-TestRun 218
            )
            $custom = New-TestRun 213
            $custom.display_title = 'Prepare v1.2.0 for Windows'
            $state.runs += $custom
            $custom = New-TestRun 214
            $custom.workflow_id = 999
            $state.runs += $custom
            $custom = New-TestRun 215 'feature/ui' 'pull_request'
            $custom.bases = @('master')
            $state.runs += $custom
            $custom = New-TestRun 216
            $custom.source = 42
            $state.runs += $custom
        }
        $before = $state.runs.Count
        $failure = $null
        try { & $cleanup -Delete:($scenario -ne 'preview') 6>$null 3>$null }
        catch { $failure = $_.Exception.Message }
        $success = $scenario -in 'preview','empty','protected only','mixed','many'
        if ($success -ne ($null -eq $failure)) { throw "Unexpected outcome for $scenario ($failure)" }
        $removed = if ($scenario -in 'mixed','many') { $state.allowed.Count } else { 0 }
        $requests = if ($scenario -in 'denied','still present') { 1 } else { $removed }
        if ($state.requests -ne $requests -or $state.runs.Count -ne ($before - $removed)) {
            throw "Wrong number of deletions in $scenario"
        }
        if ($scenario -in 'preview','empty','protected only' -and $state.prompts) {
            throw "Unexpected confirmation in $scenario"
        }
    }
}
finally { $env:PATH = $savedPath }
Write-Host "PASS - $($cases.Count) offline cleanup scenarios"
