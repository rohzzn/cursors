using System;
using System.Drawing;
using System.Windows.Forms;

namespace Cursors;

/// <summary>What the mouse and the keys do.</summary>
internal sealed partial class MainWindow
{
    private Card _pressedCard;
    private bool _dragging;    // the scrollbar
    private float _grip;       // where it was taken
    private int _focus = -1;   // where the keyboard is
    private bool _byKeyboard;  // and whether that shows

    // ---- Mouse ---------------------------------------------------------------------------------

    private void PointAtMouse()
    {
        if (!IsHandleCreated || _dragging || _marking) return;
        PointTo(Native.WindowUnder(MousePosition) == Handle ? PointToClient(MousePosition) : new Point(-1, -1));
    }

    private void PointTo(Point p)
    {
        bool inside = ClientRectangle.Contains(p);
        var key = inside ? KeyAt(p) : null;
        SetOver(key);
        bool overField = inside && key == null && _packet == null && _field.Contains(p);
        if (overField != _overField)
        {
            _overField = overField;
            ShowPointer();
        }
        bool bar = _dragging || inside && OverBar(p);
        if (_barLit.Target != (bar ? 1 : 0))
        {
            _barLit.Target = bar ? 1 : 0;
            Animate();
        }
        int index = inside && !bar && _packet == null ? IndexAt(p) : -1;
        PointAt(index < 0 ? null : _shown[index]);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            var thumb = Thumb();
            float top = StripPx + 4 * S, room = ClientSize.Height - top - 8 * S - thumb.Height;
            _scroll.Snap(Clamp((e.Y - _grip - top) / Math.Max(1, room) * MaxScroll, 0, MaxScroll));
            Supply();
            Invalidate();
        }
        else if (_marking) MarkTo(e.Location);
        else PointTo(e.Location);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!_dragging && !_marking) PointTo(new Point(-1, -1));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        PointTo(e.Location);
        if (e.Button != MouseButtons.Left) return;
        if (_overField)
        {
            MarkFrom(e.Location, e.Clicks);
            return;
        }
        LeaveSearch();
        HideFocus();
        _pressed = _over;
        _pressedCard = _pointed;
        if (!OverBar(e.Location)) return;
        var thumb = Thumb();
        if (e.Y >= thumb.Top && e.Y <= thumb.Bottom)
        {
            _dragging = true;
            _grip = e.Y - thumb.Top;
        }
        else ScrollTo(_scroll.Target + (e.Y < thumb.Top ? -1 : 1) * Page);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var key = _pressed;
        var card = _pressedCard;
        bool marked = _marking;
        _pressed = null;
        _pressedCard = null;
        _dragging = _marking = false;
        if (!marked) PointTo(e.Location);

        if (e.Button == MouseButtons.Left)
        {
            if (key != null && key == _over) key.Click();
            else if (card != null && card == _pointed)
            {
                _focus = card.Index;
                Take(card);
            }
        }
        else if (e.Button == MouseButtons.Right)
        {
            if (_overField) ShowFieldMenu();
            else if (_pointed is { IsAdd: true }) ShowAddMenu(_pointed);
            else if (_pointed != null) ShowContextMenu(_pointed, PointToScreen(e.Location));
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) _dragging = _marking = false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_dragging && _packet == null) ScrollTo(_scroll.Target - e.Delta / 120f * 110 * S);
    }

    /// <summary>Cut, copy and paste, as every text field has them.</summary>
    private void ShowFieldMenu()
    {
        _search.Focus();
        var at = MousePosition;
        Native.SendMessage(_search.Handle, Native.WM_CONTEXTMENU, _search.Handle, (IntPtr)(at.Y << 16 | at.X & 0xFFFF));
    }

    // ---- Keyboard ------------------------------------------------------------------------------

    private float Page => (ClientSize.Height - StripPx) * 0.9f;

    private Card FocusedCard => _focus >= 0 && _focus < _shown.Count ? _shown[_focus] : null;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_packet != null) return KeyInPacket(keyData) || base.ProcessCmdKey(ref msg, keyData);
        switch (keyData)
        {
            case Keys.Control | Keys.Tab:
            case Keys.Control | Keys.Shift | Keys.Tab:
                Open((View)(((int)_view + (keyData == (Keys.Control | Keys.Tab) ? 1 : 2)) % 3));
                return true;
            case Keys.Control | Keys.F:
                EnterSearch();
                return true;
            case Keys.Control | Keys.O:
                BrowseForPacks();
                return true;
            case Keys.Control | Keys.L:
                AskForLink();
                return true;
            case Keys.F5:
                foreach (var card in _all) card.Failed = false;
                ReloadLibrary();
                return true;
            case Keys.Escape:
                if (_search.TextLength > 0) _search.Clear();
                else LeaveSearch();
                return true;
            case Keys.PageDown:
            case Keys.PageUp:
                TurnPage(keyData == Keys.PageDown ? 1 : -1);
                return true;
        }
        if (_search.Focused)
        {
            switch (keyData)
            {
                case Keys.Enter:
                case Keys.Down:
                    if (_shown.Count == 0) return true;
                    LeaveSearch();
                    FocusOn(0);
                    return true;
                case Keys.Control | Keys.A:
                    _search.SelectAll();
                    return true;
                case Keys.Control | Keys.Back:
                    RubOutWord();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        switch (keyData)
        {
            case Keys.Left: MoveFocus(-1); return true;
            case Keys.Right: MoveFocus(1); return true;
            case Keys.Up: MoveFocus(-_columns); return true;
            case Keys.Down: MoveFocus(_columns); return true;
            case Keys.Home: FocusOn(0); return true;
            case Keys.End: FocusOn(_shown.Count - 1); return true;
            case Keys.Enter:
            case Keys.Space:
                if (FocusedCard is Card focused)
                {
                    FocusOn(_focus);
                    Take(focused);
                }
                return true;
            case Keys.Apps:
            case Keys.Shift | Keys.F10:
                if (FocusedCard is Card there)
                {
                    FocusOn(_focus);
                    if (there.IsAdd) ShowAddMenu(there);
                    else ShowContextMenu(there, PointToScreen(Point.Round(Middle(_focus))));
                }
                return true;
            case Keys.Control | Keys.V:
                if (ClipboardLink() is not string link) break;
                AskForLink(link);
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>The first key only shows where the keyboard is: at the one in use, or at the first in the window.</summary>
    private void MoveFocus(int by)
    {
        if (_byKeyboard && FocusedCard != null)
        {
            int next = _focus + by;
            if (next >= 0 && next < _shown.Count) FocusOn(next);
            else if (by > 1 && _focus / _columns < Rows - 1) FocusOn(_shown.Count - 1);
        }
        else if (FocusedCard != null) FocusOn(_focus);
        else FocusOn(UsedCard() is Card used && used.Index >= 0 ? used.Index : Math.Min(FirstInSight(), _shown.Count - 1));
    }

    /// <summary>A windowful further, and the keyboard's place comes along.</summary>
    private void TurnPage(int way)
    {
        if (!_byKeyboard || FocusedCard == null)
        {
            ScrollTo(_scroll.Target + way * Page);
            return;
        }
        int next = _focus + way * _columns * Math.Max(1, (int)(Page / (CellHeight * S)));
        FocusOn(next < 0 ? _focus % _columns : Math.Min(next, _shown.Count - 1));
    }

    private void FocusOn(int index)
    {
        if (index < 0 || index >= _shown.Count) return;
        HideFocus();
        _focus = index;
        _byKeyboard = true;
        InvalidateCard(_shown[index]);
        ScrollIntoView(index);
        Supply();
    }

    private void HideFocus()
    {
        if (_byKeyboard && FocusedCard is Card before) InvalidateCard(before);
        _byKeyboard = false;
    }

    // ---- Dropping something on the window ------------------------------------------------------

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        e.Effect = _packet == null ? DropEffect(e) : DragDropEffects.None;
        SetDropping(e.Effect != DragDropEffects.None);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effect = _outline.Pixels != null ? DropEffect(e) : DragDropEffects.None;
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        SetDropping(false);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        SetDropping(false);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0) ImportAsync(paths);
        else if (DroppedLink(e.Data) is string link) ImportLinkAsync(link);
    }

    // Browsers usually offer links as Link or Copy; files from Explorer as Copy or Move.
    private static DragDropEffects DropEffect(DragEventArgs e) =>
        !e.Data.GetDataPresent(DataFormats.FileDrop) && DroppedLink(e.Data) == null ? DragDropEffects.None
        : (e.AllowedEffect & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : DragDropEffects.Link;
}
