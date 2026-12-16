// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using D3SaveEditor.Core;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    internal sealed class SalvoEntry
    {
        internal Salvo Mode { get; }
        public bool Editable { get; }
        public bool Enabled { get; set; }
        public string Value { get; set; }
        public string Label => T("Mod" + Mode) + (Editable ? "" : T("ModBuiltIn"));
        public string Unit => T(Mode == Salvo.TripleOmega ? "ModEnergyUnit" : "ModAmmoUnit");

        internal SalvoEntry(ModShipRow row, Salvo mode)
        {
            Mode = mode;
            Editable = (row.Patterns.Available & mode) != 0;
            Enabled = !Editable || (row.SelectedSalvos & mode) != 0;
            Value = row.Cost(mode).ToString("R", CultureInfo.CurrentUICulture);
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
            foreach (Salvo mode in Enum.GetValues(typeof(Salvo)))
                if (((ship.Patterns.Available | ship.Patterns.BuiltIn) & mode) != 0)
                    Entries.Add(new SalvoEntry(ship, mode));
            PatternInputs.ItemsSource = Entries;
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
