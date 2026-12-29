using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Cursors;

/// <summary>The strip at the top: three words, sometimes an update, the search field and the window's own keys.</summary>
internal sealed partial class MainWindow
{
    private const float StripHeight = 56, KeyHeight = 36, KeyPadding = 14, FrameKeyWidth = 44, FieldWidth = 196, LeastField = 96;

    /// <summary>Something in the strip that can be clicked.</summary>
    private sealed class Key
    {
        public string Text;
        public View View;                 // for one of the words
        public int Hit = Native.HTCLIENT; // what it is to Windows
        public Action Click;
        public Rectangle Place;
        public Smooth Lit;                // while the mouse is over it
    }

    private Key[] _words, _frameKeys; // the latter from right to left
    private Key _lang, _news;
    private bool _hasNews;
    private Key _over, _pressed;
    private Rectangle _field;
    private bool _active = true; // the window people are working in

    private int StripPx => Px(StripHeight);

    private void InitStrip()
    {
        Key Word(string text, View view) => new() { Text = text, View = view, Click = () => Open(view) };
        _words = new[] { Word(Ui.BuiltIn, View.BuiltIn), Word(Ui.Community, View.Community), Word(Ui.Mine, View.Mine) };
        _lang = new Key { Text = Ui.LangButton, Click = ShowLanguageMenu };
        _news = new Key { Text = Ui.Update, Click = GetUpdate };
        // Let Windows track the normal placement. WinForms' WindowState setter re-derives the restored size assuming a
        // standard caption, which would grow this caption-less window on every maximize and restore.
        _frameKeys = new[]
        {
            new Key { Hit = Native.HTCLOSE, Click = Close },
            new Key { Hit = Native.HTMAXBUTTON, Click = () => Native.ShowWindow(Handle, Native.IsZoomed(Handle) ? 9 : 3) }, // SW_RESTORE : SW_MAXIMIZE
            new Key { Hit = Native.HTMINBUTTON, Click = () => Native.ShowWindow(Handle, 6) }, // SW_MINIMIZE
        };
    }

    private void LayOutStrip()
    {
        int tall = Px(KeyHeight), top = (StripPx - tall) / 2;
        float right = ClientSize.Width - 4 * S;
        foreach (var key in _frameKeys)
        {
            right -= FrameKeyWidth * S;
            key.Place = new Rectangle((int)Math.Round(right), 0, Px(FrameKeyWidth), StripPx);
        }
        right -= 10 * S;

        // The install / remove packet has no navigation or search field, but keeps the language button.
        if (IsPacked)
        {
            int langWide = (int)Math.Ceiling(_stamps.Width(_lang.Text, Voice.Word) + 20 * S);
            _lang.Place = new Rectangle((int)Math.Round(right) - langWide, top, langWide, tall);
            _field = Rectangle.Empty;
            return;
        }

        float x = KeyPadding * S;
        void Place(Key key, float padding)
        {
            key.Place = new Rectangle((int)Math.Round(x), top, (int)Math.Ceiling(_stamps.Width(key.Text, Voice.Word) + 2 * padding * S), tall);
            x = key.Place.Right + 2 * S;
        }
        foreach (var word in _words) Place(word, KeyPadding);
        Place(_lang, 10);
        if (_hasNews)
        {
            x += 6 * S;
            Place(_news, 16);
        }
        int wide = (int)Clamp(right - x - 8 * S, LeastField * S, FieldWidth * S);
        _field = new Rectangle((int)Math.Round(right) - wide, top, wide, tall);
        PlaceSearch();
    }

    private Key KeyAt(Point p)
    {
        bool strip = p.Y >= 0 && p.Y < StripPx;
        foreach (var key in _frameKeys)
            if (strip && (key.Place.Contains(p) || key.Hit == Native.HTCLOSE && p.X >= key.Place.Left)) return key; // the corner closes too
        if (strip && _lang.Place.Contains(p)) return _lang;
        if (_packet != null) return PacketKeyAt(p);
        if (!strip) return null;
        if (_hasNews && _news.Place.Contains(p)) return _news;
        return Array.Find(_words, word => word.Place.Contains(p));
    }

    private Key FrameKey(int hit) => Array.Find(_frameKeys, key => key.Hit == hit);

    private void SetOver(Key key)
    {
        if (_over == key) return;
        if (_over != null) _over.Lit.Target = 0;
        if (key != null) key.Lit.Target = 1;
        _over = key;
        Animate();
    }

    private void InvalidateStrip() => Invalidate(new Rectangle(0, 0, ClientSize.Width, StripPx));

    private bool StepStrip(float dt)
    {
        bool busy = false;
        foreach (var key in _words) busy |= Step(ref key.Lit, dt, 40);
        foreach (var key in _frameKeys) busy |= Step(ref key.Lit, dt, 40);
        busy |= Step(ref _lang.Lit, dt, 40);
        busy |= Step(ref _news.Lit, dt, 40);
        if (busy) InvalidateStrip();
        if (Step(ref _barLit, dt, 50))
        {
            busy = true;
            InvalidateBar();
        }
        return busy;
    }

    // ---- Language -------------------------------------------------------------------------------

    private void ShowLanguageMenu()
    {
        IntPtr menu = Native.CreatePopupMenu();
        try
        {
            void Item(int id, string text, bool checkedNow) =>
                Native.AppendMenu(menu, Native.MF_STRING | (checkedNow ? Native.MF_CHECKED : 0), (UIntPtr)id, text);
            Item(1, Ui.LangChinese, !Language.UiEnglish);
            Item(2, Ui.LangEnglish, Language.UiEnglish);
            int picked = Track(menu, MousePosition);
            if (picked == 1) SetUiLanguage(false);
            else if (picked == 2) SetUiLanguage(true);
        }
        finally
        {
            Native.DestroyMenu(menu);
        }
    }

    private void SetUiLanguage(bool english)
    {
        if (Language.UiEnglish == english) return;
        Language.UiEnglish = english;
        _settings["uilang"] = Language.SaveUiValue;
        SaveSettings();
        RefreshUi();
    }

    private void RefreshUi()
    {
        _words[0].Text = Ui.BuiltIn;
        _words[1].Text = Ui.Community;
        _words[2].Text = Ui.Mine;
        _lang.Text = Ui.LangButton;
        _news.Text = Ui.Update;
        RefreshPacketText();
        LayOut();
        Invalidate();
        Supply();
    }

    // ---- Drawing -------------------------------------------------------------------------------

    private void PutStrip()
    {
        if (IsPacked)
        {
            PutKey(_lang, on: false, 10);
            foreach (var key in _frameKeys) PutFrameKey(key);
            return;
        }
        bool searching = _queryWords.Length > 0;
        int from = _onTop.Count;
        foreach (var word in _words) PutKey(word, on: !searching && word.View == _view, KeyPadding);
        PutKey(_lang, on: false, 10);
        if (_hasNews) PutNews();
        PutField();
        Fade(_onTop, from, _fresh.Value);
        foreach (var key in _frameKeys) PutFrameKey(key);
    }

    private void PutKey(Key key, bool on, float padding)
    {
        var place = key.Place;
        if (on) Put(_onTop, _stamps.Pill(place.Width, place.Height, Color.White).At(place.X, place.Y));
        else if (key.Lit.Value > 0) Put(_onTop, _stamps.Pill(place.Width, place.Height, Theme.White(0.16f)).At(place.X, place.Y, key.Lit.Value));
        Put(_onTop, _stamps.Text(key.Text, Voice.Word, on ? Theme.Deep : Color.White).At(place.X + padding * S, place.Y + place.Height / 2f));
    }

    private void PutFrameKey(Key key)
    {
        float s = S;
        var place = key.Place;
        if (key.Lit.Value > 0)
        {
            int round = Px(KeyHeight);
            Put(_onTop, _stamps.Pill(round, round, key.Hit == Native.HTCLOSE ? Theme.Close : Theme.White(0.16f))
                .At(place.X + (place.Width - round) / 2, (place.Height - round) / 2, key.Lit.Value));
        }
        bool zoomed = key.Hit == Native.HTMAXBUTTON && IsHandleCreated && Native.IsZoomed(Handle);
        var sign = _stamps.Draw("frame " + key.Hit + zoomed, place.Width, place.Height, g =>
        {
            using var pen = new Pen(Color.White, 2.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            switch (key.Hit)
            {
                case Native.HTMINBUTTON:
                    g.DrawLine(pen, 16 * s, 28 * s, 28 * s, 28 * s);
                    break;
                case Native.HTMAXBUTTON when zoomed:
                    using (var front = Theme.RoundedRect(new RectangleF(15.5f * s, 24.5f * s, 9.5f * s, 9.5f * s), 1.5f * s)) g.DrawPath(pen, front);
                    g.DrawLines(pen, new[] { new PointF(19.5f * s, 21.5f * s), new PointF(28 * s, 21.5f * s), new PointF(28 * s, 30 * s) });
                    break;
                case Native.HTMAXBUTTON:
                    using (var square = Theme.RoundedRect(new RectangleF(16.5f * s, 22.5f * s, 11 * s, 11 * s), 1.5f * s)) g.DrawPath(pen, square);
                    break;
                default:
                    g.DrawLine(pen, 16.5f * s, 22.5f * s, 27.5f * s, 33.5f * s);
                    g.DrawLine(pen, 27.5f * s, 22.5f * s, 16.5f * s, 33.5f * s);
                    break;
            }
        });
        Put(_onTop, sign.At(place.X, 0, _active || key == _over ? 1 : 0.62f));
    }
}
