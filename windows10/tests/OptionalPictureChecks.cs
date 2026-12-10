// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class OptionalPictureChecks
    {
        internal static void Run(string folder)
        {
            string directory = Path.Combine(folder, "graphics");
            Directory.CreateDirectory(directory);
            string fixture = Path.Combine(folder, "fixture32-loadout");
            string helpPath = Path.Combine(directory, "SETUP.BMP");
            string shipPath = Path.Combine(directory, "flashmen_1.jpg");

            WithEditor(directory, fixture, (view, help, ship) =>
            {
                CheckCollapsed(help);
                CheckCollapsed(ship);

                // Files appearing after startup must not trigger a deferred load when the tab opens.
                WritePicture(helpPath, new BmpBitmapEncoder(), 1148, 206);
                WritePicture(shipPath, new JpegBitmapEncoder(), 400, 200);
                VisitTabs(view);
                CheckCollapsed(help);
                CheckCollapsed(ship);
            });

            File.WriteAllText(shipPath, "Invalid JPEG");
            WithEditor(directory, fixture, (view, help, ship) =>
            {
                CheckCached(help, 574, 103);
                CheckCollapsed(ship);
                VisitTabs(view);
                CheckCollapsed(ship);
            });

            File.WriteAllText(helpPath, "Invalid BMP");
            WritePicture(shipPath, new JpegBitmapEncoder(), 400, 200);
            WithEditor(directory, fixture, (view, help, ship) =>
            {
                CheckCollapsed(help);
                CheckCached(ship, 200, 100);
            });

            WritePicture(helpPath, new BmpBitmapEncoder(), 1148, 206);
            WithEditor(directory, fixture, (view, help, ship) =>
            {
                var helpSource = help.Source;
                var shipSource = ship.Source;
                CheckCached(help, 574, 103);
                CheckCached(ship, 200, 100);

                // Both source files must be closed and the decoded images must survive their removal.
                File.Delete(helpPath);
                File.Delete(shipPath);
                VisitTabs(view);
                Assert.AreSame(helpSource, help.Source);
                Assert.AreSame(shipSource, ship.Source);
                CheckCached(help, 574, 103);
                CheckCached(ship, 200, 100);
            });
        }

        private static void WithEditor(string directory, string fixture, Action<MainView, Image, Image> check)
        {
            var view = new MainView(directory);
            try
            {
                view.Show();
                Update(view);
                var help = Field<Image>(view, "HelpIllustration");
                var ship = Field<Image>(view, "ShipIllustration");
                CheckHelpPicture(view, help);
                Assert.IsTrue(view.OpenPath(fixture));
                check(view, help, ship);
            }
            finally
            {
                view.Close();
            }
        }

        private static void VisitTabs(MainView view)
        {
            var tabs = Field<TabControl>(view, "EditorTabs");
            var help = Field<TabItem>(view, "HelpTab");
            var inventory = Field<TabItem>(view, "InventoryTab");
            foreach (var tab in new[] { help, inventory, help, inventory })
            {
                tabs.SelectedItem = tab;
                Update(view);
                Assert.AreSame(tab, tabs.SelectedItem);
            }
        }

        private static void CheckHelpPicture(MainView view, Image help)
        {
            Assert.AreSame(Field<TabItem>(view, "HelpTab"), Field<TabControl>(view, "EditorTabs").SelectedItem);
            Assert.AreEqual(help.Source != null, help.IsVisible);
            if (help.IsVisible)
            {
                var instructions = Field<GroupBox>(view, "HelpSaveInstructions");
                double pictureBottom = help.TranslatePoint(new Point(0, help.ActualHeight), view).Y;
                Assert.IsTrue(instructions.TranslatePoint(new Point(), view).Y >= pictureBottom,
                    "The help picture is above the first instructions.");
            }
        }

        private static void CheckCollapsed(Image image)
        {
            Assert.IsNull(image.Source);
            Assert.AreEqual(Visibility.Collapsed, image.Visibility);
            Assert.AreEqual(new Size(0, 0), image.DesiredSize);
        }

        private static void CheckCached(Image image, int width, int height)
        {
            Assert.AreEqual(Visibility.Visible, image.Visibility);
            var bitmap = image.Source as BitmapImage;
            Assert.IsNotNull(bitmap);
            Assert.IsNull(bitmap.UriSource);
            Assert.AreEqual(BitmapCacheOption.OnLoad, bitmap.CacheOption);
            Assert.IsTrue(bitmap.IsFrozen);
            Assert.AreEqual(width, bitmap.PixelWidth);
            Assert.AreEqual(height, bitmap.PixelHeight);

            var pixel = new byte[(bitmap.Format.BitsPerPixel + 7) / 8];
            bitmap.CopyPixels(new Int32Rect(0, 0, 1, 1), pixel, pixel.Length, 0);
        }

        private static void WritePicture(string path, BitmapEncoder encoder, int width, int height)
        {
            var pixels = new byte[width * height * 3];
            var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr24, null, pixels, width * 3);
            encoder.Frames.Add(BitmapFrame.Create(source));
            using (var output = File.Create(path))
                encoder.Save(output);
        }
    }
}
