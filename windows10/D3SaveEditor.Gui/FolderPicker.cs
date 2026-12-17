// SPDX-License-Identifier: GPL-3.0-or-later
using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using System.Windows.Interop;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    // .NET Framework 4.8 has no WPF OpenFolderDialog. Use the same Windows
    // common item dialog as Open Save, with independent Shell histories.
    internal static class FolderPicker
    {
        private const string HistoryKey = @"HKEY_CURRENT_USER\Software\ixylon88\D3SaveEditor\Folders";
        private static readonly Guid Saves = new Guid("0baaae27-0c4d-426b-a81f-3068f788824b");
        private static readonly Guid Game = new Guid("6c86f7e0-073b-4658-bab3-30ab8bba7d6f");

        internal static string ChooseSaves(Window owner, string current = null) =>
            Choose(owner, Saves, T("ManagerSaves"), current);

        // A mission can live outside the installation. Share the last successful
        // browse location, but keep Game as the last confirmed d3.hog folder.
        private static string sessionGameData;

        private static string GameDataFolder
        {
            get
            {
                if (Directory.Exists(sessionGameData)) return sessionGameData;
                string folder = LastFolder("GameData");
                if (!Directory.Exists(folder)) folder = LastFolder(nameof(Game));
                return Directory.Exists(folder) ? folder : string.Empty;
            }
        }

        internal static void RememberGameData(string folder)
        {
            sessionGameData = folder;
            Remember("GameData", folder);
        }

        internal static OpenFileDialog CreateLimitsDialog() => new OpenFileDialog
        {
            Title = T("LimitsTitle"),
            InitialDirectory = GameDataFolder,
            RestoreDirectory = true,
            Filter = $"{T("DataFilter")}|*.hog;*.mn3;*.gam|{T("AllFiles")}|*.*"
        };

        internal static string ChooseGame(Window owner, string current = null) =>
            Choose(owner, Game, T("ModBaseHint"), current ?? GameDataFolder);

        // The Shell can forget a location (for example, a temporary folder).
        // Keep the last confirmed path per task, even if the next visit is cancelled.
        private static string LastFolder(string name)
        {
            try { return Registry.GetValue(HistoryKey, name, null) as string; }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                return null;
            }
        }

        private static void Remember(string name, string path)
        {
            try { Registry.SetValue(HistoryKey, name, path); }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                // A read-only profile must not prevent using the chosen folder.
            }
        }

        private static string Choose(Window owner, Guid client, string title, string current)
        {
            try
            {
                string name = client == Game ? nameof(Game) : nameof(Saves);
                if (!Directory.Exists(current)) current = LastFolder(name);
                string chosen = Show(new WindowInteropHelper(owner).Handle, client, title, current);
                if (chosen != null && (client != Game || File.Exists(Path.Combine(chosen, "d3.hog"))))
                {
                    Remember(name, chosen);
                    if (client == Game) RememberGameData(chosen);
                }
                return chosen;
            }
            catch (Exception ex) when (ex is COMException || ex is IOException ||
                ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                MessageBox.Show(owner, T("Error", ex.Message), title, MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }

        private static string Show(IntPtr owner, Guid client, string title, string current)
        {
            const uint noChangeDir = 0x8, pickFolders = 0x20, forceFileSystem = 0x40, pathMustExist = 0x800;
            const uint fileSystemPath = 0x80058000; // SIGDN_FILESYSPATH
            const int cancelled = unchecked((int)0x800704C7);
            var clsid = new Guid("dc1c5a9c-e88a-4dde-a5a1-60f82a20aef7");
            var dialog = (IFileDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(clsid, true));
            IShellItem start = null, selected = null;
            try
            {
                dialog.SetClientGuid(ref client);
                dialog.GetOptions(out uint options);
                dialog.SetOptions(options | noChangeDir | pickFolders | forceFileSystem | pathMustExist);
                dialog.SetTitle(title);
                if (Directory.Exists(current))
                {
                    start = ShellItem.Open(current);
                    dialog.SetFolder(start);
                }

                int hr = dialog.Show(owner);
                if (hr == cancelled) return null;
                Marshal.ThrowExceptionForHR(hr);
                dialog.GetResult(out selected);
                selected.GetDisplayName(fileSystemPath, out string path);
                return path;
            }
            finally
            {
                if (selected != null) Marshal.ReleaseComObject(selected);
                if (start != null) Marshal.ReleaseComObject(start);
                Marshal.ReleaseComObject(dialog);
            }
        }

        // IModalWindow and IFileDialog slots through SetClientGuid, in ShObjIdl order.
        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(uint count, IntPtr filters);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem folder);
            void SetFolder(IShellItem folder);
            void GetFolder(out IShellItem folder);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName(out IntPtr name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetResult(out IShellItem item);
            void AddPlace(IShellItem folder, int position);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
            void Close(int result);
            void SetClientGuid(ref Guid client);
        }
    }
}
