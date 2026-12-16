// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using static D3SaveEditor.Core.CoreText;

namespace D3SaveEditor.Core
{
    // A snapshot covers one selected directory, never an entire game installation.
    public sealed class ManagedFiles
    {
        private static readonly Regex NamePattern = new Regex(
            @"\A(?<base>saveg[0-9]{3}|extra\.gam)(?:\.bak-(?<time>[0-9]{8}-[0-9]{6})-(?:[0-9]{3}-[0-9a-f]{6}|0|[1-9][0-9]{0,2}))?\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public sealed class Entry
        {
            public string Path { get; }
            public string Name => System.IO.Path.GetFileName(Path);
            public string OriginalName { get; }
            public bool IsBackup => Name.Length != OriginalName.Length;
            public long Length { get; }
            public DateTime ModifiedUtc { get; }
            public DateTime? BackupDate { get; }
            internal DateTime CreatedUtc { get; }

            internal Entry(FileInfo file, string original, DateTime? date)
            {
                Path = file.FullName;
                OriginalName = original;
                BackupDate = date;
                Length = file.Length;
                ModifiedUtc = file.LastWriteTimeUtc;
                CreatedUtc = file.CreationTimeUtc;
            }
        }

        public string Folder { get; }
        public bool Mods { get; }
        public IReadOnlyList<Entry> Entries { get; }

        public ManagedFiles(string directory, bool mods)
        {
            var folder = new DirectoryInfo(directory);
            Folder = folder.FullName;
            Mods = mods;
            CheckFolder(folder);
            var files = new List<Entry>();
            if (folder.Exists)
            {
                foreach (var file in folder.EnumerateFiles())
                {
                    var match = NamePattern.Match(file.Name);
                    if (!match.Success || (file.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    string original = match.Groups["base"].Value;
                    if (mods != Same(original, WeaponMod.ExtraFileName)) continue;
                    DateTime? date = null;
                    if (match.Groups["time"].Success)
                    {
                        DateTime stamp;
                        if (!DateTime.TryParseExact(match.Groups["time"].Value, "yyyyMMdd-HHmmss",
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out stamp)) continue;
                        date = stamp;
                    }
                    files.Add(new Entry(file, original, date));
                }
            }
            Entries = files.OrderBy(e => e.OriginalName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => e.IsBackup).ThenByDescending(e => e.BackupDate)
                .ThenByDescending(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList().AsReadOnly();
        }

        internal static string NewBackup(string original)
        {
            string path;
            do
            {
                path = original + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture)
                    + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            } while (File.Exists(path) || Directory.Exists(path));
            return path;
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static void CheckFolder(DirectoryInfo directory)
        {
            for (var part = directory; part != null; part = part.Parent)
                if (part.Exists && (part.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException(Text("ManagerLink"));
        }

        private void Check(Entry entry)
        {
            if (!Entries.Contains(entry)) throw new InvalidOperationException(Text("ManagerChanged"));
            CheckFolder(new DirectoryInfo(Folder));
            var file = new FileInfo(entry.Path);
            if (!file.Exists || (file.Attributes & FileAttributes.ReparsePoint) != 0 ||
                file.Length != entry.Length || file.LastWriteTimeUtc != entry.ModifiedUtc ||
                file.CreationTimeUtc != entry.CreatedUtc)
                throw new IOException(Text("ManagerChanged"));
        }

        public SaveGame OpenSave(Entry selected)
        {
            if (Mods) throw new InvalidOperationException();
            Check(selected);
            return SaveFiles.Open(selected.Path);
        }

        public Entry ActiveFor(Entry backup) =>
            Entries.SingleOrDefault(e => !e.IsBackup && Same(e.OriginalName, backup.OriginalName));

        // Only a loose GAM with a supported ship can be uninstalled or restored.
        // A HOG or an optional editing template is never the installed file.
        private static void ValidateMod(string path)
        {
            var limits = new ShipLimits();
            limits.ReadTable(ShipLimits.ReadLooseTable(path));
            if (!WeaponMod.Ships.Any(limits.Ships.ContainsKey)) throw new FormatProblem(Text("NoLimits"));
        }

        public static bool CanUninstallMod(string path)
        {
            if (!File.Exists(path) || !Same(Path.GetFileName(path), WeaponMod.ExtraFileName)) return false;
            try
            {
                var file = new FileInfo(path);
                if ((file.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                CheckFolder(file.Directory);
                ValidateMod(path);
                return true;
            }
            catch (Exception ex) when (ex is FormatProblem || ex is IOException ||
                ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                return false;
            }
        }

        public string Deactivate(Entry current)
        {
            Check(current);
            if (current.IsBackup) throw new InvalidOperationException(Text("ManagerActiveOnly"));
            if (Mods)
            {
                ValidateMod(current.Path);
                Check(current);
            }
            string backup = NewBackup(current.Path);
            File.Move(current.Path, backup);
            return backup;
        }

        public string Restore(Entry selected)
        {
            Check(selected);
            if (!selected.IsBackup) throw new InvalidOperationException(Text("ManagerBackupOnly"));

            if (Mods) ValidateMod(selected.Path);
            else SaveFiles.Open(selected.Path);

            var active = ActiveFor(selected);
            Check(selected);
            if (active == null)
            {
                string destination = System.IO.Path.Combine(Folder, selected.OriginalName);
                File.Move(selected.Path, destination); // Never overwrite a newly arrived file.
                return destination;
            }
            Check(active);
            File.Replace(selected.Path, active.Path, NewBackup(active.Path));
            return active.Path;
        }

        // Restrict cleanup to the exact list the user saw, including when the folder changes.
        public void Recycle(IReadOnlyList<Entry> files, bool backupsOnly, Action<string> sendToBin)
        {
            foreach (var entry in files)
            {
                Check(entry);
                if (backupsOnly && !entry.IsBackup)
                    throw new InvalidOperationException(Text("ManagerBackupOnly"));
            }
            foreach (var entry in files)
            {
                Check(entry);
                sendToBin(entry.Path);
            }
        }
    }
}
