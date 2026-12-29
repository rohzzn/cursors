using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Cursors;

internal static class Theme
{
    public static readonly Color Deep = Rgb(0x262784), Night = Rgb(0x14154C), Update = Rgb(0xFFD23F), OnUpdate = Rgb(0x2B1A00), Close = Rgb(0xE5383B);

    /// <summary>What shadows on the sheet are made of.</summary>
    public const int ShadowInk = 0x060832;

    public static Color Rgb(int rgb) => Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

    public static Color White(float alpha) => Color.FromArgb((int)Math.Round(255 * alpha), 255, 255, 255);

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0.5f)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>Critically damped approach toward a target; interruptible and frame-rate independent.</summary>
internal struct Smooth
{
    public float Value;
    public float Target;

    public void Snap(float v) => Value = Target = v;

    public bool Step(float dtMs, float tauMs, float close = 0.002f)
    {
        if (Value == Target) return false;
        Value += (Target - Value) * (1f - (float)Math.Exp(-dtMs / tauMs));
        if (Math.Abs(Target - Value) < close) Value = Target;
        return true;
    }
}

/// <summary>What a piece of text is for, which decides its size and weight.</summary>
internal enum Voice
{
    Word,
    Name,
    Search,
}

/// <summary>
/// The letters in the window. Satoshi comes inside the exe when it was there at build time (see fonts\README.md);
/// without it, and for scripts it doesn't have, Windows' own letters stand in; Chinese uses Microsoft YaHei UI.
/// </summary>
internal sealed class Letters : IDisposable
{
    private static readonly PrivateFontCollection Own = LoadOwn();
    private static readonly string[] Windows = { "Segoe UI Variable Display", "Segoe UI" };
    private static readonly string[] Chinese = { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei" };

    private readonly Font[] _own = new Font[3], _windows = new Font[3], _chinese = new Font[3];

    public Letters(float scale)
    {
        float[] sizes = { 21, 15, 17 };
        for (int i = 0; i < sizes.Length; i++)
        {
            _windows[i] = Create(sizes[i] * scale, Windows);
            _chinese[i] = Create(sizes[i] * scale, Chinese);
            _own[i] = CreateOwn(i == (int)Voice.Word ? "Satoshi Black" : "Satoshi", sizes[i] * scale) ?? CreateOwn("Satoshi", sizes[i] * scale);
        }
    }

    public static bool HasOwn => Own.Families.Length > 0;

    public Font For(string text, Voice voice) =>
        _own[(int)voice] is Font own && CanWrite(text) ? own
        : HasChinese(text) ? _chinese[(int)voice] : _windows[(int)voice];

    private static bool HasChinese(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (char c in text)
            if (c >= 0x2E80) return true;
        return false;
    }

    /// <summary>How much closer together than usual the letters stand, in pixels. Large ones look better that way.</summary>
    public float Closer(string text, Voice voice)
    {
        var font = For(text, voice);
        return font != _own[(int)voice] ? 0 : voice == Voice.Word ? 0.02f * font.Size : voice == Voice.Search ? 0.01f * font.Size : 0;
    }

    /// <summary>What Satoshi can write, as the first and the last sign of every run.</summary>
    private static readonly int[] Signs =
    {
        0x20, 0x7E, 0xA1, 0xA9, 0xAB, 0xAC, 0xAE, 0xB9, 0xBB, 0x123, 0x126, 0x12B, 0x12E, 0x131, 0x134, 0x137, 0x139, 0x148, 0x14A, 0x14D, 0x150, 0x16B,
        0x16E, 0x17E, 0x218, 0x21B, 0x2013, 0x2014, 0x2018, 0x201A, 0x201C, 0x201E, 0x2020, 0x2022, 0x2026, 0x2026, 0x20AC, 0x20AC, 0x2122, 0x2122, 0x2190, 0x2199
    };

    private static bool CanWrite(string text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        foreach (char c in text)
        {
            int at = Array.BinarySearch(Signs, (int)c);
            if (at < 0 && ~at % 2 == 0) return false; // the next one is the start of a run, so this one is in none
        }
        return true;
    }

    private static PrivateFontCollection LoadOwn()
    {
        var fonts = new PrivateFontCollection();
        var assembly = Assembly.GetExecutingAssembly();
        foreach (string name in assembly.GetManifestResourceNames())
        {
            if (!name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                using var stream = assembly.GetManifestResourceStream(name);
                var data = new byte[stream.Length];
                int read = 0;
                while (read < data.Length) read += stream.Read(data, read, data.Length - read);
                // Has to stay in memory for as long as the letters are used, so it's never freed.
                IntPtr kept = Marshal.AllocCoTaskMem(data.Length);
                Marshal.Copy(data, 0, kept, data.Length);
                fonts.AddMemoryFont(kept, data.Length);
            }
            catch (Exception) { }
        }
        return fonts;
    }

    private static Font CreateOwn(string name, float px)
    {
        foreach (var family in Own.Families)
        {
            if (family.Name != name) continue;
            var style = family.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
            return new Font(family, px, style, GraphicsUnit.Pixel);
        }
        return null;
    }

    private static Font Create(float px, string[] names)
    {
        foreach (string name in names)
        {
            try
            {
                using var family = new FontFamily(name);
                if (family.IsStyleAvailable(FontStyle.Bold)) return new Font(family, px, FontStyle.Bold, GraphicsUnit.Pixel);
            }
            catch (ArgumentException) { }
        }
        return new Font(SystemFonts.MessageBoxFont.FontFamily, px, FontStyle.Bold, GraphicsUnit.Pixel);
    }

    public void Dispose()
    {
        foreach (var font in _own) font?.Dispose();
        foreach (var font in _windows) font.Dispose();
        foreach (var font in _chinese) font.Dispose();
    }
}

/// <summary>Words and plain shapes for one scale, each drawn once and kept as a small picture.</summary>
internal sealed class Stamps : IDisposable
{
    private const int Most = 300;
    private static readonly StringFormat Format = new(StringFormat.GenericTypographic) { FormatFlags = StringFormat.GenericTypographic.FormatFlags | StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap };

    private readonly Dictionary<string, Layer> _kept = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> _widths = new(StringComparer.Ordinal);
    private readonly Letters _letters;
    private readonly Bitmap _paper = new(1, 1, PixelFormat.Format32bppPArgb);
    private readonly Graphics _ruler;

    public readonly float Scale;

    public Stamps(float scale)
    {
        Scale = scale;
        _letters = new Letters(scale);
        _ruler = Prepared(_paper);
    }

    private static Graphics Prepared(Bitmap paper)
    {
        var g = Graphics.FromImage(paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        return g;
    }

    /// <summary>Something drawn on see-through paper; the same again for the same key.</summary>
    public Layer Draw(string key, int width, int height, Action<Graphics> draw)
    {
        if (_kept.TryGetValue(key, out var layer)) return layer;
        if (_kept.Count >= Most) _kept.Clear();
        return _kept[key] = Make(width, height, draw);
    }

    public static Layer Make(int width, int height, Action<Graphics> draw)
    {
        using var paper = new Bitmap(Math.Max(1, width), Math.Max(1, height), PixelFormat.Format32bppPArgb);
        using (var g = Prepared(paper)) draw(g);
        return new Layer { Width = paper.Width, Height = paper.Height, Pixels = Pictures.Read(paper), Opacity = 256 };
    }

    public Font Font(string text, Voice voice) => _letters.For(text, voice);

    public Layer Pill(int width, int height, Color ink) => Draw("pill " + width + " " + height + " " + ink.ToArgb(), width, height, g =>
    {
        using var path = Theme.RoundedRect(new RectangleF(0, 0, width, height), height / 2f);
        using var brush = new SolidBrush(ink);
        g.FillPath(brush, path);
    });

    public float Width(string text, Voice voice)
    {
        text ??= "";
        string key = (int)voice + text;
        if (_widths.TryGetValue(key, out float width)) return width;
        if (_widths.Count >= Most) _widths.Clear();
        float closer = _letters.Closer(text, voice);
        if (text.Length < 2 || closer == 0) width = text.Length == 0 ? 0 : _ruler.MeasureString(text, _letters.For(text, voice), PointF.Empty, Format).Width - closer;
        else
            foreach (char c in text) width += Width(c.ToString(), voice);
        return _widths[key] = width;
    }

    /// <summary>Cuts a text off so that it fits.</summary>
    public string Fit(string text, Voice voice, float width)
    {
        if (Width(text, voice) <= width) return text;
        int least = 0, most = text.Length;
        while (least < most)
        {
            int middle = (least + most + 1) / 2;
            if (Width(text.Substring(0, middle).TrimEnd() + "\u2026", voice) <= width) least = middle;
            else most = middle - 1;
        }
        // Not between the two halves of an emoji.
        if (least > 0 && char.IsHighSurrogate(text[least - 1])) least--;
        return text.Substring(0, least).TrimEnd() + "\u2026";
    }

    /// <summary>A line of text. It's placed by its left end and the middle of the line.</summary>
    public Layer Text(string text, Voice voice, Color ink)
    {
        var font = _letters.For(text, voice);
        float tall = LineHeight(font);
        int room = (int)Math.Ceiling(3 * Scale), half = (int)Math.Ceiling(tall / 2) + 1;
        var layer = Draw("text " + (int)voice + ink.ToArgb() + text, (int)Math.Ceiling(Width(text, voice)) + 2 * room, 2 * half, g => Write(g, text, voice, ink, room, half - tall / 2));
        layer.X = -room;
        layer.Y = -half;
        return layer;
    }

    /// <summary>White text with a soft dark glow around it, which reads on any part of the sheet.</summary>
    public Layer Glowing(string text, Voice voice)
    {
        var font = _letters.For(text, voice);
        float tall = LineHeight(font);
        int room = (int)Math.Ceiling(14 * Scale), half = (int)Math.Ceiling(tall / 2) + room;
        string key = "glow " + (int)voice + text;
        if (!_kept.TryGetValue(key, out var layer))
        {
            if (_kept.Count >= Most) _kept.Clear();
            int w = (int)Math.Ceiling(Width(text, voice)) + 2 * room, h = 2 * half, down = (int)Math.Round(Scale);
            using var paper = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var g = Prepared(paper)) Write(g, text, voice, Color.White, room, half - tall / 2);
            var pixels = Pictures.Read(paper);
            float[] near = new float[w * h], wide = new float[w * h];
            for (int i = 0; i < pixels.Length; i++)
            {
                near[i] = ((uint)pixels[i] >> 24) / 255f;
                if (i + down * w < wide.Length) wide[i + down * w] = near[i];
            }
            Pictures.Blur(near, w, h, 1.5f * Scale);
            Pictures.Blur(wide, w, h, 4 * Scale);
            int deep = Theme.Deep.ToArgb() & 0xFFFFFF;
            for (int i = 0; i < pixels.Length; i++)
            {
                uint glow = Pictures.Paint(deep, 1 - (1 - 0.75f * near[i]) * (1 - 0.63f * wide[i])), letter = (uint)pixels[i];
                pixels[i] = (int)Layer.Over(letter, letter >> 24, glow);
            }
            _kept[key] = layer = new Layer { Width = w, Height = h, Pixels = pixels, Opacity = 256 };
        }
        layer.X = -room;
        layer.Y = -half;
        return layer;
    }

    /// <summary>A part of a longer line, moved to the left by some pixels, for a field that's too narrow for all of it.</summary>
    public Layer Window(string text, Voice voice, Color ink, int width, int height, float moved)
    {
        var font = _letters.For(text, voice);
        return Draw("part " + (int)voice + ink.ToArgb() + " " + width + " " + moved + " " + text, width, height, g => Write(g, text, voice, ink, -moved, (height - LineHeight(font)) / 2));
    }

    private static float LineHeight(Font font)
    {
        var family = font.FontFamily;
        return font.Size * (family.GetCellAscent(font.Style) + family.GetCellDescent(font.Style)) / family.GetEmHeight(font.Style);
    }

    private void Write(Graphics g, string text, Voice voice, Color ink, float x, float y)
    {
        var font = _letters.For(text, voice);
        using var brush = new SolidBrush(ink);
        if (_letters.Closer(text, voice) == 0)
        {
            g.DrawString(text, font, brush, x, y, Format);
            return;
        }
        foreach (char c in text)
        {
            g.DrawString(c.ToString(), font, brush, x, y, Format);
            x += Width(c.ToString(), voice);
        }
    }

    public void Dispose()
    {
        _ruler.Dispose();
        _paper.Dispose();
        _letters.Dispose();
    }
}
