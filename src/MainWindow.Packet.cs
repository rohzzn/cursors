using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Cursors;

/// <summary>What the window is opened for.</summary>
internal enum Opening
{
    App,
    Packet,  // the app isn't on this PC yet, or only an older one
    Leaving, // somebody wants it gone
}

/// <summary>
/// The app comes in a packet of stickers. One click tears it open, and while the app is put in its place on the PC, the
/// stickers fly to theirs on the sheet. Whoever takes the app off the PC again sees the empty packet.
/// </summary>
internal sealed partial class MainWindow
{
    private const float MostTall = 560, BigKey = 52, BigPadding = 32, KeysUp = 80, Peek = 0.32f, Gravity = 0.0052f;
    private const double ComeFor = 460, TearFor = 480, BurstFor = 460;

    /// <summary>A sticker on its way from the packet to its place on the sheet.</summary>
    private sealed class Leap
    {
        public Card Card;
        public Sticker Cut;
        public double Start;
        public float Long, Rise, Fall, Spin; // the first three in milliseconds, without and with its soft landing
        public PointF From, To;
        public bool Out;                     // of the packet, and in front of it
        public Layer Now;
    }

    private readonly Opening _opening;
    private readonly List<Leap> _leaps = new();
    private Packet _packet;              // null when there's only the app
    private bool _making;                // one in another size is on its way
    private Key _go, _stay;
    private Smooth _tear, _fresh;        // how far it's open, and how much of the words in the strip can be seen
    private float _tornFrom;
    private double _came = -1, _tornAt = -1, _openAt = -1, _fellAt = -1; // when things happened to it
    private Layer _stripNow, _emptyNow;
    private bool? _installed;            // null as long as nobody knows
    private bool _stuck;                 // it couldn't be removed

    /// <summary>The sheet isn't there yet, or not any more.</summary>
    private bool IsPacked => _packet != null && _openAt < 0;

    /// <summary>What it's called in the taskbar.</summary>
    public static string TitleFor(Opening opening) => opening switch { Opening.Packet => Ui.InstallTitle, Opening.Leaving => Ui.UninstallTitle, _ => Ui.Title };

    private string PacketGoText() => _opening == Opening.Leaving ? Ui.Uninstall : Setup.Installed != null ? Ui.Update : Ui.Install;

    private void InitPacket()
    {
        _fresh.Snap(_opening == Opening.App ? 1 : 0);
        bool leaving = _opening == Opening.Leaving;
        _go = new Key { Text = PacketGoText(), Click = leaving ? RemoveApp : TearOpen };
        _stay = new Key { Text = Ui.KeepIt, Click = Close };
    }

    private void RefreshPacketText()
    {
        Text = TitleFor(_opening);
        if (_go != null) _go.Text = PacketGoText();
        if (_stay != null) _stay.Text = Ui.KeepIt;
    }

    // ---- Size and place ------------------------------------------------------------------------

    /// <summary>How much of the window below the packet belongs to the keys, and to the line above them.</summary>
    private float BelowPacket => _opening == Opening.Leaving ? 124 : 76;

    /// <summary>Gets the packet in the size it has in this window. Another size is made on the side, and shown when it's there.</summary>
    private void FitPacket()
    {
        if (_opening == Opening.App || _openAt >= 0 || _making) return;
        float unit = S;
        int tall = (int)(Clamp((ClientSize.Height / unit - BelowPacket - 66) / 1.156f, 160, MostTall) * unit);
        if (_packet == null)
        {
            _packet = new Packet(tall, unit);
            if (_opening == Opening.Leaving) _packet.Load(steps: false);
            else
            {
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    _packet.Load();
                    Post(Animate);
                });
            }
        }
        else if (_packet.Tall != tall)
        {
            _making = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var made = new Packet(tall, unit);
                made.Load(steps: _opening == Opening.Packet);
                Post(() =>
                {
                    _making = false;
                    if (_packet == null || _tornAt >= 0) return;
                    _packet = made;
                    Invalidate();
                    FitPacket(); // the window may have another size by now
                });
            });
        }
    }

    private void LayOutPacket()
    {
        if (_packet == null) return;
        var keys = _opening == Opening.Leaving ? new[] { _go, _stay } : new[] { _go };
        int tall = Px(BigKey), top = ClientSize.Height - Px(KeysUp) - tall / 2, gap = Px(10);
        int[] wide = keys.Select(key => (int)Math.Ceiling(_stamps.Width(key.Text, Voice.Word) + 2 * BigPadding * S)).ToArray();
        int x = (ClientSize.Width - wide.Sum() - gap * (keys.Length - 1)) / 2;
        for (int i = 0; i < keys.Length; i++)
        {
            keys[i].Place = new Rectangle(x, top, wide[i], tall);
            x += wide[i] + gap;
        }
    }

    /// <summary>Where the corner of its picture is in the window.</summary>
    private PointF PacketCorner => new(ClientSize.Width / 2f - _packet.Middle.X, (ClientSize.Height - BelowPacket * S) / 2 - _packet.Middle.Y);

    /// <summary>The packet can be clicked too, not only the key.</summary>
    private Key PacketKeyAt(Point p)
    {
        if (_tornAt >= 0) return null;
        if (_go.Place.Contains(p)) return _go;
        if (_opening == Opening.Leaving) return _stay.Place.Contains(p) ? _stay : null;
        return _packet.Contains(p.X - PacketCorner.X, p.Y - PacketCorner.Y) ? _go : null;
    }

    private bool KeyInPacket(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Enter:
            case Keys.Space:
                if (_tornAt < 0) (_over == _stay ? _stay : _go).Click();
                return true;
            case Keys.Tab:
            case Keys.Shift | Keys.Tab:
            case Keys.Left:
            case Keys.Right:
                if (_tornAt < 0) SetOver(_opening == Opening.Leaving && _over == _go ? _stay : _go);
                return true;
            case Keys.Escape:
                if (_tornAt < 0) Close();
                return true;
        }
        return false;
    }

    // ---- What happens --------------------------------------------------------------------------

    /// <summary>Tears the packet open, and puts the app in its place meanwhile.</summary>
    private void TearOpen()
    {
        if (_tornAt >= 0) return;
        _tornAt = Now;
        _tornFrom = _tear.Value;
        SetOver(null);
        InSight(0, out int first, out int last);
        var cuts = _shown.Skip(first).Take(last - first + 1).Where(c => c.Cut?.Front != null).Select(c => c.Cut).ToList();
        ThreadPool.QueueUserWorkItem(_ => Parallel.ForEach(cuts, cut => cut.GetReady()));

        var install = new Thread(() =>
        {
            bool done = false;
            try
            {
                PackLibrary.SnapshotCurrentOnce();
                Setup.Install();
                done = true;
            }
            catch (Exception)
            {
                Shortcuts.Ensure(); // then it's used from where it is
            }
            Post(() => OnInstalled(done));
        }) { Name = "Install" }; // closing the window doesn't end it
        install.SetApartmentState(ApartmentState.STA);
        install.Start();

        if (!_calm) Animate();
        else
        {
            _openAt = Now;
            Unpacked();
        }
    }

    private void OnInstalled(bool done)
    {
        _installed = done;
        Program.IsFirst(Opening.App); // whoever opens it now gets this window
        foreach (var setting in IniFile.Read(AppPaths.SettingsFile))
            if (!_settings.ContainsKey(setting.Key)) _settings[setting.Key] = setting.Value;
        Welcome();
    }

    /// <summary>Everything is out and in its place; from now on this is the app.</summary>
    private void Unpacked()
    {
        Text = TitleFor(Opening.App);
        _packet = null;
        _stripNow = _emptyNow = default;
        _opened = 0;
        _fresh.Target = 1;
        if (_calm) _fresh.Snap(1);
        LookForUpdate();
        PointAtMouse();
        Welcome();
        Invalidate();
        Task.Delay(1500).ContinueWith(_ => GC.Collect()); // the packet's pictures are most of what the app has in memory
    }

    private void Welcome()
    {
        if (_packet != null || _installed is not bool done) return;
        if (CardOf("prev") == null && _library.Before.Kind == PackKind.Previous) ReloadLibrary(); // what was on the mouse before is among theirs now
        Say(!done ? Ui.InstallFailedPortable : _go.Text == Ui.Update ? Ui.ThatIsTheNewOne : Ui.InStartMenu);
    }

    /// <summary>Takes the app off the PC, and the packet out of the window.</summary>
    private void RemoveApp()
    {
        if (_tornAt >= 0) return;
        _tornAt = Now;
        SetOver(null);
        Invalidate();
        var remove = new Thread(() =>
        {
            bool gone = Setup.Remove();
            Post(() => OnRemoved(gone));
        }) { Name = "Remove" };
        remove.SetApartmentState(ApartmentState.STA); // the Recycle Bin asks for it
        remove.Start();
    }

    private void OnRemoved(bool gone)
    {
        _stuck = !gone;
        if (gone) _fellAt = Now;
        else _tornAt = -1;
        Invalidate();
        Animate();
    }

    // ---- Moving --------------------------------------------------------------------------------

    private bool StepPacket(double now, float dt)
    {
        if (Step(ref _fresh, dt, 90))
        {
            Invalidate();
            if (_packet == null) return true;
        }
        if (_packet == null) return false;
        if (_came < 0) _came = now;
        bool busy = Step(ref _go.Lit, dt, 40) | Step(ref _stay.Lit, dt, 40);
        if (now - _came < ComeFor || _tornAt >= 0 && now - _tornAt < 200) busy = true;

        if (_openAt < 0 && _opening == Opening.Packet)
        {
            if (_tornAt < 0)
            {
                _tear.Target = _over == _go && _packet.IsReady ? Peek : 0;
                busy |= Step(ref _tear, dt, 90);
            }
            else
            {
                if (!_packet.IsReady) _tornAt = now; // the pictures aren't all here yet
                float share = Pictures.Share((float)((now - _tornAt) / TearFor));
                _tear.Snap(_tornFrom + (1 - _tornFrom) * share * share * (1.7f - 0.7f * share));
                if (share >= 1) OpenUp(now);
                busy = true;
            }
        }
        if (_openAt >= 0) busy |= StepBurst(now);
        if (_fellAt >= 0)
        {
            // It hops a little and drops out of the window.
            float t = (float)(now - _fellAt);
            var corner = PacketCorner;
            _emptyNow = _packet.Empty.At(corner.X + _packet.Empty.Middle.X, corner.Y + _packet.Empty.Middle.Y + (-0.2f * t + 0.0021f * t * t) * S, 1, -(0.0002f * t + 0.0000008f * t * t));
            bool fallen = _calm || _emptyNow.Y >= ClientSize.Height;
            busy |= !fallen;
            if (_opening == Opening.Leaving)
            {
                busy = true;
                if (fallen && _saidSeen.Target == 0) Say(Ui.ItsGone, stays: true);
                if (t > 2100) Close();
            }
        }
        if (busy) Invalidate();
        if (_openAt >= 0 && !busy) Unpacked();
        return busy;
    }

    /// <summary>The strip is off. The stickers with the longest way go first.</summary>
    private void OpenUp(double now)
    {
        _openAt = now;
        var corner = PacketCorner;
        var opening = _packet.Opening(0.5f);
        opening = new PointF(corner.X + opening.X, corner.Y + opening.Y);
        InSight(0, out int first, out int last);
        var cards = new List<Card>();
        for (int i = first; i <= last; i++)
            if (_shown[i].Cut?.Front != null && !IsUsed(_shown[i])) cards.Add(_shown[i]);
        float Chance(Card card) => card.Turn / 0.3f + 0.5f; // of 0 to 1, always the same for one sticker
        float Way(Card card)
        {
            var home = Middle(card.Index);
            return (float)Math.Sqrt(Math.Pow(home.X - opening.X, 2) + Math.Pow(home.Y - opening.Y, 2)) + 260 * S * Chance(card);
        }
        cards = cards.OrderByDescending(Way).ToList();
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            var home = Middle(card.Index);
            float chance = Chance(card), side = Clamp((home.X - opening.X) / (ClientSize.Width * 0.5f), -1, 1);
            var from = _packet.Opening(0.5f + side * 0.26f + (chance - 0.5f) * 0.12f);
            from = new PointF(corner.X + from.X, corner.Y + from.Y + 60 * S);
            // Thrown up out of the packet, and then down to its place.
            float top = Math.Min(Math.Max(from.Y - (126 + 60 * chance) * S, 34 * S), home.Y - 24 * S);
            float rise = (float)Math.Sqrt(2 * (from.Y - top) / (Gravity * S)), fall = (float)Math.Sqrt(2 * (home.Y - top) / (Gravity * S));
            _leaps.Add(new Leap
            {
                Card = card, Cut = card.Cut, From = from, To = home, Rise = rise, Fall = fall, Long = (rise + fall) * 1.3f,
                Start = now + Math.Min(16, BurstFor / cards.Count) * i, Spin = (chance - 0.5f) * 3.4f - side,
            });
        }
    }

    private bool StepBurst(double now)
    {
        bool busy = false;
        if (now - _openAt > 420) _fresh.Target = 1;
        for (int i = _leaps.Count - 1; i >= 0; i--)
        {
            if (now - _leaps[i].Start < _leaps[i].Long) continue;
            _leaps[i].Cut.Settle();
            _leaps.RemoveAt(i);
            busy = true;
        }
        busy |= _leaps.Count > 0;
        foreach (var leap in _leaps) Step(leap, now);
        if (_fellAt < 0 && _leaps.TrueForAll(leap => leap.Out) && now - _openAt > 250) _fellAt = now;

        float t = (float)(now - _openAt), y = _packet.Strip.Middle.Y + (-0.42f * t + 0.0017f * t * t) * S;
        if (y < ClientSize.Height)
        {
            var corner = PacketCorner;
            _stripNow = _packet.Strip.At(corner.X + _packet.Strip.Middle.X + 0.3f * t * S, corner.Y + y, 1, 0.0042f * t, 8 * S);
            busy = true;
        }
        else _stripNow = default;
        return busy || _fellAt < 0;
    }

    private void Step(Leap leap, double now)
    {
        float share = (float)((now - leap.Start) / leap.Long);
        if (share <= 0) return;
        float s = S, along = 1 - (float)Math.Pow(1 - share, 1.7), t = along * (leap.Rise + leap.Fall), arc = (float)Math.Sin(along * Math.PI);
        var home = Middle(leap.Card.Index); // the window may have another size by now
        float x = Pictures.Between(leap.From.X, home.X, (float)Math.Pow(along, 1.12));
        float y = leap.From.Y - Gravity * s * leap.Rise * t + Gravity * s * t * t / 2 + (home.Y - leap.To.Y) * along;
        float grown = Pictures.Share(along * 2.2f), size = 0.5f + 0.5f * grown * (2 - grown) + 0.12f * arc;
        leap.Now = leap.Cut.Flying(x, y, size, leap.Spin * (float)Math.Pow(1 - share, 2), (2 + 22 * arc) * s);
        if (!leap.Out) leap.Out = y + 54 * size * s < leap.From.Y - 60 * s || along > 0.5f;
    }

    // ---- Drawing -------------------------------------------------------------------------------

    private bool IsInAir(Card card) => _leaps.Exists(leap => leap.Card == card);

    /// <summary>Makes what has just been put there fainter.</summary>
    private static void Fade(List<Layer> layers, int from, float seen)
    {
        if (seen >= 1) return;
        for (int i = from; i < layers.Count; i++)
        {
            var layer = layers[i];
            layer.Opacity = (int)(layer.Opacity * seen);
            layers[i] = layer;
        }
    }

    private void PutPacket()
    {
        if (_packet == null) return;
        double now = Now;
        float come = _calm ? 1 : _came < 0 ? 0 : Pictures.Share((float)((now - _came) / ComeFor)), left = 1 - come;
        come = 1 - left * left * left;
        var corner = PacketCorner;
        float x = corner.X, y = corner.Y + (1 - come) * 46 * S;
        int from = _onTop.Count;

        if (_fellAt >= 0)
        {
            if (!_calm) Put(_onTop, _emptyNow);
        }
        else if (_openAt >= 0 || _opening == Opening.Leaving)
        {
            Put(_onTop, _packet.OpenShadow.At(x, y));
            Put(_onTop, _packet.Open.At(x, y));
            foreach (var leap in _leaps)
                if (!leap.Out) Put(_onTop, leap.Now);
            if (_packet.Front.Pixels != null) Put(_onTop, _packet.Front.At(x, y));
            Put(_onTop, _packet.Rest.At(x, y));
        }
        else
        {
            float open = _packet.IsReady ? _tear.Value : 0;
            if (open < 1) Put(_onTop, _packet.Shadow.At(x, y, 1 - open));
            if (open > 0) Put(_onTop, _packet.OpenShadow.At(x, y, open));
            Put(_onTop, _packet.TornBy(open).At(x, y));
            Put(_onTop, _packet.Rest.At(x, y));
        }
        Put(_onTop, _stripNow);
        foreach (var leap in _leaps)
            if (leap.Out) Put(_onTop, leap.Now);
        Fade(_onTop, from, Pictures.Share(come * 1.6f));

        from = _onTop.Count;
        PutBigKey(_go, main: true);
        if (_opening == Opening.Leaving)
        {
            PutBigKey(_stay, main: false);
            string line = _stuck ? Ui.StillInUse
                : HasOwn ? Ui.BackToBeforeWithAdded
                : Ui.BackToBefore;
            line = _stamps.Fit(line, Voice.Search, ClientSize.Width - 40 * S);
            Put(_onTop, _stamps.Text(line, Voice.Search, Color.White).At((ClientSize.Width - _stamps.Width(line, Voice.Search)) / 2, ClientSize.Height - (KeysUp + BigKey / 2 + 30) * S));
        }
        Fade(_onTop, from, _tornAt >= 0 ? _calm ? 0 : Pictures.Share(1 - (float)((now - _tornAt) / 160)) : Pictures.Share(come * 2.5f - 1.5f));
    }

    private bool? _hasOwn;

    /// <summary>Whether they've added some themselves.</summary>
    private bool HasOwn => _hasOwn ??= Directory.Exists(AppPaths.PacksDir) && Directory.EnumerateDirectories(AppPaths.PacksDir).Any();

    private void PutBigKey(Key key, bool main)
    {
        var place = key.Place;
        int more = Px(5);
        if (key.Lit.Value > 0) Put(_onTop, _stamps.Pill(place.Width + 2 * more, place.Height + 2 * more, Theme.White(0.24f)).At(place.X - more, place.Y - more, key.Lit.Value));
        Put(_onTop, _stamps.Pill(place.Width, place.Height, main ? Color.White : Theme.White(0.16f)).At(place.X, place.Y));
        Put(_onTop, _stamps.Text(key.Text, Voice.Word, main ? Theme.Deep : Color.White).At(place.X + BigPadding * S, place.Y + place.Height / 2f));
    }
}
