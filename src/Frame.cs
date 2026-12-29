using System;
using System.Drawing;

namespace Cursors;

/// <summary>The picture the window shows, as plain memory that can go to the screen in one step.</summary>
internal sealed unsafe class Frame : IDisposable
{
    private readonly IntPtr _dc, _section, _before;

    public readonly int Width, Height;
    public readonly uint* Bits;

    public Frame(int width, int height)
    {
        Width = width;
        Height = height;
        var info = new Native.BITMAPINFOHEADER { biSize = 40, biWidth = width, biHeight = -height, biPlanes = 1, biBitCount = 32 };
        _dc = Native.CreateCompatibleDC(IntPtr.Zero);
        _section = Native.CreateDIBSection(_dc, ref info, 0, out IntPtr bits, IntPtr.Zero, 0);
        if (_section == IntPtr.Zero)
        {
            Native.DeleteDC(_dc);
            throw new OutOfMemoryException("No memory for a window of " + width + " by " + height);
        }
        _before = Native.SelectObject(_dc, _section);
        Bits = (uint*)bits;
    }

    /// <summary>Copies a part of the picture to the window.</summary>
    public void Show(Graphics target, Rectangle part)
    {
        IntPtr hdc = target.GetHdc();
        try
        {
            Native.BitBlt(hdc, part.X, part.Y, part.Width, part.Height, _dc, part.X, part.Y, Native.SRCCOPY);
        }
        finally
        {
            target.ReleaseHdc(hdc);
        }
    }

    public void Dispose()
    {
        Native.SelectObject(_dc, _before);
        Native.DeleteObject(_section);
        Native.DeleteDC(_dc);
    }
}

/// <summary>A small picture with see-through parts, on its way into the frame. Colours are premultiplied.</summary>
internal struct Layer
{
    public int X, Y, Width, Height;
    public int[] Pixels;

    /// <summary>Instead of a picture: something in the air, which draws itself.</summary>
    public Loose Air;

    /// <summary>0 to 256.</summary>
    public int Opacity;

    public Rectangle Bounds => new(X, Y, Width, Height);

    /// <summary>The same picture some way further on, and maybe fainter.</summary>
    public Layer At(float x, float y, float opacity = 1)
    {
        var moved = this;
        moved.X += (int)Math.Round(x);
        moved.Y += (int)Math.Round(y);
        moved.Opacity = (int)(Opacity * opacity);
        return moved;
    }

    /// <summary>Draws the part of the layer that lies inside the clip.</summary>
    public unsafe void Draw(Frame frame, Rectangle clip)
    {
        var part = Rectangle.Intersect(clip, Bounds);
        if (part.Width <= 0 || part.Height <= 0 || Opacity <= 0) return;
        uint opacity = (uint)Opacity;
        if (Air != null)
        {
            Air.Draw(frame, part, opacity);
            return;
        }
        fixed (int* pixels = Pixels)
        {
            for (int y = part.Top; y < part.Bottom; y++)
            {
                uint* from = (uint*)pixels + (y - Y) * Width + (part.Left - X), end = from + part.Width, to = frame.Bits + y * frame.Width + part.Left;
                if (opacity >= 256)
                {
                    for (; from < end; from++, to++)
                    {
                        uint s = *from, a = s >> 24;
                        if (a == 0) continue;
                        *to = a == 255 ? s : Over(s, a, *to);
                    }
                }
                else
                {
                    for (; from < end; from++, to++)
                    {
                        uint s = *from;
                        if (s >> 24 == 0) continue;
                        s = (((s & 0xFF00FF) * opacity >> 8) & 0xFF00FF) | (((s >> 8) & 0xFF00FF) * opacity & 0xFF00FF00);
                        *to = Over(s, s >> 24, *to);
                    }
                }
            }
        }
    }

    /// <summary>One premultiplied pixel laid over another.</summary>
    public static uint Over(uint top, uint alpha, uint below)
    {
        uint keep = 256 - alpha;
        return top + ((((below & 0xFF00FF) * keep >> 8) & 0xFF00FF) | (((below >> 8) & 0xFF00FF) * keep & 0xFF00FF00));
    }
}

/// <summary>
/// What the stickers lie on: rings of blue around a point just below the first screen, at its left edge.
/// They belong to the sheet, so they scroll with it.
/// </summary>
internal static unsafe class Rings
{
    private static readonly uint[] Inks = ThereAndBack(0x4F86EE, 0x3A70E4, 0x2F5FD6, 0x3350C8, 0x3644B8, 0x3038A6, 0x292E92, 0x20237A);

    private static uint[] ThereAndBack(params uint[] inks)
    {
        var all = new uint[inks.Length * 2 - 2];
        for (int i = 0; i < all.Length; i++) all[i] = 0xFF000000 | inks[i < inks.Length ? i : all.Length - i];
        return all;
    }

    /// <summary>
    /// One row of the rings from left to right (without right), around a centre, each ring as wide as told. The first
    /// ones can be left out, up to a distance, and the centre is where the next one starts.
    /// </summary>
    public static void Row(uint* row, int y, int left, int right, double centreX, double centreY, double wide, double leftOut)
    {
        double down = y + 0.5 - centreY, down2 = down * down;
        int x = left;
        for (; x < right && x + 0.5 < centreX; x++) row[x] = At(leftOut + Distance(x, centreX, down2), wide);
        if (x >= right) return;

        // From here on the distance only grows, so every ring is one run of the same colour with a soft end.
        int ring = (int)Math.Max(0, (leftOut + Distance(x, centreX, down2) - 0.5) / wide);
        while (x < right)
        {
            uint ink = Inks[ring % Inks.Length], next = Inks[(ring + 1) % Inks.Length];
            double edge = (ring + 1) * wide - leftOut, solid = Math.Max(0, edge - 0.5), reach = solid * solid - down2;
            int end = reach <= 0 ? x : (int)Math.Min(right, Math.Ceiling(centreX + Math.Sqrt(reach) - 0.5));
            for (; x < end; x++) row[x] = ink;
            for (; x < right; x++)
            {
                double into = Distance(x, centreX, down2) - edge + 0.5;
                if (into >= 1) break;
                row[x] = Mix(ink, next, into);
            }
            ring++;
        }
    }

    private static double Distance(int x, double centreX, double down2)
    {
        double across = x + 0.5 - centreX;
        return Math.Sqrt(across * across + down2);
    }

    private static uint At(double distance, double wide)
    {
        int nearest = (int)Math.Round(distance / wide);
        double into = distance - nearest * wide + 0.5;
        if (nearest > 0 && into > 0 && into < 1) return Mix(Inks[(nearest - 1) % Inks.Length], Inks[nearest % Inks.Length], into);
        return Inks[(int)(distance / wide) % Inks.Length];
    }

    public static uint Mix(uint a, uint b, double share)
    {
        uint k = (uint)(256 * Math.Max(0, Math.Min(1, share))), keep = 256 - k;
        return 0xFF000000
               | ((((a & 0xFF00FF) * keep + (b & 0xFF00FF) * k) >> 8) & 0xFF00FF)
               | ((((a & 0x00FF00) * keep + (b & 0x00FF00) * k) >> 8) & 0x00FF00);
    }
}
