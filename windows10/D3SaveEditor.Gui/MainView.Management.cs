// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using D3SaveEditor.Core;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    public partial class MainView
    {
        private string lastSaveFolder;

        private void OnManageSaves(object sender, RoutedEventArgs e)
        {
            string folder = openedPath == null ? lastSaveFolder : Path.GetDirectoryName(openedPath);
            if (folder == null) folder = FileManagerDialog.ChooseFolder(this, null);
            if (folder != null) ShowManager(folder, false);
        }

        private void OnManageMods(object sender, RoutedEventArgs e)
        {
            if (ModInstallationPath != null) ShowManager(Path.GetDirectoryName(ModInstallationPath), true);
        }

        private void ShowManager(string folder, bool mods)
        {
            var manager = new FileManagerDialog(this, folder, mods);
            manager.ShowDialog();
            if (mods) ModUninstallButton.IsEnabled = File.Exists(ModInstallationPath);
            else lastSaveFolder = manager.Folder;
        }

        private void OnUninstallMod(object sender, RoutedEventArgs e)
        {
            string target = ModInstallationPath;
            if (target == null) return;
            try
            {
                var files = new ManagedFiles(Path.GetDirectoryName(target), true);
                var active = files.Entries.SingleOrDefault(file => !file.IsBackup);
                if (active == null) throw new FileNotFoundException(T("ManagerEmpty"), target);
                if (!FileManagerDialog.Confirm(this, T("ModUninstall"),
                    T("ManagerDeactivateAsk") + "\n\n" + target + "\n\n" + T("ManagerModWarning"))) return;
                string saved = files.Deactivate(active);
                RefreshManagedMod();
                Status.Text = T("ManagerRetired", Path.GetFileName(saved));
            }
            catch (Exception ex) { ShowError(ex); }
            finally { ModUninstallButton.IsEnabled = File.Exists(target); }
        }

        internal bool UsesSave(string path) =>
            openedPath != null && string.Equals(path, openedPath, StringComparison.OrdinalIgnoreCase);

        internal bool HasPendingSave(string path) => dirty && UsesSave(path);

        internal bool UsesMod(string path) =>
            string.Equals(path, ModInstallationPath, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path, modExtra, StringComparison.OrdinalIgnoreCase);

        internal void RefreshManagedMod()
        {
            modExtra = null;
            RefreshWeaponModPaths(loadConfiguration: true);
        }

        private void RefreshEmptySave()
        {
            SaveTitle.Text = T("NoSave");
            SaveDetails.Text = T("OpenHint");
            Review.Text = T("ReviewHint");
        }

        internal void RefreshManagedSave(string selected, string original, bool restored)
        {
            bool affected = UsesSave(selected) || (restored && UsesSave(original));
            if (affected)
            {
                game = null;
                openedPath = null;
                EditorTabs.SelectedItem = HelpTab;
                PlayerTab.IsEnabled = PrimaryTab.IsEnabled = SecondaryTab.IsEnabled = false;
                CountermeasureTab.IsEnabled = InventoryTab.IsEnabled = GuideBotTab.IsEnabled = false;
                SaveButton.IsEnabled = CopyButton.IsEnabled = ResetButton.IsEnabled = ReviewButton.IsEnabled = false;
                RefreshEmptySave();
            }
            if (restored && game == null) OpenPath(original);
        }
    }
}
