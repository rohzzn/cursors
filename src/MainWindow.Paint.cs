using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Cursors;

/// <summary>
/// Draws the window. Everything in it is a small picture that's made once; what's needed is laid over the rings, by
/// several processor cores when it's a lot, so even the whole window takes only a few milliseconds.
/// </summary>
internal sealed partial class MainWindow
{
    private const float RingWidth = 74, RingX = 18, RingY = 1.06f, RingTravel = 1600, Veil = 64, VeilSolid = 0.72f, NameHeight = 24, NamePadding = 9, LongestName = 300;

    private Frame _frame;
    private readonly List<Layer> _onSheet = new(), _onTop = new();
    private Rectangle _part; // of the window, being drawn now
    private double _ringMiddle, _ringsLeftOut;
    private float _veil;

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var window = ClientRectangle;
        _part = Rectangle.Intersect(e.ClipRectangle, window);
        if (_part.Width <= 0 || _part.Height <= 0) return;
        // A little larger than needed, so that pulling at the window's edge doesn't take a new one every time.
        int w = (window.Width + 255) & ~255, h = (window.Height + 255) & ~255;
        if (_frame == null || _frame.Width != w || _frame.Height != h)
        {
            _frame?.Dispose();
            _frame = null;
            _frame = new Frame(w, h);
        }

        _onSheet.Clear();
        _onTop.Clear();
        if (!IsPacked) PutSheet();
        PutPacket();
        PutStrip();
        if (_packet == null) PutBar();
        PutMessage();
        if (_outline.Pixels != null) Put(_onTop, _outline);
        foreach (var flight in _flights)
            Put(_onTop, flight.Now);

        // The rings move with the sheet. Their middle slows down on the way up, though, or the community's many rows would
        // only have straight lines behind them.
        double travel = RingTravel * S, moved = travel * (1 - Math.Exp(-Scrolled / travel));
        _ringMiddle = window.Height * RingY - moved;
        _ringsLeftOut = Scrolled - moved;
        _veil = Math.Min(1, Scrolled / (30 * S));
        // More parts than cores, because there's more to do in some of them.
        int bands = Math.Min(3 * Environment.ProcessorCount, 1 + _part.Width * _part.Height / 50000);
        if (bands == 1) DrawBand(_part);
        else
        {
            Parallel.For(0, bands, i =>
            {
                int top = _part.Top + _part.Height * i / bands, bottom = _part.Top + _part.Height * (i + 1) / bands;
                DrawBand(new Rectangle(_part.X, top, _part.Width, bottom - top));
            });
        }
        _frame.Show(e.Graphics, _part);
    }

    private unsafe void DrawBand(Rectangle band)
    {
        double x = RingX * S, wide = RingWidth * S;
        for (int y = band.Top; y < band.Bottom; y++) Rings.Row(_frame.Bits + y * _frame.Width, y, band.Left, band.Right, x, _ringMiddle, wide, _ringsLeftOut);
        foreach (var layer in _onSheet) layer.Draw(_frame, band);

        // Stickers go under the words and out of sight, so that the words can always be read.
        float end = Veil * S;
        if (_veil > 0 && band.Top < end)
        {
            uint* rings = stackalloc uint[band.Right];
            for (int y = band.Top; y < band.Bottom && y < end; y++)
            {
                float share = _veil * Pictures.Share((end - y) / (end * (1 - VeilSolid)));
                Rings.Row(rings, y, band.Left, band.Right, x, _ringMiddle, wide, _ringsLeftOut);
                uint* row = _frame.Bits + y * _frame.Width;
                for (int i = band.Left; i < band.Right; i++) row[i] = share >= 1 ? rings[i] : Rings.Mix(row[i], rings[i], share);
            }
        }
        foreach (var layer in _onTop) layer.Draw(_frame, band);
    }

    private void Put(List<Layer> where, Layer layer)
    {
        if (layer.Opacity > 0 && layer.Bounds.IntersectsWith(_part)) where.Add(layer);
    }

    // ---- The sheet -----------------------------------------------------------------------------

    private void PutSheet()
    {
        double now = Now;
        InSight(0, out int first, out int last);
        for (int i = first; i <= last; i++)
        {
            int from = _onSheet.Count;
            PutSticker(_shown[i], now);
            if (IsUsed(_shown[i])) Fade(_onSheet, from, _fresh.Value);
        }
        int names = _onSheet.Count;
        for (int i = first; i <= last; i++)
            if (HasName(_shown[i])) PutName(_shown[i]);
        Fade(_onSheet, names, _fresh.Value);
        if (_byKeyboard && _focus >= first && _focus <= last) PutFocus();
        if (_shown.Count == 0)
        {
            string nothing = Ui.NothingFound;
            Put(_onSheet, _stamps.Text(nothing, Voice.Word, Color.White).At((ClientSize.Width - _stamps.Width(nothing, Voice.Word)) / 2, ClientSize.Height * StickerMiddle));
        }
    }

    private void PutSticker(Card card, double now)
    {
        if (IsInAir(card)) return;
        var middle = Middle(card.Index);
        if (card.IsAdd) PutAdd(middle, card == _pointed);
        else if (card.Cut == null)
        {
            // Its picture is on the way from the internet, or there's none.
            if (!card.Fetch && !card.Failed) return;
            int round = Px(68);
            Put(_onSheet, _stamps.Pill(round, round, Theme.White(0.1f)).At(middle.X - round / 2f, middle.Y - round / 2f));
        }
        else if (IsAway(card))
        {
            if (card.Cut.Hole != null) Put(_onSheet, card.Cut.Put(card.Cut.Hole, middle));
        }
        else Put(_onSheet, card.Cut.Put(card.Peeled ?? card.Cut.Still, middle, Appeared(card, now)));
    }

    private void PutAdd(PointF middle, bool lit)
    {
        float s = S;
        int round = Px(68), size = round + 2 * Px(2);
        if (lit) Put(_onSheet, _stamps.Pill(round, round, Theme.White(0.16f)).At(middle.X - round / 2f, middle.Y - round / 2f));
        var sign = _stamps.Draw("add", size, size, g =>
        {
            float half = size / 2f, radius = 32.5f * s;
            using var dashes = new Pen(Color.White, 3 * s) { DashPattern = Dashes(2 * (float)Math.PI * radius, 3 * s, 8 * s) };
            g.DrawEllipse(dashes, half - radius, half - radius, 2 * radius, 2 * radius);
            using var plus = new Pen(Color.White, 4 * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(plus, half - 11 * s, half, half + 11 * s, half);
            g.DrawLine(plus, half, half - 11 * s, half, half + 11 * s);
        });
        Put(_onSheet, sign.At(middle.X - size / 2f, middle.Y - size / 2f));
    }

    /// <summary>Dashes of about a length that go round evenly.</summary>
    private static float[] Dashes(float round, float pen, float dash)
    {
        float each = round / Math.Max(1, (float)Math.Round(round / (dash * 1.8f)));
        return new[] { each / 1.8f / pen, each * 0.8f / 1.8f / pen };
    }

    private void PutFocus()
    {
        var cell = Rectangle.Round(Cell(_focus));
        float line = 3 * S;
        var ring = _stamps.Draw("focus " + cell.Width, cell.Width, cell.Height, g =>
        {
            using var pen = new Pen(Color.White, line);
            using var path = Theme.RoundedRect(new RectangleF(line / 2, line / 2, cell.Width - line, cell.Height - line), 24 * S - line / 2);
            g.DrawPath(pen, path);
        });
        Put(_onSheet, ring.At(cell.X, cell.Y));
    }

    // ---- Names ---------------------------------------------------------------------------------

    private bool HasName(Card card) => card == _pointed || card.IsAdd || IsUsed(card) || _byKeyboard && card.Index == _focus;

    private Rectangle NamePlace(Card card, out string name)
    {
        var cell = Cell(card.Index);
        name = _stamps.Fit(card.Name ?? "", Voice.Name, Math.Min(LongestName * S, ClientSize.Width - 46 * S));
        int w = (int)Math.Ceiling(_stamps.Width(name, Voice.Name) + 2 * NamePadding * S), h = Px(NameHeight);
        float x = Clamp(cell.X + (cell.Width - w) / 2, 12 * S, ClientSize.Width - 16 * S - w);
        return new Rectangle((int)Math.Round(x), (int)Math.Round(cell.Bottom - 2 * S) - h, w, h);
    }

    private void PutName(Card card)
    {
        var place = NamePlace(card, out string name);
        float x = place.X + NamePadding * S, y = place.Y + place.Height / 2f;
        if (IsUsed(card))
        {
            Put(_onSheet, _stamps.Glowing(name, Voice.Name).At(x, y));
            return;
        }
        Put(_onSheet, _stamps.Pill(place.Width, place.Height, Color.White).At(place.X, place.Y));
        Put(_onSheet, _stamps.Text(name, Voice.Name, Theme.Deep).At(x, y));
    }

    // ---- The scrollbar -------------------------------------------------------------------------

    private Smooth _barLit;

    private Rectangle BarPlace => new(ClientSize.Width - Px(16), StripPx, Px(16), Math.Max(0, ClientSize.Height - StripPx));

    private bool OverBar(Point p) => _packet == null && MaxScroll > 0 && BarPlace.Contains(p);

    private RectangleF Thumb()
    {
        float top = StripPx + 4 * S, room = Math.Max(1, ClientSize.Height - top - 8 * S);
        float tall = Math.Min(room, Math.Max(40 * S, room * ClientSize.Height / (MaxScroll + ClientSize.Height)));
        return new RectangleF(ClientSize.Width - 10 * S, top + (room - tall) * (MaxScroll > 0 ? _scroll.Value / MaxScroll : 0), 6 * S, tall);
    }

    private void InvalidateBar() => Invalidate(BarPlace);

    private void PutBar()
    {
        if (MaxScroll <= 0) return;
        var thumb = Rectangle.Round(Thumb());
        Put(_onTop, _stamps.Pill(thumb.Width, thumb.Height, Color.White).At(thumb.X, thumb.Y, 0.5f + 0.3f * _barLit.Value));
    }

    // ---- A word when something needs saying ----------------------------------------------------

    private readonly Timer _quiet = new();
    private string _said;
    private Smooth _saidSeen;

    /// <summary>Shows a line at the bottom for a few seconds, or until there's something else to say.</summary>
    private void Say(string text, bool stays = false)
    {
        InvalidateMessage();
        _said = text;
        _saidSeen.Target = 1;
        InvalidateMessage();
        if (_quiet.Tag == null)
        {
            _quiet.Tag = this;
            _quiet.Tick += (_, _) => Hush();
        }
        _quiet.Stop();
        _quiet.Interval = 2200 + 45 * text.Length;
        if (!stays) _quiet.Start();
        Animate();
    }

    private void Hush()
    {
        _quiet.Stop();
        _saidSeen.Target = 0;
        Animate();
    }

    private Rectangle MessagePlace(out string text)
    {
        text = _stamps.Fit(_said, Voice.Search, ClientSize.Width - 80 * S);
        int w = (int)Math.Ceiling(_stamps.Width(text, Voice.Search) + 40 * S), h = Px(42);
        return new Rectangle((ClientSize.Width - w) / 2, ClientSize.Height - Px(22) - h, w, h);
    }

    private void InvalidateMessage()
    {
        if (_said != null) Invalidate(MessagePlace(out _));
    }

    private bool StepMessage(double now, float dt)
    {
        if (!Step(ref _saidSeen, dt, 55)) return false;
        InvalidateMessage();
        if (_saidSeen.Value == 0) _said = null;
        return true;
    }

    private void PutMessage()
    {
        if (_said == null || _saidSeen.Value <= 0) return;
        var place = MessagePlace(out string text);
        Put(_onTop, _stamps.Pill(place.Width, place.Height, Theme.Night).At(place.X, place.Y, _saidSeen.Value));
        Put(_onTop, _stamps.Text(text, Voice.Search, Color.White).At(place.X + 20 * S, place.Y + place.Height / 2f, _saidSeen.Value));
    }

    // ---- While something is held over the window -----------------------------------------------

    private Layer _outline;

    private void SetDropping(bool on)
    {
        if (on == (_outline.Pixels != null)) return;
        float s = S, line = 3 * s;
        int w = ClientSize.Width, h = ClientSize.Height;
        _outline = !on ? default : Stamps.Make(w, h, g =>
        {
            var edge = new RectangleF(10 * s, StripPx + 2 * s, w - 20 * s, h - StripPx - 12 * s);
            using var fill = new SolidBrush(Theme.White(0.1f));
            using var pen = new Pen(Color.White, line) { DashPattern = Dashes(2 * (edge.Width + edge.Height), line, 12 * s) };
            using var path = Theme.RoundedRect(edge, 24 * s);
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        });
        Invalidate();
    }
}
