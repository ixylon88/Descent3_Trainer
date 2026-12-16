// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class FileManagerChecks
    {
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
            File.Copy(Path.Combine(folder, "salvos-base.gam"), mod + ".bak-20261102-110011-231-abc123");
            Tests.WriteTableArchive(Path.Combine(folder, "d3.hog"), "Table.gam",
                File.ReadAllBytes(Path.Combine(folder, "salvos-base.gam")));
            var editor = new MainView(folder, Path.Combine(folder, "profile"));
            try
            {
                editor.Show();
                Assert.IsTrue(editor.ManageSavesButton.IsEnabled);
                Assert.IsFalse(editor.ManageModsButton.IsEnabled);
                Assert.IsTrue(editor.OpenPath(slot));
                Assert.IsTrue(editor.SetWeaponModGameFolder(folder));
                Assert.IsTrue(editor.ModUninstallButton.IsEnabled);
                Assert.IsTrue(editor.ManageModsButton.IsEnabled);
                ChangeLanguage(editor, "de");
                var saves = new FileManagerDialog(editor, folder, false);
                try
                {
                    saves.Show();
                    Update(saves);
                    var list = saves.FileList;
                    Assert.AreEqual(3, list.Items.Count);
                    Assert.IsFalse(saves.RestoreButton.IsEnabled);
                    list.SelectedIndex = 1;
                    Assert.IsTrue(saves.RestoreButton.IsEnabled);
                    Assert.IsFalse(saves.DeactivateButton.IsEnabled);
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
                    var list = mods.FileList;
                    Assert.AreEqual(2, list.Items.Count);
                    list.SelectedIndex = 0;
                    mods.Location.Text = @"C:\Games\Descent3";
                    Update(mods);
                    UiLayoutChecks.Capture(mods, "en-ManageMods");
                    Assert.IsTrue(mods.DeactivateButton.IsEnabled);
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
