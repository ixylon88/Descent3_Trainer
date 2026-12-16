// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class UiLayoutChecks
    {
        internal static void Run(string folder)
        {
            string save = Path.Combine(folder, "saveg000");
            File.Copy(Path.Combine(folder, "fixture32-combined"), save);
            Tests.WriteTableArchive(Path.Combine(folder, "d3.hog"), "Table.gam",
                File.ReadAllBytes(Path.Combine(folder, "salvos-base.gam")));
            File.Copy(Path.Combine(folder, "salvos-laser.gam"), Path.Combine(folder, "extra.gam"));

            // Keep optional local images out of the test window.
            var view = new MainView(folder, Path.Combine(folder, "profile"));
            try
            {
                view.Width = view.MinWidth;
                view.Height = view.MinHeight;
                view.Show();
                Assert.IsTrue(view.OpenPath(save));
                Assert.IsTrue(view.SetWeaponModGameFolder(folder));
                var tabs = Field<TabControl>(view, "EditorTabs");
                foreach (string language in new[] { "en", "de" })
                {
                    ChangeLanguage(view, language);
                    foreach (int percent in new[] { 100, 150 })
                    {
                        var dpi = new DpiScale(percent / 100.0, percent / 100.0);
                        VisualTreeHelper.SetRootDpi(view, dpi);
                        foreach (TabItem page in tabs.Items)
                        {
                            tabs.SelectedItem = page;
                            Update(view);
                            Assert.AreSame(page, tabs.SelectedItem);
                            Assert.AreEqual(dpi.DpiScaleX, VisualTreeHelper.GetDpi(page).DpiScaleX);
                            if (page.Name == "ReviewTab") continue; // Can contain a full file path.
                            if (page.Name == "WeaponModTab")
                            {
                                foreach (string name in new[] { "ModBaseName", "ModInstallPath", "ModExtraName" })
                                {
                                    var path = Field<TextBlock>(view, name);
                                    path.Text = path.Text.Replace(folder, @"C:\Games\Descent3");
                                }
                                Update(view);
                            }
                            Capture(view, $"{language}-{percent}-{page.Name}");
                        }

                        var ships = Field<ItemsControl>(view, "ModShipInputs");
                        var dialog = new SalvoDialog((ModShipRow)ships.Items[2]) { Owner = view };
                        try
                        {
                            dialog.Show();
                            VisualTreeHelper.SetRootDpi(dialog, dpi);
                            Update(dialog);
                            Capture(dialog, $"{language}-{percent}-SalvoDialog");
                        }
                        finally { dialog.Close(); }
                    }
                }
            }
            finally { view.Close(); }
        }

        private static void Capture(Window window, string name)
        {
            string folder = Environment.GetEnvironmentVariable("D3_UI_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            var root = (FrameworkElement)VisualTreeHelper.GetChild(window, 0);
            var dpi = VisualTreeHelper.GetDpi(root);
            var image = new RenderTargetBitmap(
                (int)Math.Ceiling(root.ActualWidth * dpi.DpiScaleX),
                (int)Math.Ceiling(root.ActualHeight * dpi.DpiScaleY),
                dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            image.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (var output = File.Create(Path.Combine(folder, name + ".png")))
                encoder.Save(output);
        }
    }
}
