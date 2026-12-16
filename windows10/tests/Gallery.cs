// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    // Uses the temporary save folder, game archive and installed mod from UiLayoutChecks.
    internal static class Gallery
    {
        private const string ExampleFolder = @"C:\Games\Descent3";

        internal static void CaptureEditor(MainView view, string folder, string saves)
        {
            ChangeLanguage(view, "en");
            // Keep the whole form visible even on a small virtual desktop.
            view.MinWidth = view.Width = 960;
            view.MinHeight = view.Height = 860;
            VisualTreeHelper.SetRootDpi(view, new DpiScale(1.5, 1.5));

            Assert.IsTrue(view.OpenPath(Path.Combine(saves, "saveg001")));
            view.EditorTabs.SelectedItem = view.InventoryTab;
            Update(view);
            var wingnut = view.CargoInputs.ItemContainerGenerator.ContainerFromIndex(1);
            var note = Elements(wingnut).OfType<TextBlock>().Single(t => t.Name == "SupplyRestriction");
            Assert.IsFalse(Elements(wingnut).OfType<TextBox>().Single().IsEnabled);
            Assert.IsTrue(note.IsVisible && note.Text.Contains("No definition"));
            UiLayoutChecks.Capture(view, "gallery-LockedInventory");

            string slot = Path.Combine(saves, "saveg002");
            File.Copy(Path.Combine(folder, "fixture64-combined"), slot);
            Assert.IsTrue(view.OpenPath(slot));
            foreach (TabItem page in view.EditorTabs.Items)
            {
                view.EditorTabs.SelectedItem = page;
                Update(view);
                Assert.AreSame(page, view.EditorTabs.SelectedItem);
                if (page == view.WeaponModTab)
                    foreach (var path in new[] { view.ModBaseName, view.ModInstallPath, view.ModExtraName })
                        path.Text = path.Text.Replace(folder, ExampleFolder);
                if (page == view.ReviewTab)
                {
                    Click(view.ReviewButton);
                    view.Review.Text = view.Review.Text.Replace(folder, ExampleFolder);
                }
                UiLayoutChecks.Capture(view, "gallery-" + page.Name);
            }

            CaptureManager(view, saves, false);
            CaptureManager(view, folder, true);
        }

        private static void CaptureManager(MainView view, string directory, bool mods)
        {
            string file = Path.Combine(directory, mods ? "extra.gam" : "saveg000");
            var date = new DateTime(2026, 12, 16, 18, 30, 0);
            string backup = file + ".bak-20261216-183000-0";
            File.Copy(file, backup);
            File.SetLastWriteTime(backup, date);
            File.SetLastWriteTime(file, date.AddMinutes(15));
            if (!mods)
            {
                File.SetLastWriteTime(Path.Combine(directory, "saveg001"), date.AddMinutes(20));
                File.SetLastWriteTime(Path.Combine(directory, "saveg002"), date.AddMinutes(25));
            }
            var manager = new FileManagerDialog(view, directory, mods);
            try
            {
                manager.Show();
                VisualTreeHelper.SetRootDpi(manager, new DpiScale(1.5, 1.5));
                manager.Location.Text = mods ? ExampleFolder : Path.Combine(ExampleFolder, "savegame");
                manager.FileList.SelectedIndex = 1;
                Update(manager);
                Assert.IsTrue(manager.RestoreButton.IsEnabled);
                UiLayoutChecks.Capture(manager, mods ? "gallery-ManageMods" : "gallery-ManageSaves");
            }
            finally { manager.Close(); }
        }
    }
}
