using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Cursors;

/// <summary>
/// A pointer cut out of sticker paper, with a white edge all round, lying a little askew on the sheet. All its
/// pictures are already turned, have the same size and are drawn around the same middle.
/// </summary>
internal sealed class Sticker
{
    /// <summary>The corner that comes up when the mouse is over it: bottom right.</summary>
    public const float PeelX = 0.8f, PeelY = 0.6f;

    public int Width, Height;

    /// <summary>Pixels per unit of the design it was cut for.</summary>
    public float Scale;

    /// <summary>How far it is turned, clockwise, in radians.</summary>
    public float Turn;

    /// <summary>As it lies on the sheet, with its shadow.</summary>
    public int[] Still;

    /// <summary>Without the shadow, and the imprint it leaves behind. Only there for the ones that move.</summary>
    public int[] Front, Hole;

    /// <summary>How far the paper reaches from the middle towards the corner that comes up.</summary>
    public float Reach;

    private float[] _flap, _shade;
    private int[] _cast;

    /// <summary>One of its pictures with the middle at a place in the window.</summary>
    public Layer Put(int[] pixels, PointF at, float opacity = 1) => new()
    {
        X = (int)Math.Round(at.X - Width / 2f), Y = (int)Math.Round(at.Y - Height / 2f), Width = Width, Height = Height, Pixels = pixels, Opacity = (int)(256 * opacity),
    };

    /// <summary>The sticker with its corner folded over by a share of its size, and the imprint showing under it.</summary>
    public void Peel(float up, ref int[] peeled)
    {
        int w = Width, h = Height, count = w * h;
        _flap ??= new float[count];
        _shade ??= new float[count];
        peeled ??= new int[count];
        float k = Scale, cos = (float)Math.Cos(Turn), sin = (float)Math.Sin(Turn);
        float ax = PeelX * cos - PeelY * sin, ay = PeelX * sin + PeelY * cos;
        float fold = up * Reach * 2, at = Reach - fold, cx = w / 2f - 0.5f, cy = h / 2f - 0.5f;

        // What is folded over is the paper beyond the fold, mirrored at it.
        for (int j = 0, i = 0; j < h; j++)
        {
            for (int n = 0; n < w; n++, i++)
            {
                float px = n - cx, py = j - cy, along = px * ax + py * ay, back = at - along;
                _flap[i] = back < -1 || back > fold + 1 ? 0
                    : AlphaAt(px + 2 * back * ax + cx, py + 2 * back * ay + cy) * Pictures.Share(back + 1);
            }
        }
        Array.Copy(_flap, _shade, count);
        Pictures.Blur(_shade, w, h, 4.5f * k);

        float dark = 0.46f * Pictures.Share(up * 6);
        int left = (int)Math.Round(3 * k), down = (int)Math.Round(k);
        for (int j = 0, i = 0; j < h; j++)
        {
            for (int n = 0; n < w; n++, i++)
            {
                float back = at - ((n - cx) * ax + (j - cy) * ay);
                uint pixel = (uint)Hole[i];
                float lies = Pictures.Share(back + 0.5f);
                if (lies > 0)
                {
                    uint still = lies >= 1 ? (uint)Still[i] : Pictures.Times((uint)Still[i], lies);
                    pixel = Layer.Over(still, still >> 24, pixel);
                }
                if (back > -1)
                {
                    int sx = n + left, sy = j - down;
                    float shadow = sx < w && sy >= 0 ? _shade[sy * w + sx] * dark * Pictures.Share(back + 1) : 0;
                    if (shadow > 0.004f)
                    {
                        uint s = Pictures.Paint(Theme.ShadowInk, shadow);
                        pixel = Layer.Over(s, s >> 24, pixel);
                    }
                    if (_flap[i] > 0.004f)
                    {
                        uint paper = Pictures.Times(Bent(back / Math.Max(1, fold)), _flap[i]);
                        pixel = Layer.Over(paper, paper >> 24, pixel);
                    }
                }
                peeled[i] = (int)pixel;
            }
        }
    }

    // The white back of the paper: darker where it bends, light where it stands up.
    private static readonly float[] BendAt = { 0, 0.3f, 0.55f, 1 };
    private static readonly float[,] BendInk = { { 96, 60, 110, 0.5f }, { 120, 90, 140, 0.16f }, { 255, 255, 255, 0.5f }, { 160, 130, 175, 0.28f } };

    private static uint Bent(float t)
    {
        t = Pictures.Share(t);
        int i = t < BendAt[1] ? 0 : t < BendAt[2] ? 1 : 2;
        float k = (t - BendAt[i]) / (BendAt[i + 1] - BendAt[i]);
        float r = Pictures.Between(BendInk[i, 0], BendInk[i + 1, 0], k), g = Pictures.Between(BendInk[i, 1], BendInk[i + 1, 1], k);
        float b = Pictures.Between(BendInk[i, 2], BendInk[i + 1, 2], k), a = Pictures.Between(BendInk[i, 3], BendInk[i + 1, 3], k);
        return 0xFF000000 | (uint)Pictures.Between(246, r, a) << 16 | (uint)Pictures.Between(243, g, a) << 8 | (uint)Pictures.Between(250, b, a);
    }

    private float AlphaAt(float x, float y)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        if (x0 < 0 || y0 < 0 || x0 >= Width - 1 || y0 >= Height - 1) return 0;
        float fx = x - x0, fy = y - y0;
        int i = y0 * Width + x0;
        float a = (uint)Front[i] >> 24, b = (uint)Front[i + 1] >> 24, c = (uint)Front[i + Width] >> 24, d = (uint)Front[i + Width + 1] >> 24;
        return ((a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy) / 255f;
    }

    /// <summary>The sticker in the air: larger or smaller, turned some more, with its shadow a way below it.</summary>
    public Layer Flying(float x, float y, float size, float turned, float shadowDown)
    {
        float k = Scale;
        int room = (int)Math.Ceiling(24 * k), cw = Width + 2 * room, ch = Height + 2 * room;
        if (_cast == null)
        {
            var cast = new float[cw * ch];
            for (int j = 0; j < Height; j++)
                for (int n = 0; n < Width; n++) cast[(j + room) * cw + n + room] = ((uint)Front[j * Width + n] >> 24) / 255f;
            Pictures.Blur(cast, cw, ch, 8 * k);
            _cast = new int[cw * ch];
            for (int i = 0; i < cast.Length; i++) _cast[i] = (int)Pictures.Paint(Theme.ShadowInk, 0.45f * cast[i]);
        }

        float cos = (float)Math.Cos(turned), sin = (float)Math.Sin(turned);
        int w = (int)Math.Ceiling((cw * Math.Abs(cos) + ch * Math.Abs(sin)) * size) + 2;
        int h = (int)Math.Ceiling((cw * Math.Abs(sin) + ch * Math.Abs(cos)) * size + shadowDown) + 2;
        int left = (int)Math.Round(x - w / 2f), top = (int)Math.Round(y - h / 2f + shadowDown / 2);
        var pixels = new int[w * h];
        // One pixel of a small sticker stands for several of the large one, so it looks at a few of them.
        int taps = size > 0.75f ? 1 : size > 0.4f ? 2 : 3;
        for (int j = 0, i = 0; j < h; j++)
        {
            for (int n = 0; n < w; n++, i++)
            {
                float px = left + n + 0.5f - x, py = top + j + 0.5f - y;
                uint under = Pictures.Sample(_cast, cw, ch, (px * cos + (py - shadowDown) * sin) / size + cw / 2f, ((py - shadowDown) * cos - px * sin) / size + ch / 2f);
                uint over = taps == 1
                    ? Pictures.Sample(Front, Width, Height, (px * cos + py * sin) / size + Width / 2f, (py * cos - px * sin) / size + Height / 2f)
                    : Pictures.Average(Front, Width, Height, (px * cos + py * sin) / size + Width / 2f, (py * cos - px * sin) / size + Height / 2f, 1 / size, taps);
                pixels[i] = (int)Layer.Over(over, over >> 24, under);
            }
        }
        return new Layer { X = left, Y = top, Width = w, Height = h, Pixels = pixels, Opacity = 256 };
    }

    /// <summary>What moving takes beside the sticker itself, dropped again once it lies still.</summary>
    public void Settle()
    {
        _flap = _shade = null;
        _cast = null;
    }

    /// <summary>
    /// Cuts a pointer out. The outline follows it at a distance, with the narrow gaps and notches filled in, the way a
    /// machine cuts stickers. Everything is worked out at twice the size and turned while it's made smaller.
    /// </summary>
    /// <param name="scale">Pixels per unit of the design.</param>
    /// <param name="all">Also makes what's needed to move it.</param>
    public static Sticker Cut(PointerPicture picture, float scale, float turn, bool all)
    {
        float k = 2 * scale, edge = 7 * k, soft = 7 * k;
        var large = picture.Scaled(79 * scale, 2);
        int pad = (int)Math.Ceiling(edge + soft + 3), w = large.Width + 2 * pad, h = large.Height + 2 * pad;

        var solid = new bool[w * h];
        for (int y = 0; y < large.Height; y++)
            for (int x = 0; x < large.Width; x++)
                if ((uint)large.Pixels[y * large.Width + x] >> 24 > 90) solid[(y + pad) * w + x + pad] = true;
        var away = Pictures.DistanceTo(solid, w, h);
        for (int i = 0; i < solid.Length; i++) solid[i] = away[i] > edge + soft;
        var inside = Pictures.DistanceTo(solid, w, h);

        var front = new int[w * h];
        var hole = all ? new int[w * h] : null;
        float reach = 0;
        for (int y = 0, i = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++, i++)
            {
                float d = inside[i] - soft, there = Pictures.Share(d + 0.5f);
                if (there <= 0) continue;
                reach = Math.Max(reach, (x + 0.5f - w / 2f) * PeelX + (y + 0.5f - h / 2f) * PeelY);
                float rim = Pictures.Share(1.6f * k - d) / (1.6f * k);
                uint pixel = Pictures.Times(0xFF000000 | (uint)(255 - 26 * rim) << 16 | (uint)(255 - 30 * rim) << 8 | (uint)(255 - 18 * rim), there);
                int px = x - pad, py = y - pad;
                if (px >= 0 && py >= 0 && px < large.Width && py < large.Height)
                {
                    uint ink = (uint)large.Pixels[py * large.Width + px];
                    if (ink >> 24 > 0) pixel = Layer.Over(ink, ink >> 24, pixel);
                }
                front[i] = (int)pixel;
                if (hole == null) continue;

                // The imprint: a light line where the knife went, and the sheet a little darker inside, most of all at the top.
                float line = Pictures.Share(1.35f - Math.Abs(d - 0.9f * k) / (0.8f * k));
                float deep = 0.2f + 0.16f * Pictures.Share(1 - (d - 1.5f * k) / (5 * k)) * Pictures.Share(1 - ((y - h / 2f) / (h / 2f) + 0.4f));
                hole[i] = (int)Pictures.Times(0xFF000000
                    | (uint)Pictures.Between(Theme.ShadowInk >> 16 & 255, 255, line) << 16
                    | (uint)Pictures.Between(Theme.ShadowInk >> 8 & 255, 255, line) << 8
                    | (uint)Pictures.Between(Theme.ShadowInk & 255, 255, line), there * Pictures.Between(deep, 0.92f, line));
            }
        }

        float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
        int margin = (int)Math.Ceiling(12 * scale);
        int outW = (int)Math.Ceiling((w * Math.Abs(cos) + h * Math.Abs(sin)) / 2) + 2 * margin, outH = (int)Math.Ceiling((w * Math.Abs(sin) + h * Math.Abs(cos)) / 2) + 2 * margin;
        var one = new Sticker { Width = outW, Height = outH, Scale = scale, Turn = turn, Reach = reach / 2 };
        var turned = Turned(front, w, h, outW, outH, cos, sin);

        var shadow = new float[outW * outH];
        for (int i = 0; i < shadow.Length; i++) shadow[i] = ((uint)turned[i] >> 24) / 255f;
        Pictures.Blur(shadow, outW, outH, 2.5f * scale);
        one.Still = new int[outW * outH];
        int down = (int)Math.Round(2.5f * scale);
        for (int y = 0, i = 0; y < outH; y++)
        {
            for (int x = 0; x < outW; x++, i++)
            {
                uint under = y >= down ? Pictures.Paint(Theme.ShadowInk, 0.5f * shadow[i - down * outW]) : 0, over = (uint)turned[i];
                one.Still[i] = (int)Layer.Over(over, over >> 24, under);
            }
        }
        if (!all) return one;
        one.Front = turned;
        one.Hole = Turned(hole, w, h, outW, outH, cos, sin);
        return one;
    }

    private static int[] Turned(int[] from, int w, int h, int outW, int outH, float cos, float sin)
    {
        var to = new int[outW * outH];
        for (int y = 0, i = 0; y < outH; y++)
        {
            for (int x = 0; x < outW; x++, i++)
            {
                float px = x + 0.5f - outW / 2f, py = y + 0.5f - outH / 2f;
                to[i] = (int)Pictures.Average(from, w, h, (px * cos + py * sin) * 2 + w / 2f, (py * cos - px * sin) * 2 + h / 2f, 2, 2);
            }
        }
        return to;
    }
}

/// <summary>Small sums on pictures. Colours are premultiplied, positions count from the picture's corner.</summary>
internal static class Pictures
{
    public static float Share(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

    public static float Between(float a, float b, float k) => a + (b - a) * k;

    /// <summary>A colour at a share of its strength.</summary>
    public static uint Times(uint pixel, float share)
    {
        uint k = (uint)(share * 256 + 0.5f);
        return (((pixel & 0xFF00FF) * k >> 8) & 0xFF00FF) | (((pixel >> 8) & 0xFF00FF) * k & 0xFF00FF00);
    }

    public static uint Paint(int ink, float alpha)
    {
        uint a = (uint)(Share(alpha) * 255 + 0.5f);
        return a << 24 | (uint)(ink >> 16 & 255) * a / 255 << 16 | (uint)(ink >> 8 & 255) * a / 255 << 8 | (uint)(ink & 255) * a / 255;
    }

    /// <summary>The colour at a place between pixels.</summary>
    public static uint Sample(int[] pixels, int w, int h, float x, float y)
    {
        x -= 0.5f;
        y -= 0.5f;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        if (x0 < -1 || y0 < -1 || x0 >= w || y0 >= h) return 0;
        uint fx = (uint)((x - x0) * 16), fy = (uint)((y - y0) * 16);
        bool left = x0 >= 0, right = x0 < w - 1, top = y0 >= 0, bottom = y0 < h - 1;
        int i = y0 * w + x0;
        uint a = left && top ? (uint)pixels[i] : 0, b = right && top ? (uint)pixels[i + 1] : 0;
        uint c = left && bottom ? (uint)pixels[i + w] : 0, d = right && bottom ? (uint)pixels[i + w + 1] : 0;
        if ((a | b | c | d) == 0) return 0;
        uint ka = (16 - fx) * (16 - fy), kb = fx * (16 - fy), kc = (16 - fx) * fy, kd = fx * fy;
        uint low = ((a & 0xFF00FF) * ka + (b & 0xFF00FF) * kb + (c & 0xFF00FF) * kc + (d & 0xFF00FF) * kd) >> 8 & 0xFF00FF;
        uint high = (a >> 8 & 0xFF00FF) * ka + (b >> 8 & 0xFF00FF) * kb + (c >> 8 & 0xFF00FF) * kc + (d >> 8 & 0xFF00FF) * kd & 0xFF00FF00;
        return high | low;
    }

    /// <summary>The average colour of a square around a place, from taps by taps samples.</summary>
    public static uint Average(int[] pixels, int w, int h, float x, float y, float side, int taps)
    {
        uint a = 0, r = 0, g = 0, b = 0;
        float step = side / taps, first = (step - side) / 2;
        for (int j = 0; j < taps; j++)
        {
            for (int i = 0; i < taps; i++)
            {
                uint p = Sample(pixels, w, h, x + first + i * step, y + first + j * step);
                a += p >> 24;
                r += p >> 16 & 255;
                g += p >> 8 & 255;
                b += p & 255;
            }
        }
        uint n = (uint)(taps * taps), half = n / 2;
        return (a + half) / n << 24 | (r + half) / n << 16 | (g + half) / n << 8 | (b + half) / n;
    }

    /// <summary>A soft blur: three passes of a running average, which is very close to a bell curve.</summary>
    public static void Blur(float[] v, int w, int h, float sigma)
    {
        int radius = Math.Max(1, (int)Math.Round((Math.Sqrt(4 * sigma * sigma + 1) - 1) / 2));
        var line = new float[Math.Max(w, h)];
        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 0; y < h; y++) Run(v, y * w, 1, w, radius, line);
            for (int x = 0; x < w; x++) Run(v, x, w, h, radius, line);
        }
    }

    private static void Run(float[] v, int at, int step, int length, int radius, float[] line)
    {
        float sum = 0, share = 1f / (2 * radius + 1);
        for (int i = 0; i < length; i++) line[i] = v[at + i * step];
        for (int i = 0; i < radius && i < length; i++) sum += line[i];
        for (int i = 0; i < length; i++)
        {
            if (i + radius < length) sum += line[i + radius];
            if (i - radius - 1 >= 0) sum -= line[i - radius - 1];
            v[at + i * step] = Math.Max(0, sum * share);
        }
    }

    /// <summary>For each pixel how far the nearest marked one is (Felzenszwalb and Huttenlocher's exact transform).</summary>
    public static float[] DistanceTo(bool[] marked, int w, int h)
    {
        int n = Math.Max(w, h);
        var f = new float[w * h];
        for (int i = 0; i < f.Length; i++) f[i] = marked[i] ? 0 : 1e9f;
        var v = new int[n];
        var z = new float[n + 1];
        var g = new float[n];
        for (int x = 0; x < w; x++) Parabolas(f, x, w, h, v, z, g);
        for (int y = 0; y < h; y++) Parabolas(f, y * w, 1, w, v, z, g);
        for (int i = 0; i < f.Length; i++) f[i] = (float)Math.Sqrt(f[i]);
        return f;
    }

    private static void Parabolas(float[] f, int at, int step, int length, int[] v, float[] z, float[] g)
    {
        for (int q = 0; q < length; q++) g[q] = f[at + q * step];
        int k = 0;
        v[0] = 0;
        z[0] = float.NegativeInfinity;
        z[1] = float.PositiveInfinity;
        for (int q = 1; q < length; q++)
        {
            float s;
            while (true)
            {
                int r = v[k];
                s = (g[q] + q * q - (g[r] + r * r)) / (2 * q - 2 * r);
                if (s > z[k] || k == 0) break;
                k--;
            }
            if (s <= z[k]) v[k] = q; // only at the very start, where everything before is farther away
            else
            {
                k++;
                v[k] = q;
                z[k] = s;
            }
            z[k + 1] = float.PositiveInfinity;
        }
        k = 0;
        for (int q = 0; q < length; q++)
        {
            while (z[k + 1] < q) k++;
            float d = q - v[k];
            f[at + q * step] = d * d + g[v[k]];
        }
    }

    /// <summary>Bitmap to premultiplied pixels.</summary>
    public static int[] Read(Bitmap bitmap)
    {
        var pixels = new int[bitmap.Width * bitmap.Height];
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            for (int y = 0; y < bitmap.Height; y++) Marshal.Copy(data.Scan0 + y * data.Stride, pixels, y * bitmap.Width, bitmap.Width);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
        return pixels;
    }

    public static Bitmap Write(int[] pixels, int w, int h, PixelFormat format)
    {
        var bitmap = new Bitmap(w, h, format);
        var data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, format);
        try
        {
            for (int y = 0; y < h; y++) Marshal.Copy(pixels, y * w, data.Scan0 + y * data.Stride, w);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
        return bitmap;
    }
}

/// <summary>A pointer without the empty space around it. Colours are premultiplied.</summary>
internal sealed class PointerPicture
{
    public int Width, Height;
    public int[] Pixels;

    /// <summary>Drawn dot by dot, so it only grows in whole steps and never gets blurry.</summary>
    public bool Dots;

    /// <summary>
    /// The picture as high or wide as asked for, times a number of pixels. One that's made of dots gets as close as
    /// whole steps allow.
    /// </summary>
    public PointerPicture Scaled(float size, int times)
    {
        float grow = size / Math.Max(Width, Height), close = grow * 1.12f;
        if (Dots) grow = close >= 1 ? (float)Math.Floor(close) : Math.Max(0.25f, (float)Math.Floor(close * 4) / 4);
        int w = Math.Max(1, (int)Math.Round(Width * grow)) * times, h = Math.Max(1, (int)Math.Round(Height * grow)) * times;
        if (Dots && grow >= 1)
        {
            var pixels = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) pixels[y * w + x] = Pixels[y * Height / h * Width + x * Width / w];
            return new PointerPicture { Width = w, Height = h, Pixels = pixels, Dots = true };
        }
        using var from = Pictures.Write(Pixels, Width, Height, PixelFormat.Format32bppPArgb);
        using var to = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(to))
        using (var edges = new ImageAttributes())
        {
            edges.SetWrapMode(WrapMode.TileFlipXY);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(from, new Rectangle(0, 0, w, h), 0, 0, Width, Height, GraphicsUnit.Pixel, edges);
        }
        return new PointerPicture { Width = w, Height = h, Pixels = Pictures.Read(to) };
    }
}
