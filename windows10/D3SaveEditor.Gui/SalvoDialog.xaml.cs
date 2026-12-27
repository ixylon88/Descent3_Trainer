// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using D3SaveEditor.Core;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    // Keep Laser edits local to the dialog until all enabled pattern costs are valid.
    internal sealed class LaserDraft : BindableItem
    {
        private readonly ModShipRow ship;
        private int selectedIndex;

        internal LaserDraft(ModShipRow ship)
        {
            this.ship = ship;
            selectedIndex = ship.SelectedIndex;
            QuadWithoutUpgrade = ship.QuadWithoutUpgrade;
            UseSecondaryFiringSound = ship.UseSecondaryFiringSound;
        }

        public string[] Projectiles { get; } = new[] { T("ModKeepLaser") }
            .Concat(Enumerable.Range(10, SaveGame.WeaponNames.Length - 10).Select(SaveGame.WeaponDisplayName)).ToArray();
        public int SelectedIndex
        {
            get => selectedIndex;
            set
            {
                if (value < 0 || !SetField(ref selectedIndex, value)) return;
                Notify(nameof(HasReplacement));
                Notify(nameof(SoundName));
            }
        }
        public bool HasReplacement => SelectedIndex > 0;
        public bool QuadWithoutUpgrade { get; set; }
        public bool UseSecondaryFiringSound { get; set; }
        public string SoundName => ship.SoundFor(SelectedIndex);
    }

    internal sealed class SalvoEntry : BindableItem
    {
        private readonly string[] costs;
        private readonly Salvo[] modes;
        private int selection;
        private bool enabled;

        internal Salvo Mode => modes[selection];
        public bool Editable { get; }
        public bool HasWidths => Widths != null;
        public string[] Widths { get; }
        public string Label { get; }
        public string Section { get; internal set; }
        public string Unit => T(SalvoOptions.UsesEnergy(Mode) ? "ModEnergyUnit" : "ModAmmoUnit");
        public bool Invalid => Editable && Enabled && !TryRead(out _);
        public bool Enabled
        {
            get => HasWidths ? selection > 0 : enabled;
            set { if (!HasWidths && SetField(ref enabled, value)) Notify(nameof(Invalid)); }
        }

        public int Selection
        {
            get => selection;
            set
            {
                if (!HasWidths || value < 0 || value >= Widths.Length || !SetField(ref selection, value)) return;
                Notify(nameof(Value));
                Notify(nameof(Enabled));
                Notify(nameof(Invalid));
            }
        }

        public string Value
        {
            get => costs[selection];
            set { if (SetField(ref costs[selection], value)) Notify(nameof(Invalid)); }
        }

        private static int Slot(Salvo mode)
        {
            switch (mode)
            {
                case Salvo.Concussion: case Salvo.MagnumFour: return 10;
                case Salvo.Homing: case Salvo.HomingFour: return 11;
                case Salvo.Frag: case Salvo.FragFour: return 15;
                case Salvo.Napalm: case Salvo.NapalmFour: return 17;
                default: return -1;
            }
        }

        internal static string Describe(Salvo mode)
        {
            if ((mode & WeaponMod.Microwaves) != 0)
                return SaveGame.WeaponDisplayName(2) + " · " + T("Mod" + mode);
            int slot = Slot(mode);
            if (slot < 0) return T("Mod" + mode);
            bool four = mode == Salvo.MagnumFour || mode == Salvo.HomingFour ||
                mode == Salvo.FragFour || mode == Salvo.NapalmFour;
            return (four ? "4 × " : "2 × ") + SaveGame.WeaponDisplayName(slot);
        }

        internal SalvoEntry(ModShipRow row, Salvo mode)
        {
            var options = row.Patterns;
            var group = mode | WeaponMod.Alternative(mode);
            var available = WeaponMod.Modes.Where(m => (m & group & options.Available) != 0).ToArray();
            Editable = available.Length != 0;
            bool microwave = (group & WeaponMod.Microwaves) != 0;
            if (available.Length > 1 || (microwave && Editable))
            {
                // Keep a separate draft cost for each choice when switching back and forth.
                modes = new[] { microwave ? options.OriginalMicrowave : mode }.Concat(available).ToArray();
                costs = new string[modes.Length];
                costs[0] = microwave ? ModShipRow.FormatCost(options.OriginalMicrowaveCost) : "1";
                Label = SaveGame.WeaponDisplayName(microwave ? 2 : Slot(mode));
                Widths = microwave
                    ? new[] { T("ModOriginal" + modes[0]) }.Concat(available.Select(m => T("Mod" + m))).ToArray()
                    : new[] { T("ModSingle"), "2 ×", Slot(mode) == 10 ? "4 ×" : T("ModFourExperimental") };
                for (int i = 1; i < modes.Length; i++)
                {
                    costs[i] = ModShipRow.FormatCost(row.Cost(modes[i]));
                    if ((row.SelectedSalvos & modes[i]) != 0) selection = i;
                }
            }
            else
            {
                var single = Editable ? available[0] : WeaponMod.Modes.First(m => (m & group & options.BuiltIn) != 0);
                modes = new[] { single };
                Label = Describe(single) + (Editable ? "" : T("ModBuiltIn"));
                enabled = !Editable || (row.SelectedSalvos & single) != 0;
                costs = new[] { ModShipRow.FormatCost(row.Cost(single)) };
            }
        }

        internal bool TryRead(out float cost) => SalvoOptions.TryParseCost(Mode, Value, out cost);
    }

    internal partial class SalvoDialog : Window
    {
        private readonly ModShipRow ship;
        internal List<SalvoEntry> Entries { get; } = new List<SalvoEntry>();

        internal SalvoDialog(ModShipRow ship)
        {
            InitializeComponent();
            this.ship = ship;
            Title = T("ModShipTitle");
            ShipName.Text = ship.Ship;
            DataContext = new LaserDraft(ship);
            // Follow the Primary weapons tab, skipping slots without a pattern.
            AddEntry(Salvo.DoubleVauss);
            AddEntry(Salvo.PyroMicrowave);
            AddEntry(Salvo.BlackPyroPlasma);
            AddEntry(Salvo.TripleFusion);
            AddEntry(Salvo.MagnumSuperLaser);
            AddEntry(Salvo.TripleNapalm);
            AddEntry(Salvo.TripleOmega);
            if (Entries.Count > 0) Entries[0].Section = T("PrimaryTab");
            int firstSecondary = Entries.Count;
            AddEntry(Salvo.Concussion);
            AddEntry(Salvo.Homing);
            AddEntry(Salvo.Frag);
            AddEntry(Salvo.Napalm);
            if (Entries.Count > firstSecondary) Entries[firstSecondary].Section = T("SecondaryTab");
            if (Entries.Count == 0) NoPatterns.Visibility = Visibility.Visible;
            PatternInputs.ItemsSource = Entries;
        }

        private void AddEntry(Salvo mode)
        {
            var visible = ship.Patterns.Available | ship.Patterns.BuiltIn;
            if ((visible & (mode | WeaponMod.Alternative(mode))) == 0) return;
            var entry = new SalvoEntry(ship, mode);
            entry.PropertyChanged += (sender, e) =>
            {
                if (e.PropertyName == nameof(SalvoEntry.Invalid)) RefreshCostWarning();
            };
            Entries.Add(entry);
        }

        private void RefreshCostWarning()
        {
            var first = Entries.FirstOrDefault(entry => entry.Invalid);
            Error.Text = first == null ? string.Empty :
                T(SalvoOptions.UsesEnergy(first.Mode) ? "ModBadEnergyCost" : "ModBadAmmoCost", first.Label);
        }

        internal bool TryApply()
        {
            var selected = new Dictionary<Salvo, float>();
            foreach (var entry in Entries)
            {
                if (!entry.Editable || !entry.Enabled) continue;
                if (!entry.TryRead(out float cost)) return false;
                selected.Add(entry.Mode, cost);
            }
            ship.ApplyDraft((LaserDraft)DataContext, selected);
            Error.Text = string.Empty;
            return true;
        }

        private void OnApply(object sender, RoutedEventArgs e)
        {
            if (TryApply()) DialogResult = true;
        }
    }
}
