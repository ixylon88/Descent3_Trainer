// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using D3SaveEditor.Gui;
using D3SaveEditor.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class UiLayoutChecks
    {
        internal static void Run(string folder)
        {
            string saves = Directory.CreateDirectory(Path.Combine(folder, "savegame")).FullName;
            string save = Path.Combine(saves, "saveg000");
            File.Copy(Path.Combine(folder, "fixture32-combined"), save);
            var table = File.ReadAllBytes(Path.Combine(folder, "salvos-primary-base.gam"));
            Tests.WriteTableArchive(Path.Combine(folder, "d3.hog"), "Table.gam", table);
            // A loose overlay takes precedence. Derive it from the same ship definitions.
            var choices = WeaponMod.Ships.Select(_ => new WeaponModChoice(11, true, true)).ToArray();
            choices[0].Salvos = Salvo.PhoenixMicrowave | Salvo.TripleFusion;
            File.WriteAllBytes(Path.Combine(folder, "extra.gam"), WeaponMod.Build(table, table, choices, 23));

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
                CheckToolbar(view, "de");
                Capture(view, "de-Setup");
                var fixture = File.ReadAllBytes(Path.Combine(folder, "fixture32"));
                string slot = Path.Combine(saves, "saveg001");
                foreach (string mission in new[] { "d3.mn3", "merc.mn3", "AnotherCampaign.mn3" })
                {
                    File.WriteAllBytes(slot, Win32TestUi.WithMission(fixture, mission));
                    Assert.IsTrue(view.OpenPath(slot));
                    StringAssert.Contains(view.SaveDetails.Text, mission);
                    Assert.AreEqual(saves, view.SaveFolderPath.Text);
                    Assert.AreEqual("—", view.GameFolderPath.Text);
                }
                tabs.SelectedItem = Field<TabItem>(view, "InventoryTab");
                Update(view);
                Capture(view, "de-LockedInventory");

                Assert.IsTrue(view.OpenPath(save));
                Assert.IsTrue(view.SetWeaponModGameFolder(folder));
                foreach (string language in new[] { "en", "de-CH", "de" })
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
                            if (page.Name == "PlayerTab")
                            {
                                CheckToolbar(view, language);
                                CheckFolders(view, saves, folder);
                                CheckPlayerLabels(view);
                            }
                            if (page == view.InventoryTab)
                                CheckShipIllustration(view, $"{language}-{percent}-ShipIllustration");
                            if (page.Name == "ReviewTab") continue; // Can contain a full file path.
                            if (page.Name == "WeaponModTab")
                            {
                                Assert.IsTrue(view.ModEditHint.TranslatePoint(new Point(0, view.ModEditHint.ActualHeight),
                                    view.ModOpenExtraButton).Y <= 0, "The ship hint precedes the template picker.");
                                Assert.IsTrue(Math.Abs(view.ManageModsButton.TranslatePoint(
                                    new Point(view.ManageModsButton.ActualWidth, 0), view.ModExportHelp).X -
                                    view.ModExportHelp.ActualWidth) <= 1, "Manage mods aligns to the right edge.");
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
                if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("D3_UI_SCREENSHOTS")))
                    Gallery.CaptureEditor(view, folder, saves);
            }
            finally { view.Close(); }
        }

        internal static void CheckWindowSizes(string folder)
        {
            var view = new MainView(folder, Path.Combine(folder, "profile"));
            try
            {
                view.FitToWorkArea(new Rect(0, 0, 2560, 1392));
                Assert.AreEqual(920, view.Width, 0.01);
                Assert.AreEqual(800, view.Height, 0.01);
                Assert.AreEqual(540, view.MinHeight, 0.01);

                // Full HD on a display left of the primary, with a 72 px taskbar at the top.
                var dpi = new DpiScale(1.5, 1.5);
                var work = MonitorWorkArea.ToLogicalBounds(-1920, 72, 0, 1080, dpi);
                Assert.AreEqual(new Rect(-1280, 48, 1280, 672), work);
                view.FitToWorkArea(work);
                Assert.AreEqual(920, view.Width, 0.01);
                Assert.AreEqual(work.Top, view.Top, 0.01);
                Assert.AreEqual(work.Height, view.Height, 0.01);

                view.Show();
                ChangeLanguage(view, "de");
                Assert.IsTrue(view.OpenPath(Path.Combine(folder, "fixture32-combined")));
                view.EditorTabs.SelectedItem = view.PlayerTab;
                Update(view);
                var monitor = MonitorWorkArea.ForWindow(view);
                Assert.IsTrue(view.ActualWidth <= monitor.Width + 1 && view.ActualHeight <= monitor.Height + 1);
                VisualTreeHelper.SetRootDpi(view, dpi);
                Update(view);
                CheckPlayerLabels(view);
                CheckStatus(view);
                Capture(view, "de-FullHD-150");

                // Windows can limit the width of a top-level window to the runner's
                // virtual desktop. Give WPF a known minimum for the wide layout only.
                VisualTreeHelper.SetRootDpi(view, new DpiScale(1, 1));
                double minimum = view.MinWidth;
                double normalWidth = view.Width;
                view.MinWidth = 1920;
                view.Width = 1920;
                Update(view);
                Assert.IsTrue(view.EditorViewport.ActualWidth > 1800,
                    $"Wide layout received {view.EditorViewport.ActualWidth} logical pixels.");
                CheckPlayerLabels(view);
                Assert.AreEqual(140, view.EnergyInput.ActualWidth, 1);
                CheckPathWidth(view);
                Capture(view, "de-Wide");

                view.MinWidth = minimum;
                view.Width = normalWidth;
                view.WindowState = WindowState.Maximized;
                Update(view);
                Assert.AreEqual(WindowState.Maximized, view.WindowState);
                CheckPlayerLabels(view);
                CheckPathWidth(view);
                CheckStatus(view);
                view.WindowState = WindowState.Normal;
                Update(view);

                view.FitToWorkArea(new Rect(0, 0, 800, 480));
                Update(view);
                Assert.AreEqual(800, view.ActualWidth, 1);
                Assert.AreEqual(480, view.ActualHeight, 1);
                Assert.IsTrue(view.EditorViewport.ScrollableWidth > 0);
                view.EditorViewport.ScrollToRightEnd();
                Update(view);
                Assert.IsTrue(view.EditorViewport.HorizontalOffset > 0);
                CheckToolbar(view, "de");
                CheckStatus(view);
            }
            finally { view.Close(); }
        }

        private static void CheckPathWidth(MainView view)
        {
            foreach (var path in new[] { view.SaveFolderPath, view.GameFolderPath })
            {
                double right = path.TranslatePoint(new Point(path.ActualWidth, 0), view.Toolbar).X;
                Assert.AreEqual(view.Toolbar.ActualWidth, right, 1,
                    $"{path.Name} must reach the header's inner right edge.");
            }
        }

        private static void CheckToolbar(MainView view, string language)
        {
            bool german = language == "de" || language == "de-CH";
            Assert.AreEqual(german ? "Speicherstände" : "Save games", view.SaveHeading.Text);
            Assert.AreEqual(german ? "Öffnen…" : "Open…", view.OpenSaveButton.Content);
            Assert.AreEqual(german ? "Verwalten…" : "Manage…", view.ManageSavesButton.Content);
            foreach (var heading in new[] { view.SaveHeading, view.ToolsHeading })
            {
                Assert.IsTrue(heading.Margin.Top >= 0);
                Assert.IsTrue(heading.TranslatePoint(new Point(), view.Toolbar).Y >= -1);
                Assert.IsTrue(heading.TranslatePoint(new Point(0, heading.ActualHeight), view.OpenSaveButton).Y <= 0);
            }
            var buttons = Elements(view.Toolbar).OfType<Button>().ToArray();
            Assert.AreEqual(7, buttons.Length);
            foreach (var button in buttons)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(button.ToolTip as string), button.Name);
                Assert.IsTrue(button.IsEnabled || ToolTipService.GetShowOnDisabled(button), button.Name);
                Point position = button.TranslatePoint(new Point(), view.Toolbar);
                Assert.IsTrue(position.X >= -1 && position.X + button.ActualWidth <= view.Toolbar.ActualWidth + 1,
                    $"Toolbar overflow at {button.Name}");
                Assert.IsTrue(Math.Abs(button.TranslatePoint(new Point(), view.OpenSaveButton).Y) <= 1,
                    $"Toolbar wrapped at {button.Name}");
            }
            Assert.IsTrue(view.CopyButton.TranslatePoint(new Point(view.CopyButton.ActualWidth, 0), view.ToolbarDivider).X < 0);
            Assert.IsTrue(view.ResetButton.TranslatePoint(new Point(), view.ToolbarDivider).X > 0);
        }

        private static void CheckFolders(MainView view, string saves, string game)
        {
            Assert.AreEqual(saves, view.SaveFolderPath.Text);
            Assert.AreEqual(game, view.GameFolderPath.Text);
            Assert.IsTrue(view.FolderSummary.TranslatePoint(new Point(), view.SaveDetails).Y >= view.SaveDetails.ActualHeight - 1);
            Assert.AreEqual(view.SaveTitle.ActualWidth, view.FolderSummary.ActualWidth, 1.0);
            double height = view.FolderSummary.ActualHeight;
            string longPath = @"C:\" + string.Join(@"\", Enumerable.Repeat("Long folder name", 12));
            view.SaveFolderPath.Text = view.GameFolderPath.Text = longPath;
            Update(view);
            foreach (var path in new[] { view.SaveFolderPath, view.GameFolderPath })
            {
                Assert.AreEqual(longPath, path.ToolTip);
                Assert.AreEqual(TextTrimming.CharacterEllipsis, path.TextTrimming);
                Assert.IsTrue(path.ActualWidth > 100);
                Assert.IsTrue(path.TranslatePoint(new Point(path.ActualWidth, 0), view.FolderSummary).X
                    <= view.FolderSummary.ActualWidth + 1);
            }
            Assert.AreEqual(height, view.FolderSummary.ActualHeight, 1.0);
            view.SaveFolderPath.Text = saves;
            view.GameFolderPath.Text = game;
            Update(view);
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
                Assert.IsTrue(input.ActualWidth > 0 && input.ActualWidth <= 141,
                    $"Unexpected width of {input.Name}: {input.ActualWidth}");
            }
            CheckButtonGap(view.EnergyInput, view.EnergyMaxButton);
            CheckButtonGap(view.ShieldsInput, view.ShieldsMaxButton);
            CheckButtonGap(view.AfterburnerInput, view.AfterburnerMaxButton);
        }

        private static void CheckShipIllustration(MainView view, string name)
        {
            var picture = view.ShipIllustration;
            var blackPyro = view.BlackPyroUnlockInput;
            Assert.AreEqual(Visibility.Collapsed, picture.Visibility);
            double rowTop = blackPyro.TranslatePoint(new Point(), view.ShipInputs).Y;

            // A near-square picture is taller than the first three ship rows.
            picture.Source = new DrawingImage(new GeometryDrawing(Brushes.LightSteelBlue, null,
                new RectangleGeometry(new Rect(0, 0, 182, 178))));
            Update(view);
            Assert.AreEqual(rowTop, blackPyro.TranslatePoint(new Point(), view.ShipInputs).Y, 1.0,
                "The picture must not add a gap before Black Pyro.");
            Point bottomLeft = picture.TranslatePoint(new Point(0, picture.ActualHeight), blackPyro);
            Assert.IsTrue(picture.IsVisible && bottomLeft.X >= blackPyro.ActualWidth - 1 && bottomLeft.Y > 0,
                "The picture should sit to the right of all four ship permissions.");
            Capture(view, name);
            picture.Source = null;
            Update(view);
        }

        private static void CheckButtonGap(TextBox input, Button button)
        {
            double gap = button.TranslatePoint(new Point(), input).X - input.ActualWidth;
            Assert.AreEqual(input.Margin.Right, gap, 1.0, button.Name);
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
            Assert.IsTrue(status.TranslatePoint(new Point(0, status.ActualHeight), view.EditorViewport).Y
                <= view.EditorViewport.ViewportHeight + 1, "Keep the status text in view.");
            status.Text = previous;
            Update(view);
        }

        private static void CheckDialog(MainView view, DpiScale dpi, string name)
        {
            var ships = Field<ItemsControl>(view, "ModShipInputs");
            var pyro = (ModShipRow)ships.Items[0];
            Assert.AreEqual(Salvo.PhoenixMicrowave | Salvo.TripleFusion, pyro.SelectedSalvos);
            Assert.AreEqual(2, pyro.SelectedIndex);
            var dialog = new SalvoDialog((ModShipRow)ships.Items[2]) { Owner = view };
            try
            {
                dialog.Show();
                VisualTreeHelper.SetRootDpi(dialog, dpi);
                Update(dialog);
                Assert.AreEqual(dpi.DpiScaleX, VisualTreeHelper.GetDpi(dialog).DpiScaleX);
                CollectionAssert.AreEqual(new[] {
                    Salvo.DoubleVauss, Salvo.MagnumMicrowave, Salvo.BlackPyroPlasma, Salvo.TripleFusion,
                    Salvo.MagnumSuperLaser, Salvo.TripleNapalm, Salvo.TripleOmega
                }, dialog.Entries.Take(7).Select(entry => entry.Mode).ToArray(),
                    "Ship settings follow the Primary weapons tab.");
                var microwave = dialog.Entries.Single(e => (e.Mode & WeaponMod.Microwaves) != 0);
                Assert.AreEqual(Salvo.MagnumMicrowave, microwave.Mode);
                Assert.IsFalse(microwave.Enabled);
                Assert.AreEqual(4, microwave.Widths.Length);
                Assert.IsFalse(dialog.Entries.Single(e => e.Mode == Salvo.TripleFusion).Editable);
                Capture(dialog, name);
            }
            finally { dialog.Close(); }

            if (dpi.DpiScaleX != 1) return;
            var transferred = new SalvoDialog(pyro) { Owner = view };
            try
            {
                transferred.Show();
                Update(transferred);
                var microwave = transferred.Entries.Single(e => (e.Mode & WeaponMod.Microwaves) != 0);
                Assert.AreEqual(Salvo.PhoenixMicrowave, microwave.Mode);
                Assert.IsTrue(microwave.Enabled);
                Assert.IsTrue(transferred.Entries.Single(e => e.Mode == Salvo.TripleFusion).Enabled);
                Capture(transferred, name + "-Pyro");
            }
            finally { transferred.Close(); }
        }

        internal static void Capture(Window window, string name)
        {
            string folder = Environment.GetEnvironmentVariable("D3_UI_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            var client = (FrameworkElement)VisualTreeHelper.GetChild(window, 0);
            string output = Path.Combine(folder, name + ".png");
            if (!(window is MainView editor))
            {
                App.SavePng(client, output);
                return;
            }

            // Keep runner and developer profile paths out of the shared screenshots.
            string saves = editor.SaveFolderPath.Text, game = editor.GameFolderPath.Text;
            try
            {
                if (saves != "—") editor.SaveFolderPath.Text = @"C:\Games\Descent3\savegame";
                if (game != "—") editor.GameFolderPath.Text = @"C:\Games\Descent3";
                App.SavePng(client, output);
            }
            finally
            {
                editor.SaveFolderPath.Text = saves;
                editor.GameFolderPath.Text = game;
            }
        }
    }
}
