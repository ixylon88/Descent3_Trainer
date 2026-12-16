// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;
using static D3SaveEditor.Core.CoreText;

namespace D3SaveEditor.Core
{
    [Flags]
    public enum Salvo
    {
        None = 0, TripleOmega = 1, Homing = 2, Concussion = 4, Frag = 8, Napalm = 16, MagnumFour = 32, TripleNapalm = 64
    }

    public sealed class SalvoOptions
    {
        public Salvo Available { get; internal set; }
        public Salvo Enabled { get; internal set; }
        public Salvo BuiltIn { get; internal set; }
        internal readonly Dictionary<Salvo, float> Costs = new Dictionary<Salvo, float>();

        public float Cost(Salvo mode) => Costs[mode];

        public static bool ValidCost(Salvo mode, float value) =>
            SaveGame.Finite(value) && value >= 0 && (mode == Salvo.TripleOmega ||
                (value <= ushort.MaxValue && value == Math.Truncate(value)));
    }

    public static partial class WeaponMod
    {
        private sealed class Pattern
        {
            internal ShipBattery Battery;
            internal int Count, Mask, UsageOffset;
            internal float Cost;
            internal bool Active;
        }

        public static IReadOnlyList<Salvo> Modes { get; } = Array.AsReadOnly(new[] {
            Salvo.TripleOmega, Salvo.TripleNapalm, Salvo.Homing, Salvo.Concussion,
            Salvo.Frag, Salvo.Napalm, Salvo.MagnumFour
        });

        private static bool SinglePoint(int mask) => mask != 0 && (mask & (mask - 1)) == 0;
        private static bool TwoPoints(int mask) => SinglePoint(mask & (mask - 1));

        private static Pattern Inspect(ShipPage ship, Salvo mode)
        {
            if (ship == null) return null;
            int slot;
            string projectile;
            switch (mode)
            {
                case Salvo.TripleNapalm: slot = 7; projectile = "Napalm"; break;
                case Salvo.TripleOmega: slot = 9; projectile = "Omega"; break;
                case Salvo.Homing: slot = 11; projectile = "Homing"; break;
                case Salvo.MagnumFour:
                    if (!ship.Name.Equals("Magnum-AHT", StringComparison.OrdinalIgnoreCase)) return null;
                    goto case Salvo.Concussion;
                case Salvo.Concussion: slot = 10; projectile = "Concussion"; break;
                case Salvo.Frag: slot = 15; projectile = "Frag"; break;
                case Salvo.Napalm: slot = 17; projectile = "NapalmRocket"; break;
                default: return null;
            }

            var battery = ship.Batteries[slot];
            byte[] data = ship.Page.Data;
            int flags = data[battery.QuadMask - 1];
            if (SaveGame.I16(data, ship.Page.Start + 5) >= 6) flags = SaveGame.U16(data, battery.QuadMask - 2);
            if ((flags & 0x110) != 0) return null; // guided and user-detonated slots require a single projectile
            int count = data[battery.Offset + ShipPage.MaskCountOffset];
            if (count < 1 || count > 4) return null;
            var masks = Enumerable.Range(0, count).Select(i => (int)data[ShipPage.FiringMask(battery.Offset, i)]).ToArray();
            int union = masks.Aggregate(0, (a, b) => a | b);
            var pattern = new Pattern { Battery = battery, Count = count, UsageOffset = 4 };
            if (mode == Salvo.TripleNapalm)
            {
                // Primary Napalm is a continuous spray, independent of Napalm Rocket (slot 17).
                // The Magnum uses points 0/3/4. The others have Napalm at 0/1/2.
                bool magnum = ship.Name.Equals("Magnum-AHT", StringComparison.OrdinalIgnoreCase);
                int initial = ship.Name.Equals("Phoenix", StringComparison.OrdinalIgnoreCase) ? 1 : 6;
                pattern.Mask = magnum ? 0x19 : 7;
                pattern.Active = union == pattern.Mask;
                if (count != 1 || (flags & 0x41) != 0x41 || (!pattern.Active && (magnum || union != initial))) return null;
                pattern.Cost = 9;
            }
            else if (mode == Salvo.TripleOmega)
            {
                // The Phoenix uses points 3 and 4. The other stock pairs use 1 and 2.
                int pair = ship.Name.Equals("Phoenix", StringComparison.OrdinalIgnoreCase) ? 0x18 : 6;
                if (count != 1 || (union != pair && union != (pair | 1))) return null;
                pattern.Mask = pair | 1;
                pattern.Active = union == pattern.Mask;
                pattern.UsageOffset = 0;
                pattern.Cost = .3f;
            }
            else
            {
                bool four = mode == Salvo.MagnumFour;
                int points = four ? 4 : 2;
                if (four ? union != 0x1e : !TwoPoints(union)) return null;
                pattern.Active = masks.All(m => m == union);
                if (!pattern.Active && (count != points || !masks.All(SinglePoint))) return null;
                if (!pattern.Active && SaveGame.F32(data, battery.Offset + 4) != 1) return null;
                pattern.Mask = union;
                pattern.Cost = points;
            }

            if (pattern.Active) pattern.Cost = SaveGame.F32(data, battery.Offset + pattern.UsageOffset);

            // Only use a point that actually carries the requested projectile.
            var names = new Reader(data, battery.NamesStart, battery.NamesEnd);
            for (int i = 0; i < ShipPage.Gunpoints; i++)
            {
                string name = names.Z();
                if ((pattern.Mask & (1 << i)) != 0 && !name.Equals(projectile, StringComparison.OrdinalIgnoreCase)) return null;
            }
            return pattern;
        }

        // Restore only an exact transformation of the original battery. This
        // includes timing, flags, sound names and the point assignments.
        private static bool CanRestore(ShipPage ship, Pattern current, ShipPage stock, Pattern original)
        {
            if (original == null || original.Active || current.Mask != original.Mask || current.Count != original.Count) return false;
            var a = current.Battery;
            var b = original.Battery;
            if (a.NamesEnd - a.Offset != b.NamesEnd - b.Offset || a.AmmoLimit != b.AmmoLimit) return false;
            var expected = new byte[b.NamesEnd - b.Offset];
            Buffer.BlockCopy(stock.Page.Data, b.Offset, expected, 0, expected.Length);
            // The user can vary the cost independently of the firing pattern.
            ApplyPattern(expected, 0, original, null, current.Cost);
            return SaveGame.SliceEqual(ship.Page.Data, a.Offset, expected.Length, expected);
        }

        private static void ApplyPattern(byte[] page, int offset, Pattern pattern, ShipPage restore, float cost = 0)
        {
            // Retain the step count, per-step delay and per-step sound.
            for (int i = 0; i < pattern.Count; i++)
                page[ShipPage.FiringMask(offset, i)] = restore == null ? (byte)pattern.Mask :
                    restore.Page.Data[ShipPage.FiringMask(pattern.Battery.Offset, i)];
            if (restore == null) SaveGame.Put(page, offset + pattern.UsageOffset, cost);
            else Buffer.BlockCopy(restore.Page.Data, pattern.Battery.Offset + pattern.UsageOffset,
                page, offset + pattern.UsageOffset, 4);
        }

        internal static SalvoOptions InspectSalvos(ShipPage ship, ShipPage stock)
        {
            var options = new SalvoOptions();
            foreach (var mode in Modes)
            {
                var pattern = Inspect(ship, mode);
                if (pattern == null) continue;
                options.Costs[mode] = pattern.Cost;
                if (!pattern.Active) options.Available |= mode;
                else if (SalvoOptions.ValidCost(mode, pattern.Cost) && CanRestore(ship, pattern, stock, Inspect(stock, mode)))
                {
                    options.Enabled |= mode;
                    options.Available |= mode;
                }
                else options.BuiltIn |= mode;
            }
            return options;
        }

        private static void EditSalvos(byte[] page, ShipPage ship, ShipPage stock, WeaponModChoice choice)
        {
            var requested = choice.Salvos | choice.RestoreSalvos;
            if ((choice.Salvos & choice.RestoreSalvos) != 0 || ((int)requested & ~((1 << Modes.Count) - 1)) != 0)
                throw new FormatProblem(Text("ModPattern", ship.Name));
            // All these slots follow the variable-length Laser names and sounds.
            int shift = page.Length - (ship.Page.End - ship.Page.Start);
            foreach (var mode in Modes)
            {
                if ((requested & mode) == 0) continue;
                var pattern = Inspect(ship, mode);
                if (pattern == null) throw new FormatProblem(Text("ModPattern", ship.Name));
                int offset = pattern.Battery.Offset - ship.Page.Start + shift;
                if ((choice.RestoreSalvos & mode) != 0)
                {
                    var original = Inspect(stock, mode);
                    if (!pattern.Active || !SalvoOptions.ValidCost(mode, pattern.Cost) || !CanRestore(ship, pattern, stock, original))
                        throw new FormatProblem(Text("ModPattern", ship.Name));
                    ApplyPattern(page, offset, original, stock);
                }
                else
                {
                    if (!choice.SalvoCosts.TryGetValue(mode, out float cost)) cost = pattern.Cost;
                    if (!SalvoOptions.ValidCost(mode, cost)) throw new FormatProblem(Text("ModSalvoCost"));
                    if (pattern.Active)
                    {
                        if (cost == pattern.Cost) continue;
                        if (!SalvoOptions.ValidCost(mode, pattern.Cost) || !CanRestore(ship, pattern, stock, Inspect(stock, mode)))
                            throw new FormatProblem(Text("ModPattern", ship.Name));
                    }
                    ApplyPattern(page, offset, pattern, null, cost);
                }
            }
        }
    }
}
