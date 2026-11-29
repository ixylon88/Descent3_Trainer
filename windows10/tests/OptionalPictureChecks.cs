// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace D3SaveEditor.Tests
{
    internal static class OptionalPictureChecks
    {
        internal static void Run(string folder)
        {
            string directory = Path.Combine(folder, "graphics");
            Directory.CreateDirectory(directory);
            string fixture = Path.Combine(folder, "fixture32-loadout");
            string playerPath = Path.Combine(directory, "SETUP.BMP");
            string shipPath = Path.Combine(directory, "flashmen_1.jpg");

            WithEditor(directory, fixture, (view, player, ship) =>
            {
                Assert.IsNull(player.Source);
                Assert.IsNull(ship.Source);
                CheckLayout(player, ship);

                // Files appearing after startup must not trigger a deferred load when the tab opens.
                WritePicture(playerPath, new BmpBitmapEncoder(), 1148, 206);
                WritePicture(shipPath, new JpegBitmapEncoder(), 400, 200);
                VisitTabs(view);
                Assert.IsNull(player.Source);
                Assert.IsNull(ship.Source);
            });

            File.WriteAllText(shipPath, "Invalid JPEG");
            WithEditor(directory, fixture, (view, player, ship) =>
            {
                CheckCached(player.Source, 574, 103);
                Assert.IsNull(ship.Source);
                VisitTabs(view);
                Assert.IsNull(ship.Source);
            });

            File.Delete(playerPath);
            WritePicture(shipPath, new JpegBitmapEncoder(), 400, 200);
            WithEditor(directory, fixture, (view, player, ship) =>
            {
                Assert.IsNull(player.Source);
                CheckCached(ship.Source, 200, 100);
            });

            WritePicture(playerPath, new BmpBitmapEncoder(), 1148, 206);
            WithEditor(directory, fixture, (view, player, ship) =>
            {
                var playerSource = player.Source;
                var shipSource = ship.Source;
                CheckCached(playerSource, 574, 103);
                CheckCached(shipSource, 200, 100);

                // Both source files must be closed and the decoded images must survive their removal.
                File.Delete(playerPath);
                File.Delete(shipPath);
                VisitTabs(view);
                Assert.AreSame(playerSource, player.Source);
                Assert.AreSame(shipSource, ship.Source);
                CheckCached(player.Source, 574, 103);
                CheckCached(ship.Source, 200, 100);
            });
        }

        private static void WithEditor(string directory, string fixture, Action<MainView, Image, Image> check)
        {
            var view = new MainView(directory);
            try
            {
                view.Show();
                Assert.IsTrue(view.OpenPath(fixture));
                var player = (Image)view.FindName("PlayerIllustration");
                var ship = (Image)view.FindName("ShipIllustration");
                Assert.IsNotNull(player);
                Assert.IsNotNull(ship);
                check(view, player, ship);
            }
            finally
            {
                view.Close();
            }
        }

        private static void VisitTabs(MainView view)
        {
            var tabs = (TabControl)view.FindName("EditorTabs");
            var inventory = (TabItem)view.FindName("InventoryTab");
            foreach (var tab in new[] { (TabItem)tabs.Items[0], inventory, (TabItem)tabs.Items[0], inventory })
            {
                tabs.SelectedItem = tab;
                view.UpdateLayout();
                view.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.AreSame(tab, tabs.SelectedItem);
            }
        }

        private static void CheckLayout(Image player, Image ship)
        {
            Assert.AreEqual(2, Grid.GetRow(player));
            Assert.AreEqual(0, Grid.GetColumn(player));
            Assert.AreEqual(2, Grid.GetColumnSpan(player));
            Assert.AreEqual(574.0, player.Width);
            Assert.AreEqual(103.0, player.Height);
            Assert.AreEqual(new Thickness(12), player.Margin);
            Assert.AreEqual(HorizontalAlignment.Center, player.HorizontalAlignment);
            Assert.AreEqual(VerticalAlignment.Bottom, player.VerticalAlignment);
            Assert.AreEqual(Stretch.Fill, player.Stretch);

            Assert.AreEqual(1, Grid.GetColumn(ship));
            Assert.AreEqual(3, Grid.GetRow(ship));
            Assert.AreEqual(100.0, ship.MaxHeight);
            Assert.AreEqual(HorizontalAlignment.Right, ship.HorizontalAlignment);
            Assert.AreEqual(VerticalAlignment.Top, ship.VerticalAlignment);
            Assert.AreEqual(Stretch.Uniform, ship.Stretch);
        }

        private static void CheckCached(ImageSource source, int width, int height)
        {
            var bitmap = source as BitmapImage;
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
