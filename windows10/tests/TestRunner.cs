// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using D3SaveEditor.Core;

namespace D3SaveEditor.Tests
{
    internal static class Tests
    {
        private static int passed;
        private static void Check(bool condition, string label)
        {
            if (!condition) throw new Exception("FAIL: " + label); passed++; Console.WriteLine("PASS: " + label);
        }
        private static void Reject(Action action, string label)
        {
            try { action(); } catch (FormatProblem) { Check(true, label); return; }
            throw new Exception("Not rejected: " + label);
        }
        private static byte[] Changed(byte[] bytes, int offset, byte[] change) { var copy = (byte[])bytes.Clone(); Buffer.BlockCopy(change, 0, copy, offset, change.Length); return copy; }
        private static void Main(string[] args)
        {
            Run(args.Length > 0 ? args[0] : ".");
        }
        internal static void Run(string dir)
        {
            passed = 0;
            foreach (string name in new[] { "fixture32", "fixture64", "fixture32-noeffects", "fixture64-guided", "fixture32-snapshot", "fixture32-v1", "fixture32-v0" })
            {
                byte[] original = File.ReadAllBytes(Path.Combine(dir, name)); var s = SaveGame.Parse(original);
                Check(s.Energy == 100.125f && s.Shields == 87.25f && s.Callsign == "Testpilot", name + ": fields match independent C++ writer");
                Check(s.Layout.Size == (name.StartsWith("fixture64") ? 536 : 496), name + ": player ABI");
                Check(s.CurrentOptions().Ammo[10] == 4 && s.HasEquipment("Converter"), name + ": weapon and inventory reads");
                var untouched = s.Edit(s.CurrentOptions()); Check(untouched.Bytes.SequenceEqual(original), name + ": unchanged save is byte-identical");
                var x = s.CurrentOptions(); x.Energy = 200; x.Shields = 200; x.AfterburnerSeconds = 5; x.Lives = 99; x.Score = 123456;
                x.GodMode = true; x.Cloaked = true; x.Cooler = true; x.Converter = false; x.QuadLasers = true; x.RevealMap = true;
                for (int i = 0; i < 20; i++) { x.Owned[i] = true; x.Ammo[i] = (ushort)(i < 10 ? i * 17 : 65535); }
                x.Primary = 9; x.Secondary = 19;
                var edited = s.Edit(x); var again = SaveGame.Parse(edited.Bytes); var read = again.CurrentOptions();
                Check(again.Invulnerable && again.InvulnerableTime == 1e9f && again.IsCloaked && again.CloakTime == 1e9f, name + ": persistent effect flags and timers");
                Check(again.Energy == 200 && again.Shields == 200 && again.Afterburner == 5 && read.Lives == 99 && read.Score == 123456, name + ": player values");
                Check(read.Primary == 9 && read.Secondary == 19 && read.Owned.All(v => v) && read.Ammo.Skip(10).All(v => v == 65535), name + ": all twenty weapons and secondary counts");
                Check(again.HasEquipment("Afterburner") && !again.HasEquipment("Converter") && again.HasEquipment("QuadLaser") && again.HasQuad, name + ": inventory insertion/removal and both Quad batteries");
                Check((SaveGame.U32(again.Bytes, again.PlayerOffset + 168) & 0x80100000) == 0x80100000, name + ": flare and unknown ownership bits preserved");
                Check((SaveGame.U32(again.Bytes, again.PlayerOffset + 84) & 4096) != 0 && SaveGame.I32(again.Bytes, again.PlayerOffset + again.Layout.Permissions) == 7, name + ": unrelated player flags and fields preserved");
                Check(again.Bytes.Skip(again.MapOffset).Take(again.MapCount).All(v => v == 1), name + ": whole automap");
                Check(edited.Bytes.Skip(edited.Bytes.Length - 275).SequenceEqual(original.Skip(original.Length - 275)), name + ": opaque engine tail preserved");
                Check(again.Edit(again.CurrentOptions()).Bytes.SequenceEqual(edited.Bytes), name + ": modified file reopens and round-trips");
                var disabled = again.CurrentOptions(); disabled.GodMode = false; disabled.Cloaked = false; disabled.Cooler = false; disabled.QuadLasers = false;
                var off = again.Edit(disabled).Parsed;
                Check(!off.Invulnerable && !off.IsCloaked && off.InvulnerableTime == 0 && off.CloakTime == 0 && !off.HasQuad && !off.HasEquipment("Afterburner"), name + ": effects and equipment can be disabled");
            }
            var baseBytes = File.ReadAllBytes(Path.Combine(dir, "fixture32")); var valid = SaveGame.Parse(baseBytes);
            RapidFireTests(baseBytes, 448);
            RapidFireTests(File.ReadAllBytes(Path.Combine(dir, "fixture64")), 484);
            PlayerNumberTests(valid);
            PlayerNumberTests(SaveGame.Parse(File.ReadAllBytes(Path.Combine(dir, "fixture64"))));
            ExperimentalPrimaryTests(valid);
            ExperimentalPrimaryTests(SaveGame.Parse(File.ReadAllBytes(Path.Combine(dir, "fixture64"))));
            var maximum = valid.CurrentOptions();
            maximum.Energy = maximum.Shields = float.MaxValue;
            var atMaximum = valid.Edit(maximum).Parsed;
            Check(atMaximum.Energy == float.MaxValue && atMaximum.Shields == float.MaxValue, "maximum Float32 energy and shields reopen exactly");
            Check(atMaximum.Edit(atMaximum.CurrentOptions()).Bytes.SequenceEqual(atMaximum.Bytes), "maximum Float32 values survive an unchanged resave");
            maximum.Energy = float.PositiveInfinity;
            Reject(() => valid.Edit(maximum), "infinite energy is rejected");
            var missingShip = valid.CurrentOptions(); missingShip.UnlockBlackPyro = true;
            Reject(() => valid.Edit(missingShip), "Black Pyro unlock requires a saved definition");
            Reject(() => SaveGame.Parse(Changed(baseBytes, 32, BitConverter.GetBytes((short)3))), "unknown version rejected");
            Reject(() => SaveGame.Parse(Changed(baseBytes, valid.PlayerOffset - 2, BitConverter.GetBytes((short)500))), "unknown raw ABI rejected");
            Reject(() => SaveGame.Parse(Changed(baseBytes, valid.PlayerOffset + 136, BitConverter.GetBytes((short)13))), "cross-link mismatch rejected");
            Reject(() => SaveGame.Parse(Changed(baseBytes, valid.PlayerOffset + valid.Layout.Inventory + 4, BitConverter.GetBytes(2))), "raw and serialized inventory mismatch rejected");
            Reject(() => SaveGame.Parse(Changed(baseBytes, valid.MapOffset, new byte[] { 2 })), "unknown map values rejected");
            Reject(() => SaveGame.Parse(baseBytes.Take(valid.PlayerOffset + 300).ToArray()), "truncated player rejected");
            Reject(() => SaveGame.Parse(baseBytes.Concat(baseBytes.Skip(valid.PlayerObject.Start)).ToArray()), "ambiguous valid player records rejected");
            Reject(() => SaveGame.Parse(Changed(baseBytes, valid.PlayerObject.EffectOffset - 2, BitConverter.GetBytes((short)168))), "unknown effect ABI rejected");
            var badOptions = valid.CurrentOptions(); badOptions.Energy = float.NaN; Reject(() => valid.Edit(badOptions), "NaN edits rejected");
            var disarmed = valid.CurrentOptions(); disarmed.Owned[0] = false; Reject(() => valid.Edit(disarmed), "removing final primary rejected");
            var fallback = valid.CurrentOptions(); fallback.Primary = 4; var corrected = valid.Edit(fallback).Parsed;
            Check(corrected.CurrentOptions().Primary == 0, "equipped weapon corrected to owned primary");
            var finite = Changed(baseBytes, valid.PlayerOffset + 84, BitConverter.GetBytes(4097u)); SaveGame.Put(finite, valid.PlayerOffset + 116, 12.5f);
            var finiteGame = SaveGame.Parse(finite); Check(finiteGame.Edit(finiteGame.CurrentOptions()).Bytes.SequenceEqual(finite), "finite power-up timer preserved when untouched");
            var inactive = Changed(baseBytes, valid.PlayerOffset + 168, BitConverter.GetBytes(0x80100001u)); SaveGame.Put(inactive, valid.PlayerOffset + 228, 17);
            var inactiveGame = SaveGame.Parse(inactive); Check(inactiveGame.Edit(inactiveGame.CurrentOptions()).Bytes.SequenceEqual(inactive), "unused active-secondary index preserved in unchanged save");
            var unarmed = Changed(baseBytes, valid.PlayerOffset + 168, BitConverter.GetBytes(0x80100400u)); var unarmedGame = SaveGame.Parse(unarmed);
            Check(unarmedGame.Edit(unarmedGame.CurrentOptions()).Bytes.SequenceEqual(unarmed), "already unarmed source preserves exact unchanged bytes");
            var noDefinition = Changed(baseBytes, FindAscii(baseBytes, "Afterburner"), Encoding.ASCII.GetBytes("Otherburner")); var noDefGame = SaveGame.Parse(noDefinition); var noDefEdit = noDefGame.CurrentOptions(); noDefEdit.Cooler = true;
            Reject(() => noDefGame.Edit(noDefEdit), "missing equipment definition rejected");
            foreach (string name in new[] { "fixture32-loadout", "fixture64-loadout" })
                LoadoutTests(Path.Combine(dir, name));
            foreach (string name in new[] { "fixture32-guidebot", "fixture64-guidebot" })
                GuideBotTests(File.ReadAllBytes(Path.Combine(dir, name)));
            IntegrityTests(Path.Combine(dir, "fixture32-combined"), 0);
            IntegrityTests(Path.Combine(dir, "fixture64-combined"), 40);
            FileTests(dir, baseBytes);
            TableTests(dir);
            ManagerTests(dir);
            WeaponModTests(dir);
            ModEnergyTests(dir);
            SalvoTests(dir);
            PrimaryCycleTests(dir);
            LocalizationTest(Path.Combine(dir, "fixture32-loadout"));
            Console.WriteLine("\n" + passed + " assertions passed. No real in-game save/load test has been performed.");
        }

        private static void ExperimentalPrimaryTests(SaveGame fixture)
        {
            const int smart = 13;
            var loadout = fixture.CurrentOptions();
            loadout.Owned[smart] = true;
            loadout.Ammo[smart] = 6;
            var armed = fixture.Edit(loadout).Parsed;

            var edit = armed.CurrentOptions();
            edit.Primary = smart;
            var saved = armed.Edit(edit).Parsed;
            var expected = Changed(armed.Bytes, armed.PlayerOffset + 216, BitConverter.GetBytes(smart));
            Check(saved.Bytes.SequenceEqual(expected), "Selecting Smart Missile as primary changes only the primary index");
            Check(saved.CurrentOptions().Primary == smart && saved.Edit(saved.CurrentOptions()).Bytes.SequenceEqual(saved.Bytes),
                "Experimental primary selection reopens and survives a resave");

            var remove = saved.CurrentOptions();
            remove.Owned[smart] = false;
            Check(saved.Edit(remove).Parsed.CurrentOptions().Primary == 0,
                "Removing the experimental weapon restores an owned regular primary");
            Reject(() => SaveGame.Parse(Changed(armed.Bytes, armed.PlayerOffset + 216, BitConverter.GetBytes(20))),
                "Flare index is rejected as an active primary");
        }

        private static void PlayerNumberTests(SaveGame game)
        {
            var original = CultureInfo.CurrentUICulture;
            try
            {
                var expected = game.CurrentOptions();
                expected.Energy = expected.Shields = expected.AfterburnerSeconds = .01f;
                var bytes = game.Edit(expected).Bytes;
                foreach (string language in new[] { "de", "de-CH", "en" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    bool comma = language == "de";
                    Check(EditorNumber.Format(game.Energy) == (comma ? "100,125" : "100.125") &&
                        EditorNumber.Format(game.Shields) == (comma ? "87,25" : "87.25") &&
                        EditorNumber.Format(game.Afterburner) == (comma ? "3,125" : "3.125"),
                        language + " formats all three player fields");
                    Check(EditorNumber.LocalizeDraft("+0.0100e+1") == (comma ? "+0,0100e+1" : "+0.0100e+1") &&
                        EditorNumber.LocalizeDraft("0,0.1") == "0,0.1" &&
                        EditorNumber.LocalizeDraft("1000001,5", 1000000) == "1000001,5",
                        language + " keeps precision and invalid drafts");
                    foreach (float n in new[] { 0f, .01f, .000125f, 999999f, float.MaxValue })
                        Check(EditorNumber.TryParse(EditorNumber.Format(n), out float saved) && n == saved,
                            language + " player values round-trip at " + n);
                    foreach (var input in new[] { "0.01", "0,01" })
                    {
                        var edit = game.CurrentOptions();
                        Check(EditorNumber.TryParse(input, out edit.Energy) &&
                            EditorNumber.TryParse(input, out edit.Shields) &&
                            EditorNumber.TryParse(input, out edit.AfterburnerSeconds, 1000000) &&
                            game.Edit(edit).Bytes.SequenceEqual(bytes),
                            language + " saves identical player bytes for " + input);
                    }
                }
                foreach (var invalid in new[] { "", "0,0.1", "1..0", "-1", "NaN", "Infinity", "1e50", "1'234.5" })
                    Check(!EditorNumber.TryParse(invalid, out _), "reject invalid player input " + invalid);
                Check(!EditorNumber.TryParse("1000000,5", out _, 1000000) &&
                    EditorNumber.TryParse("1000000", out _, 1000000), "afterburner limit is inclusive");
            }
            finally { CultureInfo.CurrentUICulture = original; }
        }

        private static void LocalizationTest(string fixture)
        {
            var original = CultureInfo.CurrentUICulture;
            try
            {
                foreach (var language in new[] { "de", "de-DE", "de-CH", "en", "en-US", "fr-FR" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    string message = null;
                    try { SaveGame.Parse(new byte[1]); }
                    catch (FormatProblem ex) { message = ex.Message; }
                    string prefix = language.StartsWith("de", StringComparison.Ordinal) ? "Keine unterstützte" : "Unsupported";
                    Check(message?.StartsWith(prefix, StringComparison.Ordinal) == true,
                        "Parser errors resolve resources for " + language);
                }

                var game = SaveGame.Parse(File.ReadAllBytes(fixture));
                var edit = game.CurrentOptions();
                edit.CountermeasureCounts[2] = 3;
                edit.ActiveCountermeasureWeaponId = game.CountermeasureWeaponId(2);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de");
                var german = game.Edit(edit);
                Check(SaveGame.WeaponDisplayName(6) == "Massetreiber" && SaveGame.CountermeasureTypes[0].DisplayName == "Störspreu",
                    "German loadout names use the game translations");
                Check(german.Changes.Any(change => change.StartsWith("Aktive Gegenmaßnahme: Suchermine", StringComparison.Ordinal)),
                    "The change report uses the localized active countermeasure name");
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-CH");
                var swiss = game.Edit(edit);
                Check(SaveGame.WeaponDisplayName(10) == "Erschütterungsgeschoss" &&
                    swiss.Changes.Contains("Aktive Gegenmassnahme: Suchermine"),
                    "Swiss weapon names and change reports use ss and retain umlauts");
                Check(CoreText.Text("ShipMissing", "Weiß") == "Die Schiffsdefinition «Weiß» fehlt im Spielstand.",
                    "Swiss quotation marks surround the original name");
                Check(german.Bytes.SequenceEqual(swiss.Bytes), "Swiss spelling does not change saved loadout data");
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de");
                Check(SaveGame.WeaponDisplayName(10) == "Erschütterungsgeschoß",
                    "switching back restores the original German weapon spelling");
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
                var english = game.Edit(edit);
                Check(SaveGame.WeaponDisplayName(6) == "Mass Driver" && SaveGame.CountermeasureTypes[0].DisplayName == "Chaff",
                    "English loadout names use the game translations");
                Check(german.Bytes.SequenceEqual(english.Bytes), "Loadout edits are byte-identical across interface languages");
            }
            finally { CultureInfo.CurrentUICulture = original; }
        }
        private static void RapidFireTests(byte[] bytes, int rechargeOffset)
        {
            var game = SaveGame.Parse(bytes);
            int offset = game.PlayerOffset + rechargeOffset;
            var options = game.CurrentOptions();
            options.RapidFire = true;
            var enabled = game.Edit(options);
            Check(!game.HasRapidFire && enabled.Parsed.HasRapidFire &&
                enabled.Bytes.SequenceEqual(Changed(bytes, offset, BitConverter.GetBytes(0.7f))),
                game.Layout.Size + ": enabling rapid fire changes only the weapon recharge multiplier");
            Check(enabled.Changes.SequenceEqual(new[] { CoreText.Text("RapidFireOn") }),
                game.Layout.Size + ": enabling rapid fire appears in the change report");

            var saved = enabled.Parsed;
            options = saved.CurrentOptions();
            options.RapidFire = false;
            var disabled = saved.Edit(options);
            Check(!disabled.Parsed.HasRapidFire && disabled.Bytes.SequenceEqual(bytes),
                game.Layout.Size + ": disabling rapid fire restores normal recharge");

            var custom = SaveGame.Parse(Changed(bytes, offset, BitConverter.GetBytes(0.5f)));
            Check(custom.HasRapidFire && custom.Edit(custom.CurrentOptions()).Bytes.SequenceEqual(custom.Bytes),
                game.Layout.Size + ": an existing custom multiplier survives an unchanged resave");
        }
        private static void UniqueTargetTests(SaveGame game, int bot)
        {
            byte[] bytes = game.Bytes;
            int playerStart = game.PlayerObject.Start;
            var players = bytes.Concat(bytes.Skip(playerStart)).ToArray();
            Reject(() => SaveGame.Parse(players), "two valid player sequences are ambiguous");
            SaveGame.Put(players, game.PlayerOffset + 136, (ushort)13);
            var second = SaveGame.Parse(players);
            Check(second.PlayerOffset == bytes.Length + game.PlayerOffset - playerStart,
                "a broken first player link leaves only the second sequence eligible");

            int tail = game.CounterMeasures.End;
            var scripts = bytes.Concat(bytes.Skip(tail)).ToArray();
            var ambiguous = SaveGame.Parse(scripts);
            Check(ambiguous.GuideBot == null && ambiguous.BotStatus == GuideBotStatus.MultipleMatches, "two matching OSIRIS directories disable Guide-Bot editing");
            var edit = ambiguous.CurrentOptions();
            edit.GuideBotCounts = new[] { 42, 1, 2, 0, 1 };
            Reject(() => ambiguous.Edit(edit), "an ambiguous Guide-Bot edit is refused");
            var shields = ambiguous.CurrentOptions();
            shields.Shields = 200;
            var expected = Changed(scripts, game.PlayerObject.ShieldOffset, BitConverter.GetBytes(200f));
            Check(ambiguous.Edit(shields).Bytes.SequenceEqual(expected),
                "a shield edit preserves both ambiguous script blocks");

            SaveGame.Put(scripts, bot + 44, 0x1002);
            var unique = SaveGame.Parse(scripts);
            int secondBot = bytes.Length + bot - tail;
            expected = Changed(scripts, secondBot + 8, new byte[] { 42 });
            Check(unique.Edit(edit).Bytes.SequenceEqual(expected),
                "only the second Guide-Bot record with the correct owner is edited");
        }

        private static void GuideBotTests(byte[] bytes)
        {
            var original = SaveGame.Parse(bytes);
            int body = FindAscii(bytes, "Buddy");
            Check(original.GuideBot?.Name == "Buddy" && original.GuideBot.Shields == 20 && original.GuideBot.Chatter &&
                original.GuideBot.Counts.SequenceEqual(new[] { 3, 1, 2, 0, 1 }), "GuideBot memory and owning robot are decoded");
            Check(original.BotStatus == GuideBotStatus.Available &&
                original.GetSupplyStatus(SaveGame.CargoItems[1]) == SupplyStatus.NoDefinition,
                "Guide-Bot Wingnut supplies and the inventory definition are independent");
            var noScript = SaveGame.Parse(Changed(bytes, FindAscii(bytes, "OSIRIS"), new byte[] { 0 }));
            Check(noScript.BotStatus == GuideBotStatus.NoScript && noScript.GuideBot == null,
                "an unrecognized script directory has a distinct explanation");
            UniqueTargetTests(original, body);
            Check(original.Edit(original.CurrentOptions()).Bytes.SequenceEqual(bytes), "untouched GuideBot is byte-identical");
            var edit = original.CurrentOptions();
            edit.GuideBotName = "Buddy 2";
            edit.GuideBotChatter = false;
            edit.GuideBotCounts = new[] { 0, 127, 3, 4, 5 };
            var saved = original.Edit(edit).Parsed;
            Check(saved.GuideBot?.Name == "Buddy 2" && !saved.GuideBot.Chatter && saved.GuideBot.Counts.SequenceEqual(edit.GuideBotCounts),
                "GuideBot name, chatter and supplies round-trip");
            var expected = Changed(bytes, body, Encoding.ASCII.GetBytes("Buddy 2\0"));
            for (int i = 0; i < edit.GuideBotCounts.Length; i++) expected[body + 8 + i] = (byte)edit.GuideBotCounts[i];
            SaveGame.Put(expected, body + 96, 0x28u);
            Check(saved.Bytes.SequenceEqual(expected), "GuideBot edit preserves the rest of the script state and the save");
            var foreign = SaveGame.Parse(Changed(bytes, body + 44, BitConverter.GetBytes(0x1002)));
            Check(foreign.GuideBot == null && foreign.BotStatus == GuideBotStatus.Unverified, "a GuideBot chunk owned by another player is not offered");
            Reject(() => foreign.Edit(edit), "unrecognized GuideBot cannot be edited");
            edit.GuideBotCounts[0] = 128;
            Reject(() => original.Edit(edit), "GuideBot signed-byte supply limit is enforced");
        }
        private static void LoadoutTests(string path)
        {
            string name = Path.GetFileName(path);
            var original = SaveGame.Parse(File.ReadAllBytes(path));
            var untouched = original.Edit(original.CurrentOptions());
            Check(untouched.Bytes.SequenceEqual(original.Bytes), name + ": unchanged inventories stay byte-identical");
            Check(original.BotStatus == GuideBotStatus.NoDefinition &&
                original.GetSupplyStatus(SaveGame.CargoItems[1]) == SupplyStatus.Available,
                "absent Guide-Bot definition does not lock a defined Go Wingnut with zero stock");
            var duplicateCargo = SaveGame.Parse(Changed(original.Bytes, FindAscii(original.Bytes, "Forcewall"), Encoding.ASCII.GetBytes("GoWingNut")));
            Check(duplicateCargo.GetSupplyStatus(SaveGame.CargoItems[1]) == SupplyStatus.Ambiguous &&
                duplicateCargo.Edit(duplicateCargo.CurrentOptions()).Bytes.SequenceEqual(duplicateCargo.Bytes),
                "ambiguous Go Wingnut definition is read-only without rewriting saved inventory");
            Check(original.InventoryItems.Count == 3 && original.CountermeasureItems.Count == 3, name + ": both lists are decoded");
            Check(original.IsShipAllowed(SaveGame.BlackPyro) && !original.PrefersBlackPyro, name + ": existing Black Pyro permission is visible");
            var locked = SaveGame.Parse(Changed(original.Bytes, original.PlayerOffset + original.Layout.Permissions, BitConverter.GetBytes(0x40000009u)));
            var unlock = locked.CurrentOptions(); unlock.UnlockBlackPyro = true;
            var unlocked = locked.Edit(unlock).Parsed;
            Check(unlocked.IsShipAllowed(SaveGame.BlackPyro) && unlocked.ShipPermissions == 0x4000000bu,
                name + ": unlocking Black Pyro retains other permissions");
            var prefer = unlocked.CurrentOptions(); prefer.PreferBlackPyro = true;
            var preferred = unlocked.Edit(prefer).Parsed;
            Check(preferred.PrefersBlackPyro && preferred.ShipPermissions == 0x40000002u && preferred.ShipName == original.ShipName,
                name + ": Black Pyro mode clears the other ship bits and preserves the active ship and unrelated bits");
            Check(preferred.Edit(preferred.CurrentOptions()).Bytes.SequenceEqual(preferred.Bytes), name + ": saved Black Pyro mode round-trips");
            var edit = original.CurrentOptions();
            edit.CargoCounts[0] = 4;
            edit.CargoCounts[1] = 1;
            edit.CountermeasureCounts[0] = 8;
            edit.CountermeasureCounts[1] = 0;
            edit.CountermeasureCounts[2] = 12;
            edit.CountermeasureCounts[3] = 4;
            edit.CountermeasureCounts[4] = 5;
            edit.UnlockShips[1] = edit.UnlockShips[2] = true;
            var result = original.Edit(edit);
            var saved = result.Parsed;
            Check(saved.InventoryItems.Count == 4 && saved.CountermeasureItems.Count == 5, name + ": both list counts and raw counts agree");
            Check(saved.ShipName == "Pyro-GL" && saved.ShipPermissions == 0x4000002bu, name + ": ship bits use sparse table positions");
            Check(saved.InventoryItems[1].Count == 4 && saved.InventoryItems[1].Icon == "force.ogf" && saved.InventoryItems[1].InventoryFlags == 0x193,
                name + ": original cargo flags and icon retained");
            Check(saved.InventoryItems[2].Id == -1 && saved.InventoryItems[2].Name == "Mission cargo" && saved.Inventory.Selected == 2,
                name + ": selected mission entry preserved");
            Check(saved.InventoryItems[3].Type == 7 && saved.InventoryItems[3].OriginalId == 5 && saved.InventoryItems[3].Count == 1,
                name + ": new cargo entry has matching object IDs");
            Check(saved.CountermeasureItems[0].Count == 8 && saved.CountermeasureItems[0].Name == "Saved Chaff" && saved.CountermeasureItems[0].Icon == "chaff.ogf" &&
                saved.CountermeasureItems[0].InventoryFlags == 0x187, name + ": existing countermeasure metadata survives a quantity change");
            Check(saved.CounterMeasures.Selected == 0 && saved.CountermeasureItems[1].Name == "Custom countermeasure",
                name + ": removed selection falls back to a valid entry and custom entries survive");
            Check(saved.CountermeasureItems[2].Id == 5 && saved.CountermeasureItems[2].OriginalType == 7 && saved.CountermeasureItems[2].OriginalId == 8 &&
                saved.CountermeasureItems[2].Count == 12 && saved.CountermeasureItems[2].InventoryFlags == 0x87,
                name + ": new countermeasure records encode weapon and pickup IDs");
            Check(saved.CountermeasureItems[3].Count == 4 && saved.CountermeasureItems[4].Count == 5, name + ": Gunboy and Proximity Mine counts");
            Check(result.Bytes.Skip(saved.CounterMeasures.End).SequenceEqual(original.Bytes.Skip(original.CounterMeasures.End)) &&
                SaveGame.I32(result.Bytes, saved.PlayerOffset + saved.Layout.Size) == 0x1001,
                name + ": opaque tail and optional guided projectile handle preserved");
            Check(saved.Edit(saved.CurrentOptions()).Bytes.SequenceEqual(result.Bytes), name + ": edited file reopens and round-trips");
            edit.ActiveCountermeasureWeaponId = original.CountermeasureWeaponId(2);
            Check(original.Edit(edit).Parsed.ActiveCountermeasure.Id == edit.ActiveCountermeasureWeaponId,
                name + ": selection targets a newly added countermeasure after reindexing");
            edit.ActiveCountermeasureWeaponId = original.CountermeasureWeaponId(1);
            Reject(() => original.Edit(edit), name + ": removed countermeasure cannot be selected");
            edit.ActiveCountermeasureWeaponId = null;

            edit.CountermeasureCounts[3] = 5;
            Reject(() => original.Edit(edit), name + ": Gunboy maximum enforced");
            var missing = SaveGame.Parse(Changed(original.Bytes, FindAscii(original.Bytes, "Seeker3Pack"), Encoding.ASCII.GetBytes("MissingPack")));
            Check(missing.GetSupplyStatus(SaveGame.CountermeasureTypes[2]) == SupplyStatus.NoPickup && !missing.CanEditSupply(SaveGame.CountermeasureTypes[2]), name + ": no new entry when pickup definition is missing");
            edit = missing.CurrentOptions(); edit.CountermeasureCounts[2] = 1;
            Reject(() => missing.Edit(edit), name + ": missing pickup ID is never guessed");
        }
        private static int FindAscii(byte[] bytes, string value)
        {
            byte[] pattern = Encoding.ASCII.GetBytes(value);
            for (int i = 0; i <= bytes.Length - pattern.Length; i++) if (bytes.Skip(i).Take(pattern.Length).SequenceEqual(pattern)) return i;
            throw new Exception("pattern missing");
        }
        private static void IntegrityTests(string path, int delta)
        {
            byte[] input = File.ReadAllBytes(path);
            var game = SaveGame.Parse(input);
            var edit = game.CurrentOptions();
            Check(game.Edit(edit).Bytes.SequenceEqual(input), "combined fixture no-op preserves every byte");
            edit.Shields = 123.5f;
            var shield = game.Edit(edit);
            Check(shield.Parsed.Shields == 123.5f && shield.Bytes.SequenceEqual(Changed(input, 8670, BitConverter.GetBytes(123.5f))),
                "only the four shield bytes can change");

            foreach (bool cargo in new[] { true, false })
            {
                edit = game.CurrentOptions();
                if (cargo) edit.CargoCounts[1] = 1; else edit.CountermeasureCounts[2] = 1;
                var added = game.Edit(edit);
                Check(added.Bytes.Length == input.Length + (cargo ? 50 : 52) &&
                    added.Bytes.SequenceEqual(File.ReadAllBytes(path + (cargo ? "-cargo" : "-mine"))),
                    "single insertion matches independent bytes through EOF");
                var remove = added.Parsed.CurrentOptions();
                if (cargo) remove.CargoCounts[1] = 0; else remove.CountermeasureCounts[2] = 0;
                Check(added.Parsed.Edit(remove).Bytes.SequenceEqual(input), "removal restores both streams and suffix");
            }

            edit = game.CurrentOptions();
            edit.Cloaked = true;
            edit.CargoCounts[1] = edit.CountermeasureCounts[2] = 1;
            edit.GuideBotCounts = game.GuideBot.Counts.ToArray();
            edit.GuideBotCounts[0] = 42;
            var combined = game.Edit(edit);
            var saved = combined.Parsed;
            Check(combined.Bytes.Length == input.Length + 268 &&
                combined.Bytes.SequenceEqual(File.ReadAllBytes(path + "-all")), "four simultaneous edits match reference through EOF");
            Check(saved.PlayerOffset == 12467 && saved.Inventory.Start == 12967 + delta &&
                saved.CounterMeasures.Start == 13228 + delta && game.GuideBot.Offset == 13376 + delta &&
                saved.GuideBot.Offset == 13644 + delta, "independent positions after +166, +216 and +268");
            Check(saved.Inventory.Items.Count == 4 && saved.Inventory.Selected == 2 && saved.Inventory.Items[3].Name == "GoWingNut" &&
                saved.CounterMeasures.Items.Count == 4 && saved.CounterMeasures.Selected == 1 &&
                saved.CounterMeasures.Items[3].Name == "SeekerMine" && saved.GuideBot.Counts[0] == 42, "items, counts and selections");

            string destination = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(destination, input);
                foreach (int offset in new[] { saved.GuideBot.Offset + 200, combined.Bytes.Length - 1, saved.GuideBot.Offset + 8,
                    saved.Inventory.Items[3].Start + 20, saved.CounterMeasures.Items[3].Start + 12,
                    saved.Inventory.End - 4, saved.PlayerOffset + 171, saved.PlayerOffset + 64 })
                {
                    combined.Bytes[offset] ^= 2;
                    var parseable = SaveGame.Parse(combined.Bytes);
                    Reject(() => game.VerifyEdit(edit, parseable), "detect unexpected value at " + offset);
                    Reject(() => SaveFiles.Write(destination, combined, destination, game.Hash), "refuse changed preview at " + offset);
                    Reject(() => SaveFiles.Write(destination, combined, path, game.Hash), "refuse changed copy at " + offset);
                    Check(File.ReadAllBytes(destination).SequenceEqual(input), "destination is untouched");
                    combined.Bytes[offset] ^= 2;
                }
                var unverified = new EditResult { Bytes = combined.Bytes, Parsed = saved };
                Reject(() => SaveFiles.Write(destination, unverified, path, game.Hash), "a parseable unverified result cannot be written");
            }
            finally { File.Delete(destination); }

            var definitions = SaveGame.Parse(Changed(input, 246, Encoding.ASCII.GetBytes("Chaff")));
            edit = definitions.CurrentOptions();
            edit.CountermeasureCounts[0] = 4;
            Reject(() => definitions.Edit(edit), "duplicate Chaff definitions cannot identify a target");
            var duplicate = SaveGame.Parse(Changed(input, 13084 + delta + 8, BitConverter.GetBytes(2)));
            Check(duplicate.GetSupplyStatus(SaveGame.CountermeasureTypes[0]) == SupplyStatus.Ambiguous,
                "duplicate stacks are locked before the first edit");
            edit = duplicate.CurrentOptions();
            edit.CountermeasureCounts[0] = 4;
            Reject(() => duplicate.Edit(edit), "ambiguous Chaff stack cannot be changed");
            edit = duplicate.CurrentOptions();
            edit.ActiveCountermeasureWeaponId = 2;
            Reject(() => duplicate.Edit(edit), "ambiguous Chaff stack cannot be selected");
            edit = duplicate.CurrentOptions();
            edit.Shields = 123.5f;
            Check(duplicate.Edit(edit).Bytes.SequenceEqual(Changed(duplicate.Bytes, 8670, BitConverter.GetBytes(123.5f))),
                "unrelated duplicate stacks are opaque");
        }

        private static void FileTests(string dir, byte[] original)
        {
            string root = Path.Combine(dir, "file-tests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            try
            {
                string source = Path.Combine(root, "saveg000"), copy = Path.Combine(root, "copy"); File.WriteAllBytes(source, original);
                var game = SaveFiles.Open(source); var opts = game.CurrentOptions(); opts.Energy = 200; var result = game.Edit(opts);
                Check(SaveFiles.Write(copy, result, source, game.Hash) == null && File.ReadAllBytes(source).SequenceEqual(original), "copy write preserves source");
                Check(SaveFiles.Open(copy).Energy == 200, "copy reopens");
                string backup = SaveFiles.Write(source, result, source, game.Hash);
                Check(backup != null && File.ReadAllBytes(backup).SequenceEqual(original) && SaveFiles.Open(source).Energy == 200, "atomic replace creates exact backup");
                bool refused = false; try { SaveFiles.Write(source, result, source, game.Hash); } catch (IOException) { refused = true; }
                Check(refused && SaveFiles.Open(source).Energy == 200, "external modifications detected before overwriting");
                var corrupt = new EditResult { Bytes = new byte[] { 1, 2, 3 } }; Reject(() => SaveFiles.Write(copy, corrupt, source, game.Hash), "invalid output never written");
                Check(SaveFiles.Open(copy).Energy == 200 && !Directory.GetFiles(root, "*.tmp").Any(), "existing destination preserved and no temporary leftovers");
            }
            finally { Directory.Delete(root, true); }
        }
        private static void WriteZ(BinaryWriter w, string value) { w.Write(Encoding.ASCII.GetBytes(value)); w.Write((byte)0); }
        private static byte[] ShipTable(int version)
        {
            using (var pageStream = new MemoryStream()) using (var page = new BinaryWriter(pageStream))
            {
                page.Write((short)version); WriteZ(page, "Pyro-GL"); for (int i = 0; i < 6; i++) WriteZ(page, ""); page.Write(new byte[8 + 68 + 12]);
                for (int i = 0; i < 21; i++)
                {
                    page.Write((byte)0); for (int j = 0; j < 3; j++) WriteZ(page, ""); page.Write(i * 7); page.Write(new byte[version >= 6 ? 211 : 210]);
                    for (int j = 0; j < 16; j++) WriteZ(page, "");
                }
                using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
                {
                    writer.Write((byte)6); writer.Write((int)pageStream.Length + 4); writer.Write(pageStream.ToArray()); return stream.ToArray();
                }
            }
        }
        internal static void WriteTableArchive(string path, string name, byte[] table)
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(Encoding.ASCII.GetBytes("HOG2"));
                writer.Write(1u);
                writer.Write(116u);
                writer.Write(new byte[56]);
                var entry = new byte[36];
                Encoding.ASCII.GetBytes(name).CopyTo(entry, 0);
                writer.Write(entry);
                writer.Write(0u);
                writer.Write((uint)table.Length);
                writer.Write(0u);
                writer.Write(table);
            }
        }

        internal static byte[] ModShipPage(int version, string ship, string prefix, byte normal, byte quad,
            bool hasLaserSound = true)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write((byte)6);
                writer.Write(0);
                writer.Write((short)version);
                WriteZ(writer, ship);
                for (int i = 0; i < 6; i++)
                    WriteZ(writer, "");
                writer.Write(new byte[88]);

                for (int slot = 0; slot < 21; slot++)
                {
                    writer.Write((byte)0);
                    for (int i = 0; i < 3; i++)
                        WriteZ(writer, "");
                    writer.Write(slot * 7);
                    writer.Write(3f);
                    writer.Write(slot >= 10 ? 1f : 0f);
                    writer.Write(new byte[16]);

                    for (int i = 0; i < 8; i++)
                    {
                        // Secondaries fire from point six. The first populated name is deliberately unused.
                        writer.Write(slot == 0 ? normal : (byte)(i == 1 ? 0x40 : 0));
                        writer.Write(0.5f);
                        writer.Write(new byte[16]);
                    }
                    writer.Write((byte)2);
                    writer.Write(new byte[15]);
                    writer.Write((byte)16);
                    if (version == 6)
                        writer.Write((byte)1);
                    writer.Write(slot == 0 ? quad : (byte)0);

                    if (slot == 0)
                    {
                        WriteZ(writer, hasLaserSound ? "TemplateLaserA" : "");
                        WriteZ(writer, hasLaserSound ? "TemplateLaserB" : "");
                    }
                    else
                    {
                        WriteZ(writer, "InactiveSecondary");
                        WriteZ(writer, slot == 14 ? "" : prefix + "Launch" + slot);
                    }
                    WriteZ(writer, "UnusedPatternSound");
                    for (int i = 3; i < 8; i++)
                        WriteZ(writer, "");
                    for (int i = 0; i < 8; i++)
                        WriteZ(writer, i == 6 ? prefix + slot : "Unused");
                }

                var bytes = stream.ToArray();
                SaveGame.Put(bytes, 1, bytes.Length - 1);
                return bytes;
            }
        }

        private static bool LaserSoundsMatch(ShipPage ship, string first, string second)
        {
            var laser = ship.Batteries[0];
            var names = new Reader(ship.Page.Data, laser.SoundsStart, laser.NamesStart);
            return names.Z() == first && names.Z() == second && names.Z() == "UnusedPatternSound";
        }

        private static void SetSalvoCosts(IReadOnlyList<WeaponModChoice> choices)
        {
            choices[0].SalvoCosts[Salvo.TripleOmega] = .125f;
            choices[0].SalvoCosts[Salvo.TripleNapalm] = 3;
            choices[1].SalvoCosts[Salvo.TripleNapalm] = 0;
            choices[3].SalvoCosts[Salvo.TripleNapalm] = 6;
            choices[0].SalvoCosts[Salvo.Homing] = 1;
            choices[0].SalvoCosts[Salvo.Frag] = 0;
            choices[1].SalvoCosts[Salvo.TripleOmega] = 0;
            choices[2].SalvoCosts[Salvo.Homing] = 3;
            choices[2].SalvoCosts[Salvo.MagnumFour] = 1;
            choices[3].SalvoCosts[Salvo.Frag] = 5;
        }

        private static void PrimaryCycleTests(string dir)
        {
            string table = Path.Combine(dir, "salvos-primary-base.gam");
            var data = File.ReadAllBytes(table);
            var cycles = new[] { Salvo.PyroMicrowave, Salvo.PhoenixMicrowave, Salvo.MagnumMicrowave, Salvo.BlackPyroMicrowave };
            var other = new[] {
                Salvo.TripleFusion | Salvo.DoubleVauss | Salvo.MagnumSuperLaser | Salvo.BlackPyroPlasma,
                Salvo.TripleFusion | Salvo.MagnumSuperLaser | Salvo.BlackPyroPlasma, Salvo.BlackPyroPlasma,
                Salvo.TripleFusion | Salvo.DoubleVauss | Salvo.MagnumSuperLaser
            };
            var initial = WeaponMod.ReadConfiguration(table, table, out _, out var stock);
            Check(initial.All(c => c == null), "opening stock patterns leaves them unchanged");
            for (int i = 0; i < 4; i++)
                Check((stock[i].BuiltIn & WeaponMod.Microwaves) == cycles[i] &&
                    (stock[i].Available & WeaponMod.Microwaves) == (WeaponMod.Microwaves ^ cycles[i]),
                    "each ship offers the other three Microwave cycles");
            Check((stock[2].BuiltIn & (Salvo.TripleFusion | Salvo.MagnumSuperLaser)) ==
                (Salvo.TripleFusion | Salvo.MagnumSuperLaser), "Magnum already has triple Fusion and alternating pairs");

            for (int donor = 0; donor <= 4; donor++)
            {
                string name = donor == 4 ? "all" : donor.ToString();
                string path = Path.Combine(dir, "salvos-primary-" + name + ".gam");
                var choices = new WeaponModChoice[4];
                for (int i = 0; i < 4; i++)
                    if (i != donor)
                        choices[i] = new WeaponModChoice(-1, false)
                        {
                            Salvos = donor == 4 ? cycles[(i + 1) % 4] | other[i] : cycles[donor]
                        };

                var output = WeaponMod.Build(data, data, choices, 0);
                Check(output.SequenceEqual(File.ReadAllBytes(path)), name + " matches all reference masks, waits, sounds and Quad flags");
                var loaded = WeaponMod.ReadConfiguration(table, path, out _, out var options);
                Check(options.Select(p => p.Enabled).SequenceEqual(choices.Select(c => c?.Salvos ?? Salvo.None)),
                    name + " reopens the exact primary cycles");
                Check(WeaponMod.Build(data, output, loaded, 0).SequenceEqual(output), name + " is stable on re-export");
                foreach (var choice in loaded.Where(c => c != null))
                {
                    choice.RestoreSalvos = choice.Salvos;
                    choice.Salvos = Salvo.None;
                }
                Check(WeaponMod.Build(data, output, loaded, 0).SequenceEqual(data), name + " restores all inactive steps and sounds");
                if (donor == 1)
                {
                    var switched = loaded.ToArray();
                    switched[1] = new WeaponModChoice(-1, false);
                    for (int i = 0; i < 4; i++)
                        if (i != 2) switched[i].Salvos = Salvo.MagnumMicrowave;
                    Check(WeaponMod.Build(data, output, switched, 0).SequenceEqual(
                        File.ReadAllBytes(Path.Combine(dir, "salvos-primary-2.gam"))), "switch four single steps to two then one");
                }
            }

            var custom = Path.Combine(dir, "salvos-primary-custom.gam");
            WeaponMod.ReadConfiguration(table, custom, out _, out var invalid);
            Check((invalid[0].Available & Salvo.PhoenixMicrowave) == 0 &&
                (invalid[0].Available & Salvo.BlackPyroMicrowave) != 0 &&
                (invalid[3].Available & Salvo.PhoenixMicrowave) == 0 &&
                (invalid[0].Available & Salvo.TripleFusion) == 0, "preserve custom sounds, points and restricted flags");
            var bad = new WeaponModChoice[4];
            bad[0] = new WeaponModChoice(-1, false) { Salvos = Salvo.PhoenixMicrowave };
            Reject(() => WeaponMod.Build(data, File.ReadAllBytes(custom), bad, 0), "reject forced incompatible Microwave");
            bad[0].Salvos |= Salvo.MagnumMicrowave;
            Reject(() => WeaponMod.Build(data, data, bad, 0), "reject multiple Microwave cycles in one slot");
            Check(SalvoOptions.ValidCost(Salvo.MagnumMicrowave, .125f) && !SalvoOptions.ValidCost(Salvo.DoubleVauss, .5f),
                "energy can be fractional and Vauss uses whole rounds");
        }

        private static void ModEnergyTests(string dir)
        {
            string table = Path.Combine(dir, "salvos-base.gam");
            string path = Path.Combine(dir, "hundredth.gam");
            byte[] data = File.ReadAllBytes(table);
            byte[] previous = null;
            foreach (string text in new[] { "0,01", "0.01" })
            {
                Check(WeaponMod.TryParseLaserEnergy(text, out float laser) && laser == .01f, text + " Laser energy");
                Check(SalvoOptions.TryParseCost(Salvo.TripleOmega, text, out float omega) && omega == .01f &&
                    !SalvoOptions.TryParseCost(Salvo.DoubleVauss, text, out _), text + " is energy only");
                var choices = new WeaponModChoice[WeaponMod.Ships.Count];
                choices[0] = new WeaponModChoice(11, false, true) { Salvos = Salvo.TripleOmega };
                choices[0].SalvoCosts[Salvo.TripleOmega] = omega;
                var bytes = WeaponMod.Build(data, data, choices, laser);
                if (previous != null) Check(previous.SequenceEqual(bytes), "both separators produce identical GAM bytes");
                previous = bytes;
                File.WriteAllBytes(path, bytes);
                var read = WeaponMod.ReadConfiguration(table, path, out _, out _);
                Check(read[0].Energy == .01f && read[0].SalvoCosts[Salvo.TripleOmega] == .01f &&
                    WeaponMod.Build(data, bytes, read, 0).SequenceEqual(bytes), text + " survives export and re-import");
            }
            File.Delete(path);
            foreach (string invalid in new[] { "", "0,0.1", "1..0", "-1", "NaN", "Infinity", "1e50" })
                Check(!WeaponMod.TryParseLaserEnergy(invalid, out _) &&
                    !SalvoOptions.TryParseCost(Salvo.TripleOmega, invalid, out _), "reject invalid energy " + invalid);
            Check(!WeaponMod.TryParseLaserEnergy("0", out _) && !WeaponMod.TryParseLaserEnergy("2e38", out _) &&
                SalvoOptions.TryParseCost(Salvo.TripleOmega, "0", out _), "only Laser energy must be positive and safe to double");
        }

        private static void SalvoTests(string dir)
        {
            string table = Path.Combine(dir, "salvos-base.gam");
            byte[] data = File.ReadAllBytes(table);
            var pair = Salvo.Homing | Salvo.Concussion | Salvo.Frag | Salvo.Napalm;
            var all = new[] { pair | Salvo.TripleOmega | Salvo.TripleNapalm, pair | Salvo.TripleOmega | Salvo.TripleNapalm,
                Salvo.TripleOmega | Salvo.Homing | Salvo.Frag | Salvo.Napalm | Salvo.MagnumFour, Salvo.TripleNapalm | Salvo.Frag | Salvo.Napalm };
            var four = Salvo.MagnumFour | Salvo.HomingFour | Salvo.FragFour | Salvo.NapalmFour;
            var available = all.ToArray();
            available[2] = Salvo.TripleOmega | pair | four;
            var original = WeaponMod.ReadConfiguration(table, table, out _, out var patterns);
            Check(original.All(c => c == null) && patterns.Select(p => p.Available).SequenceEqual(available) &&
                patterns[3].BuiltIn == (Salvo.TripleOmega | Salvo.Homing | Salvo.Concussion),
                "detect available patterns per ship, including built-in Black Pyro settings");
            Check(patterns[2].BuiltIn == Salvo.TripleNapalm && patterns.All(p => p.Cost(Salvo.TripleNapalm) == 9),
                "Magnum supplies the built-in triple spray and the suggested cost");
            foreach (string name in new[] { "omega", "napalm", "pairs", "four", "all", "laser", "costs", "laser-costs" })
            {
                bool laser = name.StartsWith("laser", StringComparison.Ordinal);
                var requested = name == "omega" ? Salvo.TripleOmega : name == "pairs" ? pair :
                    name == "napalm" ? Salvo.TripleNapalm : name == "four" ? Salvo.MagnumFour :
                    pair | Salvo.TripleOmega | Salvo.TripleNapalm | Salvo.MagnumFour;
                var modes = name == "pairs" ? available : all;
                var choices = modes.Select(m => (m & requested) == 0 ? null :
                    new WeaponModChoice(laser ? 11 : -1, laser, laser) { Salvos = m & requested }).ToArray();
                if (name.EndsWith("costs", StringComparison.Ordinal)) SetSalvoCosts(choices);
                var output = WeaponMod.Build(data, data, choices, laser ? 23 : 0);
                var path = Path.Combine(dir, "salvos-" + name + ".gam");
                Check(output.SequenceEqual(File.ReadAllBytes(path)), name + " matches complete shared reference including timing and sounds");
                var reopened = WeaponMod.ReadConfiguration(table, path, out _, out var actual);
                Check(actual.Select(p => p.Enabled).SequenceEqual(modes.Select(m => m & requested)), name + " reopens with matching options");
                Check(WeaponMod.Build(data, output, reopened, 0).SequenceEqual(output), name + " re-export is byte-identical");
                if (name == "costs")
                {
                    Check(actual[0].Cost(Salvo.TripleNapalm) == 3 && actual[1].Cost(Salvo.TripleNapalm) == 0 &&
                        actual[3].Cost(Salvo.TripleNapalm) == 6 && actual[3].Cost(Salvo.Napalm) == 2,
                        "primary Napalm costs are independent of Napalm Rocket pairs");
                    Check(actual[0].Cost(Salvo.TripleOmega) == .125f && actual[0].Cost(Salvo.Frag) == 0 &&
                        actual[1].Cost(Salvo.TripleOmega) == 0 && actual[2].Cost(Salvo.Homing) == 3 &&
                        actual[2].Cost(Salvo.MagnumFour) == 1 && actual[3].Cost(Salvo.Frag) == 5,
                        "free, fractional and ship-specific costs reopen independently");
                    reopened[0].SalvoCosts[Salvo.TripleOmega] = .00125f;
                    reopened[2].SalvoCosts[Salvo.MagnumFour] = 3;
                    var updated = WeaponMod.Build(data, output, reopened, 0);
                    Check(updated.SequenceEqual(File.ReadAllBytes(Path.Combine(dir, "salvos-adjusted.gam"))),
                        "editing only the cost keeps every firing sound and step intact");
                }
                if (!laser)
                {
                    var reset = reopened.Select(c => c == null ? null :
                        new WeaponModChoice(-1, false) { RestoreSalvos = c.Salvos }).ToArray();
                    Check(WeaponMod.Build(data, output, reset, 0).SequenceEqual(data), name + " restores the exact original template");
                }
            }
            var magnumChoices = new WeaponModChoice[4];
            foreach (string name in new[] { "magnum-pairs", "fours", "laser-fours", "four-costs" })
            {
                bool laser = name == "laser-fours";
                var requested = name == "magnum-pairs" ? pair : four;
                var edit = new WeaponModChoice(laser ? 11 : -1, laser, laser) { Salvos = requested };
                magnumChoices[2] = edit;
                if (name == "four-costs")
                {
                    edit.SalvoCosts[Salvo.MagnumFour] = 0;
                    edit.SalvoCosts[Salvo.HomingFour] = 1;
                    edit.SalvoCosts[Salvo.FragFour] = 3;
                    edit.SalvoCosts[Salvo.NapalmFour] = 5;
                }
                byte[] output = WeaponMod.Build(data, data, magnumChoices, laser ? 23 : 0);
                string path = Path.Combine(dir, "salvos-" + name + ".gam");
                Check(output.SequenceEqual(File.ReadAllBytes(path)), name + " matches the full reference with variable-length names");
                var reopened = WeaponMod.ReadConfiguration(table, path, out _, out var options);
                Check(options[2].Enabled == requested && options[2].Available == available[2] &&
                    edit.SalvoCosts.All(kv => options[2].Cost(kv.Key) == kv.Value), name + " reopens with all alternate widths and costs");
                Check(WeaponMod.Build(data, output, reopened, 0).SequenceEqual(output), name + " re-export is byte-identical");
                if (laser) continue;
                var swap = new WeaponModChoice(-1, false) { RestoreSalvos = requested };
                magnumChoices[2] = swap;
                Check(WeaponMod.Build(data, output, magnumChoices, 0).SequenceEqual(data), name + " restores every placeholder and offset");
                swap.Salvos = requested == pair ? four : pair;
                var target = File.ReadAllBytes(Path.Combine(dir, requested == pair ? "salvos-fours.gam" : "salvos-magnum-pairs.gam"));
                Check(WeaponMod.Build(data, output, magnumChoices, 0).SequenceEqual(target), name + " changes width in a single edit");
            }
            magnumChoices[2] = new WeaponModChoice(-1, false) { Salvos = Salvo.Homing | Salvo.HomingFour };
            Reject(() => WeaponMod.Build(data, data, magnumChoices, 0), "reject conflicting widths for the same weapon");
            string noPoints = Path.Combine(dir, "salvos-no-points.gam");
            WeaponMod.ReadConfiguration(table, noPoints, out _, out var missing);
            Check((missing[2].Available & four) == 0 && missing[2].Enabled == Salvo.Homing,
                "four-shot options require all four Magnum Concussion points even with an imported pair");
            magnumChoices[2] = new WeaponModChoice(-1, false) { Salvos = Salvo.HomingFour, RestoreSalvos = Salvo.Homing };
            Reject(() => WeaponMod.Build(data, File.ReadAllBytes(noPoints), magnumChoices, 0), "no width switch without all four points");
            Check(File.ReadAllBytes(table).SequenceEqual(data), "opening and previewing never write the template");
            string incompatible = Path.Combine(dir, "salvos-incompatible.gam");
            WeaponMod.ReadConfiguration(table, incompatible, out _, out var invalid);
            Check((invalid[0].Available | invalid[0].BuiltIn) == 0,
                "ignore single points, mismatched assignments, guided and manual detonation");
            Check((invalid[2].Available & four) == Salvo.MagnumFour && (invalid[2].Available & Salvo.Homing) != 0,
                "custom extra points and restricted slots block only incompatible patterns");
            magnumChoices[2] = new WeaponModChoice(-1, false) { Salvos = Salvo.HomingFour };
            Reject(() => WeaponMod.Build(data, File.ReadAllBytes(incompatible), magnumChoices, 0), "leave custom assignments intact");
            var bad = new WeaponModChoice[4];
            foreach (Salvo mode in Enum.GetValues(typeof(Salvo)))
            {
                if (mode == 0) continue;
                bad[0] = new WeaponModChoice(-1, false) { Salvos = mode };
                Reject(() => WeaponMod.Build(data, File.ReadAllBytes(incompatible), bad, 0), "refuse incompatible " + mode);
            }
            string custom = Path.Combine(dir, "salvos-custom.gam");
            WeaponMod.ReadConfiguration(table, custom, out _, out var preserved);
            Check(preserved.All(p => (p.BuiltIn & Salvo.Homing) != 0), "custom salvo sounds are preserved");
            Check((preserved[2].BuiltIn & Salvo.FragFour) != 0 && (preserved[2].Available & (Salvo.HomingFour | Salvo.Frag)) == 0,
                "custom active modes cannot be switched");
            magnumChoices[2] = new WeaponModChoice(-1, false) { Salvos = Salvo.Frag };
            Reject(() => WeaponMod.Build(data, File.ReadAllBytes(custom), magnumChoices, 0), "preserve custom four-shot sounds");
            bad[0] = new WeaponModChoice(-1, false) { RestoreSalvos = Salvo.Homing };
            Reject(() => WeaponMod.Build(data, File.ReadAllBytes(custom), bad, 0), "do not reset a custom pattern");

            bad[0] = new WeaponModChoice(-1, false) { Salvos = Salvo.Homing };
            bad[0].SalvoCosts[Salvo.Homing] = 1;
            Reject(() => WeaponMod.Build(data, File.ReadAllBytes(custom), bad, 0), "do not reprice a custom salvo");
            foreach (var value in new[] { -1f, 1.5f, 65536f, float.NaN, float.PositiveInfinity })
            {
                bad[0].SalvoCosts[Salvo.Homing] = value;
                Reject(() => WeaponMod.Build(data, data, bad, 0), "invalid ammo cost");
            }
            bad[0] = new WeaponModChoice(-1, false) { Salvos = Salvo.TripleOmega };
            foreach (var value in new[] { -.5f, float.NaN, float.PositiveInfinity })
            {
                bad[0].SalvoCosts[Salvo.TripleOmega] = value;
                Reject(() => WeaponMod.Build(data, data, bad, 0), "invalid Omega cost");
            }

            string folder = Path.Combine(dir, "salvo-install");
            Directory.CreateDirectory(folder);
            try
            {
                var installed = Path.Combine(folder, "extra.gam");
                var choices = all.Select(m => new WeaponModChoice(-1, false) { Salvos = m }).ToArray();
                var game = Path.Combine(folder, "d3.hog");
                WriteTableArchive(game, "Table.gam", File.ReadAllBytes(incompatible));
                WriteTableArchive(Path.Combine(folder, "extra13.hog"), "extra.gam", data);
                Check(WeaponMod.Install(game, null, installed, choices, 0) == null &&
                    File.ReadAllBytes(installed).SequenceEqual(File.ReadAllBytes(Path.Combine(dir, "salvos-all.gam"))),
                    "install patterns without a Laser edit using the effective archive");
                var loaded = WeaponMod.ReadConfiguration(game, installed, out _, out var options);
                Check(options.Select(p => p.Enabled).SequenceEqual(all), "installed salvos use the archive as the original template");
                SetSalvoCosts(loaded);
                Check(File.Exists(WeaponMod.Install(game, null, installed, loaded, 0)) &&
                    File.ReadAllBytes(installed).SequenceEqual(File.ReadAllBytes(Path.Combine(dir, "salvos-costs.gam"))),
                    "change just the costs on an installed mod using the archive template");
                loaded = WeaponMod.ReadConfiguration(game, installed, out _, out options);
                foreach (var choice in loaded) { choice.RestoreSalvos = choice.Salvos; choice.Salvos = 0; }
                string backup = WeaponMod.Install(game, null, installed, loaded, 0);
                Check(File.Exists(backup) && File.ReadAllBytes(installed).SequenceEqual(data), "revert the installed mod and retain its backup");
            }
            finally { Directory.Delete(folder, true); }
        }

        private static void WeaponModTests(string dir)
        {
            byte[] normal = { 3, 16, 7, 48 };
            byte[] quad = { 15, 0x5A, 15, 0x3C };
            byte[] opaque = { 5, 7, 0, 0, 0, 0xAB, 0xCD, 0xEF };

            var legacy = WeaponMod.ReadConfiguration(Path.Combine(dir, "weapon-mod-1.1.gam"));
            Check(legacy.Count == WeaponMod.Ships.Count && legacy.All(choice => choice?.Weapon == 13 &&
                choice.Energy == 1 && !choice.UseSecondaryFiringSound && choice.CanEnableSecondaryFiringSound),
                "the v1.1 fixture offers the Smart Missile firing sound for all four ships");

            foreach (int version in new[] { 5, 6 })
            {
                var pages = WeaponMod.Ships.Select((name, i) => ModShipPage(version, name, "Stock" + i + "-", normal[i], quad[i])).ToArray();
                var baseTable = pages.SelectMany(page => page).ToArray();
                var original = (byte[])baseTable.Clone();

                for (int ship = 0; ship < WeaponMod.Ships.Count; ship++)
                {
                    for (int weapon = 10; weapon < 20; weapon++)
                    {
                        foreach (bool forcedQuad in new[] { false, true })
                        {
                            var choices = new WeaponModChoice[WeaponMod.Ships.Count];
                            bool copySound = weapon == 13 || weapon == 14; // The fixture gives Mega no launch sound.
                            choices[ship] = new WeaponModChoice(weapon, forcedQuad, copySound);
                            byte[] modified = WeaponMod.Build(baseTable, null, choices, 20);
                            var patched = ShipPage.Read(ShipLimits.ReadPages(modified).Single());
                            var laser = patched.Batteries[0];
                            var names = new Reader(modified, laser.NamesStart, laser.NamesEnd);
                            var stock = ShipPage.Read(ShipLimits.ReadPages(pages[ship]).Single());

                            int mask = forcedQuad ? quad[ship] : normal[ship];
                            bool state = patched.Name == WeaponMod.Ships[ship] &&
                                SaveGame.F32(modified, laser.Offset) == 20 && SaveGame.F32(modified, laser.Offset + 4) == 0 &&
                                modified[laser.QuadMask] == quad[ship] &&
                                modified[ShipPage.FiringMask(laser.Offset, 0)] == mask &&
                                modified[ShipPage.FiringMask(laser.Offset, 1)] == mask &&
                                (modified[laser.QuadMask - (version == 6 ? 2 : 1)] & 16) == 0 &&
                                (version == 5 || (modified[laser.QuadMask - 1] & 1) == 0);
                            bool projectiles = Enumerable.Range(0, 8).All(i => names.Z() == "Stock" + ship + "-" + weapon);
                            string launch = "Stock" + ship + "-Launch" + weapon;
                            Check(LaserSoundsMatch(patched, weapon == 13 ? launch : "TemplateLaserA", weapon == 13 ? launch : "TemplateLaserB"),
                                $"GAM v{version} {patched.Name}, firing pattern sounds for secondary {weapon}, Quad {forcedQuad}");
                            Check(state && projectiles && modified.Skip(laser.NamesEnd).SequenceEqual(stock.Page.Data.Skip(stock.Batteries[0].NamesEnd)),
                                $"GAM v{version} {patched.Name}, secondary {weapon}, Quad without upgrade {forcedQuad}");
                        }
                    }
                }
                Check(baseTable.SequenceEqual(original), "mod export keeps the input table byte-identical");

                var overlay = opaque.Concat(ModShipPage(version, WeaponMod.Ships[3], "Overlay", 0x11, 0x55)).ToArray();
                var choicesForAll = WeaponMod.Ships.Select((_, i) => new WeaponModChoice(13, false, i == 3)).ToArray();
                byte[] combined = WeaponMod.Build(baseTable, overlay, choicesForAll, 21);
                var result = ShipLimits.ReadPages(combined).ToArray();
                var overridden = ShipPage.Read(result[1]);
                Check(result.Length == 5 && combined.Take(opaque.Length).SequenceEqual(opaque) &&
                    overridden.Name == WeaponMod.Ships[3] &&
                    new Reader(combined, overridden.Batteries[0].NamesStart).Z() == "Overlay13" &&
                    LaserSoundsMatch(overridden, "OverlayLaunch13", "OverlayLaunch13"),
                    "existing overlay page supplies its own projectile and firing sound");

                Reject(() => WeaponMod.Build(pages[0], null, choicesForAll, 20), "absent ship in a mod selection is rejected");
                Reject(() => WeaponMod.Build(baseTable, null, choicesForAll, float.NaN), "invalid mod energy cost is rejected");
                Reject(() => WeaponMod.Build(baseTable, new byte[] { 6, 255 }, choicesForAll, 20), "truncated mod overlay is rejected");

                if (version == 6)
                    ModExportFileTest(dir, baseTable, overlay, choicesForAll, combined);
            }
        }

        private static void ModExportFileTest(string dir, byte[] table, byte[] overlay, WeaponModChoice[] choices, byte[] expected)
        {
            string folder = Path.Combine(dir, "weapon-mod-test");
            Directory.CreateDirectory(folder);
            try
            {
                string source = Path.Combine(folder, "Table.gam");
                string archive = Path.Combine(folder, "extra13.hog");
                string output = Path.Combine(folder, "extra.gam");
                File.WriteAllBytes(source, table);

                WriteTableArchive(archive, "extra.gam", overlay);

                var settings = WeaponMod.ReadConfiguration(source, archive, out var soundNames);
                Check(settings.All(choice => choice == null) && soundNames[0][3] == "Stock0-Launch13" &&
                    soundNames[3][3] == "OverlayLaunch13" && soundNames[3][4] == null,
                    "sound previews use the effective ship pages and omit unnamed active sounds");

                var mod = WeaponMod.Build(source, null, choices, 21);
                Check(mod.SequenceEqual(expected), "weapon mod discovers extra.gam inside the installed HOG");
                WeaponMod.Write(output, mod);
                Reject(() => WeaponMod.Write(output, Array.Empty<byte>()), "weapon mod export refuses to overwrite an existing file");
                Check(File.ReadAllBytes(output).SequenceEqual(expected) && File.ReadAllBytes(source).SequenceEqual(table),
                    "weapon mod export writes the generated table and preserves the selected inputs");

                var silentTable = ModShipPage(6, WeaponMod.Ships[0], "Legacy", 3, 15, hasLaserSound: false);
                var legacyChoices = new WeaponModChoice[WeaponMod.Ships.Count];
                legacyChoices[0] = new WeaponModChoice(14, false);
                string legacyPath = Path.Combine(folder, "legacy.gam");
                WeaponMod.Write(legacyPath, WeaponMod.Build(silentTable, null, legacyChoices, 20));
                var legacy = WeaponMod.ReadConfiguration(legacyPath)[0];
                Check(legacy?.Weapon == 14 && !legacy.UseSecondaryFiringSound && !legacy.CanEnableSecondaryFiringSound,
                    "empty sound names in a legacy mod do not imply that the sound option was used");

                string profile = Path.Combine(folder, "preferences");
                string installed = Path.Combine(profile, WeaponMod.ExtraFileName);
                Check(WeaponMod.FindExtraSource(source, installed) == archive &&
                    WeaponMod.FindExtraSource(source, WeaponMod.OriginalInstallationPath(source)) == output,
                    "current engine searches its user folder and archives, and the original searches the game folder");

                var newChoices = new WeaponModChoice[WeaponMod.Ships.Count];
                newChoices[0] = new WeaponModChoice(13, true, true);
                Check(WeaponMod.Install(source, null, installed, newChoices, 35) == null,
                    "first install creates extra.gam in the user folder");
                var first = File.ReadAllBytes(installed);
                var read = WeaponMod.ReadConfiguration(installed);
                Check(WeaponMod.FindExtraSource(source, installed) == installed &&
                    read[0].Weapon == 13 && read[0].Energy == 35 && read[0].QuadWithoutUpgrade &&
                    read[0].UseSecondaryFiringSound && !read[0].CanEnableSecondaryFiringSound && read.Skip(1).All(x => x == null),
                    "opening the installed overlay restores its projectile, energy, Quad mode and firing sound option");
                Check(WeaponMod.Build(source, null, read, 35, installed).SequenceEqual(first),
                    "exporting the reopened mod preserves the installed firing sound and other bytes");

                newChoices[0] = new WeaponModChoice(13, false);
                newChoices[1] = new WeaponModChoice(14, false, 9);
                string backup = WeaponMod.Install(source, null, installed, newChoices, 24);
                read = WeaponMod.ReadConfiguration(installed);
                byte[] updated = File.ReadAllBytes(installed);
                var pyro = ShipLimits.ReadPages(updated).Where(page => page.IsShip)
                    .Select(ShipPage.Read).Single(ship => ship.Name == WeaponMod.Ships[0]);
                Check(read[0].Weapon == 13 && read[0].Energy == 24 && !read[0].QuadWithoutUpgrade &&
                    updated[ShipPage.FiringMask(pyro.Batteries[0].Offset, 0)] == 3 && read[1].Weapon == 14 && read[1].Energy == 9,
                    "reinstalling applies new settings, restores the original normal mask and preserves per-ship costs");
                Check(!read[0].UseSecondaryFiringSound && read[0].CanEnableSecondaryFiringSound &&
                    LaserSoundsMatch(pyro, "TemplateLaserA", "TemplateLaserB"),
                    "disabling the firing sound option restores the stock Laser pattern sounds");
                Check(File.ReadAllBytes(backup).SequenceEqual(first) &&
                    File.ReadAllBytes(output).SequenceEqual(expected) && File.ReadAllBytes(source).SequenceEqual(table),
                    "reinstall backs up the previous mod and leaves original game inputs in place");

                var noChoices = new WeaponModChoice[WeaponMod.Ships.Count];
                Reject(() => WeaponMod.Install(source, null, installed, noChoices, 24), "invalid install is rejected");
                Check(File.ReadAllBytes(installed).SequenceEqual(updated), "failed install preserves the active extra.gam");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        private static void ManagerTests(string dir)
        {
            var folder = Directory.CreateDirectory(Path.Combine(dir, Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var original = File.ReadAllBytes(Path.Combine(dir, "fixture32"));
                var changed = File.ReadAllBytes(Path.Combine(dir, "fixture64-loadout"));
                string slot = Path.Combine(folder, "saveg000");
                string old = slot + ".bak-20240229-211021-0";
                File.WriteAllBytes(slot, original);
                File.WriteAllBytes(old, changed);
                foreach (string name in new[] { "saveg000.cnt", "saveg000.edited", "saveg000.bak-20260229-211021-0",
                    "saveg002.bak-20261024-210000-1000", "saveg000.bak-20240229-211021-012-abcdef.tmp",
                    "extra.hog", "extra.gam.bak-not-a-backup", "other.gam" })
                    File.WriteAllText(Path.Combine(folder, name), "Keep me");
                var files = new ManagedFiles(folder, false);
                Check(files.Entries.Count == 2, "manager ignores sidecars, invalid dates, arbitrary exports and unknown suffixes");
                Check(files.OpenSave(files.Entries.Single(f => f.IsBackup)).Bytes.SequenceEqual(changed) &&
                    File.ReadAllBytes(slot).SequenceEqual(original) && File.Exists(old),
                    "opening a backup reads its own bytes without restoring the slot");
                string restored = files.Restore(files.Entries.Single(f => f.IsBackup));
                Check(restored == slot && !File.Exists(old) && File.ReadAllBytes(slot).SequenceEqual(changed),
                    "restore promotes Win98 backup to its own slot");
                files = new ManagedFiles(folder, false);
                Check(files.Entries.Count == 2 && File.ReadAllBytes(files.Entries[1].Path).SequenceEqual(original),
                    "replacing a slot preserves its exact bytes once");
                string retired = files.Deactivate(files.Entries[0]);
                files = new ManagedFiles(folder, false);
                Check(!File.Exists(slot) && files.Entries.Count == 2, "deactivate leaves both backups");
                files.Restore(files.Entries.Single(f => f.Path == retired));
                Check(File.ReadAllBytes(slot).SequenceEqual(changed), "restore to an empty slot");
                files = new ManagedFiles(folder, false);
                var moved = new List<string>();
                try { files.Recycle(files.Entries, true, moved.Add); } catch (InvalidOperationException) { }
                Check(moved.Count == 0, "cleanup cannot target an active file");
                files.Recycle(files.Entries.Where(f => f.IsBackup).ToArray(), true, moved.Add);
                Check(moved.SequenceEqual(new[] { files.Entries[1].Path }), "cleanup passes only recognized backups to the bin");
                File.WriteAllBytes(files.Entries[1].Path, new byte[8]);
                bool stale = false;
                try { files.OpenSave(files.Entries[1]); } catch (IOException) { stale = true; }
                Check(stale, "a stale backup selection cannot open a different file");
                try { files.Recycle(files.Entries, false, moved.Add); } catch (IOException) { }
                Check(moved.Count == 1, "stale selection stops before recycling any files");
                files = new ManagedFiles(folder, false);
                Reject(() => files.Restore(files.Entries[1]), "corrupt backup rejected before the current slot is moved");
                Check(File.ReadAllBytes(slot).SequenceEqual(changed), "current save survives a failed restore");
                string mod = Path.Combine(folder, "extra.gam");
                var table = File.ReadAllBytes(Path.Combine(dir, "salvos-laser.gam"));
                Check(!ManagedFiles.CanUninstallMod(mod), "a missing extra.gam cannot be uninstalled");
                WriteTableArchive(mod, "extra.gam", table);
                Check(!ManagedFiles.CanUninstallMod(mod), "a HOG renamed to extra.gam is not a loose mod");
                File.WriteAllBytes(mod, new byte[] { 2, 4, 0, 0, 0 });
                Check(!ManagedFiles.CanUninstallMod(mod), "an unrelated GAM page is not a supported mod");
                File.WriteAllBytes(mod, table);
                Check(ManagedFiles.CanUninstallMod(mod), "an installed ship table enables uninstall");
                var mods = new ManagedFiles(folder, true);
                retired = mods.Deactivate(mods.Entries.Single());
                Check(!File.Exists(mod) && File.ReadAllBytes(retired).SequenceEqual(table), "uninstall mod by renaming");
                mods = new ManagedFiles(folder, true);
                File.WriteAllBytes(mod, original);
                bool conflict = false;
                try { mods.Restore(mods.Entries.Single()); } catch (IOException) { conflict = true; }
                Check(conflict && File.Exists(retired) && File.ReadAllBytes(mod).SequenceEqual(original),
                    "a new destination cannot be overwritten by a stale selection");
                mods = new ManagedFiles(folder, true);
                Reject(() => mods.Deactivate(mods.Entries.Single(f => !f.IsBackup)), "invalid installation rejected at rename time");
                Check(File.ReadAllBytes(mod).SequenceEqual(original), "an unreadable installation remains in place");
                mods.Restore(mods.Entries.Single(f => f.IsBackup));
                Check(File.ReadAllBytes(mod).SequenceEqual(table) && !File.Exists(retired), "restore GAM bytes without rebuilding the mod");
                mods = new ManagedFiles(folder, true);
                Reject(() => mods.Restore(mods.Entries.Single(f => f.IsBackup)), "invalid mod cannot replace the installation");
                Check(File.ReadAllText(slot + ".cnt") == "Keep me" && File.ReadAllText(Path.Combine(folder, "extra.hog")) == "Keep me",
                    "save counters and game archives preserved");
            }
            finally { Directory.Delete(folder, true); }
        }

        private static void TableTests(string dir)
        {
            foreach (int version in new[] { 5, 6 })
            {
                var limits = new ShipLimits(); limits.ReadTable(ShipTable(version)); var caps = limits.ForShip("pyro-gl");
                Check(caps != null && caps[10] == 70 && caps[19] == 133, "ship table v" + version + ": limits decoded");
            }
            var bad = ShipTable(6); SaveGame.Put(bad, 1, int.MaxValue); Reject(() => new ShipLimits().ReadTable(bad), "table length bounds checked");
            string path = Path.Combine(dir, "test-limits.hog");
            try
            {
                var table = ShipTable(6);
                using (var stream = File.Create(path)) using (var w = new BinaryWriter(stream))
                {
                    w.Write(Encoding.ASCII.GetBytes("HOG2")); w.Write(1u); w.Write(116u); w.Write(new byte[56]);
                    var name = new byte[36]; Encoding.ASCII.GetBytes("Table.gam").CopyTo(name, 0); w.Write(name); w.Write(0u); w.Write((uint)table.Length); w.Write(0u); w.Write(table);
                }
                var limits = new ShipLimits(); limits.Load(path); Check(limits.ForShip("Pyro-GL")[19] == 133, "HOG2 archive loads ship table without loading whole archive");
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
