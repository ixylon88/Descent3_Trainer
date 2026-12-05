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

        private string ModInstallationPath => ModInstallKind.SelectedIndex == 1
            ? WeaponMod.OriginalInstallationPath(modGameData)
            : modUserDirectory == null ? null : Path.Combine(modUserDirectory, WeaponMod.ExtraFileName);

        private void InitializeWeaponMod()
        {
            var weapons = new[] { new ModWeaponLabel(-1) }
                .Concat(Enumerable.Range(10, SaveGame.WeaponNames.Length - 10).Select(index => new ModWeaponLabel(index)))
                .ToArray();
            modShips = WeaponMod.Ships.Select(ship => new ModShipRow(ship, weapons)).ToArray();
            ModShipInputs.ItemsSource = modShips;
            RefreshWeaponModPaths(loadConfiguration: true);
        }

        private void RefreshWeaponModText()
        {
            foreach (var weapon in modShips[0].Weapons)
                weapon.RefreshText();

            RefreshWeaponModPaths();
            RefreshModEnergyHint();
        }

        private void RefreshWeaponModPaths(bool loadConfiguration = false)
        {
            string target = ModInstallationPath;
            ModBaseName.Text = modGameData ?? T("ModBaseHint");
            ModBaseName.ToolTip = modGameData;

            try
            {
                string template = modExtra ?? WeaponMod.FindExtraSource(modGameData, target);
                ModExtraName.Text = template ?? T(modGameData == null ? "ModExtraPending" : "ModExtraNone");
                ModExtraName.ToolTip = template;
                if (loadConfiguration)
                    LoadModConfiguration(template == null ? null : WeaponMod.ReadConfiguration(template));
            }
            catch (Exception ex) when (ex is FormatProblem || ex is IOException || ex is UnauthorizedAccessException)
            {
                ModExtraName.Text = ex.Message;
                ModExtraName.ToolTip = ex.Message;
            }

            ModInstallPath.Text = target ?? T("ModNoInstallPath");
            ModInstallPath.ToolTip = target;
            ModAutomaticButton.IsEnabled = modExtra != null;
            ModInstallButton.IsEnabled = modGameData != null && target != null;
            ModExportButton.IsEnabled = modGameData != null;
        }

        private void LoadModConfiguration(IReadOnlyList<WeaponModChoice> choices)
        {
            for (int i = 0; i < modShips.Length; i++)
                modShips[i].LoadChoice(choices?[i]);

            float[] costs = modShips.Where(ship => ship.ImportedEnergy.HasValue)
                .Select(ship => ship.ImportedEnergy.Value).Distinct().ToArray();
            modHasMixedEnergy = costs.Length > 1;
            ModEnergyInput.Text = modHasMixedEnergy ? string.Empty :
                (costs.Length == 1 ? costs[0] : DefaultModEnergy).ToString("G9", CultureInfo.CurrentCulture);
            RefreshModEnergyHint();
        }

        private void RefreshModEnergyHint() => ModEnergyInput.ToolTip = modHasMixedEnergy ? T("ModMixedEnergy") : null;

        private void OnModInstallKindChanged(object sender, SelectionChangedEventArgs e)
        {
            if (modShips != null)
                RefreshWeaponModPaths(loadConfiguration: modExtra == null);
        }

        private void OnChooseModBase(object sender, RoutedEventArgs e)
        {
            if (ChooseModData("ModOpenBase", out string path))
                SetWeaponModGameData(path);
        }

        internal void SetWeaponModGameData(string path)
        {
            modGameData = path;
            RefreshWeaponModPaths(loadConfiguration: true);
        }

        private void OnChooseModExtra(object sender, RoutedEventArgs e)
        {
            string target = ModInstallationPath;
            if (ChooseModData("ModOpenExtra", out string path, target == null ? null : Path.GetDirectoryName(target)))
            {
                SetWeaponModTemplate(path);
            }
        }

        private void OnClearModExtra(object sender, RoutedEventArgs e) => SetWeaponModTemplate(null);

        internal void SetWeaponModTemplate(string path)
        {
            modExtra = path;
            RefreshWeaponModPaths(loadConfiguration: true);
        }

        private bool ChooseModData(string title, out string path, string preferredDirectory = null)
        {
            var dialog = new OpenFileDialog
            {
                Title = T(title),
                Filter = $"{T("ModDataFilter")}|*.gam;*.hog|{T("AllFiles")}|*.*",
                InitialDirectory = Directory.Exists(preferredDirectory) ? preferredDirectory :
                    modGameData == null ? string.Empty : Path.GetDirectoryName(modGameData)
            };
            bool selected = dialog.ShowDialog(this) == true;
            path = selected ? dialog.FileName : null;
            return selected;
        }

        private void OnInstallWeaponMod(object sender, RoutedEventArgs e) => SaveWeaponMod(install: true);

        private void OnExportWeaponMod(object sender, RoutedEventArgs e) => SaveWeaponMod(install: false);

        private void SaveWeaponMod(bool install)
        {
            try
            {
                bool keepCosts = modHasMixedEnergy && string.IsNullOrWhiteSpace(ModEnergyInput.Text);
                float energy = DefaultModEnergy;
                if (!keepCosts && !float.TryParse(ModEnergyInput.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out energy))
                    throw new FormatProblem(T("ModBadEnergy"));

                var choices = modShips.Select(row => row.Choice(keepCosts)).ToArray();
                string target = ModInstallationPath;
                if (install)
                {
                    string backup = WeaponMod.Install(modGameData, modExtra, target, choices, energy);
                    RefreshWeaponModPaths();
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
        private int selectedIndex;
        private bool quadWithoutUpgrade;

        internal ModShipRow(string ship, ModWeaponLabel[] weapons)
        {
            Ship = ship;
            Weapons = weapons;
        }

        public string Ship { get; }
        public ModWeaponLabel[] Weapons { get; }
        public int SelectedIndex { get => selectedIndex; set => SetField(ref selectedIndex, value); }
        public bool QuadWithoutUpgrade { get => quadWithoutUpgrade; set => SetField(ref quadWithoutUpgrade, value); }
        internal float? ImportedEnergy { get; private set; }

        internal void LoadChoice(WeaponModChoice choice)
        {
            SelectedIndex = choice == null ? 0 : choice.Weapon - 9;
            QuadWithoutUpgrade = choice?.QuadWithoutUpgrade ?? false;
            ImportedEnergy = choice?.Energy;
        }

        internal WeaponModChoice Choice(bool keepCosts) => SelectedIndex > 0
            ? new WeaponModChoice(Weapons[SelectedIndex].Index, QuadWithoutUpgrade, keepCosts ? ImportedEnergy : null)
            : null;
    }

    internal sealed class ModWeaponLabel : BindableItem
    {
        internal ModWeaponLabel(int index) { Index = index; }

        internal int Index { get; }
        public string Label => Index < 0 ? T("ModKeepLaser") : SaveGame.WeaponDisplayName(Index);
        internal void RefreshText() => Notify(nameof(Label));
    }
}
