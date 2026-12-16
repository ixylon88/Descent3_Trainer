// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class FileManagerChecks
    {
        private static void CheckUninstallTarget(MainView editor, string folder)
        {
            string profile = Directory.CreateDirectory(Path.Combine(folder, "profile")).FullName;
            string target = Path.Combine(profile, "extra.gam");
            editor.SetWeaponModTemplate(Path.Combine(folder, "salvos-base.gam"));
            editor.ModInstallKind.SelectedItem = editor.ModInstallAppData;
            Assert.AreEqual(folder, editor.GameFolderPath.Text);
            Assert.IsTrue(editor.ManageModsButton.IsEnabled);
            Assert.IsFalse(editor.ModUninstallButton.IsEnabled, "Neither the template nor the other target counts.");

            File.WriteAllText(target, "broken");
            editor.SetWeaponModGameFolder(folder);
            Assert.IsFalse(editor.ModUninstallButton.IsEnabled);
            var manager = new FileManagerDialog(editor, profile, true);
            try
            {
                manager.Show();
                manager.FileList.SelectedIndex = 0;
                Assert.IsFalse(manager.DeactivateButton.IsEnabled);
                Assert.AreEqual("broken", File.ReadAllText(target));
            }
            finally { manager.Close(); }

            File.Copy(Path.Combine(folder, "salvos-laser.gam"), target, true);
            using (File.Open(target, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                editor.SetWeaponModGameFolder(folder);
                Assert.IsFalse(editor.ModUninstallButton.IsEnabled, "The active mod is locked.");
            }
            editor.SetWeaponModTemplate(null);
            Assert.IsTrue(editor.ModUninstallButton.IsEnabled);
            File.Delete(target);
            editor.RefreshManagedMod();
            Assert.IsFalse(editor.ModUninstallButton.IsEnabled);
            editor.ModInstallKind.SelectedItem = editor.ModInstallGameFolder;
            Assert.IsTrue(editor.ModUninstallButton.IsEnabled);
        }

        private static void DoubleClick(ListView list, DependencyObject source, MouseButton button = MouseButton.Left)
        {
            list.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, button)
            {
                RoutedEvent = Control.MouseDoubleClickEvent,
                Source = source
            });
        }

        internal static void OpenFromList(string folder)
        {
            string slot = Path.Combine(folder, "saveg000");
            string backup = slot + ".bak-20261101-143011-0";
            string invalid = Path.Combine(folder, "saveg001");
            byte[] current = File.ReadAllBytes(Path.Combine(folder, "fixture32"));
            byte[] previous = File.ReadAllBytes(Path.Combine(folder, "fixture64-loadout"));
            File.WriteAllBytes(slot, current);
            File.WriteAllBytes(backup, previous);
            File.WriteAllText(invalid, "broken");

            var editor = new MainView(folder, Path.Combine(folder, "profile"));
            try
            {
                editor.Show();
                ChangeLanguage(editor, "en");
                var manager = new FileManagerDialog(editor, folder, false);
                manager.Show();
                Update(manager);
                var list = manager.FileList;
                Assert.IsFalse(manager.OpenButton.IsEnabled);
                Assert.AreEqual("Open", manager.OpenButton.Content);
                list.SelectAll();
                Assert.IsFalse(manager.OpenButton.IsEnabled);
                list.UnselectAll();
                list.SelectedIndex = 1;
                Assert.IsTrue(manager.OpenButton.IsEnabled);
                var item = (ListViewItem)list.ItemContainerGenerator.ContainerFromIndex(1);
                Assert.IsNotNull(item);
                DoubleClick(list, list);
                DoubleClick(list, item, MouseButton.Right);
                Assert.IsTrue(manager.IsVisible);
                Assert.IsFalse(editor.UsesSave(backup));
                DoubleClick(list, item);
                Assert.IsFalse(manager.IsVisible);
                Assert.IsTrue(editor.UsesSave(backup));
                Assert.AreSame(editor.PlayerTab, editor.EditorTabs.SelectedItem);
                StringAssert.Contains(editor.SaveDetails.Text, "536");
                Assert.IsFalse(editor.SaveButton.IsEnabled);
                Assert.IsTrue(editor.CopyButton.IsEnabled);
                Click(editor.ResetButton);
                Assert.IsFalse(editor.SaveButton.IsEnabled);
                CollectionAssert.AreEqual(current, File.ReadAllBytes(slot));
                CollectionAssert.AreEqual(previous, File.ReadAllBytes(backup));

                editor.EnergyInput.Text = "137";
                manager = new FileManagerDialog(editor, folder, false);
                manager.Show();
                Update(manager);
                list = manager.FileList;
                list.SelectedIndex = 0;
                var cancelled = RespondToDialogs(manager, hwnd => Win32TestUi.AnswerConfirmation(hwnd, Win32TestUi.No));
                Click(manager.OpenButton);
                cancelled.GetAwaiter().GetResult();
                Assert.IsTrue(manager.IsVisible);
                Assert.AreEqual("137", editor.EnergyInput.Text);

                list.SelectedIndex = 2;
                var rejected = RespondToDialogs(manager, hwnd =>
                {
                    Win32TestUi.AnswerConfirmation(hwnd, Win32TestUi.Yes);
                    Win32TestUi.AcknowledgeMessageBox(hwnd);
                });
                Click(manager.OpenButton);
                rejected.GetAwaiter().GetResult();
                Assert.IsTrue(manager.IsVisible);
                Assert.IsTrue(editor.UsesSave(backup));
                Assert.AreEqual("137", editor.EnergyInput.Text);

                list.SelectedIndex = 0;
                var discard = RespondToDialogs(manager, hwnd => Win32TestUi.AnswerConfirmation(hwnd, Win32TestUi.Yes));
                Click(manager.OpenButton);
                discard.GetAwaiter().GetResult();
                Assert.IsFalse(manager.IsVisible);
                Assert.IsTrue(editor.UsesSave(slot));
                Assert.IsTrue(editor.SaveButton.IsEnabled);
                CollectionAssert.AreEqual(current, File.ReadAllBytes(slot));
                CollectionAssert.AreEqual(previous, File.ReadAllBytes(backup));
                Assert.AreEqual(3, Directory.GetFiles(folder, "saveg*").Length);
            }
            finally
            {
                if (editor.Title.StartsWith("*", StringComparison.Ordinal)) Click(editor.ResetButton);
                editor.Close();
            }
        }

        internal static void Run(string folder)
        {
            string slot = Path.Combine(folder, "saveg000");
            string sibling = Path.Combine(folder, "saveg001");
            string backup = slot + ".bak-20261101-143011-0";
            string mod = Path.Combine(folder, "extra.gam");
            string bin = Directory.CreateDirectory(Path.Combine(folder, "test-bin")).FullName;
            File.Copy(Path.Combine(folder, "fixture32"), slot);
            File.Copy(Path.Combine(folder, "fixture64-loadout"), backup);
            File.Copy(Path.Combine(folder, "fixture32-guidebot"), sibling);
            File.WriteAllText(slot + ".cnt", "leave alone");
            File.Copy(Path.Combine(folder, "salvos-laser.gam"), mod);
            string modBackup = mod + ".bak-20261102-110011-231-abc123";
            File.Copy(Path.Combine(folder, "salvos-base.gam"), modBackup);
            // The archive fixtures carry the ZIP epoch. Use readable, distinct dates in the UI captures.
            File.SetLastWriteTime(backup, new DateTime(2026, 11, 1, 14, 30, 11));
            File.SetLastWriteTime(slot, new DateTime(2026, 11, 1, 15, 17, 0));
            File.SetLastWriteTime(sibling, new DateTime(2026, 11, 1, 16, 42, 0));
            File.SetLastWriteTime(modBackup, new DateTime(2026, 11, 2, 11, 0, 11));
            File.SetLastWriteTime(mod, new DateTime(2026, 11, 2, 11, 23, 0));
            Tests.WriteTableArchive(Path.Combine(folder, "d3.hog"), "Table.gam",
                File.ReadAllBytes(Path.Combine(folder, "salvos-base.gam")));
            var editor = new MainView(folder, Path.Combine(folder, "profile"));
            try
            {
                editor.Show();
                Assert.IsTrue(editor.ManageSavesButton.IsEnabled);
                Assert.IsFalse(editor.ManageModsButton.IsEnabled);
                Assert.AreEqual("—", editor.SaveFolderPath.Text);
                Assert.AreEqual("—", editor.GameFolderPath.Text);
                Assert.IsTrue(editor.OpenPath(slot));
                Assert.AreEqual(folder, editor.SaveFolderPath.Text);
                Assert.IsTrue(editor.SetWeaponModGameFolder(folder));
                Assert.IsTrue(editor.ModUninstallButton.IsEnabled);
                Assert.IsTrue(editor.ManageModsButton.IsEnabled);
                CheckUninstallTarget(editor, folder);
                ChangeLanguage(editor, "de");
                var saves = new FileManagerDialog(editor, folder, false);
                try
                {
                    saves.Show();
                    Update(saves);
                    var list = saves.FileList;
                    Assert.AreEqual(3, list.Items.Count);
                    Assert.AreEqual("Öffnen", saves.OpenButton.Content);
                    Assert.IsTrue(saves.OpenButton.TranslatePoint(new Point(saves.OpenButton.ActualWidth, 0),
                        saves.CloseButton).X < 0);
                    Assert.IsFalse(saves.RestoreButton.IsEnabled);
                    list.SelectedIndex = 1;
                    Assert.IsTrue(saves.RestoreButton.IsEnabled);
                    Assert.IsFalse(saves.DeactivateButton.IsEnabled);
                    StringAssert.Contains(saves.Summary.Text, "1 Backup");
                    Assert.IsFalse(saves.Summary.Text.Contains("1 Backups"));
                    saves.Location.Text = @"C:\Games\Descent3\savegame";
                    Update(saves);
                    UiLayoutChecks.Capture(saves, "de-ManageSaves");
                    editor.EnergyInput.Text = "137";
                    var rejected = RespondToDialogs(saves, Win32TestUi.AcknowledgeMessageBox);
                    Click(saves.RestoreButton);
                    rejected.GetAwaiter().GetResult();
                    Assert.AreEqual("137", editor.EnergyInput.Text);
                    Assert.IsTrue(File.Exists(backup));
                    Click(editor.ResetButton);

                    saves.Ask = prompt => false;
                    Click(saves.RestoreButton);
                    Assert.IsTrue(File.Exists(backup));
                    saves.Ask = prompt => true;
                    Click(saves.RestoreButton);
                    Assert.IsFalse(File.Exists(backup));
                    Assert.IsTrue(editor.SaveDetails.Text.Contains("536"));
                    CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(folder, "fixture64-loadout")), File.ReadAllBytes(slot));
                    list.SelectAll();
                    Assert.IsFalse(saves.RestoreButton.IsEnabled);
                    Assert.IsTrue(saves.RecycleButton.IsEnabled);
                    saves.SendToBin = path => File.Move(path, Path.Combine(bin, Path.GetFileName(path)));
                    saves.Ask = prompt => false;
                    Click(saves.CleanupButton);
                    Assert.AreEqual(0, Directory.GetFiles(bin).Length);
                    saves.Ask = prompt => true;
                    Click(saves.CleanupButton);
                    Assert.IsTrue(File.Exists(slot));
                    Assert.AreEqual(2, list.Items.Count);
                    Assert.AreEqual(1, Directory.GetFiles(bin, "saveg000.bak-*").Length);
                    Assert.IsFalse(saves.CleanupButton.IsEnabled);

                    // An explicit multi-selection must leave the unselected backup and both slots alone.
                    string second = sibling + ".bak-20261011-090311-123-abc123";
                    string keep = sibling + ".bak-20261010-090311-0";
                    File.Copy(slot, backup);
                    File.Copy(sibling, second);
                    File.Copy(sibling, keep);
                    Click(saves.RefreshButton);
                    Assert.AreEqual(5, list.Items.Count);
                    list.SelectedItems.Add(list.Items[1]);
                    list.SelectedItems.Add(list.Items[3]);
                    Assert.IsFalse(saves.RestoreButton.IsEnabled);
                    Assert.IsFalse(saves.DeactivateButton.IsEnabled);
                    Click(saves.RecycleButton);
                    Assert.AreEqual(3, list.Items.Count);
                    Assert.IsTrue(File.Exists(Path.Combine(bin, Path.GetFileName(backup))));
                    Assert.IsTrue(File.Exists(Path.Combine(bin, Path.GetFileName(second))));
                    Assert.IsTrue(File.Exists(keep) && File.Exists(slot) && File.Exists(sibling));
                    Assert.IsTrue(editor.SaveButton.IsEnabled);
                    list.SelectedIndex = 0;
                    Click(saves.RecycleButton);
                    Assert.IsFalse(editor.SaveButton.IsEnabled);
                    Assert.IsFalse(File.Exists(slot));
                    Assert.IsTrue(File.Exists(slot + ".cnt") && File.Exists(mod));
                    CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(folder, "fixture32-guidebot")),
                        File.ReadAllBytes(sibling));
                }
                finally { saves.Close(); }

                ChangeLanguage(editor, "en");
                var mods = new FileManagerDialog(editor, folder, true);
                try
                {
                    mods.Show();
                    VisualTreeHelper.SetRootDpi(mods, new DpiScale(1.5, 1.5));
                    Update(mods);
                    Assert.AreEqual(Visibility.Collapsed, mods.FolderButton.Visibility);
                    Assert.AreEqual(Visibility.Collapsed, mods.OpenButton.Visibility);
                    var list = mods.FileList;
                    Assert.AreEqual(2, list.Items.Count);
                    list.SelectedIndex = 0;
                    mods.Location.Text = @"C:\Games\Descent3";
                    Update(mods);
                    UiLayoutChecks.Capture(mods, "en-ManageMods");
                    Assert.IsTrue(mods.DeactivateButton.IsEnabled);
                    DoubleClick(list, list.ItemContainerGenerator.ContainerFromIndex(0));
                    Assert.IsTrue(mods.IsVisible);
                    Assert.IsTrue(File.Exists(mod));
                    mods.Ask = prompt => true;
                    Click(mods.DeactivateButton);
                    Assert.IsFalse(File.Exists(mod));
                    Assert.IsFalse(editor.ModUninstallButton.IsEnabled);
                    Assert.AreEqual(2, list.Items.Count);
                    list.SelectedIndex = 0;
                    Click(mods.RestoreButton);
                    Assert.IsTrue(editor.ModUninstallButton.IsEnabled);
                    Assert.IsTrue(File.Exists(mod));
                    Assert.AreEqual(2, list.Items.Count);
                }
                finally { mods.Close(); }
            }
            finally
            {
                if (editor.Title.StartsWith("*", StringComparison.Ordinal)) Click(editor.ResetButton);
                editor.Close();
            }
        }

        internal static void CheckRecycleBin()
        {
            var guard = new RecycleGuard();
            Assert.IsTrue(guard.PreDeleteItem(0, IntPtr.Zero) < 0, "Veto permanent deletion.");
            Assert.AreEqual(0, guard.PreDeleteItem(0x80, IntPtr.Zero));
            guard.PostDeleteItem(0, IntPtr.Zero, 0, IntPtr.Zero);
            Assert.IsFalse(guard.Recycled);

            // Only exercise the real Shell on a disposable GitHub-hosted Windows runner.
            if (Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT") != "github-hosted") return;
            string sample = Path.Combine(Path.GetTempPath(), "D3-Recycle-" + Guid.NewGuid().ToString("N") + ".tmp");
            File.WriteAllText(sample, "Synthetic recycle test");
            RecycleBin.Move(sample, IntPtr.Zero);
            Assert.IsFalse(File.Exists(sample));
        }
    }
}
