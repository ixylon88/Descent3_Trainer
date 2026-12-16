// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.IO.Compression;
using D3SaveEditor.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace D3SaveEditor.Tests
{
    [TestClass]
    [DoNotParallelize]
    public sealed class EditorTests
    {
        [TestMethod]
        [TestCategory("Core")]
        public void SaveGameFormatAndFileOperations()
        {
            WithFixtures(Tests.Run);
        }

        [TestMethod]
        [TestCategory("Core")]
        public void LockedSaveRemainsIntactAndCanBeRetried()
        {
            WithFixtures(folder =>
            {
                string path = Path.Combine(folder, "fixture32");
                byte[] original = File.ReadAllBytes(path);
                var game = SaveFiles.Open(path);
                var options = game.CurrentOptions();
                options.Energy = 200;
                var edit = game.Edit(options);

                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    CollectionAssert.AreEqual(original, File.ReadAllBytes(path), "The lock must allow reading.");
                    Assert.ThrowsExactly<IOException>(() =>
                    {
                        SaveFiles.Write(path, edit, path, game.Hash);
                    });
                    CollectionAssert.AreEqual(original, File.ReadAllBytes(path), "A failed replacement preserves the save.");
                    Assert.AreEqual(0, Directory.GetFiles(folder, ".d3edit-*.tmp").Length);
                }

                string backup = SaveFiles.Write(path, edit, path, game.Hash);
                Assert.IsNotNull(backup);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(backup));
                CollectionAssert.AreEqual(edit.Bytes, File.ReadAllBytes(path));
                Assert.AreEqual(0, Directory.GetFiles(folder, ".d3edit-*.tmp").Length);
            });
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void ManageFilesWithoutOverwritingASecondSlot()
        {
            WithFixtures(FileManagerChecks.Run);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void OpenSaveOrInspectBackupFromManager()
        {
            WithFixtures(FileManagerChecks.OpenFromList);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void RestoreSlotWithoutOpeningASaveFirst()
        {
            WithFixtures(FolderPickerChecks.RestoreOnlyBackup);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void RememberSeparateGameAndSaveFolders()
        {
            WithFixtures(FolderPickerChecks.CheckHistory);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void RequireShellRecycling()
        {
            FileManagerChecks.CheckRecycleBin();
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void EditorChangesAndSavesLoadout()
        {
            WithFixtures(folder => new UiTests().Run(Path.Combine(folder, "fixture32-loadout")));
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void TabBindingsResolveInBothLanguages()
        {
            WithFixtures(UiBindingChecks.Run);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void MinimumLayoutInBothLanguages()
        {
            WithFixtures(UiLayoutChecks.Run);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void FitStartupToMonitorAndKeepPlayerInputsCompact()
        {
            WithFixtures(UiLayoutChecks.CheckWindowSizes);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void DamagedSaveLeavesOpenDraftIntact()
        {
            WithFixtures(UiRejectedSaveChecks.Run);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void DecliningCloseKeepsDraftEditable()
        {
            WithFixtures(UiCloseChecks.Run);
        }

        [STATestMethod]
        [TestCategory("WPF")]
        public void OptionalPicturesLoadOnlyOnceFromLocalFiles()
        {
            WithFixtures(OptionalPictureChecks.Run);
        }

        private static void WithFixtures(Action<string> run)
        {
            string folder = Path.Combine(Path.GetTempPath(), "D3SaveEditor.Tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                using (var resource = typeof(EditorTests).Assembly.GetManifestResourceStream("D3SaveEditor.Tests.fixtures.zip"))
                using (var archive = new ZipArchive(resource, ZipArchiveMode.Read))
                    archive.ExtractToDirectory(folder);

                using (var resource = typeof(EditorTests).Assembly.GetManifestResourceStream("D3SaveEditor.Tests.salvos.zip"))
                using (var archive = new ZipArchive(resource, ZipArchiveMode.Read))
                    archive.ExtractToDirectory(folder);

                using (var legacyMod = typeof(EditorTests).Assembly.GetManifestResourceStream("D3SaveEditor.Tests.weapon-mod-1.1.gam"))
                using (var file = File.Create(Path.Combine(folder, "weapon-mod-1.1.gam")))
                    legacyMod.CopyTo(file);

                run(folder);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
