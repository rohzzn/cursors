using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Cursors;

/// <summary>A place on the sheet: a set of pointers, or the one where people add their own.</summary>
internal sealed class Card
{
    public CursorPack Pack; // null for the place to add your own
    public string Name;     // in small letters
    public int Index = -1;  // where it is among the ones that are shown, or -1
    public float Turn;      // how far its sticker lies askew, in radians

    public Sticker Cut;     // null until it has been cut out
    public float CutFor;    // the scale it was cut for
    public bool Cutting;
    public bool Fetch;      // its picture has to come from the internet first
    public bool Failed;     // there's no picture of it
    public double ShownAt;  // when it starts to appear

    public float Up, Speed; // how far its corner is up
    public int[] Peeled;    // how it looks then

    public bool IsAdd => Pack == null;
}

/// <summary>
/// The window: a sheet of stickers, one for each set of pointers. This part holds its life from opening to closing,
/// the library behind it, and what happens when something is picked.
/// </summary>
internal sealed partial class MainWindow : Form
{
    private const float LeastWidth = 720, LeastHeight = 520, FirstWidth = 980, FirstHeight = 720;

    private int _dpi;
    private Stamps _stamps; // everything that depends on the scale
    private Pace _pace;
    private readonly bool _calm = !Native.AnimationsOn;
    private readonly Dictionary<string, string> _settings;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTick;
    private Rectangle _normalBounds; // last non-maximized, non-minimized bounds, saved on exit

    private PackLibrary _library;
    private readonly List<Card> _all = new();
    private readonly CursorApplier _applier = new();
    private string _usedId;    // the one on the mouse, as the window shows it
    private string _appliedId; // the one Windows has; different while a community set is still on its way
    private string _wantedId;  // the community set that goes on the mouse as soon as it's here
    private readonly HashSet<string> _onTheirWay = new();

    /// <summary>Pixels per unit of the design. A very large window is drawn larger instead of holding tiny stickers.</summary>
    private float S => _stamps.Scale;

    private float Unit => _dpi / 96f;
    private double Now => _clock.Elapsed.TotalMilliseconds;

    private int Px(float units) => (int)Math.Round(units * S);

    public MainWindow(Opening opening = Opening.App)
    {
        _opening = opening;
        Text = TitleFor(opening);
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Deep;
        ForeColor = Color.White;
        AllowDrop = true;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch { }

        _dpi = DeviceDpi > 0 ? DeviceDpi : 96;
        _stamps = new Stamps(Unit);
        _settings = IniFile.Read(AppPaths.SettingsFile);
        _applier.Completed += OnApplyCompleted;
        InitStrip();
        InitSearch();
        InitPacket();

        if (opening == Opening.App) PackLibrary.SnapshotCurrentOnce();
        ReloadLibrary();
        RestoreWindowBounds();
    }

    // ---- Lifecycle -----------------------------------------------------------------------------

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int dpi = (int)Native.GetDpiForWindow(Handle);
            if (dpi > 0) _dpi = dpi;
        }
        catch (EntryPointNotFoundException) { }

        MinimumSize = new Size((int)(LeastWidth * Unit), (int)(LeastHeight * Unit));
        Native.ApplyFrame(Handle, Native.ToColorRef(Theme.Deep));
        Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
            Native.SWP_FRAMECHANGED | Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        _pace = new Pace(Handle);
        Fit();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        _pace?.Dispose();
        _pace = null;
        base.OnHandleDestroyed(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_packet == null) LookForUpdate();
        else Animate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _applier.WaitIdle(3000);
        if (_opening == Opening.App || _installed != null) SaveSettings();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pace?.Dispose();
            _blink.Dispose();
            _quiet.Dispose();
            _stamps.Dispose();
            _frame?.Dispose();
        }
        DropPointers();
        base.Dispose(disposing);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        TrackNormalBounds();
        if (IsHandleCreated && !Native.IsIconic(Handle)) Fit();
    }

    protected override void OnMove(EventArgs e)
    {
        base.OnMove(e);
        TrackNormalBounds();
    }

    private void TrackNormalBounds()
    {
        if (IsHandleCreated && !Native.IsZoomed(Handle) && !Native.IsIconic(Handle)) _normalBounds = Bounds;
    }

    private void RestoreWindowBounds()
    {
        var area = Screen.PrimaryScreen.WorkingArea;
        int w = Math.Min(area.Width, (int)(FirstWidth * Unit)), h = Math.Min(area.Height, (int)(FirstHeight * Unit));
        var bounds = new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);

        if (_settings.TryGetValue("bounds", out var saved))
        {
            var parts = saved.Split(',');
            if (parts.Length == 4 && parts.All(p => int.TryParse(p, out _)))
            {
                var r = new Rectangle(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]), int.Parse(parts[3]));
                bool visible = Screen.AllScreens.Any(sc =>
                {
                    var overlap = Rectangle.Intersect(sc.WorkingArea, r);
                    return overlap.Width >= 120 && overlap.Height >= 80;
                });
                if (visible && r.Width >= 300 && r.Height >= 240) bounds = r;
            }
        }
        Bounds = _normalBounds = bounds;
        if (_settings.TryGetValue("maximized", out var max) && max == "1") WindowState = FormWindowState.Maximized;
    }

    private void SaveSettings()
    {
        var r = WindowState == FormWindowState.Normal ? Bounds : _normalBounds;
        _settings["bounds"] = $"{r.X},{r.Y},{r.Width},{r.Height}";
        _settings["maximized"] = WindowState == FormWindowState.Maximized ? "1" : "0";
        _settings["selected"] = _appliedId ?? "";
        foreach (string gone in new[] { "filter", "view", "sort", "filters" }) _settings.Remove(gone); // from before 2.0
        IniFile.Write(AppPaths.SettingsFile, _settings);
    }

    private void ChangeDpi(int dpi)
    {
        _dpi = dpi;
        DropPointers();
        if (!IsHandleCreated) return;
        MinimumSize = new Size((int)(LeastWidth * Unit), (int)(LeastHeight * Unit));
        Fit();
    }

    /// <summary>Lays everything out for the size the window has now.</summary>
    private void Fit()
    {
        bool large = ClientSize.Width > 1700 * Unit && ClientSize.Height > 900 * Unit;
        float scale = Unit * (large ? 1.5f : 1);
        int first = FirstInSight();
        if (scale != S)
        {
            _stamps.Dispose();
            _stamps = new Stamps(scale);
            FitSearch();
            foreach (var card in _withCut) LieFlat(card); // they're cut again for the new size, and stay until then
        }
        FitPacket();
        LayOut();
        if (first > 0) _scroll.Snap(Clamp(first / _columns * CellHeight * S, 0, MaxScroll));
        Supply();
        Invalidate();
    }

    /// <summary>Runs something on the window's thread; false if the window is gone.</summary>
    private bool Post(Action action)
    {
        try
        {
            if (IsDisposed || !IsHandleCreated) return false;
            BeginInvoke(action);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    // ---- Library -------------------------------------------------------------------------------

    private void ReloadLibrary()
    {
        var before = _all.ToDictionary(c => c.Pack.Id);
        bool first = _library == null;
        _library = PackLibrary.Load();
        _all.Clear();
        foreach (var pack in _library.Packs)
        {
            if (!before.TryGetValue(pack.Id, out var card))
            {
                card = new Card { Turn = TurnOf(pack.Id) };
                // A community set that has just been downloaded, or removed again, keeps its sticker and its place.
                if (pack.Url != null && before.Values.FirstOrDefault(c => c.Pack.Url == pack.Url) is Card same)
                {
                    card.Turn = same.Turn;
                    card.Index = same.Index;
                    card.Cut = same.Cut;
                    if (card.Cut != null) _withCut.Add(card);
                }
            }
            card.Pack = pack;
            card.Name = pack.Label.ToLowerInvariant();
            _all.Add(card);
        }
        foreach (var card in _all) before.Remove(card.Pack.Id);
        _withCut.RemoveWhere(c => before.ContainsValue(c));

        if (first || CardOf(_usedId) == null)
            _usedId = _appliedId = CursorScheme.FindActive(_library.Packs, _library.WindowsDefault,
                _usedId ?? (_settings.TryGetValue("selected", out var saved) ? saved : null))?.Id;
        _firstId ??= _usedId;
        PutInOrder();
        if (first && _opening == Opening.App && UsedCard()?.Pack is CursorPack used && IsMine(used)) _view = View.Mine;
        Fill(again: !first);
        if (!first) PointAtMouse();
    }

    private Card CardOf(string id) => id == null ? null : _all.Find(c => c.Pack.Id == id);

    private Card UsedCard() => CardOf(_usedId);

    private bool IsUsed(Card card) => !card.IsAdd && card.Pack.Id == _usedId;

    // ---- Taking one ----------------------------------------------------------------------------

    private void Take(Card card)
    {
        if (card.IsAdd)
        {
            ShowAddMenu(card);
            return;
        }
        if (IsUsed(card)) return;
        Fly(card, UsedCard());
        _usedId = card.Pack.Id;
        if (card.Pack.Kind == PackKind.Catalog) Download(card.Pack);
        else Apply(card.Pack);
        ShowPointer();
        Supply();
    }

    private void Apply(CursorPack pack)
    {
        _wantedId = null;
        _appliedId = pack.Id;
        _applier.Request(pack, _library.WindowsDefault);
    }

    /// <summary>Gets a community set from its site. It goes on the mouse if nothing else has been taken by then.</summary>
    private void Download(CursorPack entry)
    {
        _wantedId = entry.Id;
        if (!_onTheirWay.Add(entry.Id)) return;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            var result = LinkImport.Import(entry.Url, entry.Author);
            Post(() => OnDownloaded(entry, result));
        });
    }

    private void OnDownloaded(CursorPack entry, LinkImportResult result)
    {
        _onTheirWay.Remove(entry.Id);
        bool wanted = _wantedId == entry.Id;
        string id = result.Import?.AddedIds.FirstOrDefault() ?? result.Import?.ExistingIds.FirstOrDefault();
        if (id == null)
        {
            if (!wanted) return;
            // It goes back to its place, and the one before comes back to the mouse.
            _wantedId = null;
            Fly(CardOf(_appliedId), CardOf(entry.Id));
            _usedId = _appliedId;
            ShowPointer();
            string name = entry.Label.ToLowerInvariant();
            Say(result.Error == null ? $"there are no pointers in \u201C{name}\u201D"
                : result.Error == LinkImport.NotFound ? $"\u201C{name}\u201D isn't there any more"
                : result.Error);
            return;
        }
        if (wanted) _usedId = id;
        ReloadLibrary();
        if (wanted && CardOf(id) is Card card) Apply(card.Pack);
    }

    private void OnApplyCompleted(CursorPack pack, Exception error)
    {
        Post(() =>
        {
            ShowPointer();
            if (error != null) Say($"couldn't put \u201C{pack.Label.ToLowerInvariant()}\u201D on your mouse");
        });
    }

    /// <summary>Keeps the window honest when the pointer is changed elsewhere, such as in Windows' settings.</summary>
    private void RefreshFromWindows()
    {
        if (!_applier.WaitIdle(0) || _wantedId != null) return;
        string id = CursorScheme.FindActive(_library.Packs, _library.WindowsDefault, _usedId)?.Id;
        if (id == _usedId) return;
        _usedId = _appliedId = id;
        Supply();
        Invalidate();
    }

    // ---- Adding and removing -------------------------------------------------------------------

    private void BrowseForPacks()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "add your own",
            Filter = "pointers (*.zip, *.inf, *.cur, *.ani)|*.zip;*.inf;*.cur;*.ani|all files (*.*)|*.*",
            Multiselect = true,
            RestoreDirectory = true,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) ImportAsync(dialog.FileNames);
    }

    private void ImportAsync(string[] paths)
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            ImportResult result;
            try
            {
                result = PackLibrary.Import(paths);
            }
            catch
            {
                result = new ImportResult();
            }
            Post(() => OnImported(result));
        });
    }

    private void OnImported(ImportResult result)
    {
        string id = result.AddedIds.FirstOrDefault() ?? result.ExistingIds.FirstOrDefault();
        if (id == null)
        {
            Say("there are no pointers in there");
            return;
        }
        ReloadLibrary();
        Open(View.Mine);
        if (CardOf(id) is Card card) ScrollIntoView(card.Index);
        if (result.AddedIds.Count == 0) Say("you already have that one");
    }

    private void ShowContextMenu(Card card, Point screen)
    {
        var pack = card.Pack;
        string folder = pack.Folder ?? (pack.PreviewPath is string p ? Path.GetDirectoryName(p) : null);
        bool hasFolder = pack.Kind == PackKind.Bundled || folder != null && Directory.Exists(folder);
        bool hasUrl = Uri.TryCreate(pack.Url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
        string credit = string.Join(" \u00B7 ", new[] { pack.Author, pack.License, pack.Downloads > 0 ? CommunityCatalog.FormatDownloads(pack.Downloads) : null }.Where(x => !string.IsNullOrWhiteSpace(x)));

        IntPtr menu = Native.CreatePopupMenu();
        try
        {
            void Add(int id, string text, bool there = true) => Native.AppendMenu(menu, Native.MF_STRING | (there ? 0 : Native.MF_GRAYED), (UIntPtr)id, text);
            void Line() => Native.AppendMenu(menu, Native.MF_SEPARATOR, UIntPtr.Zero, null);
            Add(1, "use it", !IsUsed(card));
            if (hasUrl) Add(4, "open its page");
            if (hasFolder) Add(2, "open the folder");
            if (pack.Kind == PackKind.Library)
            {
                Line();
                Add(3, "remove");
            }
            if (credit.Length > 0)
            {
                Line();
                Add(0, credit.Replace("&", "&&"), there: false);
            }
            switch (Track(menu, screen))
            {
                case 1:
                    Take(card);
                    break;
                case 2:
                    OpenFolder(pack, folder);
                    break;
                case 3:
                    RemovePack(pack);
                    break;
                case 4:
                    Process.Start(uri.AbsoluteUri);
                    break;
            }
        }
        finally
        {
            Native.DestroyMenu(menu);
        }
    }

    private void OpenFolder(CursorPack pack, string folder)
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                PackLibrary.Install(pack); // a built-in one may only be inside the exe so far
                Process.Start("explorer.exe", "\"" + folder + "\"");
            }
            catch (Exception)
            {
                Post(() => Say("couldn't open its folder"));
            }
        });
    }

    /// <summary>Shows a menu and gives back what was picked, or 0.</summary>
    private int Track(IntPtr menu, Point screen)
    {
        // A menu only goes away reliably (click outside, Escape) when its owner is the foreground window.
        Native.SetForegroundWindow(Handle);
        return Native.TrackPopupMenuEx(menu, Native.TPM_RETURNCMD | Native.TPM_RIGHTBUTTON, screen.X, screen.Y, Handle, IntPtr.Zero);
    }

    private void RemovePack(CursorPack pack)
    {
        if (pack.Id == _appliedId)
        {
            // Another one first, so Windows isn't left pointing at files in the Recycle Bin.
            if (CardOf(_library.WindowsDefault.Id) is Card plain) Take(plain);
            _applier.WaitIdle(3000);
        }
        ForgetPointer(pack.Id);
        try
        {
            PackLibrary.Remove(pack);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            Say($"couldn't remove \u201C{pack.Label.ToLowerInvariant()}\u201D");
            return;
        }
        ReloadLibrary();
    }

    // ---- Time ----------------------------------------------------------------------------------

    /// <summary>Something is going to move: from now on there's a step for every picture the screen shows.</summary>
    private void Animate()
    {
        if (_pace == null || _pace.Running) return;
        _lastTick = Now;
        _pace.Start();
    }

    private void Tick()
    {
        double now = Now;
        float dt = (float)Math.Min(50, Math.Max(0.5, now - _lastTick));
        _lastTick = now;
        bool busy = StepScroll(dt);
        busy |= StepStickers(now, dt);
        busy |= StepFlights(now);
        busy |= StepPacket(now, dt);
        busy |= StepStrip(dt);
        busy |= StepMessage(now, dt);
        if (!busy) _pace.Stop();
        Update();
    }

    /// <summary>One step of something that fades or glides; at once when nothing is to move.</summary>
    private bool Step(ref Smooth value, float dt, float tau, float close = 0.002f)
    {
        if (!_calm) return value.Step(dt, tau, close);
        if (value.Value == value.Target) return false;
        value.Snap(value.Target);
        return true;
    }

    private static float Clamp(float v, float least, float most) => v < least ? least : v > most ? most : v;
}
