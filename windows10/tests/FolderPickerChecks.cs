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
            var owner = new Window();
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
                Assert.AreEqual(game, Accept(owner, () => FolderPicker.ChooseGame(owner, null)));
            }
            finally { owner.Close(); }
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
