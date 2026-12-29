using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Cursors;

internal enum PackKind
{
    Windows,
    Bundled,
    Library,
    User,
    Previous,
    Catalog, // listed in the Community catalog; downloaded the first time it's applied
}

/// <summary>A full cursor scheme. Role order matches the Windows scheme string format.</summary>
internal sealed class CursorPack
{
    public const int RoleCount = 17;

    public const int Arrow = 0, Help = 1, AppStarting = 2, Wait = 3, Crosshair = 4, IBeam = 5, NWPen = 6, No = 7,
        SizeNS = 8, SizeWE = 9, SizeNWSE = 10, SizeNESW = 11, SizeAll = 12, UpArrow = 13, Hand = 14, Pin = 15, Person = 16;

    public static readonly string[] RegistryNames =
    {
        "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No",
        "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Pin", "Person",
    };

    public string Id { get; set; }

    /// <summary>Name written to the registry and shown in Mouse Properties.</summary>
    public string SchemeName { get; set; }

    /// <summary>Name shown in the window.</summary>
    public string Label { get; set; }

    public PackKind Kind { get; set; }

    public string Category { get; set; }

    /// <summary>Position within its category; ties sort by label.</summary>
    public int Order { get; set; }

    /// <summary>When it came into the library.</summary>
    public DateTime Added { get; set; }

    public string Author { get; set; }
    public string License { get; set; }
    public string Url { get; set; }

    /// <summary>Community catalog: downloads on the hosting site, and the id of its picture of the arrow.</summary>
    public int Downloads { get; set; }
    public string CatalogPicture { get; set; }

    private string _searchKey;

    /// <summary>Name, style and author in the form search compares against.</summary>
    public string SearchKey
    {
        get
        {
            if (_searchKey != null) return _searchKey;
            string name = SearchText.Normalize(Label);
            NameInKey = name.Length;
            return _searchKey = name + " " + SearchText.Normalize(Category + " " + Author + " " + SchemeName);
        }
    }

    /// <summary>How many letters of the search key are the name.</summary>
    public int NameInKey { get; private set; }

    /// <summary>Folder that holds the pack's files, when it has one of its own. A built-in pack's may not be there yet (see Bundle).</summary>
    public string Folder { get; set; }

    public bool IsWindowsDefault { get; set; }

    /// <summary>Raw registry values per role (may contain environment variables). Null or empty = not provided.</summary>
    public string[] Values { get; } = new string[RoleCount];

    public static string Expand(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return Environment.ExpandEnvironmentVariables(value.Trim().Trim('"'));
    }

    public string PathFor(int role) => Expand(Values[role]);

    /// <summary>The role's file if it can be read, or null.</summary>
    public string FileFor(int role) => PathFor(role) is string path && Bundle.Has(path) ? path : null;

    public string PreviewPath
    {
        get
        {
            string arrow = FileFor(Arrow);
            if (arrow != null) return arrow;
            for (int i = 0; i < RoleCount; i++)
            {
                string p = FileFor(i);
                if (p != null) return p;
            }
            return null;
        }
    }

    public int AvailableRoleCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < RoleCount; i++)
                if (FileFor(i) != null) n++;
            return n;
        }
    }

    public override string ToString() => Label;
}

internal static class SearchText
{
    /// <summary>Lower case without accents, so "Pokémon" and "pokemon" match.</summary>
    public static string Normalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString();
    }

    public static string[] Words(string query) => Normalize(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
}
