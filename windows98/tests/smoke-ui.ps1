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

function Test-PlayerNumbers([IntPtr]$MainWindow, [IntPtr]$Tabs) {
    $energy = [Win32TestUi]::GetDlgItem($MainWindow, 120)
    $shields = [Win32TestUi]::GetDlgItem($MainWindow, 121)
    $afterburner = [Win32TestUi]::GetDlgItem($MainWindow, 122)
    $warning = [Win32TestUi]::GetDlgItem($MainWindow, 449)
    Assert-Equal '100.125' ([Win32TestUi]::ReadText($energy)) 'English displays the stored energy with a point'
    [Win32TestUi]::SetText($energy, '0,01')
    [Win32TestUi]::SetText($shields, '0,0.1')
    [Win32TestUi]::SetText($afterburner, '1000001')
    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($warning)) 'Player warning appears while typing'
    Assert-Equal $true ([Win32TestUi]::ReadText($warning).Contains('Shields')) 'The first invalid player field is named'
    [Win32TestUi]::SelectTab($Tabs, 1) | Out-Null
    Assert-Equal $false ([Win32TestUi]::IsWindowVisible($warning)) 'Player warning stays on its own tab'
    [Win32TestUi]::SelectTab($Tabs, 0) | Out-Null
    [Win32TestUi]::SetText($shields, '0.01')
    Assert-Equal $true ([Win32TestUi]::ReadText($warning).Contains('Afterburner')) 'The remaining error is named'
    [Win32TestUi]::SetText($afterburner, '0,01')
    Assert-Equal $false ([Win32TestUi]::IsWindowVisible($warning)) 'Corrections in either format clear the warning'
    [Win32TestUi]::ClickButton($MainWindow, 103)
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    while (([Win32TestUi]::ReadText($MainWindow)).StartsWith('*') -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 25
    }
    Assert-Equal '100.125' ([Win32TestUi]::ReadText($energy)) 'Reset restores the original energy'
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

function Select-Folder([IntPtr]$Owner, [string]$Folder, [int]$Answer = 1, [string]$Expected) {
    $picker = [Win32TestUi]::WaitForDialog($Owner, $Answer)
    $path = [Win32TestUi]::FindWindowEx($picker, [IntPtr]::Zero, 'Edit', $null)
    Assert-Equal $true ($path -ne [IntPtr]::Zero) 'The folder picker accepts a typed path'
    if ($Expected) {
        Assert-Equal $Expected ([Win32TestUi]::ReadText($path)) 'The picker preselects the complete folder path'
    }
    if ($Folder) { [Win32TestUi]::SetText($path, $Folder) }
    [Win32TestUi]::ClickButton($picker, $Answer)
    [Win32TestUi]::WaitForDialogToClose($picker)
}

function Test-BackupFolder([IntPtr]$MainWindow, [bool]$Reopen) {
    Write-Host "Backup-only folder, new process = $Reopen"
    [Win32TestUi]::ClickButton($MainWindow, 107)
    if ($Reopen) {
        # Accept the preselected directory in a new process without entering a path.
        Select-Folder $MainWindow -Expected $backupFolder
    } else {
        Select-Folder $MainWindow $backupFolder
    }
    $manager = [Win32TestUi]::WaitForDialog($MainWindow, 605)
    $location = [Win32TestUi]::GetDlgItem($manager, 601)
    $open = [Win32TestUi]::GetDlgItem($manager, 607)
    Assert-Equal 'Open' ([Win32TestUi]::ReadText($open)) 'Open is beside Close in the save manager'
    Assert-Equal $false ([Win32TestUi]::IsWindowEnabled($open)) 'Open needs a selection'
    Assert-Equal ($backupFolder + '\') ([Win32TestUi]::ReadText($location)) 'The manager opens the chosen backup folder'
    [Win32TestUi]::SelectListItem($manager, 603, 0)
    Assert-Equal 'Restore' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($manager, 604))) 'The only file is a backup'
    if ($Reopen) {
        [Win32TestUi]::ClickButton($manager, 604)
        [Win32TestUi]::AnswerConfirmation($manager, [Win32TestUi]::Yes)
    } else {
        [Win32TestUi]::ClickButton($manager, 602)
        Select-Folder $manager $testFolder 2 -Expected $backupFolder
        Assert-Equal ($backupFolder + '\') ([Win32TestUi]::ReadText($location)) 'Cancel keeps the current view'
        [Win32TestUi]::ClickButton($manager, 607)
        [Win32TestUi]::WaitForDialogToClose($manager)
        $backup = Join-Path $backupFolder 'saveg007.bak-20261024-203000-123-a1b2c3'
        Assert-Equal (Get-FileHash -LiteralPath $Fixture).Hash (Get-FileHash -LiteralPath $backup).Hash 'Opening preserves the backup'
        Assert-Equal $false (Test-Path -LiteralPath (Join-Path $backupFolder 'saveg007')) 'Open never restores the backup'
        Assert-Equal $false ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($MainWindow, 101))) 'Cannot overwrite an inspected backup'
        Assert-Equal $true ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($MainWindow, 102))) 'Save copy is available for a backup'
        return
    }
    [Win32TestUi]::ClickButton($manager, 2)
    [Win32TestUi]::WaitForDialogToClose($manager)
    if ($Reopen) {
        $restored = Join-Path $backupFolder 'saveg007'
        Assert-Equal (Get-FileHash -LiteralPath $Fixture).Hash (Get-FileHash -LiteralPath $restored).Hash 'Restore loads the only backup'
        Assert-Equal $true ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($MainWindow, 111)).Contains('fixture.mn3')) 'The restored slot shows its custom mission'
        Assert-Equal $true ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($MainWindow, $saveButtonId))) 'Restored slot is open'
    }
}

function Test-SaveManager([IntPtr]$MainWindow, [string]$SavePath) {
    $original = (Get-FileHash -LiteralPath $SavePath).Hash
    [Win32TestUi]::ClickButton($MainWindow, 107)
    $manager = [Win32TestUi]::WaitForDialog($MainWindow, 605)
    Assert-Equal ((Split-Path -Parent $SavePath) + '\') ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($manager, 601))) 'The open slot takes priority over folder history'
    $action = [Win32TestUi]::GetDlgItem($manager, 604)
    Assert-Equal $false ([Win32TestUi]::IsWindowEnabled($action)) "Managing files requires a selection"
    foreach ($answer in @([Win32TestUi]::No, [Win32TestUi]::Yes)) {
        [Win32TestUi]::SelectListItem($manager, 603, 0)
        Assert-Equal 'Deactivate' ([Win32TestUi]::ReadText($action)) "An active slot can be deactivated"
        [Win32TestUi]::ClickButton($manager, 604)
        [Win32TestUi]::AnswerConfirmation($manager, $answer)
        if ($answer -eq [Win32TestUi]::No) {
            Assert-Equal $original (Get-FileHash -LiteralPath $SavePath).Hash "Declining keeps the active slot"
        }
    }
    [Win32TestUi]::SelectListItem($manager, 603, 0)
    Assert-Equal 'Restore' ([Win32TestUi]::ReadText($action)) "An inactive slot can be restored"
    Assert-Equal $false (Test-Path -LiteralPath $SavePath) "Deactivation releases the slot name"
    [Win32TestUi]::ClickButton($manager, 604)
    [Win32TestUi]::AnswerConfirmation($manager, [Win32TestUi]::Yes)
    [Win32TestUi]::ClickButton($manager, 2)
    [Win32TestUi]::WaitForDialogToClose($manager)
    Assert-Equal $original (Get-FileHash -LiteralPath $SavePath).Hash "Restore preserves the original slot bytes"
    Assert-Equal $true ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($MainWindow, $saveButtonId))) "Restored slot reloads"
}

function Test-OpenFromList([IntPtr]$MainWindow, [string]$SavePath) {
    $sibling = Join-Path (Split-Path -Parent $SavePath) 'saveg002'
    Copy-Item -LiteralPath $Fixture -Destination $sibling
    $energy = [Win32TestUi]::GetDlgItem($MainWindow, $energyInputId)
    $name = [Win32TestUi]::GetDlgItem($MainWindow, 110)
    [Win32TestUi]::SetText($energy, '137')
    [Win32TestUi]::ClickButton($MainWindow, 107)
    $manager = [Win32TestUi]::WaitForDialog($MainWindow, 605)
    [Win32TestUi]::SelectListItem($manager, 603, 1)
    [Win32TestUi]::ClickButton($manager, 607)
    [Win32TestUi]::AnswerConfirmation($manager, [Win32TestUi]::No)
    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($manager)) 'Declining to discard keeps the manager open'
    [Win32TestUi]::ClickButton($manager, 607)
    [Win32TestUi]::AnswerConfirmation($manager, [Win32TestUi]::Yes)
    [Win32TestUi]::AcknowledgeMessageBox($manager)
    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($manager)) 'A damaged save leaves the list open'
    Assert-Equal '137' ([Win32TestUi]::ReadText($energy)) 'Failed open preserves pending edits'
    Assert-Equal 'saveg000' ([Win32TestUi]::ReadText($name)) 'The current slot stays loaded'
    [Win32TestUi]::DoubleClickListItem($manager, 603, 2)
    [Win32TestUi]::AnswerConfirmation($manager, [Win32TestUi]::Yes)
    [Win32TestUi]::WaitForDialogToClose($manager)
    Assert-Equal 'saveg002' ([Win32TestUi]::ReadText($name)) 'Double click opens the selected slot'
    [Win32TestUi]::ClickButton($MainWindow, 107)
    $manager = [Win32TestUi]::WaitForDialog($MainWindow, 605)
    [Win32TestUi]::SelectListItem($manager, 603, 0)
    [Win32TestUi]::ClickButton($manager, 607)
    [Win32TestUi]::WaitForDialogToClose($manager)
    Assert-Equal 'saveg000' ([Win32TestUi]::ReadText($name)) 'Open returns to the original slot'
}

function Test-LimitsFolder([IntPtr]$MainWindow, [IntPtr]$Tabs) {
    # Only the remembered game directory can resolve this relative mission path.
    [IO.Directory]::CreateDirectory($missionFolder) | Out-Null
    Copy-Item -LiteralPath (Join-Path $testFolder 'd3.hog') -Destination (Join-Path $missionFolder 'merc.mn3')
    [Win32TestUi]::ClickButton($MainWindow, 104)
    $dialog = [Win32TestUi]::WaitForDialog($MainWindow, 1)
    [Win32TestUi]::SetText([Win32TestUi]::FileNameInput($dialog), 'missions\merc.mn3')
    [Win32TestUi]::ClickButton($dialog, 1)
    [Win32TestUi]::WaitForDialogToClose($dialog)

    [Win32TestUi]::SelectTab($Tabs, 8) | Out-Null
    Assert-Equal '-' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($MainWindow, 109))) 'A mission does not activate a mod destination'
    [Win32TestUi]::ClickButton($MainWindow, 440)
    Select-Folder $MainWindow -Answer 2 -Expected $missionFolder
    [Win32TestUi]::ClickButton($MainWindow, 104)
    [Win32TestUi]::AnswerConfirmation($MainWindow, 2)
    $history = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($historyKey)
    try {
        Assert-Equal $missionFolder $history.GetValue('GameData') 'Cancel keeps the shared game data location'
        Assert-Equal $testFolder $history.GetValue('Game') 'The installation stays available as a fallback'
        Assert-Equal $backupFolder $history.GetValue('Saves') 'Loading limits leaves the save history alone'
    } finally { $history.Close() }
}

function Select-ModGameFolder([IntPtr]$MainWindow, [string]$Folder) {
    [Win32TestUi]::ClickButton($MainWindow, 440)
    Select-Folder $MainWindow $Folder

    # The picker closes before the editor has loaded the ship settings.
    $magnum = [Win32TestUi]::GetDlgItem($MainWindow, 452)
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    while (-not [Win32TestUi]::IsWindowEnabled($magnum) -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 25
    }
    Assert-Equal $true ([Win32TestUi]::IsWindowEnabled($magnum)) 'The game folder enables the Magnum editor'
}

function Test-ShipDialog([IntPtr]$MainWindow, [string]$Folder) {
    foreach ($ship in 0..3) {
        $edit = [Win32TestUi]::GetDlgItem($MainWindow, 450 + $ship)
        Assert-Equal $true ([Win32TestUi]::IsWindowVisible($edit)) "Ship $ship has an edit button"
        Assert-Equal 'Edit ship...' ([Win32TestUi]::ReadText($edit)) "The button explains its action"
        Assert-Equal $false ([Win32TestUi]::IsWindowEnabled($edit)) "The game folder is required"
    }

    # A one-entry HOG2 archive containing only our synthetic Table.gam.
    $archive = Join-Path $Folder 'd3.hog'
    Expand-Archive -LiteralPath (Join-Path $PSScriptRoot '../../tests/fixtures/salvos.zip') -DestinationPath $Folder
    $table = [IO.File]::ReadAllBytes((Join-Path $Folder 'salvos-primary-base.gam'))
    $header = [byte[]]::new(116)
    [Text.Encoding]::ASCII.GetBytes('HOG2').CopyTo($header, 0)
    $header[4] = 1
    $header[8] = 116
    [Text.Encoding]::ASCII.GetBytes('Table.gam').CopyTo($header, 68)
    [BitConverter]::GetBytes([int]$table.Length).CopyTo($header, 108)
    [IO.File]::WriteAllBytes($archive, [byte[]]($header + $table))
    $original = (Get-FileHash -LiteralPath $archive).Hash
    Select-ModGameFolder $MainWindow $Folder
    Assert-Equal $true ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($MainWindow, 109)) -notin @('', '-')) 'Game folder shown without a save'
    Assert-Equal '-' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($MainWindow, 108))) 'The game folder does not imply a save folder'
    $summary = [Win32TestUi]::GetDlgItem($MainWindow, 456)
    foreach ($answer in @(2, 1)) {
        [Win32TestUi]::ClickButton($MainWindow, 452)
        $dialog = [Win32TestUi]::WaitForDialog($MainWindow, [Win32TestUi]::Ok)
        Assert-Equal 'Magnum-AHT' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($dialog, 501))) 'Editor identifies the ship'
        $sound = [Win32TestUi]::GetDlgItem($dialog, 508)
        Assert-Equal $true ([Win32TestUi]::IsChecked($sound)) 'Secondary sound is preselected'
        Assert-Equal $false ([Win32TestUi]::IsWindowEnabled($sound)) 'Sound is disabled without a Laser replacement'
        [Win32TestUi]::SelectComboItem($dialog, 506, 2)
        Assert-Equal $true ([Win32TestUi]::IsWindowEnabled($sound)) 'Selecting Homing enables the sound option'
        Assert-Equal 'Sound-11-0' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($dialog, 509))) 'Homing sound preview'
        $primaryLabels = foreach ($id in 510, 516, 520, 525, 530, 535, 540) {
            [Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($dialog, $id)) -replace ' (?:\(built in\)|- .*)$', ''
        }
        Assert-Equal 'Twin Vauss, Microwave Cannon, Plasma, Triple Fusion, Super Laser, Triple Napalm, Triple Omega' ($primaryLabels -join ', ') 'Primary weapon order'
        Assert-Equal $false ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($dialog, 525))) 'Magnum Fusion is built in'
        Assert-Equal $true ([Win32TestUi]::IsChecked([Win32TestUi]::GetDlgItem($dialog, 525))) 'Triple Fusion is selected'
        [Win32TestUi]::SelectComboItem($dialog, 517, 2)
        $cycle = [Win32TestUi]::GetDlgItem($dialog, 518)
        $hint = [Win32TestUi]::GetDlgItem($dialog, 504)
        $regularHint = [Win32TestUi]::ReadText($hint)
        Assert-Equal '0.25' ([Win32TestUi]::ReadText($cycle)) 'Phoenix cycle energy'
        [Win32TestUi]::SetText($cycle, '0,0.1')
        Assert-Equal $true (([Win32TestUi]::ReadText($hint)) -like '*Microwave*0.01*') 'The warning identifies the invalid energy cost'
        [Win32TestUi]::SetText($cycle, '0,01')
        Assert-Equal $regularHint ([Win32TestUi]::ReadText($hint)) 'A decimal comma clears the warning in English'
        [Win32TestUi]::SetText($cycle, '-1')
        [Win32TestUi]::SelectComboItem($dialog, 517, 0)
        Assert-Equal $false ([Win32TestUi]::IsWindowEnabled($cycle)) 'Original cycle keeps its cost'
        Assert-Equal $regularHint ([Win32TestUi]::ReadText($hint)) 'Inactive costs do not raise warnings'
        [Win32TestUi]::SelectComboItem($dialog, 547, 2)
        $ammo = [Win32TestUi]::GetDlgItem($dialog, 548)
        Assert-Equal '4' ([Win32TestUi]::ReadText($ammo)) 'Four-shot default cost'
        [Win32TestUi]::SetText($ammo, '0.01')
        Assert-Equal $true (([Win32TestUi]::ReadText($hint)) -like '*Concussion*65535*') 'Ammo must still be a whole number'
        [Win32TestUi]::SetText($ammo, '4')
        Assert-Equal $regularHint ([Win32TestUi]::ReadText($hint)) 'Correcting the ammo cost restores the hint'
        [Win32TestUi]::ClickButton($dialog, 507)
        [Win32TestUi]::ClickButton($dialog, $answer)
        [Win32TestUi]::WaitForDialogToClose($dialog)
        $expected = if ($answer -eq 2) { 'No changes' } else { 'Laser > Homing Missile · Quad · Secondary sound · 4 × Concussion Missile' }
        Assert-Equal $expected ([Win32TestUi]::ReadText($summary)) 'Cancel and OK affect the entire ship draft'
    }
    Assert-Equal 'No changes' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($MainWindow, 454))) 'Other ships stay unchanged'
    Assert-Equal $original (Get-FileHash -LiteralPath $archive).Hash 'The game archive is unchanged'
    Assert-Equal $false (Test-Path -LiteralPath (Join-Path $Folder 'extra.gam')) 'OK does not install the mod'

    $modPath = Join-Path $Folder 'extra.gam'
    $uninstall = [Win32TestUi]::GetDlgItem($MainWindow, 446)
    Assert-Equal $false ([Win32TestUi]::IsWindowEnabled($uninstall)) 'No loose mod to uninstall'
    $laser = [Win32TestUi]::GetDlgItem($MainWindow, 448)
    $warning = [Win32TestUi]::GetDlgItem($MainWindow, 449)
    [Win32TestUi]::SetText($laser, '0.0,1')
    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($warning)) 'Mixed separators raise a warning before installation'
    Assert-Equal $true (([Win32TestUi]::ReadText($warning)) -like '*Laser energy*0.01*') 'The warning identifies the field and gives an example'
    [Win32TestUi]::SetText($laser, '0.01')
    Assert-Equal $false ([Win32TestUi]::IsWindowVisible($warning)) 'A decimal point clears the warning'
    [Win32TestUi]::SetText($laser, '0')
    Assert-Equal $true ([Win32TestUi]::IsWindowVisible($warning)) 'A Laser replacement needs a positive cost'
    [Win32TestUi]::SetText($laser, '0,01')
    Assert-Equal $false ([Win32TestUi]::IsWindowVisible($warning)) 'A decimal comma clears the warning'
    [Win32TestUi]::ClickButton($MainWindow, 444)
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    while (-not [Win32TestUi]::IsWindowEnabled($uninstall) -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 25
    }
    $installed = (Get-FileHash -LiteralPath $modPath).Hash
    Assert-Equal '0.01' ([Win32TestUi]::ReadText($laser)) 'Installed Laser energy reopens with a decimal point in English'
    [Win32TestUi]::ClickButton($MainWindow, 446)
    [Win32TestUi]::AnswerConfirmation($MainWindow, [Win32TestUi]::Yes)
    [Win32TestUi]::ClickButton($MainWindow, 447)
    $manager = [Win32TestUi]::WaitForDialog($MainWindow, 605)
    Assert-Equal $false (Test-Path -LiteralPath $modPath) 'Uninstall frees the mod destination'
    Assert-Equal $false ([Win32TestUi]::IsWindowVisible([Win32TestUi]::GetDlgItem($manager, 607))) 'The mod manager has no Open action'
    [Win32TestUi]::SelectListItem($manager, 603, 0)
    Assert-Equal 'Restore' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($manager, 604))) 'The manager offers the preserved mod'
    [Win32TestUi]::ClickButton($manager, 604)
    [Win32TestUi]::AnswerConfirmation($manager, [Win32TestUi]::Yes)
    [Win32TestUi]::ClickButton($manager, 2)
    [Win32TestUi]::WaitForDialogToClose($manager)
    Assert-Equal $installed (Get-FileHash -LiteralPath $modPath).Hash 'Mod restore preserves the installed bytes'
    Assert-Equal $original (Get-FileHash -LiteralPath $archive).Hash 'Mod management preserves the archive'

    # Change the file outside the editor. Returning to the tab rechecks only the target.
    $tabs = [Win32TestUi]::GetDlgItem($MainWindow, $tabsId)
    $valid = [IO.File]::ReadAllBytes($modPath)
    try {
        [IO.File]::WriteAllBytes($modPath, [byte[]](1, 2, 3))
        [Win32TestUi]::SelectTab($tabs, 7) | Out-Null
        [Win32TestUi]::SelectTab($tabs, 8) | Out-Null
        Assert-Equal $false ([Win32TestUi]::IsWindowEnabled($uninstall)) 'A damaged mod disables uninstall'
        [Win32TestUi]::ClickButton($MainWindow, 447)
        $manager = [Win32TestUi]::WaitForDialog($MainWindow, 605)
        [Win32TestUi]::SelectListItem($manager, 603, 0)
        Assert-Equal $false ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($manager, 604))) 'The manager also rejects a damaged active mod'
        [Win32TestUi]::ClickButton($manager, 2)
        [Win32TestUi]::WaitForDialogToClose($manager)
        Assert-Equal 3 ([IO.File]::ReadAllBytes($modPath).Length) 'The damaged file stays in place'
    } finally {
        [IO.File]::WriteAllBytes($modPath, $valid)
    }

}

function Test-EditorWindow([string]$SavePath, [string]$DamagedPath, [string]$ExpectedEnergy, [switch]$ReopenBackups) {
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
        Assert-Equal 'Manage...' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($mainWindow, 107))) 'Short save manager caption'
        Assert-Equal 18 ([Win32TestUi]::HeaderToolCount($mainWindow)) 'Seven button tools, seven parent rectangles and four summary fields'
        Assert-Equal $hasSave ([Win32TestUi]::IsWindowEnabled($save)) "Save is enabled only with a loaded game"

        if ($hasSave) {
            Assert-Equal $playerTab ([Win32TestUi]::SelectedTab($tabs)) "First save opens Player"
            Assert-Equal $true ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($mainWindow, 111)).Contains('merc.mn3')) 'Saved mission name survives edits without mission data'
            Assert-Equal (Split-Path -Leaf $SavePath) ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($mainWindow, 110))) 'The slot name stays visible'
            Assert-Equal $true ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($mainWindow, 108)) -notin @('', '-')) 'The save folder is shown separately'
            Assert-Equal '-' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($mainWindow, 109))) 'A save does not select a game installation'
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
                Test-PlayerNumbers $mainWindow $tabs
                [Win32TestUi]::SelectTab($tabs, $modTab) | Out-Null
                [Win32TestUi]::ClickButton($mainWindow, 440)
                Select-Folder $mainWindow -Answer 2 -Expected $missionFolder
                [Win32TestUi]::SelectTab($tabs, $playerTab) | Out-Null
                Test-SaveManager $mainWindow $SavePath
                Test-OpenFromList $mainWindow $SavePath
                Test-CancelClose $process $mainWindow $energy $SavePath
                Test-RejectedSave $mainWindow $tabs $energy $save $SavePath $DamagedPath
            }
            if ($ExpectedEnergy) {
                Assert-Equal $ExpectedEnergy ([Win32TestUi]::ReadText($energy)) "The reopened save shows the preserved edit"
                if ($captureGallery) {
                    . (Join-Path $PSScriptRoot 'gallery.ps1')
                    Export-EditorGallery $mainWindow $tabs $testFolder $Fixture
                }
            }
        } elseif ($ReopenBackups) {
            Assert-Equal $modTab ([Win32TestUi]::SelectTab($tabs, $modTab)) 'Open the mod tab in a fresh process'
            [Win32TestUi]::ClickButton($mainWindow, 440)
            Select-Folder $mainWindow -Answer 2 -Expected $testFolder
            Test-BackupFolder $mainWindow $true
            Test-LimitsFolder $mainWindow $tabs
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
                    Test-ShipDialog $mainWindow $testFolder
                }
            }
            Assert-Equal $false ([Win32TestUi]::IsWindowVisible($energy)) "Player input is hidden before loading"
            Test-BackupFolder $mainWindow $false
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

$captureGallery = $env:D3_UI_SCREENSHOTS -and $env:RUNNER_ENVIRONMENT -eq 'github-hosted'
if ($captureGallery) {
    # The hosted runner provides a neutral temporary path. Never reuse an existing directory.
    $testFolder = (New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP 'Descent3')).FullName
} else {
    $testFolder = Join-Path ([IO.Path]::GetTempPath()) ('d3-win98-' + [Guid]::NewGuid().ToString('N'))
}
$backupFolder = Join-Path $testFolder 'Backup folder'
$missionFolder = Join-Path $testFolder 'missions'
$historyKey = 'Software\ixylon88\D3Edit98\Folders'
$history = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($historyKey)
$previous = @{}
if ($history) {
    foreach ($name in 'Game', 'GameData', 'Saves') { $previous[$name] = $history.GetValue($name) }
    $history.Close()
}
[IO.Directory]::CreateDirectory($backupFolder) | Out-Null
try {
    Copy-Item -LiteralPath $Fixture -Destination (Join-Path $backupFolder 'saveg007.bak-20261024-203000-123-a1b2c3')
    $savePath = Join-Path $testFolder 'saveg000'
    $damagedPath = Join-Path $testFolder 'saveg001'
    [IO.File]::WriteAllBytes($savePath, [Win32TestUi]::WithMission([IO.File]::ReadAllBytes($Fixture), 'merc.mn3'))
    $original = [IO.File]::ReadAllBytes($savePath)
    [IO.File]::WriteAllBytes($damagedPath, [byte[]]($original[0..63]))

    Test-EditorWindow
    $history = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($historyKey)
    try {
        Assert-Equal $testFolder $history.GetValue('Game') 'Remember the game installation separately'
        Assert-Equal $backupFolder $history.GetValue('Saves') 'Remember the confirmed save folder even after Cancel'
    } finally { $history.Close() }
    Test-EditorWindow -ReopenBackups
    Write-Host 'Check the manager with an open save'
    Test-EditorWindow -SavePath $savePath -DamagedPath $damagedPath
    Test-EditorWindow -SavePath $savePath -ExpectedEnergy $draftEnergy
    Write-Host 'Win98 startup, ship dialog, save manager, close cancellation, damaged-save rejection, and recovery checks passed.'
} catch {
    Write-Host $_.ScriptStackTrace
    throw
} finally {
    # Leave a developer's previous folder choices intact when running the smoke test locally.
    $history = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($historyKey, $true)
    if ($history) {
        try {
            foreach ($name in 'Game', 'GameData', 'Saves') {
                if ($history.GetValue($name) -notin @($testFolder, $missionFolder, $backupFolder)) { continue }
                if ($null -eq $previous[$name]) { $history.DeleteValue($name) }
                else { $history.SetValue($name, $previous[$name]) }
            }
        } finally { $history.Close() }
    }
    Remove-Item -LiteralPath $testFolder -Recurse -Force
}
