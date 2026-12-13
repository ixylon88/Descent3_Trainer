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
using System.Windows.Interop;
using Forms = System.Windows.Forms;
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
            string gameFolder = modGameData == null ? null : Path.GetDirectoryName(modGameData);
            ModBaseName.Text = gameFolder ?? T("ModBaseHint");
            ModBaseName.ToolTip = gameFolder;

            try
            {
                string template = modExtra ?? WeaponMod.FindExtraSource(modGameData, target);
                ModExtraName.Text = template ?? string.Empty;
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
            ModSettings.IsEnabled = modGameData != null;
            ModResetExtraButton.Visibility = modExtra == null ? Visibility.Collapsed : Visibility.Visible;
            ModInstallButton.IsEnabled = target != null;
        }

        private void LoadModConfiguration(IReadOnlyList<WeaponModChoice> choices)
        {
            bool newMod = choices == null || choices.All(choice => choice == null);
            for (int i = 0; i < modShips.Length; i++)
                modShips[i].LoadChoice(choices?[i], newMod);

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

        private void OnOpenWeaponMod(object sender, RoutedEventArgs e) => EditorTabs.SelectedItem = WeaponModTab;

        private void OnChooseModGameFolder(object sender, RoutedEventArgs e)
        {
            using (var dialog = new Forms.FolderBrowserDialog
            {
                Description = T("ModBaseHint"),
                SelectedPath = modGameData == null ? string.Empty : Path.GetDirectoryName(modGameData),
                ShowNewFolderButton = false
            })
            {
                if (dialog.ShowDialog(new FolderDialogOwner(this)) == Forms.DialogResult.OK &&
                    !SetWeaponModGameFolder(dialog.SelectedPath))
                    ShowError(new FormatProblem(T("ModGameDataMissing")));
            }
        }

        internal bool SetWeaponModGameFolder(string folder)
        {
            string gameData = Path.Combine(folder, "d3.hog");
            modGameData = File.Exists(gameData) ? gameData : null;
            RefreshWeaponModPaths(loadConfiguration: modExtra == null);
            return modGameData != null;
        }

        private sealed class FolderDialogOwner : Forms.IWin32Window
        {
            internal FolderDialogOwner(Window window) => Handle = new WindowInteropHelper(window).Handle;

            public IntPtr Handle { get; }
        }

        private void OnChooseModExtra(object sender, RoutedEventArgs e)
        {
            if (modGameData == null)
                return;

            string target = ModInstallationPath;
            if (ChooseModFile(out string path, target == null ? null : Path.GetDirectoryName(target)))
            {
                SetWeaponModTemplate(path);
            }
        }

        private void OnClearModExtra(object sender, RoutedEventArgs e) => SetWeaponModTemplate(null);

        internal void SetWeaponModTemplate(string path)
        {
            if (modGameData == null)
                return;

            modExtra = path;
            RefreshWeaponModPaths(loadConfiguration: true);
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

        private void OnInstallWeaponMod(object sender, RoutedEventArgs e) => SaveWeaponMod(install: true);

        private void OnExportWeaponMod(object sender, RoutedEventArgs e) => SaveWeaponMod(install: false);

        private void SaveWeaponMod(bool install)
        {
            string target = ModInstallationPath;
            if (modGameData == null || (install && target == null))
                return;

            try
            {
                bool keepCosts = modHasMixedEnergy && string.IsNullOrWhiteSpace(ModEnergyInput.Text);
                float energy = DefaultModEnergy;
                if (!keepCosts && !float.TryParse(ModEnergyInput.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out energy))
                    throw new FormatProblem(T("ModBadEnergy"));

                var choices = modShips.Select(row => row.Choice(keepCosts)).ToArray();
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
        private bool useSecondaryFiringSound;

        internal ModShipRow(string ship, ModWeaponLabel[] weapons)
        {
            Ship = ship;
            Weapons = weapons;
        }

        public string Ship { get; }
        public ModWeaponLabel[] Weapons { get; }
        public int SelectedIndex { get => selectedIndex; set => SetField(ref selectedIndex, value); }
        public bool QuadWithoutUpgrade { get => quadWithoutUpgrade; set => SetField(ref quadWithoutUpgrade, value); }
        public bool UseSecondaryFiringSound { get => useSecondaryFiringSound; set => SetField(ref useSecondaryFiringSound, value); }
        internal float? ImportedEnergy { get; private set; }

        internal void LoadChoice(WeaponModChoice choice, bool newMod)
        {
            SelectedIndex = choice == null ? 0 : choice.Weapon - 9;
            QuadWithoutUpgrade = choice?.QuadWithoutUpgrade ?? false;
            UseSecondaryFiringSound = choice?.UseSecondaryFiringSound ?? newMod;
            ImportedEnergy = choice?.Energy;
        }

        internal WeaponModChoice Choice(bool keepCosts) => SelectedIndex > 0
            ? new WeaponModChoice(Weapons[SelectedIndex].Index, QuadWithoutUpgrade, UseSecondaryFiringSound,
                keepCosts ? ImportedEnergy : null)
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
