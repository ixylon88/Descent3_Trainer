// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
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
        private readonly string[] costs = new string[3];
        private readonly Salvo singleMode, fourMode;
        private int selection;
        private bool enabled;

        internal Salvo Mode => HasWidths && selection == 2 ? fourMode : singleMode;
        public bool Editable { get; }
        public bool HasWidths => Widths != null;
        public string[] Widths { get; }
        public string Label { get; }
        public string Section { get; internal set; }
        public string Unit => T(Mode == Salvo.TripleOmega ? "ModEnergyUnit" : "ModAmmoUnit");
        public bool Enabled
        {
            get => HasWidths ? selection > 0 : enabled;
            set { if (!HasWidths) SetField(ref enabled, value); }
        }

        public int Selection
        {
            get => selection;
            set
            {
                if (!HasWidths || value < 0 || value >= Widths.Length || !SetField(ref selection, value)) return;
                Notify(nameof(Value));
                Notify(nameof(Enabled));
            }
        }

        public string Value
        {
            get => costs[selection];
            set => costs[selection] = value;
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
            int slot = Slot(mode);
            if (slot < 0) return T("Mod" + mode);
            bool four = mode == Salvo.MagnumFour || mode == Salvo.HomingFour ||
                mode == Salvo.FragFour || mode == Salvo.NapalmFour;
            return (four ? "4 × " : "2 × ") + SaveGame.WeaponDisplayName(slot);
        }

        internal SalvoEntry(ModShipRow row, Salvo mode)
        {
            var options = row.Patterns;
            var other = WeaponMod.Alternative(mode);
            bool paired = ((options.Available | options.BuiltIn) & mode) != 0;
            singleMode = paired ? mode : other;
            fourMode = other;
            Editable = (options.Available & singleMode) != 0;
            if ((options.Available & mode) != 0 && (options.Available & other) != 0)
            {
                int slot = Slot(mode);
                Label = SaveGame.WeaponDisplayName(slot);
                Widths = new[] { T("ModSingle"), "2 ×", slot == 10 ? "4 ×" : T("ModFourExperimental") };
                costs[0] = "1";
                costs[1] = row.Cost(mode).ToString("R", CultureInfo.CurrentUICulture);
                costs[2] = row.Cost(other).ToString("R", CultureInfo.CurrentUICulture);
                selection = (row.SelectedSalvos & other) != 0 ? 2 : (row.SelectedSalvos & mode) != 0 ? 1 : 0;
            }
            else
            {
                Label = Describe(singleMode) + (Editable ? "" : T("ModBuiltIn"));
                enabled = !Editable || (row.SelectedSalvos & singleMode) != 0;
                costs[0] = row.Cost(singleMode).ToString("R", CultureInfo.CurrentUICulture);
            }
        }

        internal bool TryRead(out float cost)
        {
            if (Mode == Salvo.TripleOmega)
                return float.TryParse(Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out cost)
                    && SalvoOptions.ValidCost(Mode, cost);
            bool ok = ushort.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort ammo);
            cost = ammo;
            return ok;
        }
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
            AddEntry(Salvo.TripleOmega);
            AddEntry(Salvo.TripleNapalm);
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
            if ((visible & (mode | WeaponMod.Alternative(mode))) != 0)
                Entries.Add(new SalvoEntry(ship, mode));
        }

        internal bool TryApply()
        {
            var selected = new Dictionary<Salvo, float>();
            foreach (var entry in Entries)
            {
                if (!entry.Editable || !entry.Enabled) continue;
                if (!entry.TryRead(out float cost))
                {
                    Error.Text = T(entry.Mode == Salvo.TripleOmega ? "ModBadOmegaCost" : "ModBadAmmoCost", entry.Label);
                    return false;
                }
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
