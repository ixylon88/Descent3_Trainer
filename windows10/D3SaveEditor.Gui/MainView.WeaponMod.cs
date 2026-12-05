// SPDX-License-Identifier: GPL-3.0-or-later
using D3SaveEditor.Core;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    public partial class MainView
    {
        private ModShipRow[] modShips;
        private string modGameData, modExtra;

        private void InitializeWeaponMod()
        {
            var weapons = new[] { new ModWeaponLabel(-1) }
                .Concat(Enumerable.Range(10, SaveGame.WeaponNames.Length - 10).Select(index => new ModWeaponLabel(index)))
                .ToArray();
            modShips = WeaponMod.Ships.Select(ship => new ModShipRow(ship, weapons)).ToArray();
            ModShipInputs.ItemsSource = modShips;
            RefreshWeaponModText();
        }

        private void RefreshWeaponModText()
        {
            foreach (var weapon in modShips[0].Weapons)
                weapon.RefreshText();

            ModBaseName.Text = modGameData ?? T("ModBaseHint");
            ModExtraName.Text = modExtra ?? T("ModExtraHint");
            ModBaseName.ToolTip = modGameData;
            ModExtraName.ToolTip = modExtra;
            ModAutomaticButton.IsEnabled = modExtra != null;
            ModExportButton.IsEnabled = modGameData != null;
        }

        private void OnChooseModBase(object sender, RoutedEventArgs e)
        {
            if (ChooseModData("ModOpenBase", out string path))
            {
                modGameData = path;
                modExtra = null;
                RefreshWeaponModText();
            }
        }

        private void OnChooseModExtra(object sender, RoutedEventArgs e)
        {
            if (ChooseModData("ModOpenExtra", out string path))
            {
                modExtra = path;
                RefreshWeaponModText();
            }
        }

        private void OnClearModExtra(object sender, RoutedEventArgs e)
        {
            modExtra = null;
            RefreshWeaponModText();
        }

        private bool ChooseModData(string title, out string path)
        {
            var dialog = new OpenFileDialog
            {
                Title = T(title),
                Filter = $"{T("ModDataFilter")}|*.gam;*.hog",
                InitialDirectory = modGameData == null ? string.Empty : Path.GetDirectoryName(modGameData)
            };
            bool selected = dialog.ShowDialog(this) == true;
            path = selected ? dialog.FileName : null;
            return selected;
        }

        private void OnExportWeaponMod(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!float.TryParse(ModEnergyInput.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out float energy))
                    throw new FormatProblem(T("ModBadEnergy"));

                byte[] result = WeaponMod.Build(modGameData, modExtra, modShips.Select(row => row.Choice()).ToArray(), energy);
                var dialog = new SaveFileDialog
                {
                    Title = T("ModExport"),
                    FileName = "extra.gam",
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

    internal sealed class ModShipRow
    {
        internal ModShipRow(string ship, ModWeaponLabel[] weapons)
        {
            Ship = ship;
            Weapons = weapons;
        }

        public string Ship { get; }
        public ModWeaponLabel[] Weapons { get; }
        public int SelectedIndex { get; set; }
        public bool QuadWithoutUpgrade { get; set; }

        internal WeaponModChoice Choice() =>
            SelectedIndex > 0 ? new WeaponModChoice(Weapons[SelectedIndex].Index, QuadWithoutUpgrade) : null;
    }

    internal sealed class ModWeaponLabel : BindableItem
    {
        internal ModWeaponLabel(int index) { Index = index; }

        internal int Index { get; }
        public string Label => Index < 0 ? T("ModKeepLaser") : SaveGame.WeaponDisplayName(Index);
        internal void RefreshText() => Notify(nameof(Label));
    }
}
