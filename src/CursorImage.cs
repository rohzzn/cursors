using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Cursors;

/// <summary>Minimal, dependency-free reader of Windows cursor files (ICO/CUR containers and RIFF ACON animations).</summary>
internal static class CursorDecoder
{
    private sealed class RawImage
    {
        public int Width, Height;
        public int[] Pixels; // straight (non-premultiplied) ARGB
    }

    /// <summary>Up to this size a cursor is made of dots you can count, so it's enlarged dot by dot.</summary>
    private const int SmallestSmooth = 49;

    // Colour used for "invert screen" pixels of monochrome cursors, as they would appear on white paper.
    private const int InvertColor = unchecked((int)0xFF17171C);

    /// <summary>The picture of a .cur or .ani file for a sticker, or null. Of an animation it's the first frame with something in it.</summary>
    /// <param name="size">How large the pointer is going to be, in pixels.</param>
    /// <param name="detail">How many times as large a picture it asks for, if there is one.</param>
    /// <param name="smooth">Smooths even the smallest ones, which suits drawings that were only made small.</param>
    public static PointerPicture Read(string path, float size, float detail, bool smooth)
    {
        try
        {
            byte[] data = File.ReadAllBytes(path);
            bool moves = data.Length >= 12 && Ascii(data, 0) == "RIFF" && Ascii(data, 8) == "ACON";
            if (!moves) return Read(data, 0, data.Length, size, detail, smooth);
            return Frames(data).Select(f => Read(data, f.Key, f.Value, size, detail, smooth)).FirstOrDefault(p => p != null);
        }
        catch
        {
            return null;
        }
    }

    private static PointerPicture Read(byte[] data, int start, int length, float size, float detail, bool smooth)
    {
        try
        {
            var sizes = Sizes(data, start, length);
            var image = DecodeIconGroup(data, start, length, (int)(size * detail));
            // Some files have a size in them that nobody drew anything in, so then it's the largest of the others.
            for (int i = sizes.Count - 1; i >= 0 && (image == null || Box(image).IsEmpty); i--) image = DecodeIconGroup(data, start, length, sizes[i]);
            if (image == null) return null;
            if (!FewColours(image)) return Trim(image, dots: !smooth && sizes[sizes.Count - 1] < SmallestSmooth);

            // Drawn in one or two colours: of its sizes, the one that fills the space best in whole steps.
            PointerPicture best = null;
            float bestSize = 0;
            foreach (int candidate in sizes)
            {
                var picture = DecodeIconGroup(data, start, length, candidate) is RawImage raw && FewColours(raw) ? Trim(raw, dots: true) : null;
                if (picture == null) continue;
                int side = Math.Max(picture.Width, picture.Height);
                float grown = side * (float)Math.Floor(size / side * 1.12f);
                if (best != null && grown <= bestSize + 0.5f) continue;
                best = picture;
                bestSize = grown;
            }
            return bestSize > 0 ? best : Trim(image, dots: false);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>A plain image, such as a cursor site's PNG rendering, and the dot in it that points if that can be seen.</summary>
    public static PointerPicture ReadImage(string path, out Bitmap pointer, out Point hotspot)
    {
        pointer = null;
        hotspot = Point.Empty;
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var source = new Bitmap(stream);
            var img = ToRaw(source);
            Point? mark = RemoveHotspotMark(img);
            var picture = Trim(img, dots: Math.Max(img.Width, img.Height) < SmallestSmooth);
            if (picture == null) return null;
            pointer = AsPointer(img, mark, out hotspot);
            return picture;
        }
        catch
        {
            return null;
        }
    }

    private const int PointerSize = 32;

    /// <summary>
    /// The site shows a pointer of 32 dots in the middle of a larger picture; this is those 32 again. Without a mark
    /// for the dot that points, it's the first one from the top left, as with most arrows.
    /// </summary>
    private static Bitmap AsPointer(RawImage img, Point? mark, out Point hotspot)
    {
        var box = Box(img);
        if (mark == null)
        {
            int nearest = int.MaxValue;
            mark = box.Location;
            for (int y = box.Top; y < box.Bottom; y++)
                for (int x = box.Left; x < box.Right; x++)
                    if ((uint)img.Pixels[y * img.Width + x] >> 24 > 90 && x - box.X + y - box.Y < nearest)
                    {
                        nearest = x - box.X + y - box.Y;
                        mark = new Point(x, y);
                    }
        }
        int side = Math.Max(PointerSize, Math.Max(box.Width, box.Height));
        int left = Math.Min(mark.Value.X, Math.Max(0, Math.Min(img.Width - side, box.X - (side - box.Width) / 2)));
        int top = Math.Min(mark.Value.Y, Math.Max(0, Math.Min(img.Height - side, box.Y - (side - box.Height) / 2)));
        hotspot = new Point(mark.Value.X - left, mark.Value.Y - top);
        using var whole = ToBitmap(img);
        var pointer = new Bitmap(side, side, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(pointer);
        g.CompositingMode = CompositingMode.SourceCopy;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(whole, new Rectangle(0, 0, side, side), new Rectangle(left, top, side, side), GraphicsUnit.Pixel);
        return pointer;
    }

    private static List<int> Sizes(byte[] d, int offset, int length)
    {
        var sizes = new List<int>();
        if (length < 6) return sizes;
        int count = BitConverter.ToUInt16(d, offset + 4);
        for (int i = 0; i < count && 6 + (i + 1) * 16 <= length; i++)
        {
            int e = offset + 6 + i * 16, size = Math.Max(d[e] == 0 ? 256 : d[e], d[e + 1] == 0 ? 256 : d[e + 1]);
            if (!sizes.Contains(size)) sizes.Add(size);
        }
        sizes.Sort();
        return sizes;
    }

    private static bool FewColours(RawImage img)
    {
        var seen = new HashSet<int>();
        foreach (int pixel in img.Pixels)
            if ((uint)pixel >> 24 > 12 && seen.Add(pixel & 0xFFFFFF) && seen.Count > 4) return false;
        return seen.Count > 0;
    }

    /// <summary>The part of the picture with anything in it.</summary>
    private static Rectangle Box(RawImage f)
    {
        int minX = f.Width, minY = f.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < f.Height; y++)
        {
            int row = y * f.Width;
            for (int x = 0; x < f.Width; x++)
            {
                if ((uint)f.Pixels[row + x] >> 24 <= 12) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }
        return maxX < 0 ? Rectangle.Empty : new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private static PointerPicture Trim(RawImage f, bool dots)
    {
        var box = Box(f);
        if (box.IsEmpty) return null;
        var pixels = new int[box.Width * box.Height];
        for (int y = 0; y < box.Height; y++)
        {
            for (int x = 0; x < box.Width; x++)
            {
                uint p = (uint)f.Pixels[(box.Y + y) * f.Width + box.X + x], a = p >> 24;
                pixels[y * box.Width + x] = (int)(a << 24 | (p >> 16 & 255) * a / 255 << 16 | (p >> 8 & 255) * a / 255 << 8 | (p & 255) * a / 255);
            }
        }
        return new PointerPicture { Width = box.Width, Height = box.Height, Pixels = pixels, Dots = dots };
    }

    // rw-designer's cursor previews mark the hotspot with a dotted gray cross: #7F7F7F dots 2, 4, 6 and 8 px from it
    // along each axis, fading out, drawn where the cursor is transparent. It isn't part of the cursor, so it goes.
    private static readonly int[] HotspotMarkAlpha = { 0xFF, 0xFF, 0x9F, 0x3E };

    private static Point? RemoveHotspotMark(RawImage img)
    {
        int bestScore = 0, bestX = 0, bestY = 0;
        for (int y = 0; y < img.Height; y++)
        {
            for (int x = 0; x < img.Width; x++)
            {
                int score = 0;
                for (int i = 0; i < HotspotMarkAlpha.Length; i++)
                {
                    int d = 2 * (i + 1), a = HotspotMarkAlpha[i];
                    score += IsMarkDot(img, x - d, y, a) + IsMarkDot(img, x + d, y, a) + IsMarkDot(img, x, y - d, a) + IsMarkDot(img, x, y + d, a);
                }
                if (score <= bestScore) continue;
                bestScore = score;
                bestX = x;
                bestY = y;
            }
        }
        if (bestScore < 3) return null;
        for (int i = 0; i < HotspotMarkAlpha.Length; i++)
        {
            int d = 2 * (i + 1);
            FixMarkDot(img, bestX - d, bestY, 0, 1);
            FixMarkDot(img, bestX + d, bestY, 0, 1);
            FixMarkDot(img, bestX, bestY - d, 1, 0);
            FixMarkDot(img, bestX, bestY + d, 1, 0);
        }
        return new Point(bestX, bestY);
    }

    /// <summary>
    /// The cursor is drawn over the mark, so a dot shows as more coverage than the two pixels beside it across the arm.
    /// Such a pixel is rebuilt from that pair: a bare dot becomes transparent, a dot under a glow takes the glow's color.
    /// Pixels the mark doesn't show through, such as opaque outlines, are left alone.
    /// </summary>
    private static void FixMarkDot(RawImage img, int x, int y, int acrossX, int acrossY)
    {
        if (x < 0 || y < 0 || x >= img.Width || y >= img.Height) return;
        uint pixel = (uint)img.Pixels[y * img.Width + x];
        uint a = PixelOrClear(img, x - acrossX, y - acrossY), b = PixelOrClear(img, x + acrossX, y + acrossY);
        if (pixel >> 24 <= Math.Max(a >> 24, b >> 24) + 8) return;
        uint mixed = 0;
        for (int shift = 0; shift < 32; shift += 8)
            mixed |= ((((a >> shift) & 0xFF) + ((b >> shift) & 0xFF)) / 2) << shift;
        img.Pixels[y * img.Width + x] = unchecked((int)mixed);
    }

    private static uint PixelOrClear(RawImage img, int x, int y) =>
        x < 0 || y < 0 || x >= img.Width || y >= img.Height ? 0u : (uint)img.Pixels[y * img.Width + x];

    private static int IsMarkDot(RawImage img, int x, int y, int alpha) =>
        x >= 0 && y >= 0 && x < img.Width && y < img.Height && img.Pixels[y * img.Width + x] == unchecked((int)((uint)alpha << 24 | 0x7F7F7F)) ? 1 : 0;

    private static Bitmap ToBitmap(RawImage img)
    {
        var bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
        var bd = bmp.LockBits(new Rectangle(0, 0, img.Width, img.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < img.Height; y++)
                Marshal.Copy(img.Pixels, y * img.Width, bd.Scan0 + y * bd.Stride, img.Width);
        }
        finally
        {
            bmp.UnlockBits(bd);
        }
        return bmp;
    }

    /// <summary>Where the frames of an animation are inside its file, and how long, beginning with the one it starts with.</summary>
    private static List<KeyValuePair<int, int>> Frames(byte[] d)
    {
        int first = 0;
        var icons = new List<KeyValuePair<int, int>>();

        void Walk(int from, int end)
        {
            int p = from;
            while (p + 8 <= end)
            {
                string id = Ascii(d, p);
                int len = BitConverter.ToInt32(d, p + 4);
                int body = p + 8;
                if (len < 0 || body + len > end) len = end - body;
                switch (id)
                {
                    case "LIST":
                        if (len >= 4) Walk(body + 4, body + len);
                        break;
                    case "seq ":
                        if (len >= 4) first = BitConverter.ToInt32(d, body);
                        break;
                    case "icon":
                        icons.Add(new KeyValuePair<int, int>(body, len));
                        break;
                }
                p = body + len + (len & 1);
            }
        }

        Walk(12, Math.Min(d.Length, 8 + Math.Max(0, BitConverter.ToInt32(d, 4))));
        if (first > 0 && first < icons.Count) icons.Insert(0, icons[first]);
        return icons;
    }

    /// <summary>Decodes the smallest image in an ICO/CUR directory that is at least so large, or else the largest.</summary>
    private static RawImage DecodeIconGroup(byte[] d, int offset, int length, int need)
    {
        if (length < 6 || offset + length > d.Length) return null;
        int type = BitConverter.ToUInt16(d, offset + 2);
        int count = BitConverter.ToUInt16(d, offset + 4);
        if ((type != 1 && type != 2) || count == 0 || 6 + count * 16 > length) return null;

        int best = -1, bestSize = 0, bestDepth = 0;
        bool bestFits = false;
        for (int i = 0; i < count; i++)
        {
            int e = offset + 6 + i * 16;
            int w = d[e] == 0 ? 256 : d[e];
            int h = d[e + 1] == 0 ? 256 : d[e + 1];
            int size = Math.Max(w, h);
            int imgOff = offset + BitConverter.ToInt32(d, e + 12);
            int imgLen = BitConverter.ToInt32(d, e + 8);
            if (imgOff < offset || imgLen <= 0 || imgOff + Math.Min(imgLen, 16) > d.Length) continue;
            int depth = IsPng(d, imgOff) ? 32 : (imgOff + 16 <= d.Length ? BitConverter.ToUInt16(d, imgOff + 14) : 0);
            bool fits = size >= need;

            bool better;
            if (best < 0) better = true;
            else if (fits != bestFits) better = fits;
            else if (size != bestSize) better = fits ? size < bestSize : size > bestSize;
            else better = depth > bestDepth;

            if (better)
            {
                best = i;
                bestSize = size;
                bestDepth = depth;
                bestFits = fits;
            }
        }
        if (best < 0) return null;

        int be = offset + 6 + best * 16;
        int off = offset + BitConverter.ToInt32(d, be + 12);
        int len = Math.Min(BitConverter.ToInt32(d, be + 8), d.Length - off);
        return IsPng(d, off) ? DecodePng(d, off, len) : DecodeDib(d, off, len);
    }

    private static RawImage DecodePng(byte[] d, int off, int len)
    {
        using var ms = new MemoryStream(d, off, len, false);
        using var png = new Bitmap(ms);
        return ToRaw(png);
    }

    private static RawImage ToRaw(Bitmap source)
    {
        int w = source.Width, h = source.Height;
        using var argb = source.Clone(new Rectangle(0, 0, w, h), PixelFormat.Format32bppArgb);
        var img = new RawImage { Width = w, Height = h, Pixels = new int[w * h] };
        var bd = argb.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < h; y++)
                Marshal.Copy(bd.Scan0 + y * bd.Stride, img.Pixels, y * w, w);
        }
        finally
        {
            argb.UnlockBits(bd);
        }
        return img;
    }

    private static RawImage DecodeDib(byte[] d, int off, int len)
    {
        int end = off + len;
        if (len < 40) return null;
        int headerSize = BitConverter.ToInt32(d, off);
        if (headerSize < 40) return null;
        int w = BitConverter.ToInt32(d, off + 4);
        int fullH = BitConverter.ToInt32(d, off + 8);
        int bpp = BitConverter.ToUInt16(d, off + 14);
        int compression = BitConverter.ToInt32(d, off + 16);
        int clrUsed = BitConverter.ToInt32(d, off + 32);
        bool bottomUp = fullH > 0;
        int h = Math.Abs(fullH) / 2;
        if (w <= 0 || h <= 0 || w > 1024 || h > 1024) return null;
        if (bpp != 1 && bpp != 4 && bpp != 8 && bpp != 24 && bpp != 32) return null;
        if (compression != 0 && compression != 3) return null;

        int palOff = off + headerSize + (compression == 3 && headerSize == 40 ? 12 : 0);
        int palCount = bpp <= 8 ? (clrUsed > 0 && clrUsed <= 256 ? clrUsed : 1 << bpp) : 0;
        int xorOff = palOff + palCount * 4;
        int xorStride = ((w * bpp + 31) / 32) * 4;
        int andOff = xorOff + xorStride * h;
        int andStride = ((w + 31) / 32) * 4;
        if (xorOff + xorStride * h > end) return null;
        bool hasAnd = andOff + andStride * h <= end;

        var px = new int[w * h];
        bool anyAlpha = false;

        for (int y = 0; y < h; y++)
        {
            int srcRow = bottomUp ? h - 1 - y : y;
            int xr = xorOff + srcRow * xorStride;
            int ar = andOff + srcRow * andStride;
            int dst = y * w;
            for (int x = 0; x < w; x++)
            {
                int b, g, r, a = 255;
                switch (bpp)
                {
                    case 32:
                        b = d[xr + x * 4]; g = d[xr + x * 4 + 1]; r = d[xr + x * 4 + 2]; a = d[xr + x * 4 + 3];
                        if (a != 0) anyAlpha = true;
                        break;
                    case 24:
                        b = d[xr + x * 3]; g = d[xr + x * 3 + 1]; r = d[xr + x * 3 + 2];
                        break;
                    default:
                        int idx = bpp == 8 ? d[xr + x]
                            : bpp == 4 ? (d[xr + x / 2] >> (x % 2 == 0 ? 4 : 0)) & 0xF
                            : (d[xr + x / 8] >> (7 - x % 8)) & 1;
                        if (idx >= palCount) idx = 0;
                        int pe = palOff + idx * 4;
                        b = d[pe]; g = d[pe + 1]; r = d[pe + 2];
                        break;
                }

                bool masked = hasAnd && ((d[ar + x / 8] >> (7 - x % 8)) & 1) == 1;
                if (bpp == 32)
                {
                    px[dst + x] = (a << 24) | (r << 16) | (g << 8) | b;
                }
                else if (masked)
                {
                    px[dst + x] = (r | g | b) == 0 ? 0 : InvertColor;
                }
                else
                {
                    px[dst + x] = unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
                }
            }
        }

        if (bpp == 32 && !anyAlpha)
        {
            // Legacy 32bpp image without alpha: transparency comes from the AND mask.
            for (int y = 0; y < h; y++)
            {
                int ar = andOff + (bottomUp ? h - 1 - y : y) * andStride;
                for (int x = 0; x < w; x++)
                {
                    bool masked = hasAnd && ((d[ar + x / 8] >> (7 - x % 8)) & 1) == 1;
                    int rgb = px[y * w + x] & 0xFFFFFF;
                    px[y * w + x] = masked ? (rgb == 0 ? 0 : InvertColor) : unchecked((int)0xFF000000) | rgb;
                }
            }
        }

        return new RawImage { Width = w, Height = h, Pixels = px };
    }

    private static bool IsPng(byte[] d, int off) =>
        off + 8 <= d.Length && d[off] == 0x89 && d[off + 1] == 0x50 && d[off + 2] == 0x4E && d[off + 3] == 0x47;

    private static string Ascii(byte[] d, int off) => off + 4 <= d.Length ? Encoding.ASCII.GetString(d, off, 4) : "";
}
