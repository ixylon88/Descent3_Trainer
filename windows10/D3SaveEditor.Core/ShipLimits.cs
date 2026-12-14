// SPDX-License-Identifier: GPL-3.0-or-later
// GAM and HOG2 reader based on manage.cpp, shippage.cpp and cfile.cpp in DescentDevelopers/Descent3.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

using static D3SaveEditor.Core.CoreText;

namespace D3SaveEditor.Core
{
    /// <summary>Reads ship definitions from GAM tables and HOG2 archives.</summary>
    public sealed class ShipLimits
    {
        private const int MaximumTableSize = 64 * 1024 * 1024;

        public readonly Dictionary<string, ushort[]> Ships =
            new Dictionary<string, ushort[]>(StringComparer.OrdinalIgnoreCase);
        public string Source { get; private set; }

        public void Load(string path)
        {
            // Parse the complete input before replacing any of the current limits.
            var parsed = new ShipLimits();
            foreach (byte[] table in ReadTables(path))
                parsed.ReadTable(table);

            if (parsed.Ships.Count == 0)
                throw new FormatProblem(Text("NoLimits"));

            foreach (var entry in parsed.Ships)
                Ships[entry.Key] = entry.Value;

            Source = Path.GetFileName(path);
        }

        public ushort[] ForShip(string name) =>
            Ships.TryGetValue(name, out var caps) ? (ushort[])caps.Clone() : null;

        internal void ReadTable(byte[] data)
        {
            foreach (var page in ReadPages(data).Where(page => page.IsShip))
            {
                var ship = ShipPage.Read(page);
                Ships[ship.Name] = ship.Batteries.Select(battery => battery.AmmoLimit).ToArray();
            }
        }

        internal static IEnumerable<byte[]> ReadTables(string path, string archiveEntry = null)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length < 5)
                    throw new FormatProblem(Text("DataTooShort"));

                if (Encoding.ASCII.GetString(ReadExact(stream, 4)) == "HOG2")
                {
                    foreach (byte[] table in ReadArchive(stream, archiveEntry))
                        yield return table;
                }
                else
                {
                    if (stream.Length > MaximumTableSize)
                        throw new FormatProblem(Text("DataTooLarge"));

                    stream.Position = 0;
                    yield return ReadExact(stream, (int)stream.Length);
                }
            }
        }

        internal static bool HasArchiveTable(string path, string name)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length < 5)
                    throw new FormatProblem(Text("DataTooShort"));

                return Encoding.ASCII.GetString(ReadExact(stream, 4)) == "HOG2" &&
                    ReadArchiveIndex(stream, name).Count != 0;
            }
        }

        internal static byte[] ReadLooseTable(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > MaximumTableSize)
                    throw new FormatProblem(Text("DataTooLarge"));

                return ReadExact(stream, (int)stream.Length);
            }
        }

        private static byte[] ReadExact(Stream stream, int size)
        {
            var bytes = new byte[size];
            for (int pos = 0; pos < bytes.Length;)
            {
                int count = stream.Read(bytes, pos, bytes.Length - pos);
                if (count == 0)
                    throw new FormatProblem(Text("TruncatedData"));

                pos += count;
            }

            return bytes;
        }

        private static IEnumerable<byte[]> ReadArchive(FileStream stream, string archiveEntry)
        {
            // Later tables override ship limits from the base table.
            foreach (var table in ReadArchiveIndex(stream, archiveEntry)
                .OrderBy(x => x.Item1.Equals("Table.gam", StringComparison.OrdinalIgnoreCase) ? 0 : 1))
            {
                stream.Position = table.Item2;
                yield return ReadExact(stream, table.Item3);
            }
        }

        private static List<Tuple<string, long, int>> ReadArchiveIndex(FileStream stream, string archiveEntry)
        {
            byte[] header = ReadExact(stream, 8);
            uint count = SaveGame.U32(header, 0);
            uint dataOffset = SaveGame.U32(header, 4);
            long indexOffset = (long)dataOffset - (long)count * 48;
            if (count > 1000000 || (indexOffset != 68 && indexOffset != 72) || dataOffset > stream.Length)
                throw new FormatProblem(Text("ArchiveFormat"));

            var tables = new List<Tuple<string, long, int>>();
            stream.Position = indexOffset;
            long current = dataOffset;

            for (uint i = 0; i < count; i++)
            {
                byte[] entry = ReadExact(stream, 48);
                string name = SaveGame.Fixed(entry, 0, 36);
                uint length = SaveGame.U32(entry, 40);
                if (length > stream.Length - current)
                    throw new FormatProblem(Text("ArchiveEntry"));

                bool match = archiveEntry == null
                    ? name.EndsWith(".gam", StringComparison.OrdinalIgnoreCase)
                    : name.Equals(archiveEntry, StringComparison.OrdinalIgnoreCase);
                if (match && length <= MaximumTableSize)
                    tables.Add(Tuple.Create(name, current, (int)length));
                else if (match && archiveEntry != null)
                    throw new FormatProblem(Text("DataTooLarge"));

                current += length;
            }

            return tables;
        }

        internal static IEnumerable<GamPage> ReadPages(byte[] data)
        {
            var reader = new Reader(data);
            while (reader.Pos < reader.End)
            {
                int start = reader.Pos;
                reader.Skip(1);
                int length = reader.I32();
                if (length < 4 || length > reader.End - start - 1)
                    throw new FormatProblem(Text("DataPageLength"));

                reader.Pos = start + 1 + length;
                yield return new GamPage(data, start, reader.Pos);
            }
        }
    }

    internal sealed class GamPage
    {
        internal readonly byte[] Data;
        internal readonly int Start, End;

        internal GamPage(byte[] data, int start, int end)
        {
            Data = data;
            Start = start;
            End = end;
        }

        internal bool IsShip => Data[Start] == 6;

        internal void CopyTo(Stream destination) => destination.Write(Data, Start, End - Start);
    }

    internal sealed class ShipPage
    {
        internal const int Gunpoints = 8;
        internal const int MaskCountOffset = 2 * sizeof(float) + Gunpoints * sizeof(short) + Gunpoints * FiringPatternSize;
        private const int FiringPatternSize = 1 + 5 * sizeof(float);

        internal readonly GamPage Page;
        internal readonly string Name;
        internal readonly ShipBattery[] Batteries = new ShipBattery[21];

        private ShipPage(GamPage page, string name)
        {
            Page = page;
            Name = name;
        }

        internal static ShipPage Read(GamPage page)
        {
            var reader = new Reader(page.Data, page.Start + 5, page.End);
            int version = reader.I16();
            if (version < 1 || version > 6)
                throw new FormatProblem(Text("ShipVersion", version));

            var ship = new ShipPage(page, reader.Z());
            for (int i = 0; i < 6; i++)
                reader.Z(); // Cockpit, HUD, and four models.
            reader.Skip(8 + 68 + 12); // LOD distances, physics, size, armor, and flags.

            for (int slot = 0; slot < ship.Batteries.Length; slot++)
            {
                reader.Skip(1); // Fire flags.
                for (int i = 0; i < 3; i++)
                    reader.Z(); // Firing sound, release sound, and pickup name.

                int cap = reader.I32();
                if (cap < 0 || cap > ushort.MaxValue)
                    throw new FormatProblem(Text("AmmoLimit"));

                int battery = reader.Pos;
                reader.Skip(version >= 6 ? 211 : 210);
                int quadMask = reader.Pos - 1;

                for (int i = 0; i < Gunpoints; i++)
                    reader.Z(); // Launch sound names for the firing patterns.

                int names = reader.Pos;
                for (int i = 0; i < Gunpoints; i++)
                    reader.Z(); // Projectile names at each gunpoint.

                ship.Batteries[slot] = new ShipBattery((ushort)cap, battery, quadMask, names, reader.Pos);
            }

            if (reader.Pos != reader.End)
                throw new FormatProblem(Text("ShipExtraData"));

            return ship;
        }

        internal static int FiringMask(int batteryOffset, int pattern) =>
            batteryOffset + 2 * sizeof(float) + Gunpoints * sizeof(short) + pattern * FiringPatternSize;
    }

    internal sealed class ShipBattery
    {
        internal readonly ushort AmmoLimit;
        internal readonly int Offset, QuadMask, NamesStart, NamesEnd;
        internal int SoundsStart => QuadMask + 1;

        internal ShipBattery(ushort ammoLimit, int offset, int quadMask, int namesStart, int namesEnd)
        {
            AmmoLimit = ammoLimit;
            Offset = offset;
            QuadMask = quadMask;
            NamesStart = namesStart;
            NamesEnd = namesEnd;
        }
    }
}
