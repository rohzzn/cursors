using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Cursors;

/// <summary>
/// The foil packet the app comes in: pictures of it whole, being torn open in thirty steps, and open, for one size.
/// Their places count from the corner of the whole picture. They're in packet\, made by tools\packet.
/// </summary>
internal sealed class Packet
{
    private const int PictureHeight = 1000;

    // Only the upper part changes while it's torn open. The numbers are pixels of the pictures.
    private static readonly Rectangle Everything = new(0, 0, 928, PictureHeight), Upper = new(128, 32, 720, 408), Torn = new(600, 96, 240, 208);
    private static readonly int[] StepAt =
    {
        12, 24, 36, 50, 64, 80, 100, 130, 165, 200, 240, 280, 320, 360, 400, 440, 480, 520, 560, 600, 640, 680, 720, 760, 800, 840, 880, 920, 960, 1000,
    };

    private readonly float _scale, _unit;
    private readonly int _split; // the row where the upper part ends
    private readonly Layer[] _steps = new Layer[StepAt.Length];

    public readonly int Tall;

    /// <summary>The upper part, whole, and the lower part, which is always the same.</summary>
    public readonly Layer Closed, Rest;

    /// <summary>The upper part when it's open: all of it, and only the front, which hides what's still inside.</summary>
    public Layer Open, Front;

    public Layer Shadow, OpenShadow;

    /// <summary>The strip that's torn off, and the open packet, when they fly through the window.</summary>
    public Loose Strip, Empty;

    /// <summary>Whether everything is here that it takes to open it.</summary>
    public volatile bool IsReady;

    /// <param name="tall">The height of the pictures in pixels.</param>
    /// <param name="unit">Pixels per unit of the design.</param>
    public Packet(int tall, float unit)
    {
        Tall = tall;
        _unit = unit;
        _scale = tall / (float)PictureHeight;
        _split = (int)(Upper.Bottom * _scale);
        var whole = Read("whole", Everything, tall);
        Closed = Cut(whole, 0, _split);
        Rest = Cut(whole, _split, whole.Height);
        Shadow = ShadowOf(whole);
    }

    /// <summary>Reads everything else, which takes a moment. The steps are only needed to tear it open.</summary>
    public void Load(bool steps = true)
    {
        Parallel.For(0, steps ? _steps.Length + 3 : 1, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 2) }, i =>
        {
            if (i >= 3) _steps[i - 3] = Read("tear-" + StepAt[i - 3].ToString("0000"), Upper, _split);
            else if (i == 0) Open = Read("open", Upper, _split);
            else if (i == 1) Front = Read("front", Upper, _split);
            else
            {
                var strip = Read("strip", Torn, Tall);
                Strip = new Loose(strip.Pixels, strip.Width, strip.Height, 7 * _unit, 0.4f) { Middle = new PointF(strip.X + strip.Width / 2f, strip.Y + strip.Height / 2f) };
            }
        });
        var open = new Layer { Width = Rest.Width, Height = Tall, Pixels = new int[Rest.Width * Tall], Opacity = 256 };
        Array.Copy(Rest.Pixels, 0, open.Pixels, _split * open.Width, Rest.Pixels.Length);
        for (int y = 0; y < Open.Height; y++) Array.Copy(Open.Pixels, y * Open.Width, open.Pixels, (Open.Y + y) * open.Width + Open.X, Open.Width);
        OpenShadow = ShadowOf(open);
        Empty = new Loose(open.Pixels, open.Width, open.Height, OpenShadow) { Middle = new PointF(open.Width / 2f, open.Height / 2f) };
        IsReady = true;
    }

    /// <summary>The upper part, torn open by a share.</summary>
    public Layer TornBy(float share)
    {
        int nearest = -1;
        float far = share;
        for (int i = 0; i < _steps.Length; i++)
        {
            float away = Math.Abs(StepAt[i] / 1000f - share);
            if (_steps[i].Pixels == null || away >= far) continue;
            nearest = i;
            far = away;
        }
        return nearest < 0 ? Closed : _steps[nearest];
    }

    /// <summary>The middle of the packet, which isn't the middle of its picture.</summary>
    public PointF Middle => new(409.5f * _scale, 488 * _scale);

    /// <summary>Whether a place is on it.</summary>
    public bool Contains(float x, float y)
    {
        var part = y < _split ? Closed : Rest;
        int i = (int)x - part.X, j = (int)y - part.Y;
        return i >= 0 && j >= 0 && i < part.Width && j < part.Height && (uint)part.Pixels[j * part.Width + i] >> 24 > 128;
    }

    /// <summary>Where something comes out of the open packet, from the left (0) to the right (1) of the opening.</summary>
    public PointF Opening(float share) => new((146 + 600 * share) * _scale, (132 + 56 * share) * _scale);

    // ---- Making them ---------------------------------------------------------------------------

    private static Layer Cut(Layer whole, int top, int bottom)
    {
        var part = new Layer { Y = top, Width = whole.Width, Height = bottom - top, Pixels = new int[whole.Width * (bottom - top)], Opacity = 256 };
        Array.Copy(whole.Pixels, top * whole.Width, part.Pixels, 0, part.Pixels.Length);
        return part;
    }

    /// <summary>
    /// One of the pictures, in the size that's needed. The files have the colours in their upper half and in the lower one
    /// how solid it is.
    /// </summary>
    /// <param name="place">Where it belongs in the whole picture.</param>
    /// <param name="end">The row it has to end at.</param>
    private unsafe Layer Read(string name, Rectangle place, int end)
    {
        using var file = typeof(Packet).Assembly.GetManifestResourceStream("packet/" + name + ".jpg");
        using var picture = new Bitmap(file);
        int left = (int)(place.Left * _scale), top = (int)(place.Top * _scale);
        int w = (int)Math.Ceiling(place.Right * _scale) - left, h = Math.Min(end, (int)Math.Ceiling(place.Bottom * _scale)) - top;
        var made = new Layer { X = left, Y = top, Width = w, Height = h, Pixels = new int[w * h], Opacity = 256 };
        Spans(place.X, place.Width, left, w, out var firstX, out var sharesX);
        Spans(place.Y, place.Height, top, h, out var firstY, out var sharesY);

        var data = picture.LockBits(new Rectangle(0, 0, picture.Width, picture.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            byte* colours = (byte*)data.Scan0, solid = colours + place.Height * data.Stride;
            for (int y = 0, i = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++, i++)
                {
                    float a = 0, r = 0, g = 0, b = 0;
                    for (int j = 0; j < sharesY[y].Length; j++)
                    {
                        int at = (firstY[y] + j) * data.Stride + firstX[x] * 3;
                        foreach (float across in sharesX[x])
                        {
                            // The files aren't quite exact, so nearly nothing is nothing and nearly solid is solid.
                            float much = (solid[at] - 10) * (1 / 235f);
                            if (much > 0)
                            {
                                much = across * sharesY[y][j] * (much > 1 ? 1 : much);
                                a += much;
                                b += much * colours[at];
                                g += much * colours[at + 1];
                                r += much * colours[at + 2];
                            }
                            at += 3;
                        }
                    }
                    if (a > 0.002f) made.Pixels[i] = (int)((uint)(a * 255 + 0.5f) << 24 | (uint)(r + 0.5f) << 16 | (uint)(g + 0.5f) << 8 | (uint)(b + 0.5f));
                }
            }
        }
        finally
        {
            picture.UnlockBits(data);
        }
        return made;
    }

    /// <summary>For each new pixel in a row the ones it's made of, and how much of each. When it's made larger, two each.</summary>
    private void Spans(int from, int length, int start, int count, out int[] first, out float[][] shares)
    {
        first = new int[count];
        shares = new float[count][];
        for (int i = 0; i < count; i++)
        {
            float low = (start + i) / _scale - from, high = low + 1 / _scale;
            if (_scale > 1)
            {
                low = (low + high) / 2 - 0.5f;
                high = low + 1;
            }
            int a = Math.Max(0, (int)Math.Floor(low)), b = Math.Min(length, (int)Math.Ceiling(high - 0.001f));
            first[i] = Math.Min(a, length - 1);
            shares[i] = new float[Math.Max(1, b - first[i])];
            for (int j = 0; j < shares[i].Length; j++) shares[i][j] = Math.Max(0, Math.Min(high, first[i] + j + 1) - Math.Max(low, first[i] + j)) / (high - low);
        }
    }

    /// <summary>A soft shadow far below it, and a small one close to it.</summary>
    private Layer ShadowOf(Layer picture)
    {
        int room = (int)Math.Ceiling(44 * _unit), down = (int)Math.Round(16 * _unit), close = (int)Math.Round(4 * _unit);
        int w = picture.Width + 2 * room, h = picture.Height + 2 * room + down;
        float[] wide = new float[w * h], near = new float[w * h];
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                float a = ((uint)picture.Pixels[y * picture.Width + x] >> 24) / 255f;
                if (a <= 0) continue;
                wide[(y + room + down) * w + x + room] = a;
                near[(y + room + close) * w + x + room] = a;
            }
        }
        Parallel.Invoke(() => Pictures.Blur(wide, w, h, 17 * _unit), () => Pictures.Blur(near, w, h, 4 * _unit));
        var shadow = new Layer { X = -room, Y = -room, Width = w, Height = h, Pixels = new int[w * h], Opacity = 256 };
        for (int i = 0; i < wide.Length; i++) shadow.Pixels[i] = (int)Pictures.Paint(Theme.ShadowInk, 1 - (1 - 0.62f * wide[i]) * (1 - 0.4f * near[i]));
        return shadow;
    }
}

/// <summary>
/// Something flat in the air: larger or smaller, turned some more, with its shadow a way below it. It looks different in
/// every picture the screen shows, so it's never made into one of its own but drawn straight into the frame.
/// </summary>
internal sealed class Loose
{
    private readonly int[] _front, _cast; // the shadow has some room round it
    private readonly int _width, _height, _castWidth, _castHeight;
    private readonly float _castX, _castY; // where the middle of the front is in it
    private readonly int[][] _smaller = Array.Empty<int[]>();
    private float _x, _y, _size, _cos, _sin, _down; // how it is in the air now

    /// <summary>Where its middle was before it came loose.</summary>
    public PointF Middle;

    public Loose(int[] front, int width, int height, float soft, float dark)
    {
        int room = (int)Math.Ceiling(3 * soft);
        _front = front;
        _width = width;
        _height = height;
        _castWidth = width + 2 * room;
        _castHeight = height + 2 * room;
        var cast = new float[_castWidth * _castHeight];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++) cast[(y + room) * _castWidth + x + room] = ((uint)front[y * width + x] >> 24) / 255f;
        Pictures.Blur(cast, _castWidth, _castHeight, soft);
        _cast = new int[cast.Length];
        for (int i = 0; i < cast.Length; i++) _cast[i] = (int)Pictures.Paint(Theme.ShadowInk, dark * cast[i]);
        _castX = _castWidth / 2f;
        _castY = _castHeight / 2f;
        _smaller = Smaller(front, width, height, 2);
    }

    /// <summary>With a shadow that's there already.</summary>
    public Loose(int[] front, int width, int height, Layer shadow)
    {
        _front = front;
        _width = width;
        _height = height;
        _cast = shadow.Pixels;
        _castWidth = shadow.Width;
        _castHeight = shadow.Height;
        _castX = width / 2f - shadow.X;
        _castY = height / 2f - shadow.Y;
    }

    /// <summary>Puts it in the air with its middle at a place in the window, turned clockwise by some radians.</summary>
    public Layer At(float x, float y, float size = 1, float turned = 0, float shadowDown = 0)
    {
        _x = x;
        _y = y;
        _size = size;
        _cos = (float)Math.Cos(turned);
        _sin = (float)Math.Sin(turned);
        _down = shadowDown;
        float reachX = Math.Max(_castX, _castWidth - _castX), reachY = Math.Max(_castY, _castHeight - _castY);
        float wide = (reachX * Math.Abs(_cos) + reachY * Math.Abs(_sin)) * size + 1, tall = (reachX * Math.Abs(_sin) + reachY * Math.Abs(_cos)) * size + 1;
        int left = (int)Math.Floor(x - wide), top = (int)Math.Floor(y - tall);
        return new Layer { X = left, Y = top, Width = (int)Math.Ceiling(x + wide) - left, Height = (int)Math.Ceiling(y + tall + shadowDown) - top, Air = this, Opacity = 256 };
    }

    /// <summary>Draws what there is of it in a part of the frame. Places in the pictures are counted in 65536ths of a pixel.</summary>
    public unsafe void Draw(Frame frame, Rectangle part, uint opacity)
    {
        // Something small is drawn from a picture that has been made smaller already.
        int level = 0;
        for (float left = _size; left < 0.7f && level < _smaller.Length; left *= 2) level++;
        int[] front = level == 0 ? _front : _smaller[level - 1];
        int width = Math.Max(1, _width >> level), height = Math.Max(1, _height >> level);

        // One step to the right in the window is this far in the picture, and one step down is as far at a right angle to it.
        float alongX = _cos / _size, alongY = -_sin / _size, share = 1f / (1 << level);
        int castStepX = Fixed(alongX), castStepY = Fixed(alongY), stepX = Fixed(alongX * share), stepY = Fixed(alongY * share);
        fixed (int* fronts = front, casts = _cast)
        {
            for (int y = part.Top; y < part.Bottom; y++)
            {
                float py = y + 0.5f - _y, across = -py * alongY, down = py * alongX;
                float startX = across + _down * alongY + _castX, startY = down - _down * alongX + _castY;
                float from = part.Left + 0.5f - _x, to = from + part.Width;
                Narrow(ref from, ref to, startX, alongX, _castWidth);
                Narrow(ref from, ref to, startY, alongY, _castHeight);
                int left = Math.Max(part.Left, (int)Math.Floor(from + _x - 0.5f)), right = Math.Min(part.Right, (int)Math.Ceiling(to + _x + 0.5f));
                float px = left + 0.5f - _x;
                int castX = Fixed(startX + px * alongX), castY = Fixed(startY + px * alongY);
                int frontX = Fixed((across + px * alongX + _width / 2f) * share - 0.5f), frontY = Fixed((down + px * alongY + _height / 2f) * share - 0.5f);
                uint* at = frame.Bits + y * frame.Width + left, end = frame.Bits + y * frame.Width + right;
                for (; at < end; at++, castX += castStepX, castY += castStepY, frontX += stepX, frontY += stepY)
                {
                    uint pixel = 0;
                    int x0 = frontX >> 16, y0 = frontY >> 16;
                    if ((uint)x0 < width - 1 && (uint)y0 < height - 1)
                    {
                        uint* near = (uint*)fronts + y0 * width + x0;
                        uint a = near[0], b = near[1], c = near[width], d = near[width + 1];
                        if (a == b && c == d && a == c) pixel = a;
                        else
                        {
                            uint fx = (uint)frontX >> 12 & 15, fy = (uint)frontY >> 12 & 15, ka = (16 - fx) * (16 - fy), kb = fx * (16 - fy), kc = (16 - fx) * fy, kd = fx * fy;
                            pixel = (((a & 0xFF00FF) * ka + (b & 0xFF00FF) * kb + (c & 0xFF00FF) * kc + (d & 0xFF00FF) * kd) >> 8 & 0xFF00FF)
                                    | ((a >> 8 & 0xFF00FF) * ka + (b >> 8 & 0xFF00FF) * kb + (c >> 8 & 0xFF00FF) * kc + (d >> 8 & 0xFF00FF) * kd & 0xFF00FF00);
                        }
                    }
                    // The shadow is so soft that the nearest pixel of it will do.
                    if (pixel >> 24 < 255 && (uint)(castX >> 16) < _castWidth && (uint)(castY >> 16) < _castHeight)
                        pixel = Layer.Over(pixel, pixel >> 24, (uint)casts[(castY >> 16) * _castWidth + (castX >> 16)]);
                    if (opacity < 256) pixel = Pictures.Times(pixel, opacity / 256f);
                    if (pixel >> 24 != 0) *at = pixel >> 24 == 255 ? pixel : Layer.Over(pixel, pixel >> 24, *at);
                }
            }
        }
    }

    private static int Fixed(float v) => (int)Math.Round(v * 65536);

    /// <summary>Leaves out the steps at which a place that moves evenly isn't between 0 and a length.</summary>
    private static void Narrow(ref float from, ref float to, float start, float step, float length)
    {
        if (Math.Abs(step) < 1e-6f)
        {
            if (start < 0 || start > length) to = from;
            return;
        }
        float a = -start / step, b = (length - start) / step;
        from = Math.Max(from, Math.Min(a, b));
        to = Math.Max(from, Math.Min(to, Math.Max(a, b)));
    }

    /// <summary>The picture in half its size, a quarter, and so on.</summary>
    private static int[][] Smaller(int[] picture, int width, int height, int times)
    {
        var all = new int[times][];
        for (int i = 0; i < times; i++)
        {
            int w = Math.Max(1, width >> 1), h = Math.Max(1, height >> 1);
            var small = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) small[y * w + x] = (int)Pictures.Average(picture, width, height, 2 * x + 1, 2 * y + 1, 2, 2);
            all[i] = picture = small;
            width = w;
            height = h;
        }
        return all;
    }
}
