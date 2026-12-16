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
            ModInstallButton.IsEnabled = target != null;
            if (readSounds || modGameData == null)
                for (int i = 0; i < modShips.Length; i++)
                {
                    modShips[i].SetSecondaryFiringSoundNames(soundNames?[i]);
                    modShips[i].SetPatterns(salvos?[i], loadConfiguration);
                }

            if (loadedConfiguration)
                LoadModConfiguration(choices, offerSoundUpgrade);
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
                (costs.Length == 1 ? costs[0] : DefaultModEnergy).ToString("G9", CultureInfo.CurrentCulture);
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
                ship.UseSecondaryFiringSound = true;
            Status.Text = T("ModSoundPrepared");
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
                    !SetWeaponModGameFolder(dialog.SelectedPath, offerSoundUpgrade: true))
                    ShowError(new FormatProblem(T("ModGameDataMissing")));
            }
        }

        internal bool SetWeaponModGameFolder(string folder, bool offerSoundUpgrade = false)
        {
            string gameData = Path.Combine(folder, "d3.hog");
            modGameData = File.Exists(gameData) ? gameData : null;
            RefreshWeaponModPaths(loadConfiguration: modExtra == null, offerSoundUpgrade: offerSoundUpgrade,
                refreshSounds: true);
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

        private void OnModSalvos(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var menu = SalvoMenu((ModShipRow)button.DataContext);
            menu.PlacementTarget = button;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        internal static ContextMenu SalvoMenu(ModShipRow row)
        {
            var menu = new ContextMenu();
            foreach (Salvo mode in Enum.GetValues(typeof(Salvo)))
            {
                if (((row.Patterns.Available | row.Patterns.BuiltIn) & mode) == 0) continue;
                bool builtIn = (row.Patterns.BuiltIn & mode) != 0;
                var item = new MenuItem
                {
                    Header = T("Mod" + mode) + (builtIn ? T("ModBuiltIn") : ""),
                    Tag = mode,
                    IsCheckable = true,
                    IsChecked = builtIn || (row.SelectedSalvos & mode) != 0,
                    IsEnabled = !builtIn,
                    StaysOpenOnClick = true
                };
                item.Click += (s, args) => row.Toggle(mode);
                menu.Items.Add(item);
            }
            return menu;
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
                if (modShips.Any(row => row.SelectedIndex > 0) && !keepCosts &&
                    !float.TryParse(ModEnergyInput.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out energy))
                    throw new FormatProblem(T("ModBadEnergy"));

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
        private int selectedIndex;
        private bool quadWithoutUpgrade;
        private bool useSecondaryFiringSound;
        private string[] secondaryFiringSoundNames;

        internal ModShipRow(string ship, ModWeaponLabel[] weapons)
        {
            Ship = ship;
            Weapons = weapons;
        }

        public string Ship { get; }
        internal SalvoOptions Patterns { get; private set; } = new SalvoOptions();
        internal Salvo SelectedSalvos { get; private set; }
        public bool HasPatterns => (Patterns.Available | Patterns.BuiltIn) != 0;
        public string SalvoLabel => Ship + (HasPatterns ? (SelectedSalvos != 0 ? " ✓" : " ▾") : "");

        internal void SetPatterns(SalvoOptions options, bool reload)
        {
            Patterns = options ?? new SalvoOptions();
            SelectedSalvos = reload ? Patterns.Enabled : SelectedSalvos & Patterns.Available;
            Notify(nameof(HasPatterns));
            Notify(nameof(SalvoLabel));
        }

        internal void Toggle(Salvo mode)
        {
            SelectedSalvos ^= mode & Patterns.Available;
            Notify(nameof(SalvoLabel));
        }

        public ModWeaponLabel[] Weapons { get; }
        public int SelectedIndex
        {
            get => selectedIndex;
            set
            {
                if (SetField(ref selectedIndex, value))
                    Notify(nameof(SecondaryFiringSoundName));
            }
        }
        public bool QuadWithoutUpgrade { get => quadWithoutUpgrade; set => SetField(ref quadWithoutUpgrade, value); }
        public bool UseSecondaryFiringSound { get => useSecondaryFiringSound; set => SetField(ref useSecondaryFiringSound, value); }
        public string SecondaryFiringSoundName =>
            secondaryFiringSoundNames != null && selectedIndex > 0 && selectedIndex <= secondaryFiringSoundNames.Length
                ? secondaryFiringSoundNames[selectedIndex - 1] ?? string.Empty : string.Empty;
        internal float? ImportedEnergy { get; private set; }

        internal void SetSecondaryFiringSoundNames(string[] names) =>
            SetField(ref secondaryFiringSoundNames, names, nameof(SecondaryFiringSoundName));

        internal void LoadChoice(WeaponModChoice choice, bool newMod)
        {
            if (choice != null && choice.Weapon < 0) choice = null;
            SelectedIndex = choice == null ? 0 : choice.Weapon - 9;
            QuadWithoutUpgrade = choice?.QuadWithoutUpgrade ?? false;
            UseSecondaryFiringSound = choice?.UseSecondaryFiringSound ?? newMod;
            ImportedEnergy = choice?.Energy;
        }

        internal WeaponModChoice Choice(bool keepCosts)
        {
            Salvo restore = Patterns.Enabled & ~SelectedSalvos;
            if (SelectedIndex <= 0 && (restore | SelectedSalvos) == 0) return null;
            int weapon = SelectedIndex > 0 ? Weapons[SelectedIndex].Index : -1;
            return new WeaponModChoice(weapon, QuadWithoutUpgrade, UseSecondaryFiringSound, keepCosts ? ImportedEnergy : null) { Salvos = SelectedSalvos, RestoreSalvos = restore };
        }
    }

    internal sealed class ModWeaponLabel : BindableItem
    {
        internal ModWeaponLabel(int index) { Index = index; }

        internal int Index { get; }
        public string Label => Index < 0 ? T("ModKeepLaser") : SaveGame.WeaponDisplayName(Index);
        internal void RefreshText() => Notify(nameof(Label));
    }
}
