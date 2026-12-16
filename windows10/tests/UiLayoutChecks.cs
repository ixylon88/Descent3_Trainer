// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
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
                var tabs = Field<TabControl>(view, "EditorTabs");
                ChangeLanguage(view, "de");
                tabs.SelectedItem = Field<TabItem>(view, "WeaponModTab");
                Update(view);
                Capture(view, "de-Setup");
                Assert.IsTrue(view.OpenPath(Path.Combine(folder, "fixture32")));
                tabs.SelectedItem = Field<TabItem>(view, "InventoryTab");
                Update(view);
                Capture(view, "de-LockedInventory");

                Assert.IsTrue(view.OpenPath(save));
                Assert.IsTrue(view.SetWeaponModGameFolder(folder));
                foreach (string language in new[] { "en", "de" })
                {
                    ChangeLanguage(view, language);
                    foreach (int percent in new[] { 100, 125, 150 })
                    {
                        var dpi = new DpiScale(percent / 100.0, percent / 100.0);
                        VisualTreeHelper.SetRootDpi(view, dpi);
                        foreach (TabItem page in tabs.Items)
                        {
                            tabs.SelectedItem = page;
                            Update(view);
                            Assert.AreSame(page, tabs.SelectedItem);
                            Assert.AreEqual(dpi.DpiScaleX, VisualTreeHelper.GetDpi(page).DpiScaleX);
                            if (page.Name == "PlayerTab") CheckPlayerLabels(view);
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

                        CheckDialog(view, dpi, $"{language}-{percent}-SalvoDialog");
                        CheckStatus(view);
                    }
                }
                var open = Field<Button>(view, "OpenSaveButton");
                Assert.IsTrue(open.Focus());
                Assert.IsTrue(open.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
                Assert.IsTrue(Field<Button>(view, "SaveButton").IsKeyboardFocused);
                Update(view);
                Capture(view, "de-KeyboardFocus");
            }
            finally { view.Close(); }
        }

        private static void CheckPlayerLabels(MainView view)
        {
            var player = Field<TabItem>(view, "PlayerTab");
            var labels = Elements(player).OfType<Label>().Where(item => item.Target is TextBox).ToArray();
            Assert.IsTrue(labels.Any(item => item.Target == Field<TextBox>(view, "AfterburnerInput")));
            foreach (var label in labels)
            {
                var text = new TextBlock { Text = (string)label.Content, FontFamily = label.FontFamily,
                    FontSize = label.FontSize, FontWeight = label.FontWeight };
                text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double space = label.ActualWidth - label.Padding.Left - label.Padding.Right;
                Assert.IsTrue(space + 1 >= text.DesiredSize.Width, $"Clipped player label: {label.Content}");
                var input = (TextBox)label.Target;
                Assert.IsTrue(label.TranslatePoint(new Point(label.ActualWidth, 0), input).X <= 1,
                    $"Player label overlaps its input: {label.Content}");
            }
        }

        private static void CheckStatus(MainView view)
        {
            var status = Field<TextBlock>(view, "Status");
            var version = (TextBlock)((Run)view.FindName("VersionNumber")).Parent;
            string previous = status.Text;
            status.Text = string.Join(" ", Enumerable.Repeat("A long backup path", 15));
            Update(view);
            Assert.IsTrue(status.TranslatePoint(new Point(status.ActualWidth, 0), version).X <= 0,
                "A long status message must leave the version and commit link visible.");
            status.Text = previous;
            Update(view);
        }

        private static void CheckDialog(MainView view, DpiScale dpi, string name)
        {
            var ships = Field<ItemsControl>(view, "ModShipInputs");
            var dialog = new SalvoDialog((ModShipRow)ships.Items[2]) { Owner = view };
            try
            {
                dialog.Show();
                VisualTreeHelper.SetRootDpi(dialog, dpi);
                Update(dialog);
                Assert.AreEqual(dpi.DpiScaleX, VisualTreeHelper.GetDpi(dialog).DpiScaleX);
                Capture(dialog, name);
            }
            finally { dialog.Close(); }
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
