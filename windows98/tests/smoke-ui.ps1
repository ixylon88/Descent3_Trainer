# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Editor,
    [Parameter(Mandatory)]
    [string]$Fixture
)

$ErrorActionPreference = 'Stop'
$Editor = (Resolve-Path -LiteralPath $Editor).Path
$Fixture = (Resolve-Path -LiteralPath $Fixture).Path

if (-not ('Win32TestUi' -as [type])) {
    Add-Type -Path (Join-Path $PSScriptRoot '../../tests/Win32TestUi.cs')
}

# IDs and page numbers from win98.c.
$openButtonId = 100
$saveButtonId = 101
$tabsId = 106
$energyInputId = 120
$noticesButtonId = 433
$inventoryTab = 4
$draftEnergy = '137'

function Assert-Equal($Expected, $Actual, [string]$Check) {
    if ($Expected -ne $Actual) {
        throw "$Check. Expected '$Expected', got '$Actual'."
    }
}

function Test-CancelClose([System.Diagnostics.Process]$Process, [IntPtr]$MainWindow, [IntPtr]$Energy, [string]$SavePath) {
    $original = (Get-FileHash -LiteralPath $SavePath).Hash
    [Win32TestUi]::SetText($Energy, '129')
    $dirtyTitle = [Win32TestUi]::ReadText($MainWindow)
    Assert-Equal $true ($dirtyTitle.StartsWith('*')) "Changing energy creates a draft before closing"

    Assert-Equal $true ($Process.CloseMainWindow()) "The editor receives the close request"
    [Win32TestUi]::AnswerConfirmation($MainWindow, [Win32TestUi]::No)

    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($MainWindow)) "Declining to discard keeps the editor open"
    Assert-Equal $dirtyTitle ([Win32TestUi]::ReadText($MainWindow)) "Cancelling close preserves the dirty state"
    Assert-Equal '129' ([Win32TestUi]::ReadText($Energy)) "Cancelling close preserves the draft"
    Assert-Equal $true ([Win32TestUi]::IsWindowEnabled($Energy)) "The energy field stays enabled"
    [Win32TestUi]::SetText($Energy, '130')
    Assert-Equal '130' ([Win32TestUi]::ReadText($Energy)) "The draft can still be edited"
    Assert-Equal $original (Get-FileHash -LiteralPath $SavePath).Hash "Cancelling close preserves the saved file"
}

function Test-RejectedSave(
    [IntPtr]$MainWindow, [IntPtr]$Tabs, [IntPtr]$Energy, [IntPtr]$Save,
    [string]$SavePath, [string]$DamagedPath
) {
    $original = (Get-FileHash -LiteralPath $SavePath).Hash
    $damaged = (Get-FileHash -LiteralPath $DamagedPath).Hash
    [Win32TestUi]::SetText($Energy, $draftEnergy)
    $dirtyTitle = [Win32TestUi]::ReadText($MainWindow)
    Assert-Equal $true ($dirtyTitle.StartsWith('*')) "Changing energy creates a draft"
    Assert-Equal $inventoryTab ([Win32TestUi]::SelectTab($Tabs, $inventoryTab)) "Inventory opens before the failed load"

    [Win32TestUi]::ClickButton($MainWindow, $openButtonId)
    $fileDialog = [Win32TestUi]::WaitForDialog($MainWindow, [Win32TestUi]::Ok)
    $fileName = [Win32TestUi]::FileNameInput($fileDialog)
    Assert-Equal $true ($fileName -ne [IntPtr]::Zero) "The Open dialog has a file name field"
    [Win32TestUi]::SetText($fileName, $DamagedPath)
    [Win32TestUi]::ClickButton($fileDialog, [Win32TestUi]::Ok)
    [Win32TestUi]::WaitForDialogToClose($fileDialog)

    [Win32TestUi]::AnswerConfirmation($MainWindow, [Win32TestUi]::Yes)
    [Win32TestUi]::AcknowledgeMessageBox($MainWindow)

    Assert-Equal $inventoryTab ([Win32TestUi]::SelectedTab($Tabs)) "The failed load preserves the current tab"
    Assert-Equal $dirtyTitle ([Win32TestUi]::ReadText($MainWindow)) "The failed load preserves the dirty state"
    Assert-Equal $draftEnergy ([Win32TestUi]::ReadText($Energy)) "The failed load preserves the draft"
    Assert-Equal $true ([Win32TestUi]::IsWindowEnabled($Save)) "The original save remains active"
    Assert-Equal $original (Get-FileHash -LiteralPath $SavePath).Hash "The failed load preserves the saved file"
    Assert-Equal $damaged (Get-FileHash -LiteralPath $DamagedPath).Hash "The damaged file stays untouched"

    [Win32TestUi]::ClickButton($MainWindow, $saveButtonId)
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    while (([Win32TestUi]::ReadText($MainWindow)).StartsWith('*') -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 25
    }
    Assert-Equal $false (([Win32TestUi]::ReadText($MainWindow)).StartsWith('*')) "The draft can still be saved"

    $backups = @(Get-ChildItem -LiteralPath (Split-Path -Parent $SavePath) -Filter 'saveg000.bak-*')
    Assert-Equal 1 $backups.Count "Saving the preserved draft creates one backup"
    Assert-Equal $original (Get-FileHash -LiteralPath $backups[0].FullName).Hash "The backup contains the original bytes"
    Assert-Equal $damaged (Get-FileHash -LiteralPath $DamagedPath).Hash "Saving the draft preserves the damaged file too"
}

function Test-EditorWindow([string]$SavePath, [string]$DamagedPath, [string]$ExpectedEnergy) {
    $playerTab = 0
    $reviewTab = 6
    $helpTab = 7
    $modTab = 8
    $hasSave = [bool]$SavePath
    $start = @{
        FilePath = $Editor
        WorkingDirectory = Split-Path -Parent $Editor
        PassThru = $true
    }
    if ($hasSave) {
        $start.ArgumentList = '"' + $SavePath + '"'
    }

    $process = Start-Process @start
    try {
        if (-not $process.WaitForInputIdle(10000)) {
            throw "The Win98 editor did not reach its message loop."
        }
        $process.Refresh()
        $mainWindow = $process.MainWindowHandle
        Assert-Equal $true ($mainWindow -ne [IntPtr]::Zero) "Editor opens its main window"

        $tabs = [Win32TestUi]::GetDlgItem($mainWindow, $tabsId)
        $save = [Win32TestUi]::GetDlgItem($mainWindow, $saveButtonId)
        $energy = [Win32TestUi]::GetDlgItem($mainWindow, $energyInputId)
        Assert-Equal $true ($tabs -ne [IntPtr]::Zero -and $save -ne [IntPtr]::Zero -and $energy -ne [IntPtr]::Zero) "Main controls are present"
        Assert-Equal 9 ([Win32TestUi]::TabCount($tabs)) "Tab count"
        Assert-Equal $hasSave ([Win32TestUi]::IsWindowEnabled($save)) "Save is enabled only with a loaded game"

        if ($hasSave) {
            Assert-Equal $playerTab ([Win32TestUi]::SelectedTab($tabs)) "First save opens Player"
            foreach ($page in ((1..$modTab) + $playerTab)) {
                Assert-Equal $page ([Win32TestUi]::SelectTab($tabs, $page)) "Tab $page accepts selection after loading"
                Assert-Equal ($page -eq $playerTab) ([Win32TestUi]::IsWindowVisible($energy)) "Player input follows the selected tab"
                if ($page -eq $inventoryTab) {
                    $note = [Win32TestUi]::GetDlgItem($mainWindow, 461)
                    Assert-Equal $false ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($mainWindow, 321))) "Go Wingnut is locked without a definition"
                    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($note)) "Go Wingnut lock reason is visible"
                    Assert-Equal $true ([Win32TestUi]::ReadText($note).Contains('No definition')) "Go Wingnut lock reason names the missing definition"
                }
                if ($page -eq 5) {
                    $note = [Win32TestUi]::GetDlgItem($mainWindow, 462)
                    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($note)) "Guide-Bot explanation is visible"
                    Assert-Equal $true ([Win32TestUi]::ReadText($note).Contains('preserved')) "Guide-Bot explanation describes preservation"
                }
            }
            if ($DamagedPath) {
                Test-CancelClose $process $mainWindow $energy $SavePath
                Test-RejectedSave $mainWindow $tabs $energy $save $SavePath $DamagedPath
            }
            if ($ExpectedEnergy) {
                Assert-Equal $ExpectedEnergy ([Win32TestUi]::ReadText($energy)) "The reopened save shows the preserved edit"
            }
        } else {
            Assert-Equal $helpTab ([Win32TestUi]::SelectedTab($tabs)) "An empty editor opens Help"
            $levelChange = [Win32TestUi]::FindWindowEx($mainWindow, [IntPtr]::Zero, 'Button', 'Values when changing levels')
            $notices = [Win32TestUi]::GetDlgItem($mainWindow, $noticesButtonId)
            Assert-Equal $true ([Win32TestUi]::IsWindowVisible($levelChange)) "Help shows the level-change section"
            Assert-Equal $true ([Win32TestUi]::IsWindowVisible($notices)) "Help offers the bundled notices"
            foreach ($file in @('HINWEIS.txt', 'NOTICE.txt')) {
                Assert-Equal $true (Test-Path -LiteralPath (Join-Path $start.WorkingDirectory $file) -PathType Leaf) "The package includes $file"
            }
            foreach ($page in ($playerTab..($reviewTab - 1))) {
                Assert-Equal $helpTab ([Win32TestUi]::SelectTab($tabs, $page)) "Tab $page stays disabled before loading"
            }
            foreach ($page in @($reviewTab, $modTab, $helpTab)) {
                Assert-Equal $page ([Win32TestUi]::SelectTab($tabs, $page)) "Tab $page is available before loading"
                if ($page -eq $modTab) {
                    $soundOption = [IntPtr]::Zero
                    foreach ($ship in 1..4) {
                        $soundOption = [Win32TestUi]::FindWindowEx($mainWindow, $soundOption, 'Button', 'Secondary sound')
                        Assert-Equal $true ([Win32TestUi]::IsWindowVisible($soundOption)) "Ship $ship has a firing sound option"
                        Assert-Equal $true ([Win32TestUi]::IsChecked($soundOption)) "Ship $ship defaults to the secondary firing sound"
                    }
                }
            }
            Assert-Equal $false ([Win32TestUi]::IsWindowVisible($energy)) "Player input is hidden before loading"
        }

        if (-not $process.CloseMainWindow() -or -not $process.WaitForExit(3000)) {
            throw "The Win98 editor did not close normally."
        }
        Assert-Equal 0 $process.ExitCode "Editor exit code"
    } finally {
        if (-not $process.HasExited) {
            $process.Kill()
            $process.WaitForExit(3000) | Out-Null
        }
        $process.Dispose()
    }
}

$testFolder = Join-Path ([IO.Path]::GetTempPath()) ('d3-win98-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($testFolder) | Out-Null
try {
    $savePath = Join-Path $testFolder 'saveg000'
    $damagedPath = Join-Path $testFolder 'saveg001'
    Copy-Item -LiteralPath $Fixture -Destination $savePath
    $original = [IO.File]::ReadAllBytes($savePath)
    [IO.File]::WriteAllBytes($damagedPath, [byte[]]($original[0..63]))

    Test-EditorWindow
    Test-EditorWindow -SavePath $savePath -DamagedPath $damagedPath
    Test-EditorWindow -SavePath $savePath -ExpectedEnergy $draftEnergy
    Write-Host 'Win98 startup, close cancellation, damaged-save rejection, and recovery checks passed.'
} finally {
    Remove-Item -LiteralPath $testFolder -Recurse -Force
}
