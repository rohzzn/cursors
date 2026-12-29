using System;
using System.Threading;

namespace Cursors;

/// <summary>
/// Keeps time with the screen. While something in the window moves, the window gets one message for every picture the
/// screen shows; otherwise this sleeps and costs nothing.
/// </summary>
internal sealed class Pace : IDisposable
{
    public const int Message = Native.WM_APP + 1;

    private readonly AutoResetEvent _go = new(false);
    private readonly IntPtr _window;
    private volatile bool _running, _asked, _over;

    public Pace(IntPtr window)
    {
        _window = window;
        new Thread(Run) { IsBackground = true, Name = "Pace" }.Start();
    }

    public bool Running => _running;

    public void Start()
    {
        if (_running) return;
        _running = true;
        _go.Set();
    }

    public void Stop() => _running = false;

    /// <summary>The window has dealt with the last message and can take the next.</summary>
    public void Heard() => _asked = false;

    private void Run()
    {
        while (true)
        {
            if (!_running) _go.WaitOne();
            if (_over) return;
            int before = Environment.TickCount;
            // Comes back when the screen has shown a picture. Without a compositor it comes back at once.
            if (Native.DwmFlush() != 0 || Environment.TickCount == before) Thread.Sleep(4);
            if (!_running || _asked) continue;
            _asked = true;
            Native.PostMessage(_window, Message, IntPtr.Zero, IntPtr.Zero);
        }
    }

    public void Dispose()
    {
        _over = true;
        _running = false;
        _go.Set();
    }
}
