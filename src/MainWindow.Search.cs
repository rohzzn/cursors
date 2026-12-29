using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Cursors;

/// <summary>
/// The search field, which looks everywhere at once: built in, mine and the community. Behind it is a real text box
/// for the keys, the clipboard and typing in other scripts. It stays out of sight, because a text box can't be
/// see-through; the window draws what's in it.
/// </summary>
internal sealed partial class MainWindow
{
    private const float SignSize = 17, BeforeText = 25;

    private sealed class SearchBox : TextBox
    {
        /// <summary>Another place for the caret, or something else is marked.</summary>
        public event Action Moved;

        /// <summary>A word is being put together, in Japanese for example. Only the real text box can show that.</summary>
        public event Action<bool> Composing;

        private int _start, _length;
        private bool _looking;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_IME_STARTCOMPOSITION) Composing?.Invoke(true);
            base.WndProc(ref m);
            if (m.Msg == Native.WM_IME_ENDCOMPOSITION) Composing?.Invoke(false);
            if (_looking || !IsHandleCreated) return;
            _looking = true;
            int start = SelectionStart, length = SelectionLength;
            _looking = false;
            if (start == _start && length == _length) return;
            _start = start;
            _length = length;
            Moved?.Invoke();
        }
    }

    private readonly SearchBox _search = new() { BorderStyle = BorderStyle.None, BackColor = Theme.Deep, ForeColor = Color.White, TabStop = false };
    private readonly Timer _blink = new();
    private string[] _queryWords = Array.Empty<string>();
    private bool _composing, _caretSeen, _marking, _overField;
    private int _caret, _markFrom;  // counted in characters
    private float _moved;           // how far a text that's too long is moved to the left

    private void InitSearch()
    {
        FitSearch();
        _search.TextChanged += (_, _) => OnSearchChanged();
        _search.Moved += OnCaretMoved;
        _search.Composing += on =>
        {
            _composing = on;
            PlaceSearch();
            InvalidateField();
        };
        _search.GotFocus += (_, _) =>
        {
            HideFocus();
            OnCaretMoved();
        };
        _search.LostFocus += (_, _) =>
        {
            _blink.Stop();
            _caretSeen = false;
            InvalidateField();
        };
        _blink.Tick += (_, _) =>
        {
            _caretSeen = !_caretSeen;
            InvalidateField();
        };
        Controls.Add(_search);
    }

    private void FitSearch()
    {
        var before = _search.Font;
        _search.Font = new Font("Segoe UI", 17 * S, FontStyle.Bold, GraphicsUnit.Pixel);
        if (before != DefaultFont && before != Font) before.Dispose();
    }

    /// <summary>The part of the field that the text has.</summary>
    private Rectangle TextPlace
    {
        get
        {
            int left = _field.X + Px(KeyPadding + BeforeText);
            return new Rectangle(left, _field.Y, _field.Right - Px(KeyPadding) - left, _field.Height);
        }
    }

    private void PlaceSearch()
    {
        var place = TextPlace;
        int tall = _search.PreferredHeight;
        _search.Bounds = new Rectangle(_composing ? place.X : -20000, place.Y + (place.Height - tall) / 2, place.Width, tall);
    }

    private void InvalidateField() => Invalidate(_field);

    private float XOf(int characters) => _stamps.Width(_search.Text.Substring(0, Math.Min(characters, _search.TextLength)), Voice.Search);

    private int CharacterAt(int x)
    {
        float along = x - TextPlace.X + _moved;
        int at = 0;
        while (at < _search.TextLength && (XOf(at) + XOf(at + 1)) / 2 < along) at++;
        return at;
    }

    private void OnCaretMoved()
    {
        int start = _search.SelectionStart, end = start + _search.SelectionLength;
        // The end that moves is the one that isn't where the marking began.
        if (start == end) _markFrom = start;
        _caret = start == _markFrom ? end : start;
        float x = XOf(_caret), room = TextPlace.Width - 2 * S;
        _moved = Clamp(Clamp(_moved, x - room, x), 0, Math.Max(0, XOf(_search.TextLength) - room));

        _caretSeen = _search.Focused;
        _blink.Stop();
        int pace = SystemInformation.CaretBlinkTime;
        if (_caretSeen && pace > 0)
        {
            _blink.Interval = pace;
            _blink.Start();
        }
        InvalidateField();
    }

    private void OnSearchChanged()
    {
        OnCaretMoved();
        var words = SearchText.Words(_search.Text);
        if (string.Join(" ", words) == string.Join(" ", _queryWords)) return;
        _queryWords = words;
        _focus = -1;
        _scroll.Snap(0);
        InvalidateStrip();
        Fill();
        PointAtMouse();
    }

    /// <summary>
    /// What was searched for, with the ones that have it in their name first. Every word has to be in the name, the style
    /// or the maker's name; case and accents don't matter.
    /// </summary>
    private IEnumerable<Card> Found(List<Card> cards) =>
        cards.Where(c => !c.IsAdd && _queryWords.All(word => c.Pack.SearchKey.IndexOf(word, StringComparison.Ordinal) >= 0))
            .OrderByDescending(c => _queryWords.All(word => c.Pack.SearchKey.IndexOf(word, 0, c.Pack.NameInKey, StringComparison.Ordinal) >= 0));

    private void EnterSearch()
    {
        _search.Focus();
        _search.SelectAll();
    }

    private void LeaveSearch()
    {
        if (!_search.Focused) return;
        ActiveControl = null;
        Focus();
    }

    /// <summary>Typing anywhere in the window starts a search.</summary>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled || _packet != null || _search.Focused || char.IsControl(e.KeyChar) || char.IsWhiteSpace(e.KeyChar)) return;
        _search.Focus();
        _search.SelectionStart = _search.TextLength;
        _search.SelectedText = e.KeyChar.ToString();
        e.Handled = true;
    }

    /// <summary>Takes out the word before the caret, which old text boxes can't do.</summary>
    private void RubOutWord()
    {
        if (_search.SelectionLength == 0)
        {
            string text = _search.Text;
            int end = _search.SelectionStart, start = end;
            while (start > 0 && char.IsWhiteSpace(text[start - 1])) start--;
            while (start > 0 && !char.IsWhiteSpace(text[start - 1])) start--;
            _search.Select(start, end - start);
        }
        _search.SelectedText = "";
    }

    // ---- With the mouse ------------------------------------------------------------------------

    private void MarkFrom(Point p, int clicks)
    {
        if (!_search.Focused) _search.Focus();
        if (clicks > 1)
        {
            _search.SelectAll();
            return;
        }
        if ((ModifierKeys & Keys.Shift) == 0) _markFrom = CharacterAt(p.X);
        _marking = true;
        MarkTo(p);
    }

    private void MarkTo(Point p)
    {
        int at = CharacterAt(p.X);
        _search.Select(Math.Min(at, _markFrom), Math.Abs(at - _markFrom));
        OnCaretMoved();
    }

    // ---- Drawing -------------------------------------------------------------------------------

    private void PutField()
    {
        float s = S;
        Put(_onTop, _stamps.Pill(_field.Width, _field.Height, Theme.White(0.16f)).At(_field.X, _field.Y));
        int size = Px(SignSize + 2);
        var sign = _stamps.Draw("search sign", size, size, g =>
        {
            float k = SignSize / 18 * s;
            g.TranslateTransform(s, s);
            using var pen = new Pen(Color.White, 2.6f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawEllipse(pen, 2 * k, 2 * k, 11 * k, 11 * k);
            g.DrawLine(pen, 12 * k, 12 * k, 16 * k, 16 * k);
        });
        Put(_onTop, sign.At(_field.X + KeyPadding * s - s, _field.Y + (_field.Height - size) / 2f));
        if (_composing) return;

        var place = TextPlace;
        string text = _search.Text;
        if (text.Length == 0) Put(_onTop, _stamps.Text(Ui.Search, Voice.Search, Theme.White(0.86f)).At(place.X, place.Y + place.Height / 2f));
        if (_search.Focused && _search.SelectionLength > 0)
        {
            float from = Clamp(XOf(_search.SelectionStart) - _moved, 0, place.Width), to = Clamp(XOf(_search.SelectionStart + _search.SelectionLength) - _moved, 0, place.Width);
            int wide = (int)Math.Ceiling(to - from), high = Px(24);
            var mark = _stamps.Draw("marked " + wide, wide, high, g => g.Clear(Theme.White(0.3f)));
            Put(_onTop, mark.At(place.X + from, place.Y + (place.Height - high) / 2f));
        }
        if (text.Length > 0)
        {
            int more = Px(2); // for letters that reach out to the left
            Put(_onTop, _stamps.Window(text, Voice.Search, Color.White, place.Width + 2 * more, place.Height, _moved - more).At(place.X - more, place.Y));
        }
        if (_caretSeen && _search.SelectionLength == 0)
        {
            int high = Px(20), wide = Math.Max(1, Px(2));
            Put(_onTop, _stamps.Pill(wide, high, Color.White).At(place.X + XOf(_caret) - _moved, place.Y + (place.Height - high) / 2f));
        }
    }
}
