// SPDX-License-Identifier: GPL-3.0-or-later
using D3SaveEditor.Core;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    public partial class MainView
    {
        private const float DefaultModEnergy = 20;
        private readonly string modUserDirectory;
        private ModShipRow[] modShips;
        private string modGameData, modExtra;
        private bool modHasMixedEnergy;

        private static string DefaultModUserDirectory()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return string.IsNullOrEmpty(appData) ? null : Path.Combine(appData, "Outrage Entertainment", "Descent 3");
        }

        private string ModInstallationPath
        {
            get
            {
                if (modGameData == null)
                    return null;

                if (ModInstallKind.SelectedItem == ModInstallGameFolder)
                    return WeaponMod.OriginalInstallationPath(modGameData);

                return modUserDirectory == null ? null : Path.Combine(modUserDirectory, WeaponMod.ExtraFileName);
            }
        }

        private void InitializeWeaponMod()
        {
            modShips = WeaponMod.Ships.Select(ship => new ModShipRow(ship)).ToArray();
            ModShipInputs.ItemsSource = modShips;
            ModEnergyInput.TextChanged += (sender, e) => RefreshModEnergy();
            EditorTabs.SelectionChanged += (sender, e) =>
            {
                if (e.OriginalSource != EditorTabs) return;
                if (WeaponModTab.IsSelected) RefreshModUninstall();
                RefreshModEnergy();
            };
            Activated += (sender, e) =>
            {
                if (WeaponModTab.IsSelected) RefreshModUninstall();
            };
            RefreshWeaponModPaths(loadConfiguration: true);
        }

        private bool RefreshModUninstall()
        {
            ModUninstallButton.IsEnabled = ManagedFiles.CanUninstallMod(ModInstallationPath);
            return ModUninstallButton.IsEnabled;
        }

        private void RefreshWeaponModText()
        {
            foreach (var ship in modShips)
                ship.RefreshText();

            RefreshWeaponModPaths();
            RefreshModEnergyHint();
            if (WeaponMod.TryParseLaserEnergy(ModEnergyInput.Text, out float energy))
                ModEnergyInput.Text = ModShipRow.FormatCost(energy);
        }

        private void RefreshWeaponModPaths(bool loadConfiguration = false, bool offerSoundUpgrade = false,
            bool refreshSounds = false)
        {
            string target = ModInstallationPath;
            string gameFolder = modGameData == null ? null : Path.GetDirectoryName(modGameData);
            IReadOnlyList<WeaponModChoice> choices = null;
            string[][] soundNames = null;
            SalvoOptions[] salvos = null;
            bool readSounds = loadConfiguration || refreshSounds;
            bool loadedConfiguration = false;
            GameFolderPath.Text = gameFolder ?? "—";
            ModBaseName.Text = gameFolder ?? T("ModBaseHint");
            ModBaseName.ToolTip = gameFolder;

            try
            {
                string template = modExtra ?? WeaponMod.FindExtraSource(modGameData, target);
                ModExtraName.Text = template ?? string.Empty;
                ModExtraName.ToolTip = template;
                if (readSounds && modGameData != null)
                    choices = WeaponMod.ReadConfiguration(modGameData, template, out soundNames, out salvos);
                loadedConfiguration = loadConfiguration;
            }
            catch (Exception ex) when (ex is FormatProblem || ex is IOException || ex is UnauthorizedAccessException)
            {
                ModExtraName.Text = ex.Message;
                ModExtraName.ToolTip = ex.Message;
            }

            ModInstallPath.Text = target ?? T("ModNoInstallPath");
            ModInstallPath.ToolTip = target;
            ModSettings.IsEnabled = modGameData != null;
            ModResetExtraButton.Visibility = modExtra == null ? Visibility.Collapsed : Visibility.Visible;
            ModInstallButton.IsEnabled = ManageModsButton.IsEnabled = target != null;
            RefreshModUninstall();
            if (readSounds || modGameData == null)
                for (int i = 0; i < modShips.Length; i++)
                {
                    modShips[i].SetSecondaryFiringSoundNames(soundNames?[i]);
                    modShips[i].SetPatterns(salvos?[i], loadConfiguration);
                }

            if (loadedConfiguration)
                LoadModConfiguration(choices, offerSoundUpgrade);
            RefreshModEnergy();
        }

        private void LoadModConfiguration(IReadOnlyList<WeaponModChoice> choices, bool offerSoundUpgrade)
        {
            bool newMod = choices == null || choices.All(choice => choice == null || choice.Weapon < 0);
            for (int i = 0; i < modShips.Length; i++)
                modShips[i].LoadChoice(choices?[i], newMod);

            float[] costs = modShips.Where(ship => ship.ImportedEnergy.HasValue)
                .Select(ship => ship.ImportedEnergy.Value).Distinct().ToArray();
            modHasMixedEnergy = costs.Length > 1;
            ModEnergyInput.Text = modHasMixedEnergy ? string.Empty :
                ModShipRow.FormatCost(costs.Length == 1 ? costs[0] : DefaultModEnergy);
            RefreshModEnergyHint();

            if (modGameData != null)
                ShowModFiringSoundOptions(choices, offerSoundUpgrade);
        }

        private void ShowModFiringSoundOptions(IReadOnlyList<WeaponModChoice> choices, bool offerUpgrade)
        {
            var candidates = modShips.Where((ship, i) => choices?[i]?.CanEnableSecondaryFiringSound == true).ToArray();
            if (candidates.Length == 0)
            {
                Status.Text = T(choices?.Any(choice => choice?.UseSecondaryFiringSound == true) == true
                    ? "ModSoundRecognized" : "ModSettingsLoaded");
                return;
            }

            Status.Text = T("ModSoundAvailable");
            if (!offerUpgrade)
                return;

            string ships = string.Join(", ", candidates.Select(ship => ship.Ship));
            if (MessageBox.Show(this, T("ModSoundOffer", ships), T("WeaponModTab"), MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            foreach (var ship in candidates)
                ship.EnableSecondarySound();
            Status.Text = T("ModSoundPrepared");
        }

        private void RefreshModEnergyHint() => ModEnergyInput.ToolTip = modHasMixedEnergy ? T("ModMixedEnergy") : null;

        private bool TryReadModEnergy(out float energy, out bool keepCosts)
        {
            energy = DefaultModEnergy;
            keepCosts = modHasMixedEnergy && string.IsNullOrWhiteSpace(ModEnergyInput.Text);
            return keepCosts || !modShips.Any(row => row.SelectedIndex > 0) ||
                WeaponMod.TryParseLaserEnergy(ModEnergyInput.Text, out energy);
        }

        private void RefreshModEnergy()
        {
            bool invalid = modGameData != null && !TryReadModEnergy(out _, out _);
            if (invalid) ModEnergyInput.Background = (Brush)FindResource("InvalidCost");
            else ModEnergyInput.ClearValue(Control.BackgroundProperty);

            // Keep the normal status intact while the mod tab temporarily shows a warning.
            bool warn = invalid && WeaponModTab.IsSelected;
            ModEnergyWarning.Visibility = warn ? Visibility.Visible : Visibility.Collapsed;
            Status.Visibility = warn ? Visibility.Collapsed : Visibility.Visible;
        }

        private void OnModInstallKindChanged(object sender, SelectionChangedEventArgs e)
        {
            if (modShips != null)
                RefreshWeaponModPaths(loadConfiguration: modExtra == null);
        }

        private void OnOpenWeaponMod(object sender, RoutedEventArgs e) => EditorTabs.SelectedItem = WeaponModTab;

        private void OnChooseModGameFolder(object sender, RoutedEventArgs e)
        {
            string folder = FolderPicker.ChooseGame(this);
            if (folder != null && !SetWeaponModGameFolder(folder, offerSoundUpgrade: true))
                ShowError(new FormatProblem(T("ModGameDataMissing")));
        }

        internal bool SetWeaponModGameFolder(string folder, bool offerSoundUpgrade = false)
        {
            string gameData = Path.Combine(folder, "d3.hog");
            modGameData = File.Exists(gameData) ? gameData : null;
            RefreshWeaponModPaths(loadConfiguration: modExtra == null, offerSoundUpgrade: offerSoundUpgrade,
                refreshSounds: true);
            return modGameData != null;
        }

        private void OnChooseModExtra(object sender, RoutedEventArgs e)
        {
            if (modGameData == null)
                return;

            string target = ModInstallationPath;
            if (ChooseModFile(out string path, target == null ? null : Path.GetDirectoryName(target)))
            {
                SetWeaponModTemplate(path, offerSoundUpgrade: true);
            }
        }

        private void OnClearModExtra(object sender, RoutedEventArgs e) => SetWeaponModTemplate(null);

        internal void SetWeaponModTemplate(string path, bool offerSoundUpgrade = false)
        {
            if (modGameData == null)
                return;

            modExtra = path;
            RefreshWeaponModPaths(loadConfiguration: true, offerSoundUpgrade: offerSoundUpgrade);
        }

        private bool ChooseModFile(out string path, string preferredDirectory)
        {
            var dialog = new OpenFileDialog
            {
                Title = T("ModOpenExtra"),
                Filter = $"{T("ModDataFilter")}|*.gam;*.hog|{T("AllFiles")}|*.*",
                InitialDirectory = Directory.Exists(preferredDirectory) ? preferredDirectory :
                    modGameData == null ? string.Empty : Path.GetDirectoryName(modGameData)
            };
            bool selected = dialog.ShowDialog(this) == true;
            path = selected ? dialog.FileName : null;
            return selected;
        }

        private void OnEditModShip(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var dialog = new SalvoDialog((ModShipRow)button.DataContext) { Owner = this };
            if (dialog.ShowDialog() == true) RefreshModEnergy();
        }

        private void OnInstallWeaponMod(object sender, RoutedEventArgs e) => SaveWeaponMod(install: true);

        private void OnExportWeaponMod(object sender, RoutedEventArgs e) => SaveWeaponMod(install: false);

        private void SaveWeaponMod(bool install)
        {
            string target = ModInstallationPath;
            if (modGameData == null || (install && target == null))
                return;

            try
            {
                if (!TryReadModEnergy(out float energy, out bool keepCosts))
                {
                    ModEnergyInput.Focus();
                    ModEnergyInput.SelectAll();
                    return;
                }

                var choices = modShips.Select(row => row.Choice(keepCosts)).ToArray();
                if (install)
                {
                    string backup = WeaponMod.Install(modGameData, modExtra, target, choices, energy);
                    RefreshWeaponModPaths(loadConfiguration: modExtra == null);
                    Status.Text = backup == null ? T("ModInstalled") : T("ModInstalledWithBackup", Path.GetFileName(backup));
                    return;
                }

                byte[] result = WeaponMod.Build(modGameData, modExtra, choices, energy, target);
                var dialog = new SaveFileDialog
                {
                    Title = T("ModExport"),
                    FileName = WeaponMod.ExtraFileName,
                    DefaultExt = ".gam",
                    Filter = $"{T("ModTableFilter")}|*.gam",
                    OverwritePrompt = false
                };

                if (dialog.ShowDialog(this) != true)
                    return;

                WeaponMod.Write(dialog.FileName, result);
                Status.Text = T("ModSaved", Path.GetFileName(dialog.FileName));
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }
    }

    internal sealed class ModShipRow : BindableItem
    {
        internal static string FormatCost(float value) => value.ToString("R", CultureInfo.CurrentUICulture);

        private readonly Dictionary<Salvo, float> costs = new Dictionary<Salvo, float>();
        private string[] secondaryFiringSoundNames;
        internal ModShipRow(string ship) { Ship = ship; }

        public string Ship { get; }
        internal int SelectedIndex { get; private set; }
        internal bool QuadWithoutUpgrade { get; private set; }
        internal bool UseSecondaryFiringSound { get; private set; } = true;
        internal float? ImportedEnergy { get; private set; }
        internal SalvoOptions Patterns { get; private set; } = new SalvoOptions();
        internal Salvo SelectedSalvos { get; private set; }
        public string EditName => T("ModEditShip") + " " + Ship;

        public string Summary
        {
            get
            {
                var parts = new List<string>();
                if (SelectedIndex > 0)
                {
                    parts.Add("Laser → " + SaveGame.WeaponDisplayName(SelectedIndex + 9));
                    if (QuadWithoutUpgrade) parts.Add("Quad");
                    if (UseSecondaryFiringSound) parts.Add(T("ModUseSecondaryFiringSound"));
                }
                int count = WeaponMod.Modes.Count(mode => (SelectedSalvos & mode) != 0);
                if (count == 1) parts.Add(SalvoEntry.Describe(SelectedSalvos));
                else if (count > 1) parts.Add(T("ModManyPatterns", count));
                else if (Patterns.Enabled != 0) parts.Add(T("ModOriginalPatterns"));
                return parts.Count == 0 ? T("ModNoChanges") : string.Join(" · ", parts);
            }
        }

        internal void RefreshText()
        {
            Notify(nameof(EditName));
            Notify(nameof(Summary));
        }

        internal void SetPatterns(SalvoOptions options, bool reload)
        {
            if (reload || options == null) costs.Clear();
            Patterns = options ?? new SalvoOptions();
            SelectedSalvos = reload ? Patterns.Enabled : SelectedSalvos & Patterns.Available;
            Notify(nameof(Summary));
        }

        internal float Cost(Salvo mode) =>
            (Patterns.Available & mode) != 0 && costs.TryGetValue(mode, out float value) ? value : Patterns.Cost(mode);

        internal void ApplyDraft(LaserDraft laser, Dictionary<Salvo, float> selected)
        {
            SelectedIndex = laser.SelectedIndex;
            QuadWithoutUpgrade = laser.QuadWithoutUpgrade;
            UseSecondaryFiringSound = laser.UseSecondaryFiringSound;
            SelectedSalvos = 0;
            foreach (var pair in selected)
            {
                if ((Patterns.Available & pair.Key) == 0) continue;
                SelectedSalvos |= pair.Key;
                costs[pair.Key] = pair.Value;
            }
            Notify(nameof(Summary));
        }

        internal void SetSecondaryFiringSoundNames(string[] names) => secondaryFiringSoundNames = names;

        internal string SoundFor(int selectedIndex) =>
            secondaryFiringSoundNames != null && selectedIndex > 0 && selectedIndex <= secondaryFiringSoundNames.Length
                ? secondaryFiringSoundNames[selectedIndex - 1] ?? string.Empty : string.Empty;

        internal void EnableSecondarySound()
        {
            UseSecondaryFiringSound = true;
            Notify(nameof(Summary));
        }

        internal void LoadChoice(WeaponModChoice choice, bool newMod)
        {
            if (choice != null && choice.Weapon < 0) choice = null;
            SelectedIndex = choice == null ? 0 : choice.Weapon - 9;
            QuadWithoutUpgrade = choice?.QuadWithoutUpgrade ?? false;
            UseSecondaryFiringSound = choice?.UseSecondaryFiringSound ?? newMod;
            ImportedEnergy = choice?.Energy;
            Notify(nameof(Summary));
        }

        internal WeaponModChoice Choice(bool keepCosts)
        {
            Salvo restore = Patterns.Enabled & ~SelectedSalvos;
            if (SelectedIndex <= 0 && (restore | SelectedSalvos) == 0) return null;
            int weapon = SelectedIndex > 0 ? SelectedIndex + 9 : -1;
            var choice = new WeaponModChoice(weapon, QuadWithoutUpgrade, UseSecondaryFiringSound, keepCosts ? ImportedEnergy : null)
                { Salvos = SelectedSalvos, RestoreSalvos = restore };
            foreach (Salvo mode in WeaponMod.Modes)
                if ((SelectedSalvos & mode) != 0) choice.SalvoCosts[mode] = Cost(mode);
            return choice;
        }
    }
}
