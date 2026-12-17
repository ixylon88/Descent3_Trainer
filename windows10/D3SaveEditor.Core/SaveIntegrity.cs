// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using static D3SaveEditor.Core.CoreText;

namespace D3SaveEditor.Core {
    public sealed partial class SaveGame {
        // Walk both parses in file order. The writer's patches, serialized lists
        // and calculated displacements are deliberately not inputs to this check.
        internal void VerifyEdit(EditOptions request, SaveGame output) {
            var check = new IntegrityCheck(this, output, request);
            check.Verify();
        }

        private sealed class IntegrityCheck {
            private readonly SaveGame source, result;
            private readonly EditOptions edit;
            private int before, after;

            internal IntegrityCheck(SaveGame source, SaveGame result, EditOptions edit) {
                this.source = source;
                this.result = result;
                this.edit = edit;
            }

            private static void Require(bool ok) {
                if (!ok) throw new FormatProblem(Text("EditIntegrity"));
            }

            // Consume an opaque span, including padding, at corresponding offsets.
            private void Preserve(int end) {
                Require(end >= before && end <= source.Bytes.Length && end - before <= result.Bytes.Length - after);
                while (before < end) Require(source.Bytes[before++] == result.Bytes[after++]);
            }

            private void Expect(int start, byte[] value, int replaced = -1) {
                Preserve(start);
                Require(value.Length <= result.Bytes.Length - after && SliceEqual(result.Bytes, after, value.Length, value));
                before += replaced < 0 ? value.Length : replaced;
                after += value.Length;
            }

            internal void Verify() {
                var old = source.PlayerObject;
                var current = result.PlayerObject;
                Require(source.Layout == result.Layout && old.Start == current.Start &&
                    old.ShieldOffset == current.ShieldOffset && old.BatteryStart == current.BatteryStart &&
                    old.EffectRecord == current.EffectRecord && source.MapOffset == result.MapOffset &&
                    source.MapCount == result.MapCount);
                if (edit.RevealMap) {
                    Preserve(source.MapOffset);
                    for (int i = 0; i < source.MapCount; i++) Require(result.Bytes[after++] == 1);
                    before += source.MapCount;
                }
                Expect(old.ShieldOffset, BitConverter.GetBytes(edit.Shields));
                if (edit.QuadLasers.HasValue) {
                    Require(source.SupportsQuad);
                    foreach (int slot in new[] { 0, 5 }) {
                        int flags = old.BatteryStart + slot * 108 + 104;
                        Expect(flags, new[] { (byte)((source.Bytes[flags] & ~16) | (edit.QuadLasers.Value ? 16 : 0)) });
                    }
                }
                VerifyEffect(old);
                Preserve(old.End);
                Require(after == current.End);
                Preserve(source.PlayerOffset);
                Require(after == result.PlayerOffset);
                VerifyPlayer();
                Preserve(source.Inventory.Start); // includes the optional guided handle
                VerifyList(source.Inventory, result.Inventory, false);
                VerifyList(source.CounterMeasures, result.CounterMeasures, true);
                VerifyBot();
                Preserve(source.Bytes.Length);
                Require(after == result.Bytes.Length);
            }

            private void VerifyEffect(ObjectBlock old) {
                if (!edit.Cloaked.HasValue) return;
                bool on = edit.Cloaked.Value;
                if (old.EffectOffset < 0) {
                    if (!on) return;
                    var record = new byte[167];
                    record[0] = 1;
                    record[1] = 164;
                    Put(record, 3, 1);
                    Put(record, 7, 1f);
                    Put(record, 15, 1e9f);
                    Put(record, 59, -1);
                    Put(record, 143, 1f);
                    Put(record, 147, -1);
                    Put(record, 151, -1);
                    Expect(old.EffectRecord, record, 1);
                    return;
                }
                int p = old.EffectOffset;
                uint flags = U32(source.Bytes, p) & ~0x1601u;
                Expect(p, BitConverter.GetBytes(flags | (on ? 1u : 0u)));
                Expect(p + 12, BitConverter.GetBytes(on ? 1e9f : 0f));
                Expect(p + 36, new byte[8]);
            }

            private int Selection(int requested, int original, int first, bool ownershipChanged) {
                if (requested >= first && requested < 20 &&
                    (edit.Owned[requested] || (!ownershipChanged && requested == original))) return requested;
                for (int i = first; i < first + 10; i++) if (edit.Owned[i]) return i;
                return first;
            }

            private void VerifyPlayer() {
                var layout = source.Layout;
                int p = source.PlayerOffset;
                byte[] data = source.Bytes;
                if (edit.GodMode.HasValue) {
                    uint flags = U32(data, p + 84) & ~0x400001u;
                    Expect(p + 84, BitConverter.GetBytes(flags | (edit.GodMode.Value ? 1u : 0u)));
                }
                Expect(p + 88, BitConverter.GetBytes(edit.Score));
                Expect(p + 104, BitConverter.GetBytes(edit.Energy));
                Expect(p + 108, new[] { edit.Lives });
                if (edit.GodMode.HasValue) Expect(p + 116, BitConverter.GetBytes(edit.GodMode.Value ? 1e9f : 0f));
                uint saved = U32(data, p + 168), owned = saved;
                for (int i = 0; i < edit.Owned.Length; i++)
                    owned = edit.Owned[i] ? owned | (1u << i) : owned & ~(1u << i);
                Expect(p + 168, BitConverter.GetBytes(owned));
                for (int i = 0; i < edit.Ammo.Length; i++) Expect(p + 172 + 2*i, BitConverter.GetBytes(edit.Ammo[i]));
                Expect(p + 216, BitConverter.GetBytes(Selection(edit.Primary, I32(data, p + 216), 0, owned != saved)));
                Expect(p + 228, BitConverter.GetBytes(Selection(edit.Secondary, I32(data, p + 228), 10, owned != saved)));
                // Each count must also match a separately verified item sequence below.
                Expect(p + layout.Inventory + layout.PointerBytes, BitConverter.GetBytes(result.Inventory.Items.Count));
                Expect(p + layout.CounterMeasures + layout.PointerBytes, BitConverter.GetBytes(result.CounterMeasures.Items.Count));
                Expect(p + layout.Afterburner, BitConverter.GetBytes(edit.AfterburnerSeconds));
                if (edit.RapidFire.HasValue) Expect(p + layout.WeaponRecharge, BitConverter.GetBytes(edit.RapidFire.Value ? .7f : 1f));
                uint permissions = source.ShipPermissions;
                if (edit.PreferBlackPyro) permissions &= ~ShipPermissionMask;
                if (edit.UnlockBlackPyro || edit.PreferBlackPyro) permissions |= Permission(BlackPyro);
                for (int i = 0; i < StandardShips.Count; i++) if (edit.UnlockShips[i]) permissions |= Permission(StandardShips[i]);
                Expect(p + layout.Permissions, BitConverter.GetBytes(permissions));
            }

            private uint Permission(string name) {
                uint bit = source.ShipPermissionBit(name);
                Require(bit != 0);
                return bit;
            }

            private sealed class Target {
                internal int Type, Id, Pickup, Count, Flags;
                internal string Name, Description;
                internal bool Equipment, Seen;
            }

            private void Equipment(List<Target> targets, bool? enabled, string key, string name, int flags) {
                if (!enabled.HasValue) return;
                int id = source.FindEquipment(key);
                targets.Add(new Target { Type=7, Id=id, Pickup=id, Count=enabled.Value ? 1 : 0,
                    Flags=flags, Equipment=true, Name=name, Description="" });
            }

            private List<Target> Targets(bool countermeasures) {
                var targets = new List<Target>();
                if (!countermeasures) {
                    Equipment(targets, edit.Cooler, "Afterburner", "AB Cooler", 128);
                    Equipment(targets, edit.Converter, "Converter", "Energy to Shield Converter", 131);
                    Equipment(targets, edit.QuadLasers, "QuadLaser", "Quad Laser", 132);
                }
                var items = countermeasures ? CountermeasureTypes : CargoItems;
                var counts = countermeasures ? edit.CountermeasureCounts : edit.CargoCounts;
                for (int i = 0; i < counts.Length; i++) {
                    if (!counts[i].HasValue) continue;
                    var item = items[i];
                    int id = source.SupplyId(item);
                    targets.Add(new Target { Type=item.Type, Id=id, Count=counts[i].Value,
                        Pickup=countermeasures ? source.FindTableId(0, item.Pickup, MaxObjectIds) : id,
                        Flags=countermeasures ? 0x87 : 0x83, Name=item.Key, Description=item.Name });
                }
                foreach (var target in targets) Require(target.Id >= 0);
                return targets;
            }

            private void VerifyList(InventoryBlock old, InventoryBlock current, bool countermeasures) {
                var targets = Targets(countermeasures);
                int index = 0, selected = 0;
                Require(before == old.Start && after == current.Start);
                before += 4;
                after += 4;
                for (int i = 0; i < old.Items.Count; i++) {
                    var item = old.Items[i];
                    var target = targets.Find(t => t.Type == item.Type && t.Id == item.Id);
                    if (target != null) {
                        Require(!target.Seen);
                        target.Seen = true;
                        if (target.Count == 0) { before = item.End; continue; }
                        // Equipment toggles preserve the saved stack size.
                        if (!target.Equipment) Expect(item.Start + 20, BitConverter.GetBytes(target.Count));
                    }
                    if (old.Selected == i) selected = index;
                    Preserve(item.End);
                    Require(index < current.Items.Count && current.Items[index++].End == after);
                }
                foreach (var t in targets) {
                    if (t.Seen || t.Count == 0) continue;
                    Require(index < current.Items.Count && t.Pickup >= 0);
                    var item = current.Items[index++];
                    Require(item.Type == t.Type && item.Id == t.Id && item.OriginalType == 7 &&
                        item.OriginalId == t.Pickup && item.Count == t.Count && item.Flags == 0 &&
                        item.InventoryFlags == t.Flags && item.Name == t.Name && item.Description == t.Description && item.Icon == "");
                    after = item.End;
                }
                if (countermeasures && edit.ActiveCountermeasureWeaponId.HasValue) {
                    int id = edit.ActiveCountermeasureWeaponId.Value;
                    selected = current.Items.FindIndex(x => x.Type == 5 && x.Id == id);
                    Require(selected >= 0 && selected == current.Items.FindLastIndex(x => x.Type == 5 && x.Id == id));
                }
                Require(index == current.Items.Count && selected == current.Selected);
                before += 4;
                after += 4;
            }

            private void VerifyBot() {
                if (edit.GuideBotName == null && edit.GuideBotCounts == null && !edit.GuideBotChatter.HasValue) return;
                Require(source.GuideBot != null && result.GuideBot != null);
                int p = source.GuideBot.Offset;
                Preserve(p);
                Require(after == result.GuideBot.Offset);
                if (edit.GuideBotName != null) {
                    var name = new byte[8];
                    Ansi.GetBytes(edit.GuideBotName).CopyTo(name, 0);
                    Expect(p, name);
                }
                if (edit.GuideBotCounts != null)
                    Expect(p + 8, Array.ConvertAll(edit.GuideBotCounts, count => (byte)count));
                if (edit.GuideBotChatter.HasValue)
                    Expect(p + 96, new[] { (byte)((source.Bytes[p+96] & ~8) | (edit.GuideBotChatter.Value ? 0 : 8)) });
            }
        }
    }
}
