// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using D3SaveEditor.Core;
using D3SaveEditor.Gui;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal sealed class UiTests
    {
        private int passed;

        internal void Run(string fixture)
        {
            string root = Path.GetDirectoryName(fixture);
            string source = Path.Combine(root, "saveg000");
            File.Copy(fixture, source);
            string modProfile = Path.Combine(root, "d3-user");
            Directory.CreateDirectory(modProfile);
            string installed = Path.Combine(modProfile, WeaponMod.ExtraFileName);
            string gameFolder = Path.Combine(root, "d3-game");
            Directory.CreateDirectory(gameFolder);
            string gameData = Path.Combine(gameFolder, "d3.hog");
            Tests.WriteTableArchive(gameData, "Table.gam", Tests.ModShipPage(6, WeaponMod.Ships[0], "Pyro-", 3, 15));
            var modChoices = new WeaponModChoice[WeaponMod.Ships.Count];
            modChoices[0] = new WeaponModChoice(13, true, true);
            WeaponMod.Write(installed, WeaponMod.Build(gameData, null, modChoices, 35, installed));
            var view = new MainView(AppDomain.CurrentDomain.BaseDirectory, modProfile);
            try
            {
                view.Show();
                ChangeLanguage(view, "de");
                Update(view);
                Check(!Field<Button>(view, "SaveButton").IsEnabled, "Save requires a loaded file");
                var tabs = Field<TabControl>(view, "EditorTabs");
                var player = Field<TabItem>(view, "PlayerTab");
                var help = Field<TabItem>(view, "HelpTab");
                Check(tabs.SelectedItem == help && !player.IsEnabled, "Help opens first while the Player tab is disabled");
                view.ShowTab(tabs.Items.IndexOf(player));
                Check(tabs.SelectedItem == help, "startup tab requests cannot select the disabled Player tab");
                CheckHelpLinks(view);
                CheckWeaponModTab(view, gameData, installed, Path.Combine(root, "weapon-mod-1.1.gam"));
                Check(view.OpenPath(source), "WPF opens independent synthetic fixture");
                Update(view);
                Check(tabs.SelectedItem == player && player.IsEnabled, "the first save opens the Player tab");
                CheckPlayerNumbers(view, tabs, player);

                var save = Field<Button>(view, "SaveButton");
                var energy = Field<TextBox>(view, "EnergyInput");
                var rapidFire = Field<CheckBox>(view, "RapidFireInput");
                var map = Field<CheckBox>(view, "MapInput");
                Check(save.IsEnabled && energy.Text.StartsWith("100", StringComparison.Ordinal), "Loaded player values are displayed");
                Check(map.IsEnabled && map.IsChecked == false, "A partially revealed map can be edited");
                Check(rapidFire.IsEnabled && rapidFire.IsChecked == false && Equals(rapidFire.Content, "Schnellfeuer"),
                    "Rapid fire displays its saved state in German");
                tabs.SelectedItem = Field<TabItem>(view, "InventoryTab");
                Update(view);
                Check(!view.Title.StartsWith("*", StringComparison.Ordinal), "Viewing inventory leaves the save unchanged");
                Click(save);
                Check(File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(fixture)), "Initial save preserves exact bytes");

                tabs.SelectedItem = Field<TabItem>(view, "PrimaryTab");
                Update(view);
                SelectWeapon(tabs, 4);
                Update(view);
                Check(WeaponCheck(tabs, "Fusionskanone").IsChecked == true, "Choosing active primary grants that weapon");

                tabs.SelectedItem = Field<TabItem>(view, "SecondaryTab");
                Update(view);
                SelectWeapon(tabs, 0);
                Update(view);
                Check(WeaponCheck(tabs, "Erschütterungsgeschoß").IsChecked == false, "Choosing no secondary removes its ownership");
                WeaponCheck(tabs, "Black Shark Geschoß").SetCurrentValue(ToggleButton.IsCheckedProperty, true);
                Update(view);
                Text(Find<TextBox>(tabs, box => AutomationProperties.GetName(box) == "Munition Black Shark Geschoß"), "65535");

                tabs.SelectedItem = player;
                Update(view);
                energy.Text = "200";
                Field<TextBox>(view, "ShieldsInput").Text = "200";
                Field<TextBox>(view, "AfterburnerInput").Text = "5";
                Field<TextBox>(view, "LivesInput").Text = "50";
                Field<TextBox>(view, "ScoreInput").Text = "999";
                foreach (string name in new[] { "GodModeInput", "CloakInput", "RapidFireInput", "CoolerInput", "QuadInput", "MapInput" })
                    Field<CheckBox>(view, name).IsChecked = true;
                Field<CheckBox>(view, "ConverterInput").IsChecked = false;

                tabs.SelectedItem = Field<TabItem>(view, "CountermeasureTab");
                Update(view);
                var modHint = Find<TextBlock>(tabs, text => text.Name == "PrimaryModHint");
                Check(modHint.Visibility == Visibility.Collapsed &&
                    modHint.GetBindingExpression(UIElement.VisibilityProperty)?.Status == BindingStatus.Active,
                    "the weapon mod hint binds and stays collapsed for countermeasures");
                Check(Equals(Find<ComboBox>(tabs, box => box.Name == "ActiveWeapon").SelectedItem, "Hüpfende Betty"),
                    "The saved countermeasure selection is visible");
                var chaffInput = Find<TextBox>(tabs, box => AutomationProperties.GetName(box) == "Menge Störspreu");
                Check(chaffInput.Text == "2", "Saved Chaff count is displayed");
                var countInputs = Descendants(tabs).OfType<TextBox>()
                    .Where(box => box.Name == "WeaponAmmo").ToArray();
                var maxButtons = Descendants(tabs).OfType<Button>()
                    .Where(button => button.Name == "WeaponMaxButton").ToArray();
                Click(Find<Button>(tabs, button => button.Name == "ClearWeaponsButton"));
                Update(view);
                Check(countInputs.Length == 5 && maxButtons.Length == 5 &&
                    countInputs.All(box => !box.IsEnabled && box.Text == "0") && maxButtons.All(button => !button.IsEnabled),
                    "Clearing all countermeasures disables the count inputs and Max buttons");
                Click(Find<Button>(tabs, button => button.Name == "SelectAllWeaponsButton"));
                Update(view);
                Check(countInputs.All(box => box.IsEnabled) && maxButtons.All(button => button.IsEnabled),
                    "Selecting the available countermeasures re-enables their controls");
                Click(Find<Button>(tabs, button => button.Name == "FillWeaponLimitButton"));
                Update(view);
                Check(chaffInput.Text == "12" && Find<TextBox>(tabs, box => AutomationProperties.GetName(box) == "Menge GunBoy").Text == "4",
                    "Countermeasure fill uses the individual game limits");
                WeaponCheck(tabs, "Hüpfende Betty").SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                SelectWeapon(tabs, 4);
                ChangeLanguage(view, "en");
                Update(view);
                Check(Equals(Field<TabItem>(view, "CountermeasureTab").Header, "Countermeasures") &&
                    Equals(Find<ComboBox>(tabs, box => box.Name == "ActiveWeapon").SelectedItem, "GunBoy") &&
                    Find<ComboBox>(tabs, box => box.Name == "ActiveWeapon").Items.Contains("Bouncing Betty") &&
                    Find<TextBox>(tabs, box => AutomationProperties.GetName(box) == "Count for Chaff").Text == "12",
                    "English updates captions and preserves draft values and active selection");
                ChangeLanguage(view, "de");
                Update(view);

                tabs.SelectedItem = Field<TabItem>(view, "InventoryTab");
                Update(view);
                var cargo = Field<ItemsControl>(view, "CargoInputs");
                var ships = Field<ItemsControl>(view, "ShipInputs");
                var inventory = Field<ListBox>(view, "SavedInventory").Items.Cast<string>().ToArray();
                Check(CountInput(cargo, 0).Text == "2" && inventory.Any(item => item.Contains("Mission cargo")) &&
                    inventory.All(item => !item.Contains("Saved Chaff")), "Saved inventory lists only player inventory entries");
                var pyro = Find<CheckBox>(ships, box => Equals(box.Content, "Pyro-GL"));
                var phoenix = Find<CheckBox>(ships, box => Equals(box.Content, "Phoenix"));
                Check(pyro.IsChecked == true && !pyro.IsEnabled && phoenix.IsChecked == false && phoenix.IsEnabled,
                    "Already allowed ships and available unlocks are distinguished");
                var blackPyro = Field<CheckBox>(view, "BlackPyroUnlockInput");
                var blackPyroMode = Field<Button>(view, "PreferBlackPyroButton");
                Check(Equals(blackPyro.Content, "Black Pyro") && blackPyro.IsChecked == true && blackPyroMode.IsEnabled,
                    "Black Pyro and its saved permission are visible");

                Text(CountInput(cargo, 0), "4");
                phoenix.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
                Update(view);
                Click(save);

                var saved = SaveFiles.Open(source);
                var options = saved.CurrentOptions();
                Check(saved.Energy == 200 && saved.Shields == 200 && options.Lives == 50 && options.Score == 999,
                    "WPF save writes edited player values");
                Check(options.Primary == 4 && options.Secondary == 19 && options.Ammo[19] == 65535,
                    "WPF save writes selected weapons and maximum ammo");
                Check(saved.Invulnerable && saved.IsCloaked && saved.HasEquipment("Afterburner") && saved.HasQuad && !saved.HasEquipment("Converter"),
                    "WPF save writes effects and equipment");
                Check(saved.HasRapidFire && rapidFire.IsChecked == true, "WPF saves and displays enabled rapid fire");
                Check(saved.RevealedRooms == saved.HighestRoom + 1 && map.IsChecked == true && !map.IsEnabled,
                    "Saving a revealed map leaves the map checkbox checked and disabled");
                Check(saved.InventoryItems.Any(item => item.Name == "Force Wall" && item.Count == 4)
                    && saved.CountermeasureItems.Any(item => item.Name == "Saved Chaff" && item.Count == 12)
                    && saved.CountermeasureItems.All(item => item.Name != "Saved Betty"), "WPF save writes inventory edits");
                Check(saved.ActiveCountermeasure?.Id == saved.CountermeasureWeaponId(3), "WPF saves the chosen active countermeasure");
                Check(saved.ShipPermissions == 0x40000023u && saved.ShipName == "Pyro-GL", "WPF saves the unlock by ship name");
                Check(Directory.GetFiles(root, "*.bak-*").Length == 2, "Both saves create backups");

                byte[] before = File.ReadAllBytes(source);
                Click(save);
                Check(File.ReadAllBytes(source).SequenceEqual(before), "Unchanged resave preserves exact bytes");
                Click(blackPyroMode);
                Update(view);
                Check(Find<CheckBox>(ships, box => Equals(box.Content, "Pyro-GL")).IsChecked == false && blackPyro.IsChecked == true,
                    "The Black Pyro button clears other visible permissions immediately");
                Click(save);
                Check(SaveFiles.Open(source).PrefersBlackPyro && !blackPyroMode.IsEnabled,
                    "WPF saves the Black Pyro briefing mode and shows the saved state");
                tabs.SelectedItem = player;
                Update(view);
                Click(Field<Button>(view, "EnergyHighButton"));
                Click(Field<Button>(view, "ShieldsHighButton"));
                Click(Field<Button>(view, "AfterburnerHighButton"));
                Click(save);
                var highValues = SaveFiles.Open(source);
                Check(highValues.Energy == 999999 && highValues.Shields == 999999 && highValues.Afterburner == 999999,
                    "WPF high-value presets save 999,999 for all three supplies");
                rapidFire.IsChecked = false;
                Click(save);
                Check(!SaveFiles.Open(source).HasRapidFire && rapidFire.IsChecked == false, "WPF can turn rapid fire off again");
                CheckFullyRevealedMap(view, fixture);
                CheckProtectionNotes(view, tabs, root);
                CheckGuideBotMaximums(view, tabs, root);
                CheckPrimaryWeaponModLink(view, tabs, fixture);
                Console.WriteLine(passed + " WPF assertions passed.");
            }
            finally
            {
                // Discard temporary edits before closing after a failed assertion.
                var reset = Field<Button>(view, "ResetButton");
                if (reset.IsEnabled)
                    Click(reset);
                view.Close();
            }
        }

        private void CheckPrimaryWeaponModLink(MainView view, TabControl tabs, string fixture)
        {
            const int smart = 13;
            string path = Path.Combine(Path.GetDirectoryName(fixture), "older-preview-save");
            var original = SaveFiles.Open(fixture);
            var options = original.CurrentOptions();
            options.Primary = smart;
            options.Owned[smart] = true;
            options.Ammo[smart] = 6;
            File.WriteAllBytes(path, original.Edit(options).Bytes);

            Check(view.OpenPath(path), "WPF opens a save with a primary selection from an older preview");
            tabs.SelectedItem = Field<TabItem>(view, "PrimaryTab");
            Update(view);
            var primary = Find<ComboBox>(tabs, box => box.Name == "ActiveWeapon");
            Check(primary.Items.Count == 10 && primary.SelectedIndex == -1,
                "the dropdown offers only the regular primary weapons");

            var hint = Find<TextBlock>(tabs, text => text.Name == "PrimaryModHint");
            double dropdownBottom = primary.TranslatePoint(new Point(0, primary.ActualHeight), tabs).Y;
            Check(hint.TranslatePoint(new Point(0, 0), tabs).Y >= dropdownBottom,
                "the mod hint is below the active primary selection");
            var link = hint.Inlines.OfType<Hyperlink>().Single();
            Check(hint.IsVisible && link.Inlines.OfType<Run>().Single().Text == "Waffen-Mod",
                "the primary hint links to the localized mod tab");
            link.RaiseEvent(new RoutedEventArgs(Hyperlink.ClickEvent));
            Update(view);
            Check(tabs.SelectedItem == Field<TabItem>(view, "WeaponModTab"), "the link opens the mod tab");

            Text(Field<TextBox>(view, "EnergyInput"), "125");
            Click(Field<Button>(view, "SaveButton"));
            var saved = SaveFiles.Open(path);
            Check(saved.Energy == 125 && saved.CurrentOptions().Primary == smart,
                "editing player values preserves a legacy primary selection");

            tabs.SelectedItem = Field<TabItem>(view, "PrimaryTab");
            Update(view);
            SelectWeapon(tabs, 0);
            Click(Field<Button>(view, "SaveButton"));
            var weapons = SaveFiles.Open(path).CurrentOptions();
            Check(weapons.Primary == 0 && weapons.Ammo[smart] == 6,
                "choosing a regular primary replaces the legacy selection while preserving secondary ammo");
        }

        private static void EditShip(MainView view, Button button, Action<SalvoDialog> edit)
        {
            // Exercise the actual button and modal owner. Close even when an assertion fails.
            var interaction = view.Dispatcher.InvokeAsync(() =>
            {
                var dialog = view.OwnedWindows.OfType<SalvoDialog>().Single();
                try { edit(dialog); }
                finally { if (dialog.IsVisible) dialog.Close(); }
            }, DispatcherPriority.ApplicationIdle);
            Click(button);
            interaction.Task.GetAwaiter().GetResult();
            Update(view);
        }

        private static bool IsYellow(TextBox input) =>
            input.Background is SolidColorBrush brush && brush.Color == Color.FromRgb(255, 242, 168);

        private void CheckPlayerNumbers(MainView view, TabControl tabs, TabItem player)
        {
            var energy = Field<TextBox>(view, "EnergyInput");
            var shields = Field<TextBox>(view, "ShieldsInput");
            var afterburner = Field<TextBox>(view, "AfterburnerInput");
            var warning = Field<TextBlock>(view, "InputWarning");
            var status = Field<TextBlock>(view, "Status");
            var german = CultureInfo.GetCultureInfo("de-DE");
            var swiss = CultureInfo.GetCultureInfo("de-CH");
            Check(LocalizationService.InitialLanguage(german, swiss) == "de-CH" &&
                LocalizationService.InitialLanguage(swiss, german) == "de-CH" &&
                LocalizationService.InitialLanguage(german, german) == "de" &&
                LocalizationService.InitialLanguage(CultureInfo.GetCultureInfo("en-US"), swiss) == "en",
                "Swiss settings select a point while keeping the Windows interface language");

            Check(energy.Text == "100,125" && shields.Text == "87,25" && afterburner.Text == "3,125",
                "the German player page loads decimal commas independently of Windows number settings");
            ChangeLanguage(view, "de-CH");
            Update(view);
            Check(energy.Text == "100.125" && shields.Text == "87.25" && afterburner.Text == "3.125" &&
                Equals(player.Header, "Spieler / Ausrüstung") && !view.Title.StartsWith("*", StringComparison.Ordinal),
                "a Swiss display change keeps German labels and does not create an edit");
            var measures = Field<TabItem>(view, "CountermeasureTab");
            Check(Equals(measures.Header, "Gegenmassnahmen") &&
                LocalizationService.T("ManagerLength") == "Grösse (KiB)" &&
                LocalizationService.T("FileReport", @"C:\Straße\saveg000", "hash", 2, "layout", 10, 1, 2, 3)
                    .Contains(@"C:\Straße\saveg000"),
                "Swiss UI spelling leaves the original file path intact");

            energy.Text = "0,0100";
            shields.Text = "0,0.1";
            afterburner.Text = "1000001";
            ChangeLanguage(view, "en");
            Update(view);
            Check(energy.Text == "0.0100" && !IsYellow(energy) && shields.Text == "0,0.1" &&
                IsYellow(shields) && IsYellow(afterburner) && warning.IsVisible && !status.IsVisible &&
                warning.Text.Contains("Shields"), "valid drafts keep their digits and invalid text stays editable");
            tabs.SelectedItem = Field<TabItem>(view, "HelpTab");
            Update(view);
            Check(!warning.IsVisible && status.IsVisible, "player warnings stay on the Player tab");
            tabs.SelectedItem = player;
            ChangeLanguage(view, "de");
            Update(view);
            Check(Equals(measures.Header, "Gegenmaßnahmen"), "switching back restores German spelling");
            Check(energy.Text == "0,0100" && warning.IsVisible && warning.Text.Contains("Schild"),
                "returning to the player page translates the pending warning");
            shields.Text = "0.01";
            Check(!IsYellow(shields) && warning.Text.Contains("Nachbrenner"), "the second error remains visible");
            afterburner.Text = "0,01";
            Update(view);
            Check(!IsYellow(afterburner) && !warning.IsVisible && status.IsVisible, "either separator clears the warning");
            ChangeLanguage(view, "de-CH");
            Update(view);
            Check(energy.Text == "0.0100" && shields.Text == "0.01" && afterburner.Text == "0.01" &&
                view.Title.StartsWith("*", StringComparison.Ordinal), "Swiss German preserves pending player edits");
            tabs.SelectedItem = Field<TabItem>(view, "ReviewTab");
            Click(Field<Button>(view, "ReviewButton"));
            string review = Field<TextBox>(view, "Review").Text;
            Check(review.Contains("Energie: 100.125 → 0.01") && review.Contains("Grösse:") &&
                review.Contains("Gegenmassnahmen:"), "the Swiss review uses a decimal point and ss");
            ChangeLanguage(view, "de");
            tabs.SelectedItem = player;
            Click(Field<Button>(view, "ResetButton"));
            Update(view);
            Check(!warning.IsVisible && energy.Text == "100,125" && afterburner.Text == "3,125",
                "reset restores player values in the selected display format");
        }

        private void CheckWeaponModTab(MainView view, string gameData, string installed, string legacyPath)
        {
            var tabs = Field<TabControl>(view, "EditorTabs");
            tabs.SelectedItem = Field<TabItem>(view, "WeaponModTab");
            Update(view);

            var inputs = Field<ItemsControl>(view, "ModShipInputs");
            var buttons = Descendants(inputs).OfType<Button>().Where(b => b.Name == "ModEditShip").ToArray();
            var ships = buttons.Select(b => (ModShipRow)b.DataContext).ToArray();
            var summaries = Descendants(inputs).OfType<TextBlock>().Where(t => t.Name == "ModShipSummary").ToArray();
            Check(ships.Select(ship => ship.Ship).SequenceEqual(WeaponMod.Ships) &&
                buttons.All(b => Equals(b.Content, "Schiff bearbeiten…") &&
                    AutomationProperties.GetName(b).Contains(((ModShipRow)b.DataContext).Ship)) &&
                summaries.Length == 4 && summaries.All(t => t.Text == "Keine Änderungen") &&
                !Descendants(inputs).Any(c => c is ComboBox || c is CheckBox),
                "the overview names each ship, summarizes its settings and offers one edit button");
            var install = Field<Button>(view, "ModInstallButton");
            var export = Field<Button>(view, "ModExportButton");
            var openMod = Field<Button>(view, "ModOpenExtraButton");
            var openGameFolder = Field<Button>(view, "ModOpenGameFolderButton");
            var exportHelp = Field<TextBlock>(view, "ModExportHelp");
            var reset = Field<Button>(view, "ModResetExtraButton");
            var settings = Field<StackPanel>(view, "ModSettings");
            var version = Field<ComboBox>(view, "ModInstallKind");
            var original = Field<ComboBoxItem>(view, "ModInstallGameFolder");
            var appData = Field<ComboBoxItem>(view, "ModInstallAppData");
            var target = Field<TextBlock>(view, "ModInstallPath");
            var template = Field<TextBlock>(view, "ModExtraName");
            var status = Field<TextBlock>(view, "Status");
            var cost = Field<TextBox>(view, "ModEnergyInput");
            var versionHint = Field<TextBlock>(view, "ModVersionHint");
            Check(Equals(original.Content, "Spielordner – 1.4 & 1.5 (getestet bis einschließlich c01ef38)") &&
                Equals(appData.Content, "AppData – 1.6 (getestet mit 4f2bb09)") &&
                versionHint.IsVisible && versionHint.Text.Contains("1.6 vor 67244d9") && versionHint.Text.Contains("Spielordner"),
                "German labels distinguish the tested build from the 1.6 path change");
            Check(version.SelectedItem == original && version.IsEnabled && openGameFolder.IsEnabled,
                "the game-folder destination is selected by default and setup remains available");
            Check(!settings.IsEnabled && settings.Opacity < 1 && !openMod.IsEnabled &&
                buttons.All(b => !b.IsEnabled) &&
                !cost.IsEnabled && !export.IsEnabled && !install.IsEnabled && target.ToolTip == null,
                "all mod settings are dimmed and disabled before a game folder is selected");
            Check(reset.Visibility == Visibility.Collapsed, "reset starts hidden");
            Check(Equals(install.Content, "Mod-Datei installieren") && Equals(export.Content, "Kopie exportieren…") &&
                exportHelp.Text.Contains("(optional)"),
                "the buttons name their actions and the export help explains that it is optional");
            version.SelectedItem = appData;
            view.SetWeaponModTemplate(installed);
            Update(view);
            Check(!settings.IsEnabled && target.ToolTip == null && template.Text == string.Empty &&
                ships.All(ship => ship.SelectedIndex == 0),
                "switching to AppData cannot load or open a mod before d3.hog is found");

            version.SelectedItem = original;
            string gameFolder = Path.GetDirectoryName(gameData);
            Check(view.SetWeaponModGameFolder(gameFolder) && settings.IsEnabled && settings.Opacity == 1 &&
                openMod.IsEnabled && buttons.All(b => b.IsEnabled) &&
                cost.IsEnabled && install.IsEnabled && export.IsEnabled &&
                target.Text == WeaponMod.OriginalInstallationPath(gameData) &&
                Field<TextBlock>(view, "ModBaseName").Text == gameFolder,
                "a folder containing d3.hog unlocks the settings and is the default destination");

            EditShip(view, buttons[0], editor =>
            {
                var projectile = Field<ComboBox>(editor, "ModProjectileInput");
                var quad = Field<CheckBox>(editor, "ModQuadInput");
                var sound = Field<CheckBox>(editor, "ModFiringSoundInput");
                var preview = Field<TextBlock>(editor, "ModFiringSoundName");
                Check(editor.Title == "Schiff bearbeiten" && Field<TextBlock>(editor, "ShipName").Text == ships[0].Ship &&
                    projectile.Items.Count == 11 && projectile.SelectedIndex == 0 && !quad.IsEnabled &&
                    !sound.IsEnabled && sound.IsChecked == true && Equals(sound.Content, "Sekundärton") &&
                    preview.Text == string.Empty && Field<TextBlock>(editor, "NoPatterns").IsVisible,
                    "Laser controls remain accessible when a template has no compatible firing patterns");
                projectile.SetCurrentValue(Selector.SelectedIndexProperty, 4);
                Update(editor);
                Check(quad.IsEnabled && sound.IsEnabled && preview.Text == "Pyro-Launch13",
                    "a fresh selection previews the launch sound from Table.gam");
                projectile.SetCurrentValue(Selector.SelectedIndexProperty, 5);
                Update(editor);
                Check(preview.Text == string.Empty, "selecting a weapon with no named launch sound clears the previous name");
                quad.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
                sound.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                Click(Descendants(editor).OfType<Button>().Single(b => b.IsCancel));
            });
            Check(ships[0].Choice(false) == null && !ships[0].QuadWithoutUpgrade && ships[0].UseSecondaryFiringSound &&
                summaries[0].Text == "Keine Änderungen", "cancel discards every Laser setting");

            version.SelectedItem = appData;
            Update(view);
            Check(target.Text == installed && template.Text == installed &&
                ships[0].SelectedIndex == 4 && ships[0].QuadWithoutUpgrade && ships[0].UseSecondaryFiringSound && cost.Text == "35" &&
                summaries[0].Text.Contains("Sekundärton") && status.Text == "Waffen-Mod geladen. Sekundärwaffenton erkannt.",
                "selecting AppData loads the user-folder template after the game folder is set");

            var warning = Field<TextBlock>(view, "InputWarning");
            string priorStatus = status.Text;
            cost.Text = "0,0.1";
            Update(view);
            Check(IsYellow(cost) && warning.IsVisible && warning.Text.Contains("Laser-Energie") && !status.IsVisible,
                "invalid Laser energy is marked before saving");
            cost.Text = "0.01";
            Update(view);
            Check(!IsYellow(cost) && !warning.IsVisible && status.IsVisible && status.Text == priorStatus,
                "a decimal point clears the warning in German and restores the previous status");
            cost.Text = "0,01";
            ChangeLanguage(view, "en");
            Update(view);
            Check(cost.Text == "0.01" && !warning.IsVisible, "English displays the same draft with a point");
            ChangeLanguage(view, "de");
            Update(view);
            Check(cost.Text == "0,01" && !warning.IsVisible, "German displays the same draft with a comma");
            ChangeLanguage(view, "de-CH");
            Update(view);
            Check(cost.Text == "0.01" && !warning.IsVisible && original.Content.ToString().Contains("einschliesslich") &&
                view.ModEditHint.Text.Contains("«Schiff bearbeiten»"),
                "Swiss German updates the Laser cost, installation label and editing hint together");
            cost.Text = "0..01";
            ChangeLanguage(view, "en");
            Update(view);
            Check(cost.Text == "0..01" && warning.IsVisible && warning.Text.Contains("Laser energy"),
                "switching languages preserves an invalid draft and translates its warning");
            tabs.SelectedItem = Field<TabItem>(view, "HelpTab");
            Update(view);
            Check(!warning.IsVisible && status.IsVisible, "the mod warning stays on its own tab");
            tabs.SelectedItem = Field<TabItem>(view, "WeaponModTab");
            Update(view);
            Check(warning.IsVisible, "the warning returns with the invalid field");
            cost.Text = "0.01";
            Check(Equals(original.Content, "Game folder – 1.4 & 1.5 (tested through c01ef38)") &&
                Equals(appData.Content, "AppData – 1.6 (tested on 4f2bb09)") &&
                versionHint.Text.Contains("1.6 before 67244d9") && versionHint.Text.Contains("game folder") &&
                version.SelectedItem == appData && target.Text == installed,
                "English version labels retain the selected destination and explain early 1.6 builds");
            Check(Equals(buttons[0].Content, "Edit ship…") &&
                summaries[0].Text == "Laser → Smart Missile · Quad · Secondary sound",
                "changing language refreshes the overview and retains all settings");

            byte[] previous = File.ReadAllBytes(installed);
            EditShip(view, buttons[0], editor =>
            {
                var quad = Field<CheckBox>(editor, "ModQuadInput");
                var sound = Field<CheckBox>(editor, "ModFiringSoundInput");
                Check(Equals(Field<ComboBox>(editor, "ModProjectileInput").SelectedItem, "Smart Missile") &&
                    quad.IsChecked == true && sound.IsChecked == true && Equals(sound.Content, "Secondary sound") &&
                    Field<TextBlock>(editor, "ModFiringSoundName").Text == "Pyro-Launch13",
                    "the ship dialog shows the imported projectile, Quad option and sound in English");
                quad.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                sound.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                Click(Descendants(editor).OfType<Button>().Single(b => b.IsDefault));
            });
            Check(summaries[0].Text == "Laser → Smart Missile" && summaries.Skip(1).All(t => t.Text == "No changes"),
                "confirming updates only the active ship summary");
            cost.Text = "0";
            Click(install);
            Check(warning.IsVisible && IsYellow(cost) && File.ReadAllBytes(installed).SequenceEqual(previous),
                "zero Laser energy cannot overwrite the installed mod");
            cost.Text = "0,01";
            Update(view);
            Check(!warning.IsVisible && !IsYellow(cost) && File.ReadAllBytes(installed).SequenceEqual(previous),
                "a comma is valid in English and editing only changes the draft until Install is clicked");
            Click(install);
            var saved = WeaponMod.ReadConfiguration(installed)[0];
            Check(saved.Weapon == 13 && saved.Energy == .01f && cost.Text == "0.01" &&
                !saved.QuadWithoutUpgrade && !saved.UseSecondaryFiringSound &&
                File.ReadAllBytes(Directory.GetFiles(Path.GetDirectoryName(installed), "extra.gam.bak-*").Single()).SequenceEqual(previous),
                "install updates the existing file and keeps a backup without a save dialog");

            Check(!view.SetWeaponModGameFolder(Path.GetDirectoryName(installed)) &&
                !settings.IsEnabled && !openMod.IsEnabled && target.ToolTip == null && template.Text == string.Empty,
                "a folder without d3.hog clears the target and disables all mod settings again");
            Check(view.SetWeaponModGameFolder(gameFolder), "valid game folder can be selected after an invalid one");

            version.SelectedItem = original;
            Update(view);
            Check(target.Text == WeaponMod.OriginalInstallationPath(gameData) && ships[0].SelectedIndex == 0,
                "original-game mode shows the game-folder target and loads its template");
            byte[] beforeSoundOffer = File.ReadAllBytes(installed);
            var declined = RespondToDialogs(view, owner => Win32TestUi.AnswerConfirmation(owner, Win32TestUi.No));
            view.SetWeaponModTemplate(installed, offerSoundUpgrade: true);
            declined.GetAwaiter().GetResult();
            Update(view);
            Check(template.Text == installed && ships[0].SelectedIndex == 4 && ships.All(ship => !ship.UseSecondaryFiringSound) &&
                ships[0].SoundFor(ships[0].SelectedIndex) == "Pyro-Launch13" && cost.Text == "0.01" && reset.IsVisible &&
                status.Text == "Weapon mod loaded. Firing sound differs from the secondary weapon's sound.",
                "declining the sound offer keeps the imported choices and reports the sound difference");

            byte[] legacyBytes = File.ReadAllBytes(legacyPath);
            var accepted = RespondToDialogs(view, owner => Win32TestUi.AnswerConfirmation(owner, Win32TestUi.Yes));
            view.SetWeaponModTemplate(legacyPath, offerSoundUpgrade: true);
            accepted.GetAwaiter().GetResult();
            Update(view);
            Check(ships.All(ship => ship.SelectedIndex == 4 && ship.UseSecondaryFiringSound &&
                    ship.SoundFor(ship.SelectedIndex) == "Fixture-Launch13") &&
                summaries.All(t => t.Text.Contains("Secondary sound")) &&
                status.Text.StartsWith("Secondary firing sound selected.", StringComparison.Ordinal) &&
                File.ReadAllBytes(legacyPath).SequenceEqual(legacyBytes) && File.ReadAllBytes(installed).SequenceEqual(beforeSoundOffer),
                "accepting prepares the sound for all four v1.1 fixture ships without writing either file");
            Click(reset);
            Update(view);
            Check(ships.All(ship => ship.SelectedIndex == 0 && ship.UseSecondaryFiringSound) &&
                summaries.All(t => t.Text == "No changes") && reset.Visibility == Visibility.Collapsed,
                "reset returns to the new mod defaults when there is no template in the game folder");

            string sample = Path.Combine(Path.GetDirectoryName(legacyPath), "salvos-base.gam");
            byte[] before = File.ReadAllBytes(sample);
            string mixed = Path.Combine(Path.GetDirectoryName(legacyPath), "mixed-energy.gam");
            var choices = new WeaponModChoice[WeaponMod.Ships.Count];
            choices[0] = new WeaponModChoice(11, false, .01f);
            choices[1] = new WeaponModChoice(11, false, .2f);
            File.WriteAllBytes(mixed, WeaponMod.Build(before, before, choices, 0));
            view.SetWeaponModTemplate(mixed);
            ChangeLanguage(view, "de");
            Update(view);
            Check(cost.Text == "" && !IsYellow(cost) && !warning.IsVisible &&
                ships[0].Choice(true).Energy == .01f && ships[1].Choice(true).Energy == .2f,
                "switching languages keeps a mixed template blank and preserves per-ship energy");
            ChangeLanguage(view, "en");
            view.SetWeaponModTemplate(sample);
            Update(view);
            var magnum = ships[2];
            var dialog = new SalvoDialog(magnum) { Owner = view };
            try
            {
                dialog.Show();
                Update(dialog);
                Check(dialog.Entries[0].Section == "Primary weapons" && dialog.Entries[2].Section == "Secondary weapons" &&
                    !Field<TextBlock>(dialog, "NoPatterns").IsVisible, "the ship dialog labels both weapon groups");
                var projectile = Field<ComboBox>(dialog, "ModProjectileInput");
                projectile.SetCurrentValue(Selector.SelectedIndexProperty, 2);
                Update(dialog);
                Field<CheckBox>(dialog, "ModQuadInput").SetCurrentValue(ToggleButton.IsCheckedProperty, true);
                var inputsByMode = Descendants(dialog).OfType<TextBox>().Where(t => t.Name == "Cost")
                    .ToDictionary(t => ((SalvoEntry)t.DataContext).Mode);
                var toggles = Descendants(dialog).OfType<CheckBox>().Where(c => c.Name == "Pattern")
                    .ToDictionary(c => ((SalvoEntry)c.DataContext).Mode);
                var widths = Descendants(dialog).OfType<ComboBox>().Where(c => c.Name == "SalvoWidth" && c.IsVisible).ToArray();
                Check(inputsByMode.Count == 6 && widths.Length == 4 &&
                    widths.Select(c => ((SalvoEntry)c.DataContext).Mode).SequenceEqual(new[] {
                        Salvo.Concussion, Salvo.Homing, Salvo.Frag, Salvo.Napalm }) &&
                    widths.All(c => c.SelectedIndex == 0 && Equals(c.SelectedItem, "1 × (default)")) &&
                    toggles[Salvo.TripleNapalm].IsChecked == true && !toggles[Salvo.TripleNapalm].IsEnabled &&
                    !inputsByMode[Salvo.Concussion].IsEnabled && inputsByMode[Salvo.Concussion].Text == "1",
                    "six Magnum rows with Concussion before Homing and single shots by default");
                Check(Equals(widths[0].Items[2], "4 ×") && widths.Skip(1).All(c => Equals(c.Items[2], "4 × (experimental)")),
                    "only the three four-shot patterns with new point assignments are experimental");
                widths[0].SetCurrentValue(Selector.SelectedIndexProperty, 1);
                Update(dialog);
                var concussion = inputsByMode[Salvo.Concussion];
                Check(concussion.IsEnabled && concussion.Text == "2", "paired Concussion has a default cost of two rounds");
                concussion.SetCurrentValue(TextBox.TextProperty, "7");
                widths[0].SetCurrentValue(Selector.SelectedIndexProperty, 2);
                widths[1].SetCurrentValue(Selector.SelectedIndexProperty, 1);
                toggles[Salvo.TripleOmega].SetCurrentValue(ToggleButton.IsCheckedProperty, true);
                Update(dialog);
                Check(concussion.Text == "4" && inputsByMode[Salvo.Homing].Text == "2", "widths and cost defaults are independent");
                widths[0].SetCurrentValue(Selector.SelectedIndexProperty, 1);
                Update(dialog);
                Check(concussion.Text == "7", "switching back retains a draft cost");
                widths[0].SetCurrentValue(Selector.SelectedIndexProperty, 2);
                Update(dialog);
                var omega = inputsByMode[Salvo.TripleOmega];
                var message = Field<TextBlock>(dialog, "Error");
                omega.SetCurrentValue(TextBox.TextProperty, "0,0.1");
                concussion.SetCurrentValue(TextBox.TextProperty, "1.5");
                Update(dialog);
                Check(IsYellow(omega) && IsYellow(concussion) && message.Text.Contains("Omega"),
                    "all invalid costs are marked and the first is named");
                omega.SetCurrentValue(TextBox.TextProperty, "0,01");
                Update(dialog);
                Check(!IsYellow(omega) && IsYellow(concussion) && message.Text.Contains("Concussion"),
                    "correcting one cost keeps the remaining warning");
                Check(!dialog.TryApply() && magnum.Choice(false) == null && summaries[2].Text == "No changes",
                    "bad ammo cost prevents Laser and salvo changes from leaking into the draft");
                widths[0].SetCurrentValue(Selector.SelectedIndexProperty, 0);
                Update(dialog);
                Check(!IsYellow(concussion) && message.Text == "", "inactive fields do not raise warnings");
                widths[0].SetCurrentValue(Selector.SelectedIndexProperty, 2);
                Update(dialog);
                Check(IsYellow(concussion), "returning to an invalid draft restores the warning");
                concussion.SetCurrentValue(TextBox.TextProperty, "1");
                inputsByMode[Salvo.Homing].SetCurrentValue(TextBox.TextProperty, "0");
                Update(dialog);
                Check(!IsYellow(concussion) && message.Text == "", "correction clears the warning before OK");
                Check(dialog.TryApply(), "apply separate costs, accepting a decimal comma");
                var salvo = magnum.Choice(false);
                Check(salvo.Weapon == 11 && salvo.QuadWithoutUpgrade && salvo.UseSecondaryFiringSound && salvo.Salvos == (Salvo.MagnumFour | Salvo.Homing | Salvo.TripleOmega) &&
                    salvo.SalvoCosts[Salvo.MagnumFour] == 1 && salvo.SalvoCosts[Salvo.Homing] == 0 &&
                    salvo.SalvoCosts[Salvo.TripleOmega] == .01f && File.ReadAllBytes(sample).SequenceEqual(before),
                    "Laser and pattern changes apply together without touching the template");
                Update(view);
                Check(summaries[2].Text == "Laser → Homing Missile · Quad · Secondary sound · 3 firing patterns",
                    "the overview combines the Laser replacement and pattern count");
            }
            finally { dialog.Close(); }
            var black = new SalvoDialog((ModShipRow)buttons[3].DataContext);
            Check(black.Entries[2].Mode == Salvo.Concussion && black.Entries[3].Mode == Salvo.Homing &&
                black.Entries.All(item => !item.HasWidths) &&
                black.Entries.Count(item => item.Enabled && !item.Editable) == 3 &&
                black.Entries.Count(item => !item.Enabled && item.Editable) == 3 &&
                black.Entries.Any(item => item.Editable && item.Mode == Salvo.TripleNapalm),
                "Black Pyro retains built-in modes and offers triple Napalm, Frag and Napalm Rocket");
            black.Close();
            var cancel = new SalvoDialog(magnum);
            Check(cancel.Entries.Single(e => e.Mode == Salvo.TripleOmega).Value == "0.01",
                "energy reopens without extra digits");
            var restored = cancel.Entries.Single(e => e.Mode == Salvo.MagnumFour);
            Check(restored.Selection == 2 && restored.Value == "1", "the selected width and cost reopen together");
            restored.Value = "15";
            ((LaserDraft)cancel.DataContext).SelectedIndex = 0;
            cancel.Close();
            Check(magnum.Choice(false).SalvoCosts[Salvo.MagnumFour] == 1 && magnum.Choice(false).Weapon == 11,
                "closing the dialog discards unconfirmed costs and Laser edits");
            EditShip(view, buttons[2], editor =>
            {
                Field<ComboBox>(editor, "ModProjectileInput").SetCurrentValue(Selector.SelectedIndexProperty, 0);
                Update(editor);
                Check(!Field<CheckBox>(editor, "ModQuadInput").IsEnabled &&
                    Field<TextBlock>(editor, "ModFiringSoundName").Text == string.Empty,
                    "keeping the Laser hides the preview and disables Laser-specific options");
                Click(Descendants(editor).OfType<Button>().Single(b => b.IsDefault));
            });
            Check(magnum.Choice(false).Weapon == -1 && summaries[2].Text == "3 firing patterns",
                "salvos can still be applied without a Laser replacement");
            ChangeLanguage(view, "de");
            var translated = new SalvoDialog(magnum);
            Check(translated.Entries.Single(e => e.Mode == Salvo.TripleOmega).Value == "0,01",
                "the ship dialog reopens the same energy in German");
            translated.Close();
            ChangeLanguage(view, "de-CH");
            var swiss = new SalvoDialog(magnum);
            Check(swiss.Entries.Single(e => e.Mode == Salvo.TripleOmega).Value == "0.01" &&
                swiss.Entries[2].Label == "Erschütterungsgeschoss" && swiss.Entries[3].Label == "Zielpeilgeschoss",
                "the ship dialog reopens with Swiss spelling and a decimal point");
            swiss.Close();
            ChangeLanguage(view, "en");
            EditShip(view, buttons[2], editor =>
            {
                foreach (var entry in editor.Entries.Where(e => e.HasWidths))
                    entry.Selection = entry.Mode == Salvo.MagnumFour ? 2 : 0;
                editor.Entries.Single(e => e.Mode == Salvo.TripleOmega).Enabled = false;
                Click(Descendants(editor).OfType<Button>().Single(b => b.IsDefault));
            });
            Check(summaries[2].Text == "4 × Concussion Missile", "a single pattern is named in the overview");
            ChangeLanguage(view, "de");
            var german = new SalvoDialog(magnum);
            Check(german.Entries[2].Label == "Erschütterungsgeschoß" && german.Entries[2].Widths[0] == "1 × (Standard)" &&
                german.Entries[3].Label == "Zielpeilgeschoß" && german.Entries.Skip(3).All(e => e.Widths[2] == "4 × (experimentell)"),
                "German labels explain the default and all three experimental widths");
            german.Close();
            view.SetWeaponModTemplate(Path.Combine(Path.GetDirectoryName(legacyPath), "salvos-primary-base.gam"));
            Update(view);
            EditShip(view, buttons[0], editor =>
            {
                var cycle = editor.Entries.Single(e => (e.Mode & WeaponMod.Microwaves) != 0);
                var combo = Descendants(editor).OfType<ComboBox>().Single(c => c.Name == "SalvoWidth" && c.DataContext == cycle);
                Check(!cycle.Enabled && cycle.Widths.Length == 4 && cycle.Widths[1].Contains("1 aus 4"),
                    "the Phoenix choice describes one active point of four");
                combo.SetCurrentValue(Selector.SelectedIndexProperty, 1);
                Update(editor);
                Check(cycle.Mode == Salvo.PhoenixMicrowave && cycle.Unit == "Energie", "Phoenix uses energy");
                cycle.Value = "0,125";
                combo.SetCurrentValue(Selector.SelectedIndexProperty, 2);
                Update(editor);
                Check(cycle.Mode == Salvo.MagnumMicrowave && cycle.Value == "0,3", "Magnum keeps its own cost");
                combo.SetCurrentValue(Selector.SelectedIndexProperty, 1);
                Update(editor);
                Check(cycle.Value == "0,125", "switching back keeps the draft energy");
                editor.Entries.Single(e => e.Mode == Salvo.TripleFusion).Enabled = true;
                Click(Descendants(editor).OfType<Button>().Single(b => b.IsDefault));
            });
            var primary = ships[0].Choice(false);
            Check(primary.Salvos == (Salvo.PhoenixMicrowave | Salvo.TripleFusion) &&
                primary.SalvoCosts[Salvo.PhoenixMicrowave] == .125f, "new primary choices apply together");
            Click(reset);
            Update(view);

            tabs.SelectedItem = Field<TabItem>(view, "HelpTab");
            Update(view);
        }

        private void CheckHelpLinks(MainView view)
        {
            var tabs = Field<TabControl>(view, "EditorTabs");
            tabs.SelectedItem = Field<TabItem>(view, "HelpTab");
            Update(view);

            var about = Field<GroupBox>(view, "AboutGroup");
            var levelChangeGroup = Field<GroupBox>(view, "HelpLevelChangeGroup");
            var levelChangeText = Field<TextBlock>(view, "HelpLevelChangeText");
            string germanLevelChangeText = levelChangeText.Text;
            var licenseText = Field<TextBlock>(view, "AboutLicenseText");
            var license = (Hyperlink)view.FindName("AboutLicenseLink");
            var notices = (Hyperlink)view.FindName("AboutNoticesLink");
            var historicalLicense = (Hyperlink)view.FindName("AboutHistoricalLicenseLink");
            var repository = (Hyperlink)view.FindName("AboutRepositoryLink");
            string appDirectory = AppDomain.CurrentDomain.BaseDirectory;

            Check(about.IsVisible && repository.IsEnabled &&
                repository.NavigateUri.AbsoluteUri == "https://github.com/ixylon88/Descent3_Trainer",
                "Help provides the GitHub repository link before loading any save");
            Check(levelChangeGroup.IsVisible && !string.IsNullOrWhiteSpace(germanLevelChangeText) &&
                levelChangeText.GetBindingExpression(TextBlock.TextProperty)?.Status == BindingStatus.Active,
                "the new level-change help is shown without a loaded save");
            Check(licenseText.IsVisible && license.NavigateUri?.LocalPath == Path.Combine(appDirectory, "LICENSE"),
                "Help links to the bundled GPL");
            Check(notices.NavigateUri?.LocalPath == Path.Combine(appDirectory, "HINWEIS.txt") &&
                historicalLicense.NavigateUri?.LocalPath ==
                    Path.Combine(appDirectory, "docs", "origin", "LICENSE-MIT-from-old-Win98-package.txt"),
                "Help links to the German notices and the bundled historical MIT text");
            Check(Equals(about.Header, "Über") && ((Run)license.Inlines.FirstInline).Text == "GNU GPL v3" &&
                ((Run)notices.Inlines.FirstInline).Text == "Lizenz- und Herkunftshinweise" &&
                ((Run)repository.Inlines.FirstInline).Text == "GitHub-Repository",
                "About and its links have German captions");

            ChangeLanguage(view, "en");
            Update(view);
            Check(Equals(about.Header, "About") && ((Run)notices.Inlines.FirstInline).Text == "License and attribution notices" &&
                notices.NavigateUri?.LocalPath == Path.Combine(appDirectory, "NOTICE.txt") &&
                ((Run)repository.Inlines.FirstInline).Text == "GitHub repository",
                "About and its links update when switching to English");
            Check(!string.IsNullOrWhiteSpace(levelChangeText.Text) && levelChangeText.Text != germanLevelChangeText,
                "the level-change help switches from German to English");

            ChangeLanguage(view, "de");
            tabs.SelectedItem = Field<TabItem>(view, "HelpTab");
            Update(view);
        }

        private void CheckFullyRevealedMap(MainView view, string fixture)
        {
            var original = SaveFiles.Open(fixture);
            byte[] bytes = (byte[])original.Bytes.Clone();
            // Reveal the level's room slots and keep the rest of the stored map as-is.
            for (int i = 0; i <= original.HighestRoom; i++)
                bytes[original.MapOffset + i] = 1;

            string path = Path.Combine(Path.GetDirectoryName(fixture), "full-map-save");
            File.WriteAllBytes(path, bytes);
            Check(view.OpenPath(path), "WPF opens a map with every room slot revealed");
            var map = Field<CheckBox>(view, "MapInput");
            Check(map.IsChecked == true && !map.IsEnabled, "A fully revealed map loads checked and disabled");
            Click(Field<Button>(view, "SaveButton"));
            Check(File.ReadAllBytes(path).SequenceEqual(bytes), "The disabled map checkbox preserves the saved map bytes");
        }

        private void CheckProtectionNotes(MainView view, TabControl tabs, string root)
        {
            string path = Path.Combine(root, "fixture32");
            byte[] bytes = File.ReadAllBytes(path);
            ChangeLanguage(view, "de");
            Check(view.OpenPath(path), "open a save without Wingnut or a supported bot");
            tabs.SelectedItem = Field<TabItem>(view, "InventoryTab");
            Update(view);
            var cargo = Field<ItemsControl>(view, "CargoInputs");
            var note = Find<TextBlock>(cargo.ItemContainerGenerator.ContainerFromIndex(1), b => b.Name == "SupplyRestriction");
            Check(!CountInput(cargo, 1).IsEnabled && CountInput(cargo, 1).Text == "–" && note.IsVisible &&
                note.Text.Contains("Definition fehlt"), "Go Wingnut explains the lock without implying a zero count");
            ChangeLanguage(view, "en");
            Update(view);
            Check(note.Text.Contains("No definition"), "the lock explanation follows language changes");
            tabs.SelectedItem = Field<TabItem>(view, "GuideBotTab");
            Update(view);
            var info = Field<TextBlock>(view, "GuideBotInfo");
            Check(info.IsVisible && info.Text.Contains("locked") && info.Text.Contains("preserved") &&
                !Field<Grid>(view, "GuideBotEditor").IsVisible, "Guide-Bot lock stays readable without unverified fields");
            Check(File.ReadAllBytes(path).SequenceEqual(bytes) && !view.Title.StartsWith("*", StringComparison.Ordinal),
                "displaying and translating lock reasons leaves the save untouched");
            Check(view.OpenPath(Path.Combine(root, "fixture32-loadout")), "open a defined inventory after a locked one");
            tabs.SelectedItem = Field<TabItem>(view, "InventoryTab");
            Update(view);
            Check(CountInput(cargo, 1).IsEnabled && CountInput(cargo, 1).Text == "0" &&
                !Find<TextBlock>(cargo.ItemContainerGenerator.ContainerFromIndex(1), b => b.Name == "SupplyRestriction").IsVisible,
                "zero stock remains editable and clears the previous notice");
            ChangeLanguage(view, "de");
        }

        private void CheckGuideBotMaximums(MainView view, TabControl tabs, string fixtureFolder)
        {
            string source = Path.Combine(fixtureFolder, "guidebot-save");
            File.Copy(Path.Combine(fixtureFolder, "fixture32-guidebot"), source);
            Check(view.OpenPath(source), "WPF opens the Guide-Bot fixture");
            tabs.SelectedItem = Field<TabItem>(view, "GuideBotTab");
            Update(view);

            Check(Field<Grid>(view, "GuideBotEditor").IsVisible &&
                !Field<TextBlock>(view, "GuideBotInfo").Text.Contains("gesperrt"), "a verified bot clears the lock explanation");
            var selectAll = Field<Button>(view, "GuideBotSelectAll");
            var clearAll = Field<Button>(view, "GuideBotClearAll");
            var fillOwned = Field<Button>(view, "GuideBotFillOwned");
            Check(((Panel)selectAll.Parent).Children.Cast<Button>().SequenceEqual(new[] { selectAll, clearAll, fillOwned }),
                "The Guide-Bot bulk buttons follow the weapon tabs' order");

            var supplies = Field<ItemsControl>(view, "GuideBotSupplies");
            var inputs = Descendants(supplies).OfType<TextBox>().Where(box => box.Name == "GuideBotCount").ToArray();
            Check(inputs.Length == GuideBotData.PowerupCount, "All five Guide-Bot supply fields are displayed");
            string maximum = GuideBotData.MaximumCount.ToString(CultureInfo.CurrentCulture);
            string[] expected = inputs.Select(box => box.Text).ToArray();
            for (int i = 0; i < inputs.Length; i++)
            {
                var row = supplies.ItemContainerGenerator.ContainerFromIndex(i);
                var max = Find<Button>(row, button => button.Name == "GuideBotMax");
                Check(max.IsEnabled, "The Guide-Bot Max button is available for the saved supply");
                Click(max);
                Update(view);
                expected[i] = maximum;
                Check(inputs.Select(box => box.Text).SequenceEqual(expected), "Guide-Bot Max changes only its own supply");
            }

            Click(clearAll);
            Update(view);
            Check(inputs.All(box => box.Text == "0"), "Guide-Bot Clear all empties every supply");

            Text(inputs[0], "3");
            Text(inputs[2], "5");
            Click(fillOwned);
            Update(view);
            Check(inputs.Select(box => box.Text).SequenceEqual(new[] { maximum, "0", maximum, "0", "0" }),
                "Guide-Bot Owned: 127 fills only stocked rows");

            Click(selectAll);
            Update(view);
            Check(inputs.Select(box => box.Text).SequenceEqual(new[] { maximum, "1", maximum, "1", "1" }),
                "Guide-Bot Select all stocks empty rows without changing existing counts");
            Click(fillOwned);
            Click(Field<Button>(view, "SaveButton"));
            var bot = SaveFiles.Open(source).GuideBot;
            Check(bot != null && bot.Counts.SequenceEqual(Enumerable.Repeat(GuideBotData.MaximumCount, GuideBotData.PowerupCount)),
                "The Guide-Bot supply maximums survive save and reopen");
        }

        private static void SelectWeapon(TabControl tabs, int index) =>
            Find<ComboBox>(tabs, box => box.Name == "ActiveWeapon").SetCurrentValue(Selector.SelectedIndexProperty, index);
        private static CheckBox WeaponCheck(DependencyObject tab, string name) =>
            Find<CheckBox>(tab, box => AutomationProperties.GetName(box) == name);
        private static TextBox CountInput(ItemsControl items, int index) =>
            Find<TextBox>(items.ItemContainerGenerator.ContainerFromIndex(index), box => box.Name == "SupplyCount");
        private static void Text(TextBox input, string text) => input.SetCurrentValue(TextBox.TextProperty, text);

        private static T Find<T>(DependencyObject root, Func<T, bool> matches) where T : DependencyObject
        {
            var result = Descendants(root).OfType<T>().FirstOrDefault(matches);
            return result ?? throw new InvalidOperationException(typeof(T).Name + " not found");
        }

        private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                yield return child;
                foreach (var descendant in Descendants(child))
                    yield return descendant;
            }
        }

        private void Check(bool condition, string description)
        {
            if (!condition)
                throw new InvalidOperationException(description);
            passed++;
            Console.WriteLine("PASS: " + description);
        }
    }
}
