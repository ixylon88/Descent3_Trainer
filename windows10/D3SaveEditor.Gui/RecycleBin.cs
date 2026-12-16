// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Runtime.InteropServices;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    // Windows 10/11 only. Require a recycle operation, veto a permanent
    // transfer and check the resulting Shell item. No File.Delete fallback.
    internal static class RecycleBin
    {
        private const uint RecycleOnDelete = 0x00080000;  // FOFX_RECYCLEONDELETE
        private const uint EarlyFailure = 0x00100000;
        private const uint NoConnectedElements = 0x2000;
        private const uint NoErrorUI = 0x0400;
        private const uint Silent = 0x0004;
        private const uint NoConfirmation = 0x0010;

        internal static void Move(string path, IntPtr owner)
        {
            string full = Path.GetFullPath(path);
            if (full.StartsWith(@"\\", StringComparison.Ordinal) ||
                new DriveInfo(Path.GetPathRoot(full)).DriveType != DriveType.Fixed)
                throw new IOException(T("ManagerLocal"));
            if ((File.GetAttributes(full) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new IOException(T("ManagerUnavailable"));

            var clsid = new Guid("3ad05575-8857-4850-9277-11b85bdb8e09");
            var shellItem = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");
            var operation = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(clsid, true));
            IntPtr item = IntPtr.Zero;
            try
            {
                int hr = SHCreateItemFromParsingName(full, IntPtr.Zero, ref shellItem, out item);
                Marshal.ThrowExceptionForHR(hr);
                var guard = new RecycleGuard();
                operation.SetOwnerWindow(owner);
                operation.SetOperationFlags(RecycleOnDelete | EarlyFailure | NoConnectedElements |
                    Silent | NoErrorUI | NoConfirmation);
                operation.DeleteItem(item, guard);
                operation.PerformOperations();
                operation.GetAnyOperationsAborted(out bool aborted);
                if (aborted || !guard.Recycled) throw new IOException(T("ManagerUnavailable"));
            }
            catch (COMException ex) { throw new IOException(T("ManagerUnavailable"), ex); }
            finally
            {
                if (item != IntPtr.Zero) Marshal.Release(item);
                Marshal.ReleaseComObject(operation);
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int SHCreateItemFromParsingName(string name, IntPtr context, ref Guid iid, out IntPtr item);

        // Slots are in the order specified by ShObjIdl_core.h.
        [ComImport, Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOperation
        {
            void Advise(IntPtr sink, out uint cookie);
            void Unadvise(uint cookie);
            void SetOperationFlags(uint flags);
            void SetProgressMessage(IntPtr message);
            void SetProgressDialog(IntPtr dialog);
            void SetProperties(IntPtr properties);
            void SetOwnerWindow(IntPtr owner);
            void ApplyPropertiesToItem(IntPtr item);
            void ApplyPropertiesToItems(IntPtr items);
            void RenameItem(IntPtr item, IntPtr name, IntPtr sink);
            void RenameItems(IntPtr items, IntPtr name);
            void MoveItem(IntPtr item, IntPtr folder, IntPtr name, IntPtr sink);
            void MoveItems(IntPtr items, IntPtr folder);
            void CopyItem(IntPtr item, IntPtr folder, IntPtr name, IntPtr sink);
            void CopyItems(IntPtr items, IntPtr folder);
            void DeleteItem(IntPtr item, [MarshalAs(UnmanagedType.Interface)] IFileOperationProgressSink sink);
            void DeleteItems(IntPtr items);
            void NewItem(IntPtr folder, uint attributes, IntPtr name, IntPtr template, IntPtr sink);
            void PerformOperations();
            void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
        }
    }

    [ComVisible(true), Guid("04b0f1a7-9490-44bc-96e1-4296a31252e2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IFileOperationProgressSink
    {
        void StartOperations();
        void FinishOperations(int result);
        void PreRenameItem(uint flags, IntPtr item, IntPtr name);
        void PostRenameItem(uint flags, IntPtr item, IntPtr name, int hr, IntPtr created);
        void PreMoveItem(uint flags, IntPtr item, IntPtr folder, IntPtr name);
        void PostMoveItem(uint flags, IntPtr item, IntPtr folder, IntPtr name, int hr, IntPtr created);
        void PreCopyItem(uint flags, IntPtr item, IntPtr folder, IntPtr name);
        void PostCopyItem(uint flags, IntPtr item, IntPtr folder, IntPtr name, int hr, IntPtr created);
        [PreserveSig] int PreDeleteItem(uint flags, IntPtr item);
        void PostDeleteItem(uint flags, IntPtr item, int hr, IntPtr recycled);
        void PreNewItem(uint flags, IntPtr folder, IntPtr name);
        void PostNewItem(uint flags, IntPtr folder, IntPtr name, IntPtr template, uint attributes, int hr, IntPtr created);
        void UpdateProgress(uint total, uint completed);
        void ResetTimer();
        void PauseTimer();
        void ResumeTimer();
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    internal sealed class RecycleGuard : IFileOperationProgressSink
    {
        internal bool Recycled { get; private set; }

        public int PreDeleteItem(uint flags, IntPtr item)
        {
            const uint recycle = 0x80; // TSF_DELETE_RECYCLE_IF_POSSIBLE
            const int cancel = unchecked((int)0x800704C7);
            return (flags & recycle) != 0 ? 0 : cancel;
        }

        public void PostDeleteItem(uint flags, IntPtr item, int hr, IntPtr recycled) =>
            Recycled = hr >= 0 && recycled != IntPtr.Zero;

        public void StartOperations() { }
        public void FinishOperations(int result) { }
        public void PreRenameItem(uint flags, IntPtr item, IntPtr name) { }
        public void PostRenameItem(uint flags, IntPtr item, IntPtr name, int hr, IntPtr created) { }
        public void PreMoveItem(uint flags, IntPtr item, IntPtr folder, IntPtr name) { }
        public void PostMoveItem(uint flags, IntPtr item, IntPtr folder, IntPtr name, int hr, IntPtr created) { }
        public void PreCopyItem(uint flags, IntPtr item, IntPtr folder, IntPtr name) { }
        public void PostCopyItem(uint flags, IntPtr item, IntPtr folder, IntPtr name, int hr, IntPtr created) { }
        public void PreNewItem(uint flags, IntPtr folder, IntPtr name) { }
        public void PostNewItem(uint flags, IntPtr folder, IntPtr name, IntPtr template, uint attributes, int hr, IntPtr created) { }
        public void UpdateProgress(uint total, uint completed) { }
        public void ResetTimer() { }
        public void PauseTimer() { }
        public void ResumeTimer() { }
    }
}
