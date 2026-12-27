// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static D3SaveEditor.Core.CoreText;

namespace D3SaveEditor.Core
{
    [Flags]
    public enum Salvo
    {
        None = 0, TripleOmega = 1, Homing = 2, Concussion = 4, Frag = 8, Napalm = 16, MagnumFour = 32,
        TripleNapalm = 64, HomingFour = 128, FragFour = 256, NapalmFour = 512,
        PyroMicrowave = 1024, PhoenixMicrowave = 2048, MagnumMicrowave = 4096, BlackPyroMicrowave = 8192,
        TripleFusion = 16384, DoubleVauss = 32768, MagnumSuperLaser = 65536, BlackPyroPlasma = 131072
    }

    public sealed class SalvoOptions
    {
        public Salvo Available { get; internal set; }
        public Salvo Enabled { get; internal set; }
        public Salvo BuiltIn { get; internal set; }
        public Salvo OriginalMicrowave { get; internal set; }
        public float OriginalMicrowaveCost { get; internal set; }
        internal readonly Dictionary<Salvo, float> Costs = new Dictionary<Salvo, float>();

        public float Cost(Salvo mode) => Costs[mode];

        public static bool UsesEnergy(Salvo mode) =>
            (mode & (Salvo.TripleOmega | WeaponMod.Microwaves | Salvo.TripleFusion |
                Salvo.MagnumSuperLaser | Salvo.BlackPyroPlasma)) != 0;

        public static bool ValidCost(Salvo mode, float value) =>
            SaveGame.Finite(value) && value >= 0 && (UsesEnergy(mode) ||
                (value <= ushort.MaxValue && value == Math.Truncate(value)));

        public static bool TryParseCost(Salvo mode, string text, out float cost)
        {
            if (UsesEnergy(mode))
                return WeaponMod.TryParseEnergy(text, out cost) && ValidCost(mode, cost);
            bool ok = ushort.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort ammo);
            cost = ammo;
            return ok;
        }
    }

    public static partial class WeaponMod
    {
        private sealed class Pattern
        {
            internal ShipBattery Battery;
            internal byte[] Data;
            internal int Slot, Count, Mask, UsageOffset;
            internal float Cost;
            internal bool Active, AlternatePairs;
            internal int PairStart, ExtraStart, ExtraEnd;
            internal PrimaryCycle Cycle;
            internal byte[] Steps;
            internal int SoundStart, SoundEnd, SoundSize;
            internal Pattern FusionTiming;

            internal int Step(int index) => AlternatePairs ? (index % 2 == 0 ? 0x06 : 0x18) : Mask;

            internal byte[] Render(bool restore, float cost)
            {
                int start = Battery.Offset, end = Battery.NamesEnd;
                byte[] bytes;
                if (!restore && SoundEnd != 0)
                {
                    int added = Steps.Length - Count;
                    int pos = SoundStart - start;
                    bytes = new byte[pos + added * SoundSize + end - SoundEnd];
                    Buffer.BlockCopy(Data, start, bytes, 0, pos);
                    for (int i = 0; i < added; i++, pos += SoundSize)
                        Buffer.BlockCopy(Data, Battery.SoundsStart, bytes, pos, SoundSize);
                    Buffer.BlockCopy(Data, SoundEnd, bytes, pos, end - SoundEnd);
                }
                else if (!restore && ExtraEnd != 0)
                {
                    // Replace the two Laser placeholders with the exact names from points 1 and 2.
                    int pairSize = ExtraStart - PairStart;
                    bytes = new byte[ExtraStart - start + pairSize + end - ExtraEnd];
                    Buffer.BlockCopy(Data, start, bytes, 0, ExtraStart - start);
                    Buffer.BlockCopy(Data, PairStart, bytes, ExtraStart - start, pairSize);
                    Buffer.BlockCopy(Data, ExtraEnd, bytes, ExtraStart - start + pairSize, end - ExtraEnd);
                }
                else
                {
                    bytes = new byte[end - start];
                    Buffer.BlockCopy(Data, start, bytes, 0, bytes.Length);
                }
                if (FusionTiming != null)
                    for (int i = 0; i < ShipPage.Gunpoints; i++)
                    {
                        int offset = ShipPage.FiringMask(0, i) + 1;
                        Buffer.BlockCopy(FusionTiming.Data, FusionTiming.Battery.Offset + offset, bytes, offset, 4);
                    }

                if (!restore)
                {
                    if (Cycle == null)
                    {
                        for (int i = 0; i < Count; i++) bytes[ShipPage.FiringMask(0, i)] = (byte)Step(i);
                    }
                    else
                    {
                        bytes[ShipPage.MaskCountOffset] = (byte)Steps.Length;
                        for (int i = 0; i < Steps.Length; i++)
                        {
                            int offset = ShipPage.FiringMask(0, i);
                            bytes[offset] = Steps[i];
                            if (Cycle.FirstWait > 0)
                                SaveGame.Put(bytes, offset + 1, i == 0 ? Cycle.FirstWait : Cycle.NextWait);
                        }
                    }
                    SaveGame.Put(bytes, UsageOffset, cost);
                }
                return bytes;
            }
        }

        public static IReadOnlyList<Salvo> Modes { get; } = Array.AsReadOnly(new[] {
            Salvo.PyroMicrowave, Salvo.PhoenixMicrowave, Salvo.MagnumMicrowave, Salvo.BlackPyroMicrowave,
            Salvo.TripleFusion, Salvo.DoubleVauss, Salvo.MagnumSuperLaser, Salvo.BlackPyroPlasma,
            Salvo.TripleOmega, Salvo.TripleNapalm, Salvo.Concussion, Salvo.MagnumFour,
            Salvo.Homing, Salvo.HomingFour, Salvo.Frag, Salvo.FragFour, Salvo.Napalm, Salvo.NapalmFour
        });

        public static Salvo Alternative(Salvo mode)
        {
            if ((mode & Microwaves) != 0) return Microwaves & ~mode;
            switch (mode)
            {
                case Salvo.Concussion: return Salvo.MagnumFour;
                case Salvo.MagnumFour: return Salvo.Concussion;
                case Salvo.Homing: return Salvo.HomingFour;
                case Salvo.HomingFour: return Salvo.Homing;
                case Salvo.Frag: return Salvo.FragFour;
                case Salvo.FragFour: return Salvo.Frag;
                case Salvo.Napalm: return Salvo.NapalmFour;
                case Salvo.NapalmFour: return Salvo.Napalm;
                default: return Salvo.None;
            }
        }

        private static bool NeedsExtraPoints(Salvo mode) =>
            mode == Salvo.HomingFour || mode == Salvo.FragFour || mode == Salvo.NapalmFour;

        private static bool SinglePoint(int mask) => mask != 0 && (mask & (mask - 1)) == 0;
        private static bool TwoPoints(int mask) => SinglePoint(mask & (mask - 1));

        private static Pattern Inspect(ShipPage ship, Salvo mode)
        {
            if (ship == null) return null;
            foreach (var cycle in PrimaryCycles)
                if (cycle.Mode == mode) return InspectPrimary(ship, cycle);
            int slot;
            string projectile;
            switch (mode)
            {
                case Salvo.TripleNapalm: slot = 7; projectile = "Napalm"; break;
                case Salvo.TripleOmega: slot = 9; projectile = "Omega"; break;
                case Salvo.Concussion: case Salvo.MagnumFour: slot = 10; projectile = "Concussion"; break;
                case Salvo.Homing: case Salvo.HomingFour: slot = 11; projectile = "Homing"; break;
                case Salvo.Frag: case Salvo.FragFour: slot = 15; projectile = "Frag"; break;
                case Salvo.Napalm: case Salvo.NapalmFour: slot = 17; projectile = "NapalmRocket"; break;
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
            var pattern = new Pattern { Slot = slot, Battery = battery, Data = data, Count = count, UsageOffset = 4 };
            bool extend = false;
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
                bool magnum = ship.Name.Equals("Magnum-AHT", StringComparison.OrdinalIgnoreCase);
                bool four = mode == Salvo.MagnumFour || NeedsExtraPoints(mode);
                if (four && !magnum) return null;
                bool fourSteps = magnum && slot == 10 && count == 4 && union == 0x1e;
                if (four && slot != 10)
                {
                    if (count != 2 || (union != 6 && union != 0x1e)) return null;
                    extend = union == 6;
                }
                else if (!fourSteps && (four || !TwoPoints(union))) return null;
                pattern.Mask = four ? 0x1e : union;
                pattern.AlternatePairs = fourSteps && !four;
                pattern.Active = masks.Select((m, i) => m == pattern.Step(i)).All(matches => matches);
                if (!pattern.Active && (count != (fourSteps ? 4 : 2) || (!fourSteps && !TwoPoints(union)) ||
                    !masks.All(SinglePoint) || SaveGame.F32(data, battery.Offset + 4) != 1)) return null;
                pattern.Cost = four ? 4 : 2;
            }

            if (pattern.Active) pattern.Cost = SaveGame.F32(data, battery.Offset + pattern.UsageOffset);

            // Never overwrite a different projectile in a custom table.
            var names = new Reader(data, battery.NamesStart, battery.NamesEnd);
            int placeholders = 0;
            for (int i = 0; i < ShipPage.Gunpoints; i++)
            {
                if (i == 1) pattern.PairStart = names.Pos;
                if (i == 3) pattern.ExtraStart = names.Pos;
                string name = names.Z();
                if ((pattern.Mask & (1 << i)) == 0 || name.Equals(projectile, StringComparison.OrdinalIgnoreCase)) continue;
                if (!extend || (i != 3 && i != 4) || !name.Equals("Laser", StringComparison.OrdinalIgnoreCase)) return null;
                pattern.ExtraEnd = names.Pos;
                placeholders++;
            }
            return placeholders == 1 ? null : pattern;
        }

        // Compare the complete transformed battery, including variable-length point names,
        // launch sounds and timing. Only a verified transformation may be reset or switched.
        private static bool CanRestore(ShipPage ship, Salvo mode, Pattern current, Pattern original)
        {
            if (current == null || !current.Active || !SalvoOptions.ValidCost(mode, current.Cost) ||
                original == null || original.Active || current.Mask != original.Mask ||
                (current.Cycle == null && current.Count != original.Count) ||
                current.Battery.AmmoLimit != original.Battery.AmmoLimit) return false;
            // Descent 3 overrides these two ships' Fusion waits on load. Older overlays
            // store different waits. Preserve them even when restoring the original pair.
            if (mode == Salvo.TripleFusion && (ship.Name.Equals("Pyro-GL", StringComparison.OrdinalIgnoreCase) ||
                ship.Name.Equals("Phoenix", StringComparison.OrdinalIgnoreCase))) original.FusionTiming = current;
            var a = current.Battery;
            return SaveGame.SliceEqual(ship.Page.Data, a.Offset, a.NamesEnd - a.Offset, original.Render(false, current.Cost));
        }

        private static Pattern Resolve(ShipPage ship, ShipPage stock, Salvo mode)
        {
            // Player batteries share model points. Even for a switch from an imported
            // pair, the current ship must have all four Concussion assignments.
            if (NeedsExtraPoints(mode) && Inspect(ship, Salvo.MagnumFour) == null &&
                Inspect(ship, Salvo.Concussion)?.Mask != 0x1e) return null;
            var pattern = Inspect(ship, mode);
            if (pattern != null || stock == null) return pattern;
            var alternatives = Alternative(mode);
            if (!Modes.Any(other => (alternatives & other) != 0 &&
                CanRestore(ship, other, Inspect(ship, other), Inspect(stock, other)))) return null;
            // Switch from the original, so 4 -> 2 also restores the two unused names.
            var target = Inspect(stock, mode);
            return target != null && !target.Active ? target : null;
        }

        internal static SalvoOptions InspectSalvos(ShipPage ship, ShipPage stock)
        {
            var options = new SalvoOptions();
            foreach (var mode in Modes)
            {
                var pattern = Resolve(ship, stock, mode);
                if (pattern == null) continue;
                options.Costs[mode] = pattern.Cost;
                if (!pattern.Active) options.Available |= mode;
                else if (CanRestore(ship, mode, pattern, Inspect(stock, mode)))
                {
                    options.Enabled |= mode;
                    options.Available |= mode;
                }
                else options.BuiltIn |= mode;
            }
            if ((options.Available & Microwaves) != 0)
            {
                var source = (options.Enabled & Microwaves) == 0 ? ship : stock;
                options.OriginalMicrowave = MicrowaveFor(source.Name);
                options.OriginalMicrowaveCost = SaveGame.F32(source.Page.Data, source.Batteries[2].Offset);
            }
            return options;
        }

        private static byte[] EditSalvos(byte[] page, ShipPage ship, ShipPage stock, WeaponModChoice choice)
        {
            var requested = choice.Salvos | choice.RestoreSalvos;
            if (requested == 0) return page;
            if ((choice.Salvos & choice.RestoreSalvos) != 0 || ((int)requested & ~((1 << Modes.Count) - 1)) != 0)
                throw new FormatProblem(Text("ModPattern", ship.Name));
            var edits = new List<Patch>();
            foreach (var mode in Modes)
            {
                if ((requested & mode) == 0) continue;
                bool restore = (choice.RestoreSalvos & mode) != 0;
                bool switching = (choice.Salvos & Alternative(mode)) != 0;
                var pattern = Resolve(ship, stock, mode);
                if (pattern == null || (!restore && switching)) throw new FormatProblem(Text("ModPattern", ship.Name));
                var current = ship.Batteries[pattern.Slot];
                if (!choice.SalvoCosts.TryGetValue(mode, out float cost)) cost = pattern.Cost;
                if (!restore && !SalvoOptions.ValidCost(mode, cost)) throw new FormatProblem(Text("ModSalvoCost"));
                if (restore || pattern.Active)
                {
                    if (!restore && pattern.Cost == cost) continue;
                    var original = Inspect(stock, mode);
                    if (!CanRestore(ship, mode, pattern, original)) throw new FormatProblem(Text("ModPattern", ship.Name));
                    if (switching) continue; // The new mode replaces this battery in one edit.
                    pattern = original;
                }
                // Positions refer to the original page before variable-length sound or name edits.
                int offset = page.Length - (ship.Page.End - current.Offset);
                edits.Add(new Patch(offset, current.NamesEnd - current.Offset, pattern.Render(restore, cost)));
            }
            if (edits.Count == 0) return page;
            byte[] result = SaveGame.ApplyPatches(page, edits);
            SaveGame.Put(result, 1, result.Length - 1);
            return result;
        }
    }
}
