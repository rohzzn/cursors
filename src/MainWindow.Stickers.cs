using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Threading;

namespace Cursors;

/// <summary>
/// The stickers: having them cut out in time, the corner that comes up, the flights between the sheet and the mouse,
/// and the pointer that's on the mouse while it's over one of them.
/// </summary>
internal sealed partial class MainWindow
{
    private const float PointerInSticker = 79, WholeSticker = 93, PeeledUp = 0.17f;
    private const int Fetchers = 4, MostCut = 260, MostPointers = 40;
    private static readonly int Cutters = Math.Max(2, Math.Min(8, Environment.ProcessorCount - 2));

    private readonly HashSet<Card> _withCut = new();
    private readonly List<Card> _moving = new(); // the ones that are appearing or have a corner up
    private int _cutting, _fetching;
    private double _opened = -1; // when the first ones could be seen
    private Card _pointed; // the one under the mouse

    /// <summary>Every sticker lies a little askew, always the same way.</summary>
    private static float TurnOf(string id)
    {
        uint hash = 2166136261;
        foreach (char c in id) hash = (hash ^ c) * 16777619;
        return ((hash ^ hash >> 15) % 17 / 16f - 0.5f) * 0.3f;
    }

    // ---- Cutting them out ----------------------------------------------------------------------

    /// <summary>Has the ones in the window cut out first, then those just above and below it.</summary>
    private void Supply()
    {
        if (!IsHandleCreated || ClientSize.Height == 0 || _opening == Opening.Leaving) return;
        if (_pointed != null) Order(_pointed);
        InSight(0, out int first, out int last);
        for (int i = first; i <= last; i++) Order(_shown[i]);
        for (int i = 1, more = last - first + 1; i <= more && _cutting + _fetching < Cutters + Fetchers; i++)
        {
            if (last + i < _shown.Count) Order(_shown[last + i]);
            if (first - i >= 0) Order(_shown[first - i]);
        }
    }

    private void Order(Card card)
    {
        if (card.IsAdd || card.Cutting || card.Failed) return;
        // The ones that move are cut with everything it takes.
        bool all = _packet != null || card == _pointed || IsUsed(card) || card.Cut?.Front != null || _byKeyboard && card.Index == _focus;
        if (card.Cut != null && card.CutFor == S && (!all || card.Cut.Front != null)) return;
        bool fetch = card.Fetch;
        if (fetch ? _fetching >= Fetchers : _cutting >= Cutters) return;
        if (fetch) _fetching++;
        else _cutting++;
        card.Cutting = true;

        var pack = card.Pack;
        float scale = S, turn = card.Turn;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            Sticker cut = null;
            bool missing = false;
            try
            {
                PointerPicture picture;
                if (pack.Kind == PackKind.Catalog)
                {
                    string file = fetch ? CommunityCatalog.FetchImage(pack.CatalogPicture) : CommunityCatalog.CachedImage(pack.CatalogPicture);
                    missing = file == null && !fetch;
                    if (file == null) picture = null;
                    else
                    {
                        picture = CursorDecoder.ReadImage(file, out var pointer, out var point);
                        pointer?.Dispose();
                    }
                }
                else
                {
                    // What comes with the app or with Windows was drawn smoothly, even where the only picture is a small one.
                    // Windows' own arrow has a hair-thin line round it in the largest size, so that one's from a smaller size.
                    picture = CursorDecoder.Read(pack.PreviewPath, PointerInSticker * scale, pack.Kind == PackKind.Windows ? 1.2f : 2, smooth: !IsMine(pack));
                }
                if (picture != null) cut = Sticker.Cut(picture, scale, turn, all);
            }
            catch (Exception) { }
            Post(() => OnCut(card, cut, scale, fetch, missing));
        });
    }

    private void OnCut(Card card, Sticker cut, float scale, bool fetched, bool missing)
    {
        if (fetched) _fetching--;
        else _cutting--;
        card.Cutting = false;
        if (missing) card.Fetch = true;
        else if (cut == null) card.Failed = true;
        else
        {
            card.Fetch = false;
            if (card.Cut == null && !IsPacked)
            {
                // The first windowful comes in one after the other, everything further down at once.
                double now = Now;
                if (_opened < 0) _opened = now;
                InSight(0, out int first, out int last);
                card.ShownAt = first == 0 && card.Index <= last ? Math.Max(now, _opened + 12.5 * card.Index) : now;
                if (!_calm) SetMoving(card);
            }
            else if (card.Cut != null && card.CutFor != scale) Invalidate(); // the one before may have been larger than its place is now
            card.Cut = cut;
            card.CutFor = scale;
            LieFlat(card);
            _withCut.Add(card);
            if (_withCut.Count > MostCut) Trim();
        }
        if (card.Index >= 0 && !IsPacked) InvalidateCard(card);
        if (card == _pointed) SetMoving(card); // its corner can come up now
        Supply();
    }

    /// <summary>Lets go of stickers far from the window; there can be thousands.</summary>
    private void Trim()
    {
        InSight(0, out int first, out int last);
        int near = 2 * (last - first + 1);
        foreach (var card in _withCut.Where(c => (c.Index < first - near || c.Index > last + near) && !IsAway(c)).ToList())
        {
            _withCut.Remove(card);
            _moving.Remove(card);
            LieFlat(card);
            card.Cut = null;
        }
    }

    private static void LieFlat(Card card)
    {
        card.Up = card.Speed = 0;
        card.Peeled = null;
    }

    private void SetMoving(Card card)
    {
        if (!_moving.Contains(card)) _moving.Add(card);
        Animate();
    }

    private const double AppearFor = 260;

    /// <summary>How much of a new sticker can be seen already.</summary>
    private float Appeared(Card card, double now) => _calm ? 1 : Clamp((float)((now - card.ShownAt) / AppearFor), 0, 1);

    private void InvalidateCard(Card card)
    {
        if (card.Index < 0) return;
        var place = Rectangle.Round(Cell(card.Index));
        if (HasName(card)) place = Rectangle.Union(place, NamePlace(card, out _));
        place.Inflate(Px(12), Px(12));
        Invalidate(place);
    }

    // ---- The corner that comes up --------------------------------------------------------------

    private void PointAt(Card card)
    {
        var before = _pointed;
        if (card == before) return;
        if (before != null) InvalidateCard(before);
        _pointed = card;
        foreach (var one in new[] { before, card })
        {
            if (one == null) continue;
            InvalidateCard(one);
            SetMoving(one);
        }
        Supply();
        ShowPointer();
    }

    private bool StepStickers(double now, float dt)
    {
        bool busy = false;
        for (int i = _moving.Count - 1; i >= 0; i--)
        {
            var card = _moving[i];
            bool appearing = card.Cut != null && Appeared(card, now) < 1;
            float want = card == _pointed && !IsAway(card) && card.Cut?.Front != null && !appearing ? PeeledUp : 0;
            bool still = Math.Abs(card.Up - want) < 0.001f && Math.Abs(card.Speed) < 0.01f;
            if (!still && _calm)
            {
                card.Up = want;
                card.Speed = 0;
            }
            // A spring, in steps so small that it can't jump.
            for (float left = dt / 1000; !still && !_calm && left > 0; left -= 0.004f)
            {
                float t = Math.Min(left, 0.004f);
                card.Speed += ((want - card.Up) * 260 - card.Speed * 24) * t;
                card.Up = Math.Max(0, card.Up + card.Speed * t);
            }
            if (still && card.Up != want) card.Up = want;
            if (!still || appearing) InvalidateCard(card);

            if (card.Up > 0.004f && card.Cut?.Front != null)
            {
                if (!still || card.Peeled == null) card.Cut.Peel(card.Up, ref card.Peeled);
            }
            else if (card.Peeled != null)
            {
                card.Peeled = null;
                card.Cut?.Settle();
                InvalidateCard(card);
            }

            if (!still || appearing)
            {
                busy = true;
                continue;
            }
            _moving.RemoveAt(i);
            InvalidateCard(card); // the last step
        }
        return busy;
    }

    // ---- Between the sheet and the mouse -------------------------------------------------------

    private sealed class Flight
    {
        public Card Card;
        public Sticker Cut;
        public bool Home; // back to its place, instead of to the mouse
        public double Start, Long;
        public PointF From, To;
        public Layer Now;
    }

    private readonly List<Flight> _flights = new();

    /// <summary>It isn't in its place on the sheet: it's on the mouse, or on its way.</summary>
    private bool IsAway(Card card) => IsUsed(card) || _flights.Any(f => f.Card == card);

    /// <summary>One sticker flies to the mouse and gets as small as a pointer; the one before goes back to its place.</summary>
    private void Fly(Card taken, Card before)
    {
        foreach (var flight in _flights)
        {
            Invalidate(flight.Now.Bounds);
            InvalidateCard(flight.Card);
        }
        _flights.Clear();
        foreach (var card in new[] { taken, before })
        {
            if (card == null) continue;
            LieFlat(card);
            InvalidateCard(card);
        }
        if (_calm || !IsHandleCreated) return;

        var mouse = PointToClient(MousePosition);
        var hand = new PointF(Clamp(mouse.X, 0, ClientSize.Width) + 10 * Unit, Clamp(mouse.Y, 0, ClientSize.Height) + 12 * Unit);
        if (taken?.Cut?.Front != null && InWindow(taken))
            _flights.Add(new Flight { Card = taken, Cut = taken.Cut, Start = Now, Long = 340, From = Middle(taken.Index), To = hand });
        if (before?.Cut?.Front != null && InWindow(before))
            _flights.Add(new Flight { Card = before, Cut = before.Cut, Home = true, Start = Now + 40, Long = 420, From = hand });
        Animate();
    }

    private bool InWindow(Card card) => card.Index >= 0 && Cell(card.Index) is var cell && cell.Bottom > StripPx && cell.Top < ClientSize.Height;

    private bool StepFlights(double now)
    {
        if (_flights.Count == 0) return false;
        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            var flight = _flights[i];
            if (flight.Now.Opacity > 0) Invalidate(flight.Now.Bounds);
            float share = Clamp((float)((now - flight.Start) / flight.Long), 0, 1);
            if (share >= 1 || flight.Card.Index < 0)
            {
                _flights.RemoveAt(i);
                flight.Cut.Settle();
                InvalidateCard(flight.Card);
                continue;
            }
            float along = share * share * (3 - 2 * share), arc = (float)Math.Sin(share * Math.PI), small = 32 * Unit / (WholeSticker * S);
            var to = flight.Home ? Middle(flight.Card.Index) : flight.To; // its place moves with the sheet
            float x = Pictures.Between(flight.From.X, to.X, along), y = Pictures.Between(flight.From.Y, to.Y, along) - arc * 26 * S;
            float size = flight.Home ? Pictures.Between(small, 1, along) : Pictures.Between(1, small, along);
            float turned = (flight.Home ? 0 : -flight.Cut.Turn * along) - arc * 0.22f;
            flight.Now = flight.Cut.Flying(x, y, size, turned, (12 * arc + 2) * S);
            Invalidate(flight.Now.Bounds);
        }
        return true;
    }

    // ---- Trying one by pointing at it ----------------------------------------------------------

    private readonly Dictionary<string, IntPtr> _pointers = new(); // by pack; zero while it's being read, or if it can't be
    private readonly List<string> _pointerAges = new(); // the oldest first

    /// <summary>Puts the pointer on the mouse that belongs there: of the sticker under it, or of the set that's on its way.</summary>
    private void ShowPointer()
    {
        if (IsHandleCreated && ClientRectangle.Contains(PointToClient(MousePosition)) && Native.WindowUnder(MousePosition) == Handle) Native.SetCursor(PointerNow());
    }

    private IntPtr PointerNow()
    {
        if (_overField) return Native.LoadCursor(IntPtr.Zero, (IntPtr)Native.IDC_IBEAM);
        var card = _pointed ?? (_wantedId != null ? UsedCard() : null);
        IntPtr pointer = card == null || card.IsAdd ? IntPtr.Zero : PointerOf(card);
        return pointer != IntPtr.Zero ? pointer : Native.LoadCursor(IntPtr.Zero, (IntPtr)Native.IDC_ARROW);
    }

    private IntPtr PointerOf(Card card)
    {
        var pack = card.Pack;
        if (_pointers.TryGetValue(pack.Id, out var pointer))
        {
            _pointerAges.Remove(pack.Id);
            _pointerAges.Add(pack.Id);
            return pointer;
        }
        if (pack.Kind == PackKind.Catalog && (card.Cut == null || card.Fetch)) return IntPtr.Zero; // its picture isn't here yet

        _pointers[pack.Id] = IntPtr.Zero;
        _pointerAges.Add(pack.Id);
        float unit = Unit;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            IntPtr read = IntPtr.Zero;
            try
            {
                read = ReadPointer(pack, unit);
            }
            catch (Exception) { }
            if (read == IntPtr.Zero) return;
            bool kept = Post(() =>
            {
                if (!_pointers.ContainsKey(pack.Id) || unit != Unit)
                {
                    Native.DestroyCursor(read);
                    return;
                }
                _pointers[pack.Id] = read;
                ShowPointer();
                while (_pointerAges.Count > MostPointers) ForgetPointer(_pointerAges[0]);
            });
            if (!kept) Native.DestroyCursor(read);
        });
        return IntPtr.Zero;
    }

    /// <summary>The real thing, as large as Windows shows its pointers, and moving if it's one that moves.</summary>
    private static IntPtr ReadPointer(CursorPack pack, float unit)
    {
        int size = (int)Math.Round(CursorScheme.PointerSize * unit);
        if (pack.Kind != PackKind.Catalog)
        {
            if (pack.FileFor(CursorPack.Arrow) is not string file) return IntPtr.Zero;
            Bundle.Unpack(file);
            return Native.LoadImage(IntPtr.Zero, file, Native.IMAGE_CURSOR, size, size, Native.LR_LOADFROMFILE);
        }

        // Not downloaded yet, so from the picture its site has of it.
        if (CommunityCatalog.CachedImage(pack.CatalogPicture) is not string image || CursorDecoder.ReadImage(image, out var dots, out var hotspot) == null) return IntPtr.Zero;
        using (dots)
        using (var paper = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(paper))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = size % dots.Width == 0 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(dots, new Rectangle(0, 0, size, size), new Rectangle(0, 0, dots.Width, dots.Height), GraphicsUnit.Pixel);
            }
            IntPtr icon = paper.GetHicon();
            if (!Native.GetIconInfo(icon, out var info)) return IntPtr.Zero;
            info.fIcon = false;
            info.xHotspot = hotspot.X * size / dots.Width;
            info.yHotspot = hotspot.Y * size / dots.Height;
            IntPtr pointer = Native.CreateIconIndirect(ref info);
            Native.DeleteObject(info.hbmColor);
            Native.DeleteObject(info.hbmMask);
            Native.DestroyIcon(icon);
            return pointer;
        }
    }

    private void ForgetPointer(string id)
    {
        if (!_pointers.TryGetValue(id, out var pointer)) return;
        _pointers.Remove(id);
        _pointerAges.Remove(id);
        if (pointer == IntPtr.Zero) return;
        if (Native.GetCursor() == pointer) Native.SetCursor(Native.LoadCursor(IntPtr.Zero, (IntPtr)Native.IDC_ARROW));
        Native.DestroyCursor(pointer);
    }

    private void DropPointers()
    {
        foreach (string id in _pointerAges.ToList()) ForgetPointer(id);
    }
}
