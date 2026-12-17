// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace D3SaveEditor.Gui
{
    internal static class MonitorWorkArea
    {
        private const uint MonitorDefaultToNearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            public NativeRect Monitor, Work;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        internal static Rect ForWindow(Window window)
        {
            // CenterScreen can place the window on a secondary monitor. SystemParameters
            // only reports the primary work area, so use it as a fallback.
            var monitor = MonitorFromWindow(new WindowInteropHelper(window).Handle, MonitorDefaultToNearest);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref info)) return SystemParameters.WorkArea;

            var work = info.Work;
            return ToLogicalBounds(work.Left, work.Top, work.Right, work.Bottom, VisualTreeHelper.GetDpi(window));
        }

        internal static Rect ToLogicalBounds(int left, int top, int right, int bottom, DpiScale dpi)
        {
            return new Rect(left / dpi.DpiScaleX, top / dpi.DpiScaleY,
                (right - left) / dpi.DpiScaleX, (bottom - top) / dpi.DpiScaleY);
        }
    }
}
