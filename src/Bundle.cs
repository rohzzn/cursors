using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Cursors;

/// <summary>
/// What's inside the exe, as one zip: the built-in packs, their licenses and the list of community sets. A file in it
/// goes by the path it has on the disk, in %LOCALAPPDATA%\Cursors\Bundled, but it's only put there once Windows has to
/// read it, so when somebody points at that pack or uses it.
/// </summary>
internal static class Bundle
{
    private static readonly ZipArchive Zip = new(typeof(Bundle).Assembly.GetManifestResourceStream("packs.zip"));
    private static readonly Dictionary<string, ZipArchiveEntry> Files = Zip.Entries.ToDictionary(e => PathOf(e.FullName), StringComparer.OrdinalIgnoreCase);

    /// <summary>What's known to be on the disk just as it is in here.</summary>
    private static readonly HashSet<string> Unpacked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The folders in it, one for each pack.</summary>
    public static IEnumerable<string> Folders => Names.Where(n => n.Contains("/")).Select(n => n.Substring(0, n.IndexOf('/'))).Distinct().Select(PathOf);

    /// <summary>The licenses of the packs, which go where the packs go.</summary>
    public static IEnumerable<string> Licenses => Names.Where(n => n == "NOTICE.md" || n.StartsWith("LICENSES/")).Select(PathOf);

    private static IEnumerable<string> Names => Zip.Entries.Select(e => e.FullName);

    private static string PathOf(string name) => Path.Combine(AppPaths.BundledDir, name.Replace('/', '\\'));

    /// <summary>Whether it can be read, from in here or from the disk.</summary>
    public static bool Has(string path) => Files.ContainsKey(path) || File.Exists(path);

    /// <summary>The file as it is in here, or else as it is on the disk.</summary>
    public static byte[] Read(string path)
    {
        if (!Files.TryGetValue(path, out var entry)) return File.ReadAllBytes(path);
        var data = new byte[entry.Length];
        lock (Zip)
        {
            using var from = entry.Open();
            int at = 0, read;
            while ((read = from.Read(data, at, data.Length - at)) > 0) at += read;
        }
        return data;
    }

    public static IEnumerable<string> ReadLines(string path)
    {
        using var reader = new StreamReader(new MemoryStream(Read(path)), Encoding.UTF8);
        while (reader.ReadLine() is string line) yield return line;
    }

    /// <summary>Puts a file on the disk, if it's one from in here and the same isn't there already.</summary>
    public static void Unpack(string path)
    {
        if (!Files.ContainsKey(path)) return;
        lock (Unpacked)
        {
            if (Unpacked.Contains(path) && File.Exists(path)) return;
            byte[] data = Read(path);
            if (!IsSame(path, data))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllBytes(temp, data);
                File.Delete(path);
                File.Move(temp, path);
            }
            Unpacked.Add(path);
        }
    }

    private static bool IsSame(string path, byte[] data)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length != data.Length) return false;
        byte[] there = File.ReadAllBytes(path);
        for (int i = 0; i < data.Length; i++)
            if (there[i] != data[i]) return false;
        return true;
    }

    /// <summary>
    /// Version 2.0.0 had the packs in a folder beside the exe. Deletes the files there that are in here too, byte for
    /// byte (or, of the notice, a newer one), and the folders that are empty after that. Anything else stays, and so does
    /// what a link leads to.
    /// </summary>
    public static void TakeOver(DirectoryInfo folder, string inside = "")
    {
        if (!folder.Exists || (folder.Attributes & FileAttributes.ReparsePoint) != 0) return;
        foreach (var sub in folder.GetDirectories()) TakeOver(sub, Path.Combine(inside, sub.Name));
        foreach (var file in folder.GetFiles())
        {
            string path = Path.Combine(AppPaths.BundledDir, inside, file.Name);
            bool notice = inside.Length == 0 && file.Name == "NOTICE.md";
            if (Files.ContainsKey(path) && (notice || IsSame(file.FullName, Read(path)))) file.Delete();
        }
        if (!folder.EnumerateFileSystemInfos().Any()) folder.Delete();
    }
}
