// SPDX-License-Identifier: GPL-3.0-or-later
// Based on the GAM ship format and firing routines in DescentDevelopers/Descent3.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using static D3SaveEditor.Core.CoreText;

namespace D3SaveEditor.Core
{
    public sealed class WeaponModChoice
    {
        public int Weapon { get; }
        public bool QuadWithoutUpgrade { get; }

        public WeaponModChoice(int weapon, bool quadWithoutUpgrade)
        {
            Weapon = weapon;
            QuadWithoutUpgrade = quadWithoutUpgrade;
        }
    }

    public static class WeaponMod
    {
        public static IReadOnlyList<string> Ships { get; } =
            Array.AsReadOnly(SaveGame.StandardShips.Concat(new[] { SaveGame.BlackPyro }).ToArray());

        public static byte[] Build(string gameDataPath, string extraPath, IReadOnlyList<WeaponModChoice> choices, float energy)
        {
            var table = ReadRequiredTable(gameDataPath, "Table.gam");
            var extra = string.IsNullOrEmpty(extraPath)
                ? FindExtraTable(gameDataPath)
                : ReadRequiredTable(extraPath, "extra.gam");

            return Build(table, extra, choices, energy);
        }

        public static void Write(string path, byte[] table)
        {
            path = Path.GetFullPath(path);
            if (File.Exists(path) || Directory.Exists(path))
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

                File.Move(temporary, path);
                created = false;
            }
            finally
            {
                if (created)
                    File.Delete(temporary);
            }
        }

        internal static byte[] Build(byte[] table, byte[] extra, IReadOnlyList<WeaponModChoice> choices, float energy)
        {
            if (choices == null || choices.Count != Ships.Count || !choices.Any(choice => choice != null))
                throw new FormatProblem(Text("ModNoShips"));
            if (!(energy > 0) || float.IsInfinity(energy * 2))
                throw new FormatProblem(Text("ModEnergyRange"));

            var original = new Dictionary<string, ShipPage>(StringComparer.OrdinalIgnoreCase);
            var overlays = (extra == null ? Enumerable.Empty<GamPage>() : ShipLimits.ReadPages(extra)).ToArray();
            foreach (var page in ShipLimits.ReadPages(table).Concat(overlays).Where(page => page.IsShip))
            {
                var ship = ShipPage.Read(page);
                original[ship.Name] = ship;
            }

            // Replace the active overlay page in place. Append ships supplied by Table.gam.
            var replacements = new Dictionary<int, byte[]>();
            var additions = new List<byte[]>();
            for (int i = 0; i < Ships.Count; i++)
            {
                var choice = choices[i];
                if (choice == null)
                    continue;
                if (choice.Weapon < 10 || choice.Weapon >= SaveGame.WeaponNames.Length)
                    throw new FormatProblem(Text("InvalidWeapon"));
                if (!original.TryGetValue(Ships[i], out var ship))
                    throw new FormatProblem(Text("ModShipMissing", Ships[i]));

                byte[] page = CreateShipPage(ship, choice, energy);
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

        private static byte[] ReadRequiredTable(string path, string name) =>
            ShipLimits.ReadTables(path, name).FirstOrDefault() ?? throw new FormatProblem(Text("ModTableMissing", name));

        private static byte[] FindExtraTable(string gameDataPath)
        {
            string folder = Path.GetDirectoryName(Path.GetFullPath(gameDataPath));
            string loose = Path.Combine(folder, "extra.gam");
            if (File.Exists(loose))
                return ReadRequiredTable(loose, "extra.gam");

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

                byte[] found = ShipLimits.ReadTables(archive, "extra.gam").FirstOrDefault();
                if (found != null)
                    return found;
            }

            return null;
        }

        private static byte[] CreateShipPage(ShipPage ship, WeaponModChoice choice, float energy)
        {
            byte[] data = ship.Page.Data;
            var laser = ship.Batteries[0];
            var missile = ship.Batteries[choice.Weapon];
            int laserMasks = MaskCount(ship, laser);
            int quadMask = data[laser.QuadMask];
            if (quadMask == 0 || !Enumerable.Range(0, laserMasks).Any(i => data[ShipPage.FiringMask(laser.Offset, i)] != 0))
                throw new FormatProblem(Text("ModFireMaskMissing", ship.Name));

            byte[] projectile = ProjectileName(ship, missile, choice.Weapon);
            int prefixSize = laser.NamesStart - ship.Page.Start;
            int namesSize = projectile.Length * ShipPage.Gunpoints;
            int tailSize = ship.Page.End - laser.NamesEnd;
            var page = new byte[prefixSize + namesSize + tailSize];

            Buffer.BlockCopy(data, ship.Page.Start, page, 0, prefixSize);
            for (int i = 0; i < ShipPage.Gunpoints; i++)
                Buffer.BlockCopy(projectile, 0, page, prefixSize + i * projectile.Length, projectile.Length);
            Buffer.BlockCopy(data, laser.NamesEnd, page, prefixSize + namesSize, tailSize);

            int battery = laser.Offset - ship.Page.Start;
            SaveGame.Put(page, 1, page.Length - 1);
            SaveGame.Put(page, battery, energy);
            SaveGame.Put(page, battery + sizeof(float), 0f);
            if (choice.QuadWithoutUpgrade)
            {
                for (int i = 0; i < laserMasks; i++)
                    page[ShipPage.FiringMask(battery, i)] = (byte)quadMask;
            }

            // Launch their projectiles through a normal primary battery.
            // Guided flight and manual detonation require the secondary fire control.
            int flags = laser.QuadMask - ship.Page.Start - 1;
            if (SaveGame.I16(page, 5) >= 6)
                page[flags--] &= unchecked((byte)~1); // WBF_USER_TIMEOUT (0x100)
            page[flags] &= unchecked((byte)~16); // WBF_GUIDED

            return page;
        }

        private static int MaskCount(ShipPage ship, ShipBattery battery)
        {
            int count = ship.Page.Data[battery.Offset + ShipPage.MaskCountOffset];
            if (count < 1 || count > ShipPage.Gunpoints)
                throw new FormatProblem(Text("ModFireMaskMissing", ship.Name));

            return count;
        }

        private static byte[] ProjectileName(ShipPage ship, ShipBattery battery, int weapon)
        {
            byte[] data = ship.Page.Data;
            int active = 0;
            int masks = MaskCount(ship, battery);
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

            throw new FormatProblem(Text("ModProjectileMissing", ship.Name, SaveGame.WeaponDisplayName(weapon)));
        }
    }
}
