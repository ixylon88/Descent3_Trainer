// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

public static class Win32TestUi
{
    public const int Ok = 1;
    public const int Yes = 6;
    public const int No = 7;

    private const int Cancel = 2;
    private const uint GetOwner = 4;
    private const int FileNameComboId = 0x047C;
    private const int FileNameEditId = 0x0480;
    private const uint SetWindowText = 0x000C;
    private const uint GetWindowText = 0x000D;
    private const uint CloseWindow = 0x0010;
    private const uint GetButtonCheck = 0x00F0;
    private const uint ClickControl = 0x00F5;
    private const uint GetTabCount = 0x1304;
    private const uint GetSelectedTab = 0x130B;
    private const uint SetFocusedTab = 0x1330;
    private const uint AbortIfHung = 0x0002;
    private const int DialogTimeoutMs = 8000;

    [DllImport("user32.dll")]
    public static extern IntPtr GetDlgItem(IntPtr parent, int id);

    [DllImport("user32.dll")]
    public static extern bool IsWindowEnabled(IntPtr window);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint relation);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

    [DllImport("user32.dll", EntryPoint = "PostMessageW", ExactSpelling = true, SetLastError = true)]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam,
        IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr SendTextTimeout(IntPtr window, uint message, IntPtr wParam,
        string text, uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr ReadTextTimeout(IntPtr window, uint message, IntPtr wParam,
        StringBuilder text, uint flags, uint timeout, out IntPtr result);

    private static int TabMessage(IntPtr tabs, uint message, int value)
    {
        IntPtr result;
        if (SendMessageTimeout(tabs, message, new IntPtr(value), IntPtr.Zero,
            AbortIfHung, 2000, out result) == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "The editor's tab control did not respond.");
        return result.ToInt32();
    }

    // Both fixture generators write this one NUL-terminated field before the level state.
    public static byte[] WithMission(byte[] fixture, string mission)
    {
        const string marker = "fixture.mn3\0";
        int start = Encoding.ASCII.GetString(fixture).IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) throw new ArgumentException("Missing synthetic mission field.", nameof(fixture));
        byte[] name = Encoding.ASCII.GetBytes(mission + "\0");
        byte[] result = new byte[fixture.Length - marker.Length + name.Length];
        Buffer.BlockCopy(fixture, 0, result, 0, start);
        Buffer.BlockCopy(name, 0, result, start, name.Length);
        Buffer.BlockCopy(fixture, start + marker.Length, result, start + name.Length,
            fixture.Length - start - marker.Length);
        return result;
    }

    public static int HeaderToolCount(IntPtr owner)
    {
        const uint getToolCount = 0x040D; // TTM_GETTOOLCOUNT
        for (IntPtr window = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "tooltips_class32", null);
            window != IntPtr.Zero; window = FindWindowEx(IntPtr.Zero, window, "tooltips_class32", null))
        {
            if (GetWindow(window, GetOwner) != owner) continue;
            IntPtr count;
            if (SendMessageTimeout(window, getToolCount, IntPtr.Zero, IntPtr.Zero,
                AbortIfHung, 2000, out count) != IntPtr.Zero)
                return count.ToInt32();
        }
        return 0;
    }

    public static int TabCount(IntPtr tabs)
    {
        return TabMessage(tabs, GetTabCount, 0);
    }

    public static int SelectedTab(IntPtr tabs)
    {
        return TabMessage(tabs, GetSelectedTab, 0);
    }

    public static int SelectTab(IntPtr tabs, int index)
    {
        // Changing focus sends the selection notifications used by keyboard navigation.
        TabMessage(tabs, SetFocusedTab, index);
        return SelectedTab(tabs);
    }

    public static string ReadText(IntPtr window)
    {
        var text = new StringBuilder(512);
        IntPtr result;
        if (ReadTextTimeout(window, GetWindowText, new IntPtr(text.Capacity), text,
            AbortIfHung, 2000, out result) == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read the control text.");
        return text.ToString();
    }

    public static void SetText(IntPtr window, string text)
    {
        IntPtr result;
        if (SendTextTimeout(window, SetWindowText, IntPtr.Zero, text,
            AbortIfHung, 2000, out result) == IntPtr.Zero || result == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not set the control text.");
    }

    public static void SelectComboItem(IntPtr owner, int id, int index)
    {
        SelectItem(owner, id, index, 0x014E); // CB_SETCURSEL
    }

    public static void SelectListItem(IntPtr owner, int id, int index)
    {
        SelectItem(owner, id, index, 0x0186); // LB_SETCURSEL
    }

    public static void DoubleClickListItem(IntPtr owner, int id, int index)
    {
        SelectListItem(owner, id, index);
        const uint command = 0x0111;
        const int doubleClick = 2; // LBN_DBLCLK
        if (!PostMessage(owner, command, new IntPtr(id | (doubleClick << 16)), GetDlgItem(owner, id)))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not activate the selected list item.");
    }

    private static void SelectItem(IntPtr owner, int id, int index, uint select)
    {
        const uint Command = 0x0111;
        const int SelectionChanged = 1; // CBN_SELCHANGE and LBN_SELCHANGE
        IntPtr control = GetDlgItem(owner, id);
        IntPtr result;
        if (!CanClick(control) || SendMessageTimeout(control, select, new IntPtr(index), IntPtr.Zero,
            AbortIfHung, 2000, out result) == IntPtr.Zero || result.ToInt32() != index ||
            SendMessageTimeout(owner, Command, new IntPtr(id | (SelectionChanged << 16)), control,
                AbortIfHung, 2000, out result) == IntPtr.Zero)
            throw new InvalidOperationException("Could not select item " + index + " on control " + id + ".");
    }

    public static bool IsChecked(IntPtr button)
    {
        IntPtr result;
        if (SendMessageTimeout(button, GetButtonCheck, IntPtr.Zero, IntPtr.Zero,
            AbortIfHung, 2000, out result) == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read the checkbox state.");
        return result.ToInt32() == 1; // BST_CHECKED
    }

    public static void ClickButton(IntPtr owner, int id)
    {
        IntPtr button = GetDlgItem(owner, id);
        if (!CanClick(button))
            throw new InvalidOperationException("Button " + id + " is unavailable.");
        PostClick(button);
    }

    private static bool CanClick(IntPtr button)
    {
        return button != IntPtr.Zero && IsWindowVisible(button) && IsWindowEnabled(button);
    }

    private static void PostClick(IntPtr button)
    {
        if (!PostMessage(button, ClickControl, IntPtr.Zero, IntPtr.Zero))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not activate the editor button.");
    }

    public static IntPtr WaitForDialog(IntPtr owner, int button)
    {
        return WaitForDialog(owner, dialog => CanClick(GetDlgItem(dialog, button)), "with button " + button);
    }

    public static void AnswerConfirmation(IntPtr owner, int answer)
    {
        IntPtr dialog = WaitForDialog(owner, answer);
        ClickButton(dialog, answer);
        WaitForDialogToClose(dialog);
    }

    public static void AcknowledgeMessageBox(IntPtr owner)
    {
        // A single-button message box can use IDCANCEL for its visible OK button.
        IntPtr dialog = WaitForDialog(owner, candidate => CanClick(OnlyVisibleButton(candidate)),
            "with one acknowledgement button");
        PostClick(OnlyVisibleButton(dialog));
        WaitForDialogToClose(dialog);
    }

    private static IntPtr OnlyVisibleButton(IntPtr dialog)
    {
        IntPtr only = IntPtr.Zero;
        for (IntPtr button = FindWindowEx(dialog, IntPtr.Zero, "Button", null);
            button != IntPtr.Zero; button = FindWindowEx(dialog, button, "Button", null))
        {
            if (!IsWindowVisible(button))
                continue;
            if (only != IntPtr.Zero)
                return IntPtr.Zero;
            only = button;
        }
        return only;
    }

    private static IntPtr WaitForDialog(IntPtr owner, Predicate<IntPtr> matches, string description)
    {
        var elapsed = Stopwatch.StartNew();
        do
        {
            IntPtr dialog = FindDialog(owner, matches);
            if (dialog != IntPtr.Zero)
                return dialog;
            Thread.Sleep(25);
        }
        while (elapsed.ElapsedMilliseconds < DialogTimeoutMs);

        IntPtr other = FindDialog(owner, candidate => true);
        string detail = other == IntPtr.Zero ? " No dialog is visible." : " Visible dialog: " + ReadText(other);
        throw new TimeoutException("No editor dialog " + description + " appeared." + detail);
    }

    public static void WaitForDialogToClose(IntPtr dialog)
    {
        var elapsed = Stopwatch.StartNew();
        while (IsWindowVisible(dialog) && elapsed.ElapsedMilliseconds < DialogTimeoutMs)
            Thread.Sleep(25);
        if (IsWindowVisible(dialog))
            throw new TimeoutException("The editor dialog did not close.");
    }

    public static IntPtr FileNameInput(IntPtr dialog)
    {
        IntPtr edit = GetDlgItem(dialog, FileNameEditId);
        if (edit != IntPtr.Zero && IsWindowVisible(edit))
            return edit;

        IntPtr combo = GetDlgItem(dialog, FileNameComboId);
        if (combo == IntPtr.Zero)
            return IntPtr.Zero;

        IntPtr innerCombo = FindWindowEx(combo, IntPtr.Zero, "ComboBox", null);
        return FindWindowEx(innerCombo == IntPtr.Zero ? combo : innerCombo, IntPtr.Zero, "Edit", null);
    }

    public static void DismissOwnedDialog(IntPtr owner)
    {
        IntPtr dialog = FindDialog(owner, candidate => true);
        if (dialog == IntPtr.Zero)
            return;

        // Release an unexpected modal so a failed assertion can finish on the UI thread.
        foreach (int id in new[] { Cancel, No, Ok })
        {
            IntPtr button = GetDlgItem(dialog, id);
            if (CanClick(button))
            {
                PostMessage(button, ClickControl, IntPtr.Zero, IntPtr.Zero);
                return;
            }
        }
        PostMessage(dialog, CloseWindow, IntPtr.Zero, IntPtr.Zero);
    }

    private static IntPtr FindDialog(IntPtr owner, Predicate<IntPtr> matches)
    {
        IntPtr dialog = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "#32770", null);
        while (dialog != IntPtr.Zero)
        {
            if (IsWindowVisible(dialog) && GetWindow(dialog, GetOwner) == owner && matches(dialog))
                return dialog;
            dialog = FindWindowEx(IntPtr.Zero, dialog, "#32770", null);
        }
        return IntPtr.Zero;
    }
}
