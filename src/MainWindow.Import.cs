using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Cursors;

/// <summary>Adding your own: the menu for it, and pointers from a link.</summary>
internal sealed partial class MainWindow
{
    private bool _gettingLink;

    private void ShowAddMenu(Card card)
    {
        var at = _byKeyboard ? PointToScreen(Point.Round(Middle(card.Index))) : MousePosition;
        IntPtr menu = Native.CreatePopupMenu();
        try
        {
            Native.AppendMenu(menu, Native.MF_STRING, (UIntPtr)1, "from files\u2026\tCtrl+O");
            Native.AppendMenu(menu, Native.MF_STRING, (UIntPtr)2, "from a link\u2026\tCtrl+L");
            int picked = Track(menu, at);
            if (picked == 1) BrowseForPacks();
            else if (picked == 2) AskForLink();
        }
        finally
        {
            Native.DestroyMenu(menu);
        }
    }

    private static string ClipboardLink()
    {
        try
        {
            string text = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : null;
            return LinkImport.LooksLikeLink(text) ? text : null;
        }
        catch (Exception)
        {
            return null; // another program is holding on to the clipboard
        }
    }

    private void AskForLink(string link = null)
    {
        using var stamps = new Stamps(Unit);
        using var dialog = new LinkDialog(stamps, link ?? ClipboardLink());
        if (dialog.ShowDialog(this) == DialogResult.OK) ImportLinkAsync(dialog.Link);
    }

    /// <summary>A link dragged from a browser (URL formats or plain text).</summary>
    private static string DroppedLink(IDataObject data)
    {
        foreach (string format in new[] { "UniformResourceLocatorW", "UniformResourceLocator", DataFormats.UnicodeText, DataFormats.Text })
        {
            try
            {
                if (!data.GetDataPresent(format)) continue;
                string text = data.GetData(format) switch
                {
                    string s => s,
                    MemoryStream ms => (format.EndsWith("W") ? Encoding.Unicode : Encoding.Default).GetString(ms.ToArray()),
                    _ => null,
                };
                text = text?.Split(new[] { '\0', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
                if (LinkImport.LooksLikeLink(text)) return text;
            }
            catch (Exception) { }
        }
        return null;
    }

    private void ImportLinkAsync(string link)
    {
        if (_gettingLink)
        {
            Say("still getting the last one");
            return;
        }
        _gettingLink = true;
        Say("getting it\u2026", stays: true);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            var result = LinkImport.Import(link);
            Post(() =>
            {
                _gettingLink = false;
                Hush();
                if (result.Error != null) Say(result.Error);
                else OnImported(result.Import);
            });
        });
    }
}

/// <summary>A small window that asks for a link.</summary>
internal sealed class LinkDialog : Form
{
    private static readonly Color FieldInk = Theme.Rgb(0x494A98); // the field's white over the blue

    private readonly TextBox _box;

    public string Link => _box.Text.Trim();

    public LinkDialog(Stamps stamps, string link)
    {
        int Px(float v) => (int)Math.Round(v * stamps.Scale);
        Text = "add from a link";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Deep;
        ForeColor = Color.White;
        ClientSize = new Size(Px(460), Px(172));

        const string ask = "a page with pointers, or a .zip, .cur or .ani file";
        Paint += (_, e) =>
        {
            e.Graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            e.Graphics.DrawString(ask, stamps.Font(ask, Voice.Search), Brushes.White, Px(22), Px(20), StringFormat.GenericTypographic);
        };

        var field = new Panel { Bounds = new Rectangle(Px(20), Px(54), Px(420), Px(40)) };
        field.Paint += (_, e) => Fill(e.Graphics, field.ClientRectangle, FieldInk);
        _box = new TextBox { BorderStyle = BorderStyle.None, BackColor = FieldInk, ForeColor = Color.White, Font = new Font("Segoe UI", Px(16), GraphicsUnit.Pixel), Text = link ?? "", AccessibleName = ask };
        _box.Bounds = new Rectangle(Px(18), (field.Height - _box.PreferredHeight) / 2, field.Width - Px(36), _box.PreferredHeight);
        field.Controls.Add(_box);
        field.Click += (_, _) => _box.Focus();
        Controls.Add(field);

        var add = new PillButton { Text = "add", DialogResult = DialogResult.OK, Main = true };
        var cancel = new PillButton { Text = "cancel", DialogResult = DialogResult.Cancel };
        int right = Px(440);
        foreach (var button in new[] { add, cancel })
        {
            button.Font = stamps.Font(button.Text, Voice.Search);
            int w = (int)stamps.Width(button.Text, Voice.Search) + Px(36);
            button.Bounds = new Rectangle(right - w, Px(116), w, Px(36));
            right -= w + Px(4);
            Controls.Add(button);
        }
        AcceptButton = add;
        CancelButton = cancel;

        _box.TextChanged += (_, _) => add.Enabled = LinkImport.LooksLikeLink(_box.Text);
        add.Enabled = LinkImport.LooksLikeLink(_box.Text);
        Shown += (_, _) =>
        {
            _box.Focus();
            _box.SelectAll();
        };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.ApplyFrame(Handle, Native.ToColorRef(Theme.Deep), caption: true);
    }

    private static void Fill(Graphics g, Rectangle place, Color ink)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        using var path = Theme.RoundedRect(place, place.Height / 2f);
        using var brush = new SolidBrush(ink);
        g.FillPath(brush, path);
    }

    private sealed class PillButton : Button
    {
        public bool Main;
        private bool _over;

        protected override void OnMouseEnter(EventArgs e)
        {
            _over = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _over = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Deep);
            bool filled = Main && Enabled;
            if (filled) Fill(g, ClientRectangle, Color.White);
            else if (_over && Enabled) Fill(g, ClientRectangle, FieldInk);
            if (Focused && ShowFocusCues && !filled)
            {
                float line = Height / 18f;
                using var pen = new Pen(Color.White, line);
                using var path = Theme.RoundedRect(new RectangleF(line / 2, line / 2, Width - line, Height - line), Height / 2f);
                g.DrawPath(pen, path);
            }
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using var ink = new SolidBrush(filled ? Theme.Deep : Theme.White(Enabled ? 1 : 0.5f));
            using var format = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
            g.DrawString(Text, Font, ink, new RectangleF(0, 0, Width, Height), format);
        }
    }
}
