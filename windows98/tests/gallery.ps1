# SPDX-License-Identifier: GPL-3.0-or-later
# Called by the hosted smoke test with the packaged editor and its temporary data.
if (-not ('GalleryWindow' -as [type])) {
    Add-Type -AssemblyName System.Drawing
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

public static class GalleryWindow
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr window, out Rect bounds);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);
}
'@
}

function Save-EditorWindow([IntPtr]$Window, [string]$Name) {
    # Render this window alone, including child controls. Never read the desktop.
    $bounds = [GalleryWindow+Rect]::new()
    if (-not [GalleryWindow]::GetWindowRect($Window, [ref]$bounds)) { throw "Missing window for $Name" }
    $bitmap = [Drawing.Bitmap]::new(($bounds.Right - $bounds.Left), ($bounds.Bottom - $bounds.Top),
        [Drawing.Imaging.PixelFormat]::Format24bppRgb)
    try {
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $dc = $graphics.GetHdc()
            try {
                if (-not [GalleryWindow]::PrintWindow($Window, $dc, 0)) { throw "Could not capture $Name" }
            } finally { $graphics.ReleaseHdc($dc) }
        } finally { $graphics.Dispose() }
        $bitmap.Save((Join-Path $env:D3_UI_SCREENSHOTS "gallery-$Name.png"), [Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose() }
}

function Save-ManagerWindow([IntPtr]$Owner, [int]$Button, [string]$Name) {
    [Win32TestUi]::ClickButton($Owner, $Button)
    $manager = [Win32TestUi]::WaitForDialog($Owner, 605)
    [Win32TestUi]::SelectListItem($manager, 603, 1)
    Assert-Equal 'Restore' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($manager, 604))) "Backup selected in $Name"
    Save-EditorWindow $manager $Name
    [Win32TestUi]::ClickButton($manager, 2)
    [Win32TestUi]::WaitForDialogToClose($manager)
}

function Export-EditorGallery([IntPtr]$Owner, [IntPtr]$Tabs, [string]$Game, [string]$Fixture) {
    [IO.Directory]::CreateDirectory($env:D3_UI_SCREENSHOTS) | Out-Null
    [Win32TestUi]::SelectTab($Tabs, 4) | Out-Null
    Assert-Equal $false ([Win32TestUi]::IsWindowEnabled([Win32TestUi]::GetDlgItem($Owner, 321))) 'Go Wingnut is locked'
    Assert-Equal $true ([Win32TestUi]::IsWindowVisible([Win32TestUi]::GetDlgItem($Owner, 461))) 'The lock reason is visible'
    Save-EditorWindow $Owner 'LockedInventory'

    # Use a second slot with a populated inventory and a recognized Guide-Bot.
    $saves = (New-Item -ItemType Directory -Path (Join-Path $Game 'savegame')).FullName
    $slot = Join-Path $saves 'saveg000'
    Copy-Item -LiteralPath "${Fixture}-combined" -Destination $slot
    Copy-Item -LiteralPath $Fixture -Destination (Join-Path $saves 'saveg001')
    Copy-Item -LiteralPath $slot -Destination "$slot.bak-20261216-183000-0"
    [Win32TestUi]::ClickButton($Owner, 100)
    $open = [Win32TestUi]::WaitForDialog($Owner, 1)
    [Win32TestUi]::SetText([Win32TestUi]::FileNameInput($open), $slot)
    [Win32TestUi]::ClickButton($open, 1)
    [Win32TestUi]::WaitForDialogToClose($open)
    Assert-Equal 'saveg000' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($Owner, 110))) 'Gallery slot loaded'
    Save-ManagerWindow $Owner 107 'ManageSaves'

    $pages = 'PlayerTab','PrimaryTab','SecondaryTab','CountermeasureTab','InventoryTab','GuideBotTab','ReviewTab','HelpTab'
    for ($index = 0; $index -lt $pages.Count; $index++) {
        Assert-Equal $index ([Win32TestUi]::SelectTab($Tabs, $index)) "Gallery tab $index"
        Save-EditorWindow $Owner $pages[$index]
    }

    # Reopen the installed synthetic mod produced by Test-ShipDialog.
    [Win32TestUi]::SelectTab($Tabs, 8) | Out-Null
    [Win32TestUi]::ClickButton($Owner, 440)
    Select-Folder $Owner $Game
    [Win32TestUi]::ClickButton($Owner, 452)
    $ship = [Win32TestUi]::WaitForDialog($Owner, 1)
    Assert-Equal 'Magnum-AHT' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($ship, 501))) 'Magnum settings are open'
    [Win32TestUi]::SelectComboItem($ship, 517, 2)
    Save-EditorWindow $ship 'EditShip'
    [Win32TestUi]::ClickButton($ship, 1)
    [Win32TestUi]::WaitForDialogToClose($ship)
    Save-EditorWindow $Owner 'WeaponModTab'

    # Preview a pattern that is optional on Pyro-GL and built in on the Magnum.
    [Win32TestUi]::ClickButton($Owner, 450)
    $ship = [Win32TestUi]::WaitForDialog($Owner, 1)
    Assert-Equal 'Pyro-GL' ([Win32TestUi]::ReadText([Win32TestUi]::GetDlgItem($ship, 501))) 'Pyro settings are open'
    $fusion = [Win32TestUi]::GetDlgItem($ship, 525)
    [Win32TestUi]::ClickButton($ship, 525)
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    while (-not [Win32TestUi]::IsChecked($fusion) -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 25
    }
    Assert-Equal $true ([Win32TestUi]::IsChecked($fusion)) 'Triple Fusion is selectable on the Pyro'
    Save-EditorWindow $ship 'EditPyro'
    [Win32TestUi]::ClickButton($ship, 2)
    [Win32TestUi]::WaitForDialogToClose($ship)

    Copy-Item -LiteralPath (Join-Path $Game 'extra.gam') -Destination (Join-Path $Game 'extra.gam.bak-20261216-183000-0')
    Save-ManagerWindow $Owner 447 'ManageMods'
}
