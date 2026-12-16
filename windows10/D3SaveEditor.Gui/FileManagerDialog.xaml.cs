// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using D3SaveEditor.Core;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    internal partial class FileManagerDialog : Window
    {
        private readonly MainView editor;
        private readonly bool mods;
        private ManagedFiles files;
        internal string Folder { get; private set; }
        internal Action<string> SendToBin { get; set; }
        internal Func<string, bool> Ask { get; set; }

        private sealed class Row
        {
            internal ManagedFiles.Entry File { get; }
            public string Name => File.Name;
            public bool IsBackup => File.IsBackup;
            public string Modified => File.ModifiedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentUICulture);
            public string Size => (File.Length / 1024.0).ToString("N1", CultureInfo.CurrentUICulture);

            internal Row(ManagedFiles.Entry file) { File = file; }
        }

        internal FileManagerDialog(MainView owner, string folder, bool mods)
        {
            InitializeComponent();
            editor = owner;
            Owner = owner;
            Folder = folder;
            this.mods = mods;
            Title = T(mods ? "ManagerMods" : "ManagerSaves");
            FolderButton.Visibility = OpenButton.Visibility = mods ? Visibility.Collapsed : Visibility.Visible;
            ManagerHint.Text = T(mods ? "ManagerHint" : "ManagerSaveHint");
            if (mods) RestoreButton.Style = (Style)FindResource("PrimaryButton");
            DeactivateButton.Content = T(mods ? "ModUninstall" : "ManagerDeactivate");
            Ask = prompt => Confirm(this, Title, prompt);
            SendToBin = path => RecycleBin.Move(path, new WindowInteropHelper(this).Handle);
            Loaded += OnRefresh;
        }

        internal static bool Confirm(Window owner, string title, string prompt) =>
            MessageBox.Show(owner, prompt, title, MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) == MessageBoxResult.Yes;

        private void OnChooseFolder(object sender, RoutedEventArgs e)
        {
            string choice = FolderPicker.ChooseSaves(this, Folder);
            if (choice == null) return;
            Folder = choice;
            Refresh();
        }

        private void OnRefresh(object sender, RoutedEventArgs e) => Refresh();

        private void Refresh()
        {
            Location.Text = Folder;
            FileList.ItemsSource = null;
            files = null;
            try
            {
                files = new ManagedFiles(Folder, mods);
                FileList.ItemsSource = files.Entries.Select(file => new Row(file)).ToList();
            }
            catch (Exception ex) { ShowError(ex.Message); }
            UpdateActions();
        }

        private void OnSelection(object sender, SelectionChangedEventArgs e) => UpdateActions();

        private void UpdateActions()
        {
            int total = FileList.Items.Count, selected = FileList.SelectedItems.Count;
            int backups = files == null ? 0 : files.Entries.Count(file => file.IsBackup);
            var single = selected == 1 ? (Row)FileList.SelectedItem : null;
            OpenButton.IsEnabled = !mods && single != null;
            RestoreButton.IsEnabled = single != null && single.IsBackup;
            DeactivateButton.IsEnabled = single != null && !single.IsBackup &&
                (!mods || ManagedFiles.CanUninstallMod(single.File.Path));
            RecycleButton.IsEnabled = selected != 0;
            CleanupButton.IsEnabled = backups != 0;
            Empty.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;
            Summary.Text = T(backups == 1 ? "ManagerCountOne" : "ManagerCount", total - backups, backups, selected);
        }

        private void OnOpen(object sender, RoutedEventArgs e) => OpenSelectedSave();

        private void OnFileDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // A double click on a column header or blank space must not open the previous selection.
            if (mods || e.ChangedButton != MouseButton.Left || !(e.OriginalSource is DependencyObject source) ||
                !(ItemsControl.ContainerFromElement(FileList, source) is ListViewItem item) || !item.IsSelected)
                return;

            e.Handled = true;
            OpenSelectedSave();
        }

        private void OpenSelectedSave()
        {
            if (mods || FileList.SelectedItems.Count != 1) return;
            var selected = ((Row)FileList.SelectedItem).File;
            try
            {
                if (editor.OpenManagedSave(this, files, selected)) Close();
            }
            catch (Exception ex) { ShowError(ex.Message); }
        }

        private void OnRestore(object sender, RoutedEventArgs e) => Rename(true);
        private void OnDeactivate(object sender, RoutedEventArgs e) => Rename(false);

        internal void Rename(bool restore)
        {
            if (FileList.SelectedItems.Count != 1) return;
            var file = ((Row)FileList.SelectedItem).File;
            if (file.IsBackup != restore || (!restore && !DeactivateButton.IsEnabled)) return;
            string original = Path.Combine(Folder, file.OriginalName);
            if (!mods && (editor.HasPendingSave(file.Path) || editor.HasPendingSave(original)))
            {
                ShowError(T("ManagerDirty"));
                return;
            }
            string prompt = restore ? T("ManagerRestoreAsk", file.OriginalName) : T("ManagerDeactivateAsk");
            if (!Ask(prompt + "\n\n" + file.Path + (mods ? "\n\n" + T("ManagerModWarning") : ""))) return;
            try
            {
                string result = restore ? files.Restore(file) : files.Deactivate(file);
                if (mods) editor.RefreshManagedMod();
                else editor.RefreshManagedSave(file.Path, original, restore);
                editor.Status.Text = T(restore ? "ManagerRestored" : "ManagerRetired", Path.GetFileName(result));
            }
            catch (Exception ex) { ShowError(ex.Message); }
            Refresh();
        }

        private void OnRecycle(object sender, RoutedEventArgs e) => Recycle(false);
        private void OnCleanup(object sender, RoutedEventArgs e) => Recycle(true);

        internal void Recycle(bool cleanup)
        {
            var list = cleanup ? files.Entries.Where(file => file.IsBackup).ToArray()
                : FileList.SelectedItems.Cast<Row>().Select(row => row.File).ToArray();
            if (list.Length == 0) return;
            if (!mods && list.Any(file => editor.HasPendingSave(file.Path)))
            {
                ShowError(T("ManagerDirty"));
                return;
            }
            string prompt = list.Length == 1
                ? T(cleanup ? "ManagerCleanupOneAsk" : "ManagerTrashOneAsk")
                : T(cleanup ? "ManagerCleanupAsk" : "ManagerTrashAsk", list.Length);
            prompt += "\n\n" + Folder + "\n" + string.Join("\n", list.Take(10).Select(f => f.Name));
            if (list.Length > 10) prompt += "\n" + T("ManagerMore", list.Length - 10);
            if (mods && list.Any(f => editor.UsesMod(f.Path))) prompt += "\n\n" + T("ManagerModWarning");
            if (!Ask(prompt)) return;
            int moved = 0;
            try
            {
                files.Recycle(list, cleanup, path =>
                {
                    SendToBin(path);
                    moved++;
                    if (mods && editor.UsesMod(path)) editor.RefreshManagedMod();
                    if (!mods) editor.RefreshManagedSave(path, null, false);
                });
                editor.Status.Text = T("ManagerRecycled", moved);
            }
            catch (Exception ex) { ShowError(T("ManagerStopped", moved, list.Length, ex.Message)); }
            Refresh();
        }

        private void ShowError(string message) =>
            MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
