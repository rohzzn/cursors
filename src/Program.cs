using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;

namespace Cursors;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool Asked(string what) => Array.Exists(args, arg => arg.Equals("--" + what, StringComparison.OrdinalIgnoreCase) || arg.Equals("/" + what, StringComparison.OrdinalIgnoreCase));

        if (Asked("restore"))
        {
            // Headless escape hatch: Cursors.exe --restore puts the Windows Default pointers back.
            try
            {
                var library = PackLibrary.Load();
                CursorScheme.Apply(library.WindowsDefault, library.WindowsDefault);
                return 0;
            }
            catch (Exception)
            {
                return 1;
            }
        }

        // From Windows' list of apps: --uninstall asks first, and with --quiet it doesn't.
        if (Asked("uninstall") && Asked("quiet")) return Setup.Remove() ? 0 : 1;

        bool updated = args.Length > 1 && args[0] == "--after";
        if (updated) Updates.WaitFor(args[1]); // the version this one has just replaced

        // It's the app in its place on the PC, and wherever it's used from already. Anywhere else it's still in its packet,
        // unless it's asked to be --portable: then it runs from where it is, and there are no icons either.
        var opening = Asked("uninstall") ? Opening.Leaving
            : updated || Asked("portable") || Setup.IsInstalled || Shortcuts.LeadHere ? Opening.App
            : Opening.Packet;
        if (opening == Opening.Packet && Setup.Installed is Version there && there >= Updates.Current && Setup.Open()) return 0;

        if (!IsFirst(opening))
        {
            var others = Setup.Others(MainWindow.TitleFor(opening));
            if (others.Count > 0) Show(others[0]);
            return 0;
        }

        if (opening == Opening.App)
        {
            if (!Asked("portable")) Shortcuts.Ensure();
            ThreadPool.QueueUserWorkItem(_ => Setup.TidyUp());
        }
        Native.AllowDarkMenus();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainWindow(opening));
        return 0;
    }

    private static readonly List<Mutex> Held = new();

    /// <summary>There's only one window of each kind. False if somebody has it open already.</summary>
    public static bool IsFirst(Opening opening)
    {
        Held.Add(new Mutex(true, @"Local\Cursors." + opening + ".SingleInstance", out bool first));
        return first;
    }

    private static void Show(IntPtr window)
    {
        if (Native.IsIconic(window)) Native.ShowWindow(window, 9); // SW_RESTORE
        Native.SetForegroundWindow(window);
    }
}
