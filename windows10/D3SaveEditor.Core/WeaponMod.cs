// SPDX-License-Identifier: GPL-3.0-or-later
// Based on the GAM ship format and firing routines in DescentDevelopers/Descent3.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

using static D3SaveEditor.Core.CoreText;

namespace D3SaveEditor.Core
{
    public sealed class WeaponModChoice
    {
        public int Weapon { get; }
        public bool QuadWithoutUpgrade { get; }
        public bool UseSecondaryFiringSound { get; }
        public bool CanEnableSecondaryFiringSound { get; internal set; }
        public float? Energy { get; }
        public Salvo Salvos { get; set; }
        public Salvo RestoreSalvos { get; set; }
        // Missing entries use the suggested cost for a new pattern, or the saved cost for an active one.
        public Dictionary<Salvo, float> SalvoCosts { get; } = new Dictionary<Salvo, float>();

        public WeaponModChoice(int weapon, bool quadWithoutUpgrade, float? energy = null)
            : this(weapon, quadWithoutUpgrade, false, energy) { }

        public WeaponModChoice(int weapon, bool quadWithoutUpgrade, bool useSecondaryFiringSound, float? energy = null)
        {
            Weapon = weapon;
            QuadWithoutUpgrade = quadWithoutUpgrade;
            UseSecondaryFiringSound = useSecondaryFiringSound;
            Energy = energy;
        }
    }

    public static partial class WeaponMod
    {
        public const string ExtraFileName = "extra.gam";

        public static IReadOnlyList<string> Ships { get; } =
            Array.AsReadOnly(SaveGame.StandardShips.Concat(new[] { SaveGame.BlackPyro }).ToArray());

        public static byte[] Build(string gameDataPath, string extraPath, IReadOnlyList<WeaponModChoice> choices,
            float energy, string installationPath = null)
        {
            installationPath = installationPath ?? OriginalInstallationPath(gameDataPath);
            return BuildForDestination(gameDataPath, extraPath, installationPath, null, choices, energy);
        }

        public static string OriginalInstallationPath(string gameDataPath) =>
            string.IsNullOrEmpty(gameDataPath) ? null :
                Path.Combine(Path.GetDirectoryName(Path.GetFullPath(gameDataPath)), ExtraFileName);

        public static string FindExtraSource(string gameDataPath, string installationPath)
        {
            if (File.Exists(installationPath))
                return installationPath;

            return !string.IsNullOrEmpty(gameDataPath) ? FindArchiveExtra(gameDataPath) : null;
        }

        public static IReadOnlyList<WeaponModChoice> ReadConfiguration(string path) =>
            ReadChoices(ReadShips(ShipLimits.ReadPages(ReadRequiredTable(path, ExtraFileName))));

        public static IReadOnlyList<WeaponModChoice> ReadConfiguration(string gameDataPath, string extraPath,
            out string[][] secondaryFiringSoundNames) =>
            ReadConfiguration(gameDataPath, extraPath, out secondaryFiringSoundNames, out _);

        public static IReadOnlyList<WeaponModChoice> ReadConfiguration(string gameDataPath, string extraPath,
            out string[][] secondaryFiringSoundNames, out SalvoOptions[] salvos)
        {
            var extra = ReadShips(ReadPages(extraPath == null ? null : ReadRequiredTable(extraPath, ExtraFileName)));
            var stock = ReadShips(ReadPages(ShipLimits.ReadTables(gameDataPath, "Table.gam").FirstOrDefault()));
            secondaryFiringSoundNames = Ships.Select(name =>
                extra.TryGetValue(name, out var ship) || stock.TryGetValue(name, out ship)
                    ? ReadSecondaryFiringSoundNames(ship) : null).ToArray();
            var reference = new Dictionary<string, ShipPage>(stock, StringComparer.OrdinalIgnoreCase);
            if (extraPath != null && Path.GetExtension(extraPath).Equals(".gam", StringComparison.OrdinalIgnoreCase))
            {
                string archive = FindArchiveExtra(gameDataPath);
                if (archive != null)
                    foreach (var pair in ReadShips(ReadPages(ReadRequiredTable(archive, ExtraFileName))))
                        reference[pair.Key] = pair.Value;
            }
            var choices = ReadChoices(extra).ToArray();
            salvos = new SalvoOptions[Ships.Count];
            for (int i = 0; i < Ships.Count; i++)
            {
                if (!extra.TryGetValue(Ships[i], out var ship)) stock.TryGetValue(Ships[i], out ship);
                reference.TryGetValue(Ships[i], out var template);
                salvos[i] = InspectSalvos(ship, template);
                if (salvos[i].Enabled == Salvo.None) continue;
                if (choices[i] == null) choices[i] = new WeaponModChoice(-1, false);
                choices[i].Salvos = salvos[i].Enabled;
                foreach (var mode in Modes)
                    if ((choices[i].Salvos & mode) != 0) choices[i].SalvoCosts[mode] = salvos[i].Cost(mode);
            }
            return choices;
        }

        private static IReadOnlyList<WeaponModChoice> ReadChoices(Dictionary<string, ShipPage> ships) =>
            Ships.Select(name => ships.TryGetValue(name, out var ship) ? ReadChoice(ship) : null).ToArray();

        public static string Install(string gameDataPath, string extraPath, string destination,
            IReadOnlyList<WeaponModChoice> choices, float energy)
        {
            string path = Path.GetFullPath(destination);
            byte[] previous = File.Exists(path) ? ShipLimits.ReadLooseTable(path) : null;
            byte[] table = BuildForDestination(gameDataPath, extraPath, path, previous, choices, energy);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return Write(path, table, previous);
        }

        public static void Write(string path, byte[] table) => Write(Path.GetFullPath(path), table, null);

        private static string Write(string path, byte[] table, byte[] previous)
        {
            if (Directory.Exists(path) || (previous == null && File.Exists(path)))
                throw new FormatProblem(Text("ModDestinationExists"));

            string temporary = Path.Combine(Path.GetDirectoryName(path), Path.GetRandomFileName());
            bool created = false;
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    stream.Write(table, 0, table.Length);
                    stream.Flush(true);
                }

                string backup = null;
                if (previous == null)
                {
                    File.Move(temporary, path);
                }
                else
                {
                    if (!File.Exists(path) || !ShipLimits.ReadLooseTable(path).SequenceEqual(previous))
                        throw new FormatProblem(Text("ModDestinationChanged"));

                    backup = ManagedFiles.NewBackup(path);
                    File.Replace(temporary, path, backup);
                }
                created = false;
                return backup;
            }
            finally
            {
                if (created)
                    File.Delete(temporary);
            }
        }

        private static byte[] BuildForDestination(string gameDataPath, string extraPath, string installationPath,
            byte[] previous, IReadOnlyList<WeaponModChoice> choices, float energy)
        {
            var table = ReadRequiredTable(gameDataPath, "Table.gam");
            string source = string.IsNullOrEmpty(extraPath)
                ? (previous == null ? FindExtraSource(gameDataPath, installationPath) : installationPath)
                : extraPath;
            bool fromDestination = source != null && installationPath != null && string.Equals(Path.GetFullPath(source),
                Path.GetFullPath(installationPath), StringComparison.OrdinalIgnoreCase);
            var extra = fromDestination && previous != null ? previous :
                source == null ? null : ReadRequiredTable(source, ExtraFileName);

            bool checkSalvos = choices != null && choices.Any(c => c != null &&
                (c.RestoreSalvos != 0 || c.Salvos != 0));
            Func<byte[]> original = fromDestination || (checkSalvos && source != null) ? (Func<byte[]>)(() =>
            {
                string archive = FindArchiveExtra(gameDataPath);
                return archive == null ? null : ReadRequiredTable(archive, ExtraFileName);
            }) : null;
            return Build(table, extra, choices, energy, original, fromDestination);
        }

        internal static byte[] Build(byte[] table, byte[] extra, IReadOnlyList<WeaponModChoice> choices, float energy,
            Func<byte[]> originalExtra = null, bool restoreLaser = true)
        {
            if (choices == null || choices.Count != Ships.Count || !choices.Any(choice => choice != null))
                throw new FormatProblem(Text("ModNoShips"));
            var overlays = ReadPages(extra).ToArray();
            var original = ReadShips(ShipLimits.ReadPages(table).Concat(overlays));
            var standard = new Lazy<Dictionary<string, ShipPage>>(
                () => ReadShips(ShipLimits.ReadPages(table).Concat(ReadPages(originalExtra?.Invoke()))));

            // Replace the active overlay page in place. Append ships supplied by Table.gam.
            var replacements = new Dictionary<int, byte[]>();
            var additions = new List<byte[]>();
            for (int i = 0; i < Ships.Count; i++)
            {
                var choice = choices[i];
                if (choice == null)
                    continue;
                bool keepLaser = choice.Weapon == -1 && (choice.Salvos | choice.RestoreSalvos) != 0;
                if (!keepLaser && (choice.Weapon < 10 || choice.Weapon >= SaveGame.WeaponNames.Length))
                    throw new FormatProblem(Text("InvalidWeapon"));
                float cost = choice.Energy ?? energy;
                if (!keepLaser && !ValidEnergy(cost))
                    throw new FormatProblem(Text("ModEnergyRange"));
                if (!original.TryGetValue(Ships[i], out var ship))
                    throw new FormatProblem(Text("ModShipMissing", Ships[i]));

                var existing = !keepLaser && restoreLaser && originalExtra != null && ReferenceEquals(ship.Page.Data, extra) ? ReadChoice(ship) : null;
                bool restoreMasks = !choice.QuadWithoutUpgrade && existing?.QuadWithoutUpgrade == true;
                bool restoreSounds = !choice.UseSecondaryFiringSound && existing?.UseSecondaryFiringSound == true;
                ShipPage stock = null;
                if (restoreMasks || restoreSounds || choice.RestoreSalvos != 0 ||
                    (choice.Salvos != 0 && ReferenceEquals(ship.Page.Data, extra)))
                    standard.Value.TryGetValue(ship.Name, out stock);

                byte[] page;
                if (keepLaser)
                {
                    page = new byte[ship.Page.End - ship.Page.Start];
                    Buffer.BlockCopy(ship.Page.Data, ship.Page.Start, page, 0, page.Length);
                }
                else page = CreateShipPage(ship, choice, cost, restoreMasks ? stock : null, restoreSounds ? stock : null);
                page = EditSalvos(page, ship, stock, choice);
                if (ReferenceEquals(ship.Page.Data, extra))
                    replacements.Add(ship.Page.Start, page);
                else
                    additions.Add(page);
            }

            using (var stream = new MemoryStream())
            {
                foreach (var page in overlays)
                {
                    if (replacements.TryGetValue(page.Start, out var replacement))
                        stream.Write(replacement, 0, replacement.Length);
                    else
                        page.CopyTo(stream);
                }
                foreach (byte[] page in additions)
                    stream.Write(page, 0, page.Length);

                return stream.ToArray();
            }
        }

        private static IEnumerable<GamPage> ReadPages(byte[] data) =>
            data == null ? Enumerable.Empty<GamPage>() : ShipLimits.ReadPages(data);

        // A single point or comma is always decimal. Never interpret either as a group separator.
        internal static bool TryParseEnergy(string text, out float value) =>
            float.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        public static bool TryParseLaserEnergy(string text, out float value) =>
            TryParseEnergy(text, out value) && ValidEnergy(value);

        private static bool ValidEnergy(float energy) => energy > 0 && energy <= float.MaxValue / 2;

        private static Dictionary<string, ShipPage> ReadShips(IEnumerable<GamPage> pages)
        {
            var ships = new Dictionary<string, ShipPage>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in pages.Where(page => page.IsShip))
            {
                var ship = ShipPage.Read(page);
                ships[ship.Name] = ship;
            }
            return ships;
        }

        private static byte[] ReadRequiredTable(string path, string name) =>
            ShipLimits.ReadTables(path, name).FirstOrDefault() ?? throw new FormatProblem(Text("ModTableMissing", name));

        private static string FindArchiveExtra(string gameDataPath)
        {
            string folder = Path.GetDirectoryName(Path.GetFullPath(gameDataPath));
            // HOGs are searched in reverse of the game's open order.
            string extra = Path.Combine(folder, "extra.hog");
            string extra1 = Path.Combine(folder, "extra1.hog");
            string merc = Path.Combine(folder, "merc.hog");
            var archives = new[] {
                Path.Combine(folder, "extra13.hog"),
                File.Exists(merc) ? merc : extra,
                File.Exists(extra1) ? extra1 : extra,
                Path.Combine(folder, "d3.hog"),
                gameDataPath
            };

            foreach (string archive in archives.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(archive) || !Path.GetExtension(archive).Equals(".hog", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (ShipLimits.HasArchiveTable(archive, ExtraFileName))
                    return archive;
            }

            return null;
        }

        private static byte[] CreateShipPage(ShipPage ship, WeaponModChoice choice, float energy, ShipPage normal,
            ShipPage soundTemplate)
        {
            byte[] data = ship.Page.Data;
            var laser = ship.Batteries[0];
            var missile = ship.Batteries[choice.Weapon];
            int laserMasks = MaskCount(ship, laser);
            int quadMask = data[laser.QuadMask];
            if (quadMask == 0 || !Enumerable.Range(0, laserMasks).Any(i => data[ShipPage.FiringMask(laser.Offset, i)] != 0))
                throw new FormatProblem(Text("ModFireMaskMissing", ship.Name));

            MaskCount(ship, missile);
            byte[] projectile = ProjectileName(ship, missile) ??
                throw new FormatProblem(Text("ModProjectileMissing", ship.Name, SaveGame.WeaponDisplayName(choice.Weapon)));
            byte[] launchSound = choice.UseSecondaryFiringSound ? SecondaryFiringSound(ship, missile) : null;
            byte[] page;
            using (var stream = new MemoryStream())
            {
                stream.Write(data, ship.Page.Start, laser.SoundsStart - ship.Page.Start);
                WriteLaserSounds(stream, ship, laserMasks, launchSound, soundTemplate);
                for (int i = 0; i < ShipPage.Gunpoints; i++)
                    stream.Write(projectile, 0, projectile.Length);
                stream.Write(data, laser.NamesEnd, ship.Page.End - laser.NamesEnd);
                page = stream.ToArray();
            }

            int battery = laser.Offset - ship.Page.Start;
            SaveGame.Put(page, 1, page.Length - 1);
            SaveGame.Put(page, battery, energy);
            SaveGame.Put(page, battery + sizeof(float), 0f);
            if (choice.QuadWithoutUpgrade)
            {
                for (int i = 0; i < laserMasks; i++)
                    page[ShipPage.FiringMask(battery, i)] = (byte)quadMask;
            }
            else if (normal != null)
            {
                var stock = normal.Batteries[0];
                byte[] original = normal.Page.Data;
                if (original[stock.QuadMask] == quadMask && original[stock.Offset + ShipPage.MaskCountOffset] == laserMasks)
                {
                    var masks = Enumerable.Range(0, laserMasks).Select(i => original[ShipPage.FiringMask(stock.Offset, i)]).ToArray();
                    if (masks.Any(mask => mask != 0))
                        for (int i = 0; i < laserMasks; i++)
                            page[ShipPage.FiringMask(battery, i)] = masks[i];
                }
            }

            // Launch their projectiles through a normal primary battery.
            // Guided flight and manual detonation require the secondary fire control.
            int flags = laser.QuadMask - ship.Page.Start - 1;
            if (SaveGame.I16(page, 5) >= 6)
                page[flags--] &= unchecked((byte)~1); // WBF_USER_TIMEOUT (0x100)
            page[flags] &= unchecked((byte)~16); // WBF_GUIDED

            return page;
        }

        private static Reader ReadFiringSounds(ShipPage ship, ShipBattery battery) =>
            new Reader(ship.Page.Data, battery.SoundsStart, battery.NamesStart);

        private static string[] ReadSecondaryFiringSoundNames(ShipPage ship)
        {
            var names = new string[SaveGame.WeaponNames.Length - 10];
            for (int i = 0; i < names.Length; i++)
            {
                byte[] sound = SecondaryFiringSound(ship, ship.Batteries[i + 10]);
                if (sound != null)
                    names[i] = SaveGame.Ansi.GetString(sound, 0, sound.Length - 1);
            }
            return names;
        }

        private static byte[] SecondaryFiringSound(ShipPage ship, ShipBattery battery)
        {
            var reader = ReadFiringSounds(ship, battery);
            int count = reader.Data[battery.Offset + ShipPage.MaskCountOffset];
            if (count < 1 || count > ShipPage.Gunpoints)
                return null;

            for (int i = 0; i < count; i++)
            {
                int start = reader.Pos;
                if (reader.Z().Length > 0 && reader.Data[ShipPage.FiringMask(battery.Offset, i)] != 0)
                {
                    var sound = new byte[reader.Pos - start];
                    Buffer.BlockCopy(reader.Data, start, sound, 0, sound.Length);
                    return sound;
                }
            }

            return null;
        }

        private static void WriteLaserSounds(Stream output, ShipPage ship, int count, byte[] launchSound, ShipPage template)
        {
            var laser = ship.Batteries[0];
            var original = ReadFiringSounds(ship, laser);
            for (int i = 0; i < count; i++)
                original.Z();

            if (launchSound != null)
            {
                // Normal and Quad firing both use the sound of the current pattern.
                for (int i = 0; i < count; i++)
                    output.Write(launchSound, 0, launchSound.Length);
            }
            else if (template != null && template.Page.Data[template.Batteries[0].Offset + ShipPage.MaskCountOffset] == count)
            {
                var stockLaser = template.Batteries[0];
                var stockSounds = ReadFiringSounds(template, stockLaser);
                for (int i = 0; i < count; i++)
                    stockSounds.Z();
                output.Write(stockSounds.Data, stockLaser.SoundsStart, stockSounds.Pos - stockLaser.SoundsStart);
            }
            else
            {
                output.Write(original.Data, laser.SoundsStart, original.Pos - laser.SoundsStart);
            }

            output.Write(original.Data, original.Pos, laser.NamesStart - original.Pos);
        }

        private static int MaskCount(ShipPage ship, ShipBattery battery)
        {
            int count = ship.Page.Data[battery.Offset + ShipPage.MaskCountOffset];
            if (count < 1 || count > ShipPage.Gunpoints)
                throw new FormatProblem(Text("ModFireMaskMissing", ship.Name));

            return count;
        }

        private static WeaponModChoice ReadChoice(ShipPage ship)
        {
            // A replacement uses energy and names the same secondary projectile at every gunpoint.
            byte[] data = ship.Page.Data;
            var laser = ship.Batteries[0];
            float energy = SaveGame.F32(data, laser.Offset);
            int quad = data[laser.QuadMask];
            int count = data[laser.Offset + ShipPage.MaskCountOffset];
            if (!ValidEnergy(energy) || SaveGame.F32(data, laser.Offset + sizeof(float)) != 0 ||
                count < 1 || count > ShipPage.Gunpoints)
                return null;

            var names = new Reader(data, laser.NamesStart, laser.NamesEnd);
            string projectile = names.Z();
            if (projectile.Length == 0 || Enumerable.Range(1, ShipPage.Gunpoints - 1).Any(_ => names.Z() != projectile))
                return null;

            for (int weapon = 10; weapon < SaveGame.WeaponNames.Length; weapon++)
            {
                byte[] name = ProjectileName(ship, ship.Batteries[weapon]);
                if (name != null && string.Equals(SaveGame.Ansi.GetString(name, 0, name.Length - 1), projectile,
                    StringComparison.OrdinalIgnoreCase))
                {
                    bool forcedQuad = quad != 0 && Enumerable.Range(0, count)
                        .All(i => data[ShipPage.FiringMask(laser.Offset, i)] == quad);
                    var sound = SecondaryFiringSound(ship, ship.Batteries[weapon]);
                    var laserSounds = ReadFiringSounds(ship, laser);
                    bool useSecondarySound = sound != null;
                    for (int i = 0; useSecondarySound && i < count; i++)
                    {
                        int start = laserSounds.Pos;
                        laserSounds.Z();
                        useSecondarySound = SaveGame.SliceEqual(data, start, laserSounds.Pos - start, sound);
                    }
                    return new WeaponModChoice(weapon, forcedQuad, useSecondarySound, energy)
                    {
                        CanEnableSecondaryFiringSound = sound != null && !useSecondarySound
                    };
                }
            }
            return null;
        }

        private static byte[] ProjectileName(ShipPage ship, ShipBattery battery)
        {
            byte[] data = ship.Page.Data;
            int active = 0;
            int masks = data[battery.Offset + ShipPage.MaskCountOffset];
            if (masks < 1 || masks > ShipPage.Gunpoints)
                return null;
            for (int i = 0; i < masks; i++)
                active |= data[ShipPage.FiringMask(battery.Offset, i)];

            var reader = new Reader(data, battery.NamesStart, battery.NamesEnd);
            for (int i = 0; i < ShipPage.Gunpoints; i++)
            {
                int start = reader.Pos;
                string name = reader.Z();
                if ((active & (1 << i)) != 0 && name.Length > 0)
                {
                    var projectile = new byte[reader.Pos - start];
                    Buffer.BlockCopy(data, start, projectile, 0, projectile.Length);
                    return projectile;
                }
            }

            return null;
        }
    }
}
