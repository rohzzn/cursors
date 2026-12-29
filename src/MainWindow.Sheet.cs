using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Cursors;

/// <summary>What lies on the sheet and in what order, and where each sticker has its place.</summary>
internal sealed partial class MainWindow
{
    private enum View
    {
        BuiltIn,
        Community,
        Mine,
    }

    private const float SheetTop = 58, SheetSide = 16, SheetBottom = 20, CellWidth = 136, CellHeight = 136, StickerMiddle = 0.46f;

    /// <summary>The built-in packs by their folder names, the colourful ones first. Any others come after them.</summary>
    private static readonly string[] Colourful =
    {
        "banana", "neon-magenta", "bibata-bee", "catppuccin-mauve", "bibata-modern-amber", "fuchsia", "kenney-toon", "bibata-turquoise",
        "googledot-blue", "bibata-rainbow-modern", "kenney-adventure", "neon-cyan", "catppuccin-latte-pink", "banana-blue", "xcursor-pro-red",
        "retrosmart-win", "bibata-dodgerblue", "lyra", "neon-lime", "kenney-pixel", "bibata-pink", "future", "comix-blue", "fuchsia-pop",
        "macos", "bibata-zebra", "kenney-scifi", "catppuccin-mocha", "bibata-tinted", "retrosmart-terminal", "googledot-black", "phinger-light",
        "nordzy", "bibata-original-ice", "whitesur", "bibata-rainbow-original", "comix-white", "bibata-modern-classic", "hackneyed",
        "bibata-ghost", "xcursor-pro-light", "retrosmart-mac", "nordzy-white", "googledot-white", "bibata-modern-ice", "macos-white",
        "capitaine", "phinger-dark", "breezex-light", "bibata-spirit", "xcursor-pro-dark", "aosp", "bibata-original-classic", "notwaita-white",
        "vimix", "comix-black", "breezex-black", "hackneyed-dark", "notwaita-black", "modern-inverted",
    };

    private readonly Card _add = new() { Name = Ui.Add };
    private List<Card> _builtIn = new(), _community = new(), _mine = new();
    private readonly List<Card> _shown = new();
    private View _view;
    private string _firstId; // the one that was on the mouse when the window opened; it keeps its place near the start
    private int _columns = 1;
    private float _cellWidth = CellWidth;
    private Smooth _scroll;

    /// <summary>How far the sheet has been scrolled, in whole pixels so that everything on it moves alike.</summary>
    private int Scrolled => (int)Math.Round(_scroll.Value);

    private int Rows => (_shown.Count + _columns - 1) / _columns;
    private float MaxScroll => Math.Max(0, (SheetTop + SheetBottom + Rows * CellHeight) * S - ClientSize.Height);

    private static bool IsMine(CursorPack pack) => pack.Kind is PackKind.Library or PackKind.User or PackKind.Previous;

    // ---- Order ---------------------------------------------------------------------------------

    /// <summary>
    /// Built in: Windows' own, the one in use, then the colourful ones. Mine: the one in use, then the newest. The
    /// community's are in the order of the catalog, which is by downloads.
    /// </summary>
    private void PutInOrder()
    {
        int Rank(CursorPack pack)
        {
            if (pack.Kind == PackKind.Windows) return -2;
            if (pack.Id == _firstId) return -1;
            int i = Array.IndexOf(Colourful, pack.Id.Substring(pack.Id.IndexOf(':') + 1));
            return i >= 0 ? i : Colourful.Length;
        }

        _builtIn = _all.Where(c => c.Pack.Kind is PackKind.Windows or PackKind.Bundled).OrderBy(c => Rank(c.Pack)).ToList();
        _community = _all.Where(c => c.Pack.Category == CommunityCatalog.Category).OrderBy(c => c.Pack.Order).ToList();
        _mine = _all.Where(c => IsMine(c.Pack)).OrderByDescending(c => c.Pack.Id == _firstId)
            .ThenByDescending(c => c.Pack.Kind == PackKind.Library).ThenByDescending(c => c.Pack.Added).ToList();
        _mine.Insert(0, _add);
    }

    private void Open(View view)
    {
        _view = view;
        _byKeyboard = false;
        _focus = -1;
        foreach (var card in _community) card.Failed = false; // maybe there's a connection again
        if (_search.TextLength > 0) _search.Clear(); // fills the sheet too
        else Fill();
        _scroll.Snap(0);
        Supply();
        PointAtMouse();
    }

    /// <summary>Puts on the sheet what belongs there now: one of the three pages, or what was searched for in all of them.</summary>
    private void Fill(bool again = false)
    {
        IEnumerable<Card> page = _view == View.Community ? _community : _view == View.Mine ? _mine : _builtIn;
        if (_queryWords.Length > 0)
        {
            page = Found(_builtIn).Concat(Found(_mine)).Concat(Found(_community));
            // What has been found stays where it is when one of them has just been downloaded.
            if (again) page = _all.Where(c => c.Index >= 0).OrderBy(c => c.Index).Concat(page);
        }
        page = page.ToList();
        foreach (var card in _shown.Concat(page)) card.Index = -1;
        _shown.Clear();
        foreach (var card in page)
        {
            if (card.Index >= 0) continue; // a downloaded community set is among mine too
            card.Index = _shown.Count;
            _shown.Add(card);
        }
        _focus = Math.Min(_focus, _shown.Count - 1);
        _pointed = null;
        LayOut();
        Supply();
        Invalidate();
    }

    // ---- Places --------------------------------------------------------------------------------

    private void LayOut()
    {
        float room = ClientSize.Width - 2 * SheetSide * S;
        _columns = Math.Max(1, (int)(room / (CellWidth * S)));
        _cellWidth = room / _columns;
        LayOutStrip();
        LayOutPacket();
        _scroll.Target = Clamp(_scroll.Target, 0, MaxScroll);
        _scroll.Value = Clamp(_scroll.Value, 0, MaxScroll);
    }

    /// <summary>A sticker's place in the window.</summary>
    private RectangleF Cell(int index) =>
        new(SheetSide * S + index % _columns * _cellWidth, (SheetTop + index / _columns * CellHeight) * S - Scrolled, _cellWidth, CellHeight * S);

    private PointF Middle(int index)
    {
        var cell = Cell(index);
        return new PointF(cell.X + cell.Width / 2, cell.Y + cell.Height * StickerMiddle);
    }

    private int IndexAt(Point p)
    {
        int column = (int)Math.Floor((p.X - SheetSide * S) / _cellWidth), row = (int)Math.Floor((p.Y + Scrolled - SheetTop * S) / (CellHeight * S));
        int index = row * _columns + column;
        return column < 0 || column >= _columns || row < 0 || index >= _shown.Count || p.Y < StripPx ? -1 : index;
    }

    /// <summary>The ones in the window, with a margin above and below in rows.</summary>
    private void InSight(int margin, out int first, out int last)
    {
        float tall = CellHeight * S;
        int top = (int)Math.Floor((Scrolled - SheetTop * S) / tall) - margin, bottom = (int)Math.Floor((Scrolled + ClientSize.Height - SheetTop * S) / tall) + margin;
        first = Math.Max(0, top) * _columns;
        last = Math.Min(_shown.Count, (bottom + 1) * _columns) - 1;
    }

    /// <summary>The first sticker of the topmost whole row, or 0 at the start of the sheet.</summary>
    private int FirstInSight() => Scrolled == 0 ? 0 : (int)Math.Ceiling(Scrolled / (CellHeight * S)) * _columns;

    private void ScrollIntoView(int index)
    {
        if (index < 0) return;
        float top = index / _columns * CellHeight * S, bottom = (SheetTop + SheetBottom + (index / _columns + 1) * CellHeight) * S - ClientSize.Height;
        ScrollTo(top < _scroll.Target ? top : Math.Max(_scroll.Target, bottom));
    }

    private void ScrollTo(float target)
    {
        _scroll.Target = Clamp(target, 0, MaxScroll);
        Animate();
    }

    private bool StepScroll(float dt)
    {
        if (!Step(ref _scroll, dt, 60, 0.4f)) return false;
        Supply();
        PointAtMouse();
        Invalidate();
        return true;
    }
}
