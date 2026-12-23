using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;

namespace GestirnDev
{
// The compiler that ships inside Gestirn dev (the MinGW64 folder next to the program). Gestirn dev is meant
// to work on its own, so it checks that toolchain itself and can put it back from a release package.
internal static class CompilerBundle
{
    // Named after the compiler generation: an update never mixes new files into an older toolchain.
    public const string DirName = "MinGW16";

    public static string Folder { get { return Path.Combine(Toolchain.AppDir, DirName); } }

    // Versions up to 0.62 shipped GCC 4.9.2 here; after an update it is left over.
    public static string OldFolder { get { return Path.Combine(Toolchain.AppDir, "MinGW64"); } }

    // Written by build.ps1: one "size|relative path" line per file of the toolchain.
    public static string ManifestPath { get { return Path.Combine(Toolchain.AppDir, "compiler.manifest"); } }

    // True when this installation is supposed to carry its own compiler (not the lite package).
    public static bool Expected { get { return File.Exists(ManifestPath) || Directory.Exists(Folder); } }

    public static bool Healthy { get { return Expected && Missing(1).Count == 0; } }

    // The deepest file of the toolchain sits about 130 characters below Folder, and Windows stops at 260.
    public static bool FolderTooDeep { get { return Folder.Length + 131 >= 260; } }

    // The files without which nothing compiles, links or debugs; used when there is no manifest.
    private static readonly string[] Essentials =
    {
        "g++.exe", "gcc.exe", "cc1plus.exe", "cc1.exe", "as.exe", "ld.exe", "collect2.exe", "gdborig.exe",
        "libstdc++.a", "libmingw32.a", "libkernel32.a", "crt2.o", "iostream",
    };

    // Relative paths of files that are absent or have the wrong size (at most max of them).
    public static List<string> Missing(int max = int.MaxValue)
    {
        var missing = new List<string>();
        if (!Expected) return missing;
        try
        {
            if (File.Exists(ManifestPath))
            {
                foreach (var line in File.ReadLines(ManifestPath))
                {
                    int bar = line.IndexOf('|');
                    long size;
                    if (bar <= 0 || !long.TryParse(line.Substring(0, bar).TrimStart('﻿'), out size)) continue;
                    string relative = line.Substring(bar + 1);
                    var info = new FileInfo(Path.Combine(Folder, relative));
                    if (info.Exists && info.Length == size) continue;
                    missing.Add(relative);
                    if (missing.Count >= max) break;
                }
                return missing;
            }
            var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Directory.Exists(Folder))
                foreach (var f in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories)) present.Add(Path.GetFileName(f));
            missing.AddRange(Essentials.Where(e => !present.Contains(e)).Take(max));
        }
        catch (IOException) { missing.Add(Folder); }
        catch (UnauthorizedAccessException) { missing.Add(Folder); }
        return missing;
    }

    // The full package of this very version; the repair only takes the compiler out of it.
    public static string PackageUrl
    {
        get { return Updater.RepoUrl + "/releases/download/v" + MainForm.Version + "/Gestirn-dev-" + MainForm.Version + "-win64.zip"; }
    }

    // The part of a zip entry below its compiler folder, or null when the entry isn't part of the compiler.
    private static string CompilerPart(string entryName)
    {
        var parts = entryName.Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length - 1 && i < 2; i++)
            if (parts[i].Equals(DirName, StringComparison.OrdinalIgnoreCase))
                return string.Join("\\", parts.Skip(i + 1));
        return null;
    }

    // Copies the compiler out of a release package into the program folder.
    public static void RestoreFrom(string zipPath, IProgress<double> progress, CancellationToken cancel)
    {
        using (var zip = ZipFile.OpenRead(zipPath))
        {
            var entries = zip.Entries.Where(e => e.Name.Length > 0 && CompilerPart(e.FullName) != null).ToList();
            if (entries.Count == 0)
                throw new InvalidDataException(L.T("This package has no compiler in it. Choose the -win64 package, not the lite one.",
                                                   "这个压缩包里没有编译器。请选择文件名带 -win64 的完整包，不要选 lite 版。"));
            string root = Path.GetFullPath(Folder) + "\\";
            var manifest = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                string relative = CompilerPart(entries[i].FullName);
                string target = Path.GetFullPath(Path.Combine(root, relative));
                if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;   // never write outside the compiler folder
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                var existing = new FileInfo(target);
                if (!existing.Exists || existing.Length != entries[i].Length)
                {
                    if (existing.Exists) existing.IsReadOnly = false;
                    entries[i].ExtractToFile(target, true);
                }
                manifest.Add(entries[i].Length + "|" + relative);
                if (progress != null && (i % 50 == 0 || i == entries.Count - 1)) progress.Report((i + 1.0) / entries.Count);
            }
            File.WriteAllLines(ManifestPath, manifest);
        }
    }
}
}
