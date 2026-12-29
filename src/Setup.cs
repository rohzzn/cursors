using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace Cursors;

/// <summary>
/// The app's own place on the PC, with its icons and its entry in Windows' list of apps, and how it all goes away
/// again. Everything is in the user's own folders and their own part of the registry, so nobody is asked for permission.
/// </summary>
internal static class Setup
{
    private const string Entry = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Cursors", Site = "https://cursors.rohan.run";

    private static readonly string Home =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Cursors");

    public static readonly string Program = Path.Combine(Home, "Cursors.exe");

    /// <summary>The copy that will be opened from now on: this one, or the one that has just been installed from it.</summary>
    public static string Copy { get; private set; } = Application.ExecutablePath;

    public static bool IsInstalled => IsSame(Copy, Program);

    /// <summary>The version that's installed, or null.</summary>
    public static Version Installed
    {
        get
        {
            try
            {
                return File.Exists(Program) ? Updates.Read(FileVersionInfo.GetVersionInfo(Program).ProductVersion) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>Opens the one that's installed.</summary>
    public static bool Open() => Try(() => Process.Start(Program).Dispose());

    public static bool IsSame(string path, string other) => string.Equals(Path.GetFullPath(path), Path.GetFullPath(other), StringComparison.OrdinalIgnoreCase);

    // ---- In ------------------------------------------------------------------------------------

    /// <summary>Puts this copy in its place, or a newer one in the place of an older one.</summary>
    public static void Install()
    {
        CloseOthers();
        bool had = Directory.Exists(Home);
        try
        {
            Directory.CreateDirectory(Home);
            Replace(Program, Application.ExecutablePath);
        }
        catch
        {
            if (!had) Try(() => Directory.Delete(Home));
            throw;
        }
        Copy = Program;
        Register();
        Shortcuts.Ensure();
    }

    /// <summary>
    /// Puts a program where another one is, or was never. One that's running can't be overwritten but renamed. Only what's
    /// in the file is copied: Windows has already asked about the one from the internet, and would ask about this one too.
    /// </summary>
    public static void Replace(string place, string with)
    {
        string coming = place + ".new", before = place + ".old";
        bool moved = false;
        try
        {
            using (var from = new FileStream(with, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            using (var to = File.Create(coming))
                from.CopyTo(to, 1 << 20);
            File.Delete(before);
            if (File.Exists(place))
            {
                Move(place, before);
                moved = true;
            }
            Move(coming, place);
        }
        catch
        {
            if (moved) Try(() => Move(before, place));
            Try(() => File.Delete(coming));
            throw;
        }
    }

    /// <summary>Renames a file. A virus scanner may be looking at it, which doesn't take long.</summary>
    private static void Move(string file, string name)
    {
        for (int left = 20; ; left--)
        {
            try
            {
                File.Move(file, name);
                return;
            }
            catch (Exception ex) when (left > 0 && ex is IOException or UnauthorizedAccessException && File.Exists(file) && !File.Exists(name))
            {
                Thread.Sleep(50);
            }
        }
    }

    /// <summary>Writes the entry in Windows' list of apps.</summary>
    public static void Register()
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(Entry);
            void Set(string name, object value)
            {
                if (!value.Equals(key.GetValue(name))) key.SetValue(name, value);
            }
            Set("DisplayName", "Cursors");
            Set("DisplayVersion", Updates.Current.ToString());
            Set("DisplayIcon", Program);
            Set("Publisher", "Rohan");
            Set("URLInfoAbout", Site);
            Set("InstallLocation", Home);
            Set("UninstallString", "\"" + Program + "\" --uninstall");
            Set("QuietUninstallString", "\"" + Program + "\" --uninstall --quiet");
            Set("EstimatedSize", (int)(new FileInfo(Program).Length / 1024));
            Set("NoModify", 1);
            Set("NoRepair", 1);
            if (key.GetValue("InstallDate") == null) Set("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
        }
        catch (Exception) { } // it works without one
    }

    // ---- Out -----------------------------------------------------------------------------------

    /// <summary>
    /// Takes everything away that belongs to the app. If one of its sets is on the mouse, the pointers that were there
    /// before it come back. Sets that people have added themselves go to the Recycle Bin.
    /// </summary>
    /// <returns>Whether it's all gone.</returns>
    public static bool Remove()
    {
        CloseOthers();
        return Try(() =>
        {
            // The first thing that doesn't work ends it, and the next try goes on from there.
            if (CursorScheme.ReadCurrent(out _)?.Any(AppPaths.IsOurs) == true)
            {
                var library = PackLibrary.Load();
                CursorScheme.Apply(library.Before, library.WindowsDefault);
            }
            if (Directory.Exists(AppPaths.PacksDir) && Directory.EnumerateFileSystemEntries(AppPaths.PacksDir).Any())
                FileSystem.DeleteDirectory(AppPaths.PacksDir, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            if (Directory.Exists(AppPaths.DataDir)) Directory.Delete(AppPaths.DataDir, true);
            LeaveHome();
            Shortcuts.Remove();
            Registry.CurrentUser.DeleteSubKeyTree(Entry, false);
        });
    }

    /// <summary>
    /// Deletes the program, and its folder if there's nothing else in it. If it's the one that's running, it can't be
    /// deleted but moved, so it goes to Windows' folder for what nobody needs any more.
    /// </summary>
    private static void LeaveHome()
    {
        if (!Directory.Exists(Home)) return;
        Directory.CreateDirectory(Temp);
        Directory.SetCurrentDirectory(Temp); // a folder that somebody is in stays
        if (File.Exists(Program) && IsSame(Application.ExecutablePath, Program)) Move(Program, Path.Combine(Temp, Leftover + Process.GetCurrentProcess().Id + ".exe"));
        foreach (string file in new[] { Program, Program + ".old", Program + ".new", Path.Combine(Home, "update.tmp") }) File.Delete(file);
        if (!Directory.EnumerateFileSystemEntries(Home).Any()) Directory.Delete(Home);
    }

    private const string Leftover = "Cursors-removed-";

    /// <summary>The temporary folder on the disk with the program. Something that's running can't be moved to another disk.</summary>
    private static string Temp => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp");

    /// <summary>Whenever the app starts: after an update there's a new version in the list, after a removal there may be a file left.</summary>
    public static void TidyUp()
    {
        if (IsInstalled) Register();
        Try(() =>
        {
            foreach (string file in Directory.GetFiles(Temp, Leftover + "*.exe")) Try(() => File.Delete(file));
        });
    }

    private static bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // ---- Others that are open ------------------------------------------------------------------

    /// <summary>
    /// The windows of other copies with a title, the one in front first. A browser calls the second download
    /// "Cursors (1).exe", and there may be a folder open that's called Cursors.
    /// </summary>
    public static List<IntPtr> Others(string title)
    {
        using var me = Process.GetCurrentProcess();
        var windows = new List<IntPtr>();
        for (IntPtr window = IntPtr.Zero; (window = Native.FindWindowEx(IntPtr.Zero, window, null, title)) != IntPtr.Zero;)
        {
            Native.GetWindowThreadProcessId(window, out int id);
            Try(() =>
            {
                using var process = Process.GetProcessById(id);
                if (id != me.Id && (process.ProcessName == me.ProcessName || Regex.IsMatch(process.ProcessName, @"^Cursors( ?\(\d+\))?$", RegexOptions.IgnoreCase))) windows.Add(window);
            });
        }
        return windows;
    }

    /// <summary>Closes the app if it's open, the way people do.</summary>
    private static void CloseOthers()
    {
        foreach (IntPtr window in Others("Cursors"))
        {
            Native.GetWindowThreadProcessId(window, out int id);
            Try(() =>
            {
                using var process = Process.GetProcessById(id);
                if (Native.IsWindowEnabled(window) && Native.PostMessage(window, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero)) process.WaitForExit(5000);
            });
        }
    }
}
