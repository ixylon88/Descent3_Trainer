// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Linq;

namespace D3SaveEditor.Core
{
    public static partial class WeaponMod
    {
        // Each mask is one step of a stock cycle, not a list of simultaneous shots.
        // A zero interval leaves the recipient's Fusion charge/release timing intact.
        private sealed class PrimaryCycle
        {
            internal readonly Salvo Mode;
            internal readonly int Slot;
            internal readonly string Projectile;
            internal readonly byte[] Steps;
            internal readonly float Cost, FirstWait, NextWait;

            internal PrimaryCycle(Salvo mode, int slot, string projectile, float cost, float wait,
                byte[] steps, float? nextWait = null)
            {
                Mode = mode;
                Slot = slot;
                Projectile = projectile;
                Cost = cost;
                FirstWait = wait;
                NextWait = nextWait ?? wait;
                Steps = steps;
            }
        }

        private static readonly PrimaryCycle[] PrimaryCycles =
        {
            new PrimaryCycle(Salvo.PyroMicrowave, 2, "Raygun", .2f, .1f, new byte[] { 8, 16 }),
            new PrimaryCycle(Salvo.PhoenixMicrowave, 2, "Raygun", .25f, .16f, new byte[] { 4, 8, 16, 2 }),
            new PrimaryCycle(Salvo.MagnumMicrowave, 2, "Raygun", .3f, .1f, new byte[] { 5, 2 }),
            new PrimaryCycle(Salvo.BlackPyroMicrowave, 2, "Raygun", .2f, .095f, new byte[] { 24, 24 }),
            new PrimaryCycle(Salvo.TripleFusion, 4, "Fusion", 6, 0, new byte[] { 7 }),
            new PrimaryCycle(Salvo.DoubleVauss, 1, "Vauss", 34, .22f, new byte[] { 6 }),
            new PrimaryCycle(Salvo.MagnumSuperLaser, 5, "Laser Level 5 -Yellow", .3f, .24f, new byte[] { 12, 18 }),
            new PrimaryCycle(Salvo.BlackPyroPlasma, 3, "Plasma", .1f, .31f, new byte[] { 6, 6, 6, 6, 6, 6 }, .0725f)
        };

        public const Salvo Microwaves = Salvo.PyroMicrowave | Salvo.PhoenixMicrowave |
            Salvo.MagnumMicrowave | Salvo.BlackPyroMicrowave;

        private static Salvo MicrowaveFor(string name)
        {
            if (name.Equals("Phoenix", StringComparison.OrdinalIgnoreCase)) return Salvo.PhoenixMicrowave;
            if (name.Equals("Magnum-AHT", StringComparison.OrdinalIgnoreCase)) return Salvo.MagnumMicrowave;
            if (name.Equals("Black Pyro", StringComparison.OrdinalIgnoreCase)) return Salvo.BlackPyroMicrowave;
            return Salvo.PyroMicrowave;
        }

        private static Pattern InspectPrimary(ShipPage ship, PrimaryCycle cycle)
        {
            int slot = cycle.Slot;
            var battery = ship.Batteries[slot];
            byte[] data = ship.Page.Data;
            int start = battery.Offset;
            int count = data[start + ShipPage.MaskCountOffset];
            bool phoenix = ship.Name.Equals("Phoenix", StringComparison.OrdinalIgnoreCase);
            bool magnum = ship.Name.Equals("Magnum-AHT", StringComparison.OrdinalIgnoreCase);
            bool black = ship.Name.Equals("Black Pyro", StringComparison.OrdinalIgnoreCase);
            int flags = SaveGame.I16(data, ship.Page.Start + 5) >= 6
                ? SaveGame.U16(data, battery.QuadMask - 2) : data[battery.QuadMask - 1];
            if (count < 1 || count > ShipPage.Gunpoints || flags != (slot == 1 ? 0x40 : 0) ||
                data[battery.QuadMask] != (slot == 5 ? 0x1e : 0)) return null;

            byte[] stock, steps = cycle.Steps;
            switch (slot)
            {
                case 1:
                    stock = magnum ? new byte[] { 24 } : phoenix ? steps : new byte[] { 4, 2 };
                    if (magnum) steps = stock; // Already fires a pair from points 3 and 4.
                    break;
                case 2: stock = PrimaryCycles.Single(c => c.Mode == MicrowaveFor(ship.Name)).Steps; break;
                case 3: stock = black ? steps : new byte[] { 6 }; break;
                case 4:
                    if (phoenix) steps = new byte[] { 0x19 }; // Center plus the existing 3/4 pair.
                    stock = magnum ? steps : new byte[] { (byte)(phoenix ? 24 : 6) };
                    break;
                case 5: stock = magnum ? steps : new byte[] { 6 }; break;
                default: return null;
            }

            var current = Enumerable.Range(0, count).Select(i => data[ShipPage.FiringMask(start, i)]).ToArray();
            bool active = current.SequenceEqual(steps);
            if (!active && !current.SequenceEqual(stock)) return null;

            // The model must already have the correct projectile at every point used.
            int points = steps.Concat(current).Aggregate(0, (mask, step) => mask | step);
            var names = new Reader(data, battery.NamesStart, battery.NamesEnd);
            for (int i = 0; i < ShipPage.Gunpoints; i++)
            {
                string name = names.Z();
                if ((points & (1 << i)) != 0 && !name.Equals(cycle.Projectile, StringComparison.OrdinalIgnoreCase))
                    return null;
            }

            var pattern = new Pattern { Data = data, Battery = battery, Slot = slot, Count = count,
                Active = active, UsageOffset = slot == 1 ? 4 : 0, Cycle = cycle, Steps = steps };
            pattern.Cost = active ? SaveGame.F32(data, start + pattern.UsageOffset) : cycle.Cost;
            if (!SalvoOptions.ValidCost(cycle.Mode, pattern.Cost)) return null;

            // Extend the ship's own firing sound only over unused Default entries.
            if (steps.Length > count)
            {
                var sounds = ReadFiringSounds(ship, battery);
                string first = sounds.Z();
                pattern.SoundSize = sounds.Pos - battery.SoundsStart;
                for (int i = 1; i < count; i++)
                    if (sounds.Z() != first) return null;
                pattern.SoundStart = sounds.Pos;
                for (int i = count; i < steps.Length; i++)
                    if (!sounds.Z().Equals("Default", StringComparison.OrdinalIgnoreCase)) return null;
                pattern.SoundEnd = sounds.Pos;
            }
            return pattern;
        }
    }
}
