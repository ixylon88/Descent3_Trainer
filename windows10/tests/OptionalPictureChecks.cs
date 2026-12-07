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
                view.UpdateLayout();
                var help = (Image)view.FindName("HelpIllustration");
                var ship = (Image)view.FindName("ShipIllustration");
                Assert.IsNotNull(help);
                Assert.IsNotNull(ship);
                CheckLayout(view, help, ship);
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
            var tabs = (TabControl)view.FindName("EditorTabs");
            var help = (TabItem)view.FindName("HelpTab");
            var inventory = (TabItem)view.FindName("InventoryTab");
            foreach (var tab in new[] { help, inventory, help, inventory })
            {
                tabs.SelectedItem = tab;
                view.UpdateLayout();
                view.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.AreSame(tab, tabs.SelectedItem);
            }
        }

        private static void CheckLayout(MainView view, Image help, Image ship)
        {
            var tabs = (TabControl)view.FindName("EditorTabs");
            var helpTab = (TabItem)view.FindName("HelpTab");
            Assert.AreSame(helpTab, tabs.SelectedItem);

            var helpPanel = (StackPanel)((ScrollViewer)helpTab.Content).Content;
            Assert.AreSame(help, helpPanel.Children[0]);
            Assert.AreEqual(574.0, help.Width);
            Assert.AreEqual(103.0, help.Height);
            Assert.AreEqual(HorizontalAlignment.Center, help.HorizontalAlignment);
            Assert.AreEqual(VerticalAlignment.Top, help.VerticalAlignment);
            Assert.AreEqual(Stretch.Fill, help.Stretch);
            Assert.AreEqual(help.Source != null, help.IsVisible);

            double firstGroupTop = helpPanel.Children[1].TranslatePoint(new Point(), helpPanel).Y;
            double expectedTop = help.Source == null ? 0 : help.ActualHeight + help.Margin.Bottom;
            Assert.AreEqual(expectedTop, firstGroupTop, 1.0);

            Assert.AreEqual(1, Grid.GetColumn(ship));
            Assert.AreEqual(3, Grid.GetRow(ship));
            Assert.AreEqual(100.0, ship.MaxHeight);
            Assert.AreEqual(HorizontalAlignment.Right, ship.HorizontalAlignment);
            Assert.AreEqual(VerticalAlignment.Top, ship.VerticalAlignment);
            Assert.AreEqual(Stretch.Uniform, ship.Stretch);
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
