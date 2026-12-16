// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using D3SaveEditor.Core;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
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

        internal SalvoEntry(ModShipRow row, Salvo mode, int slot)
        {
            var options = row.Patterns;
            var other = WeaponMod.Alternative(mode);
            bool paired = ((options.Available | options.BuiltIn) & mode) != 0;
            singleMode = paired ? mode : other;
            fourMode = other;
            Editable = (options.Available & singleMode) != 0;
            string name = slot < 0 ? T("Mod" + mode) : SaveGame.WeaponDisplayName(slot);
            if ((options.Available & mode) != 0 && (options.Available & other) != 0)
            {
                Label = name;
                Widths = new[] { T("ModSingle"), "2 ×", slot == 10 ? "4 ×" : T("ModFourExperimental") };
                costs[0] = "1";
                costs[1] = row.Cost(mode).ToString("R", CultureInfo.CurrentUICulture);
                costs[2] = row.Cost(other).ToString("R", CultureInfo.CurrentUICulture);
                selection = (row.SelectedSalvos & other) != 0 ? 2 : (row.SelectedSalvos & mode) != 0 ? 1 : 0;
            }
            else
            {
                string prefix = slot < 0 ? "" : paired ? "2 × " : "4 × ";
                Label = prefix + name + (Editable ? "" : T("ModBuiltIn"));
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
            Title = T("ModSalvos");
            ShipName.Text = ship.Ship;
            AddEntry(Salvo.TripleOmega);
            AddEntry(Salvo.TripleNapalm);
            AddEntry(Salvo.Concussion, 10);
            AddEntry(Salvo.Homing, 11);
            AddEntry(Salvo.Frag, 15);
            AddEntry(Salvo.Napalm, 17);
            if (Entries.Exists(entry => entry.HasWidths)) Width = 592;
            PatternInputs.ItemsSource = Entries;
        }

        private void AddEntry(Salvo mode, int slot = -1)
        {
            var visible = ship.Patterns.Available | ship.Patterns.BuiltIn;
            if ((visible & (mode | WeaponMod.Alternative(mode))) != 0)
                Entries.Add(new SalvoEntry(ship, mode, slot));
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
            ship.ApplySalvos(selected);
            return true;
        }

        private void OnApply(object sender, RoutedEventArgs e)
        {
            if (TryApply()) DialogResult = true;
        }
    }
}
