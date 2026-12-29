using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Cursors;

/// <summary>
/// A window without a title bar that still behaves like every other: Windows' shadow and round corners, snapping,
/// Windows 11's snap layouts on the maximize key, and edges to pull at.
/// </summary>
internal sealed partial class MainWindow
{
    private bool _inWindowPosChanged;

    private int FrameThickness
    {
        get
        {
            try
            {
                return Native.GetSystemMetricsForDpi(Native.SM_CYSIZEFRAME, (uint)_dpi) + Native.GetSystemMetricsForDpi(Native.SM_CXPADDEDBORDER, (uint)_dpi);
            }
            catch (EntryPointNotFoundException)
            {
                return (int)(8 * Unit);
            }
        }
    }

    /// <summary>
    /// After a restore from maximized, Form's WM_WINDOWPOSCHANGED handler re-applies the saved size by converting the
    /// client size back to a window size as if the window had a standard caption, which would grow this caption-less
    /// window on every restore. Windows has already put the window at its real normal bounds by then, so keep those.
    /// </summary>
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (_inWindowPosChanged && IsHandleCreated && !Native.IsZoomed(Handle) && !Native.IsIconic(Handle)) return;
        base.SetBoundsCore(x, y, width, height, specified);
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case Pace.Message:
                _pace?.Heard();
                Tick();
                return;

            case Native.WM_SETCURSOR when m.WParam == Handle && (m.LParam.ToInt64() & 0xFFFF) == Native.HTCLIENT:
                Native.SetCursor(PointerNow());
                m.Result = (IntPtr)1;
                return;

            case Native.WM_NCCALCSIZE when m.WParam != IntPtr.Zero:
            {
                var p = Marshal.PtrToStructure<Native.NCCALCSIZE_PARAMS>(m.LParam);
                int top = p.rgrc0.Top;
                base.WndProc(ref m);
                p = Marshal.PtrToStructure<Native.NCCALCSIZE_PARAMS>(m.LParam);
                // Drop the caption but keep the side/bottom frame; maximized windows overhang the monitor by one frame.
                p.rgrc0.Top = top + (Native.IsZoomed(Handle) ? FrameThickness : 0);
                Marshal.StructureToPtr(p, m.LParam, false);
                m.Result = IntPtr.Zero;
                return;
            }

            case Native.WM_NCHITTEST:
                base.WndProc(ref m);
                if ((int)m.Result == Native.HTCLIENT) m.Result = (IntPtr)HitTest(m.LParam);
                return;

            case Native.WM_NCACTIVATE:
                _active = m.WParam != IntPtr.Zero;
                InvalidateStrip();
                m.LParam = new IntPtr(-1); // don't let DefWindowProc repaint a caption over our client area
                base.WndProc(ref m);
                return;

            case Native.WM_NCMOUSEMOVE:
            {
                var key = FrameKey((int)m.WParam);
                PointTo(new Point(-1, -1));
                SetOver(key);
                if (key == null) break;
                var leave = new Native.TRACKMOUSEEVENT { cbSize = Marshal.SizeOf<Native.TRACKMOUSEEVENT>(), dwFlags = Native.TME_LEAVE | Native.TME_NONCLIENT, hwndTrack = Handle };
                Native.TrackMouseEvent(ref leave);
                m.Result = IntPtr.Zero;
                return;
            }

            case Native.WM_NCLBUTTONDOWN:
            case Native.WM_NCLBUTTONDBLCLK:
                _pressed = FrameKey((int)m.WParam);
                if (_pressed == null) break;
                m.Result = IntPtr.Zero;
                return;

            case Native.WM_NCLBUTTONUP:
            {
                var key = FrameKey((int)m.WParam);
                bool click = key != null && key == _pressed;
                _pressed = null;
                if (key == null) break;
                m.Result = IntPtr.Zero;
                if (click) key.Click();
                return;
            }

            case Native.WM_NCMOUSELEAVE:
                _pressed = null;
                SetOver(null);
                break;

            case Native.WM_DPICHANGED:
            {
                var r = Marshal.PtrToStructure<Native.RECT>(m.LParam);
                ChangeDpi((int)(m.WParam.ToInt64() & 0xFFFF));
                Native.SetWindowPos(Handle, IntPtr.Zero, r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
                m.Result = IntPtr.Zero;
                return;
            }

            case Native.WM_WINDOWPOSCHANGED:
                _inWindowPosChanged = true;
                try
                {
                    base.WndProc(ref m);
                }
                finally
                {
                    _inWindowPosChanged = false;
                }
                return;

            case Native.WM_SETTINGCHANGE when m.WParam.ToInt64() == Native.SPI_SETCURSORS:
                Post(RefreshFromWindows);
                break;
        }
        base.WndProc(ref m);
    }

    private int HitTest(IntPtr lParam)
    {
        long at = lParam.ToInt64();
        var p = PointToClient(new Point((short)(at & 0xFFFF), (short)((at >> 16) & 0xFFFF)));
        int edge = FrameThickness;
        if (!Native.IsZoomed(Handle) && p.Y < edge)
            return p.X < edge * 2 ? Native.HTTOPLEFT : p.X >= ClientSize.Width - edge * 2 ? Native.HTTOPRIGHT : Native.HTTOP;
        if (p.Y >= StripPx || _packet == null && _field.Contains(p)) return Native.HTCLIENT;
        return KeyAt(p)?.Hit ?? Native.HTCAPTION; // the rest of the strip moves the window
    }
}
