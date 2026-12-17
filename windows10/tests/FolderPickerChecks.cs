// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class FolderPickerChecks
    {
        internal static void RestoreOnlyBackup(string root)
        {
            string folder = Directory.CreateDirectory(Path.Combine(root, "saves")).FullName;
            string slot = Path.Combine(folder, "saveg007");
            string backup = slot + ".bak-20261024-210000-0";
            byte[] original = File.ReadAllBytes(Path.Combine(root, "fixture32"));
            File.WriteAllBytes(backup, original);

            var editor = new MainView(root, Path.Combine(root, "profile"));
            try
            {
                editor.Show();
                Assert.IsFalse(editor.SaveButton.IsEnabled);
                Assert.IsTrue(editor.ManageSavesButton.IsEnabled);
                var manager = new FileManagerDialog(editor, folder, false);
                try
                {
                    manager.Show();
                    Assert.AreEqual(1, manager.FileList.Items.Count);
                    manager.FileList.SelectedIndex = 0;
                    Assert.IsTrue(manager.RestoreButton.IsEnabled);
                    manager.Ask = prompt => true;
                    Click(manager.RestoreButton);
                    Assert.IsFalse(File.Exists(backup));
                    CollectionAssert.AreEqual(original, File.ReadAllBytes(slot));
                    Assert.IsTrue(editor.SaveButton.IsEnabled);
                    Assert.IsTrue(editor.UsesSave(slot));
                    Assert.AreEqual(folder, editor.SaveFolderPath.Text);
                }
                finally { manager.Close(); }
            }
            finally { editor.Close(); }
        }

        internal static void CheckHistory(string root)
        {
            // The Shell records real locations. Never replace a developer's own history.
            if (Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT") != "github-hosted") return;
            string game = Directory.CreateDirectory(Path.Combine(root, "Game")).FullName;
            string saves = Directory.CreateDirectory(Path.Combine(root, "Save games")).FullName;
            Tests.WriteTableArchive(Path.Combine(game, "d3.hog"), "Table.gam",
                File.ReadAllBytes(Path.Combine(root, "salvos-base.gam")));
            var owner = new MainView(root, Path.Combine(root, "profile"));
            try
            {
                owner.Show();
                Assert.AreEqual(saves, Accept(owner, () => FolderPicker.ChooseSaves(owner, saves)));
                Assert.AreEqual(game, Accept(owner, () => FolderPicker.ChooseGame(owner, game)));
                var cancel = RespondToDialogs(owner, hwnd => Win32TestUi.AnswerConfirmation(hwnd, 2));
                string cancelled = FolderPicker.ChooseSaves(owner, game);
                cancel.GetAwaiter().GetResult();
                Assert.IsNull(cancelled);
                Assert.AreEqual(saves, Accept(owner, () => FolderPicker.ChooseSaves(owner, Path.Combine(root, "gone"))));
                // Confirming a directory without d3.hog must not replace the last installation.
                Assert.AreEqual(saves, Accept(owner, () => FolderPicker.ChooseGame(owner, saves)));
                Assert.AreEqual(game, Accept(owner, () => FolderPicker.ChooseGame(owner)));
                CheckLimitsLocation(owner, root, game, saves);
            }
            finally { owner.Close(); }
        }

        private static void CheckLimitsLocation(MainView editor, string root, string game, string saves)
        {
            string slot = Path.Combine(saves, "saveg000");
            File.Copy(Path.Combine(root, "fixture32"), slot);
            Assert.IsTrue(editor.OpenPath(slot));
            Assert.IsTrue(editor.SetWeaponModGameFolder(game));
            string target = editor.ModInstallPath.Text;

            // Resolve a relative filename through the real Explorer dialog. If the
            // initial location regresses, report the resulting path without a modal error.
            var limits = FolderPicker.CreateLimitsDialog();
            Assert.AreEqual(game, limits.InitialDirectory);
            limits.FileName = "d3.hog";
            limits.CheckFileExists = false;
            var accept = RespondToDialogs(editor, owner => Win32TestUi.AnswerConfirmation(owner, Win32TestUi.Ok));
            bool? confirmed = limits.ShowDialog(editor);
            accept.GetAwaiter().GetResult();
            Assert.IsTrue(confirmed == true);
            Assert.AreEqual(Path.Combine(game, "d3.hog"), limits.FileName);
            editor.LoadShipLimits(limits.FileName);

            string missions = Directory.CreateDirectory(Path.Combine(game, "missions")).FullName;
            string mission = Path.Combine(missions, "merc.mn3");
            File.Copy(limits.FileName, mission);
            editor.LoadShipLimits(mission);
            Assert.AreEqual(missions, FolderPicker.CreateLimitsDialog().InitialDirectory);
            Assert.AreEqual(missions, Accept(editor, () => FolderPicker.ChooseGame(editor)));
            Assert.AreEqual(game, editor.GameFolderPath.Text);
            Assert.AreEqual(target, editor.ModInstallPath.Text);
            Assert.AreEqual(saves, editor.SaveFolderPath.Text);
            Assert.AreEqual(saves, Accept(editor, () => FolderPicker.ChooseSaves(editor)));

            string bad = Path.Combine(saves, "broken.gam");
            File.WriteAllText(bad, "bad");
            Assert.ThrowsExactly<D3SaveEditor.Core.FormatProblem>(() => editor.LoadShipLimits(bad));
            var cancel = RespondToDialogs(editor, owner => Win32TestUi.AnswerConfirmation(owner, 2));
            Assert.IsFalse(FolderPicker.CreateLimitsDialog().ShowDialog(editor) == true);
            cancel.GetAwaiter().GetResult();
            Assert.AreEqual(missions, FolderPicker.CreateLimitsDialog().InitialDirectory);
            File.Delete(mission);
            Directory.Delete(missions);
            Assert.AreEqual(game, FolderPicker.CreateLimitsDialog().InitialDirectory);
        }

        private static string Accept(Window owner, Func<string> open)
        {
            var accept = RespondToDialogs(owner, hwnd => Win32TestUi.AnswerConfirmation(hwnd, Win32TestUi.Ok));
            string result = open();
            accept.GetAwaiter().GetResult();
            return result;
        }
    }
}
