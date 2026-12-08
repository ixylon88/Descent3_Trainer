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

Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

public static class Win98TestUi
{
    // Stable IDs from win98.c. The test does not depend on control coordinates.
    public const int SaveButton = 101;
    public const int Tabs = 106;
    public const int EnergyInput = 120;

    private const uint GetTabCount = 0x1304;
    private const uint GetSelectedTab = 0x130B;
    private const uint SetFocusedTab = 0x1330;
    private const uint AbortIfHung = 0x0002;

    [DllImport("user32.dll")]
    public static extern IntPtr GetDlgItem(IntPtr parent, int id);

    [DllImport("user32.dll")]
    public static extern bool IsWindowEnabled(IntPtr window);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam,
        IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    private static int ReadTabMessage(IntPtr tabs, uint message, int value)
    {
        IntPtr result;
        if (SendMessageTimeout(tabs, message, new IntPtr(value), IntPtr.Zero,
            AbortIfHung, 2000, out result) == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "No response from the editor's tab control.");
        return result.ToInt32();
    }

    public static int TabCount(IntPtr tabs)
    {
        return ReadTabMessage(tabs, GetTabCount, 0);
    }

    public static int SelectedTab(IntPtr tabs)
    {
        return ReadTabMessage(tabs, GetSelectedTab, 0);
    }

    public static int SelectTab(IntPtr tabs, int index)
    {
        // Changing focus sends the same selection notifications as keyboard navigation.
        ReadTabMessage(tabs, SetFocusedTab, index);
        return SelectedTab(tabs);
    }
}
'@

function Assert-Equal($Expected, $Actual, [string]$Check) {
    if ($Expected -ne $Actual) {
        throw "$Check. Expected '$Expected', got '$Actual'."
    }
}

function Test-EditorWindow([string]$SavePath) {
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

        $tabs = [Win98TestUi]::GetDlgItem($mainWindow, [Win98TestUi]::Tabs)
        $save = [Win98TestUi]::GetDlgItem($mainWindow, [Win98TestUi]::SaveButton)
        $energy = [Win98TestUi]::GetDlgItem($mainWindow, [Win98TestUi]::EnergyInput)
        Assert-Equal $true ($tabs -ne [IntPtr]::Zero -and $save -ne [IntPtr]::Zero -and $energy -ne [IntPtr]::Zero) "Main controls are present"
        Assert-Equal 9 ([Win98TestUi]::TabCount($tabs)) "Tab count"
        Assert-Equal $hasSave ([Win98TestUi]::IsWindowEnabled($save)) "Save is enabled only with a loaded game"

        if ($hasSave) {
            Assert-Equal $playerTab ([Win98TestUi]::SelectedTab($tabs)) "First save opens Player"
            foreach ($page in ((1..$modTab) + $playerTab)) {
                Assert-Equal $page ([Win98TestUi]::SelectTab($tabs, $page)) "Tab $page accepts selection after loading"
                Assert-Equal ($page -eq $playerTab) ([Win98TestUi]::IsWindowVisible($energy)) "Player input follows the selected tab"
            }
        } else {
            Assert-Equal $helpTab ([Win98TestUi]::SelectedTab($tabs)) "An empty editor opens Help"
            foreach ($page in ($playerTab..($reviewTab - 1))) {
                Assert-Equal $helpTab ([Win98TestUi]::SelectTab($tabs, $page)) "Tab $page stays disabled before loading"
            }
            foreach ($page in @($reviewTab, $modTab, $helpTab)) {
                Assert-Equal $page ([Win98TestUi]::SelectTab($tabs, $page)) "Tab $page is available before loading"
            }
            Assert-Equal $false ([Win98TestUi]::IsWindowVisible($energy)) "Player input is hidden before loading"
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

Test-EditorWindow
Test-EditorWindow -SavePath $Fixture
Write-Host 'Win98 GUI smoke test passed with and without a save.'
