using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Cursors;

/// <summary>Newer versions of the app, from its releases on GitHub.</summary>
internal static class Updates
{
    public sealed class Release
    {
        public Version Version;
        public Uri Program;
        public string Sha256;
    }

    public const string Page = "https://github.com/rohzzn/cursors/releases/latest";
    private const long MostBytes = 400L * 1024 * 1024;

    public static readonly Version Current = Tidy(typeof(Updates).Assembly.GetName().Version);

    /// <summary>Where GitHub tells what's new.</summary>
    public static string Source { get; set; } = "https://api.github.com/repos/rohzzn/cursors/releases/latest";

    private static string Work => Path.Combine(AppPaths.DataDir, "Update");

    /// <summary>The newest release. Fails when there's no connection.</summary>
    public static Release Newest()
    {
        string answer = Encoding.UTF8.GetString(LinkImport.GetBytes(new Uri(Source), 2 * 1024 * 1024));
        var about = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(answer);
        var release = new Release { Version = Read(about["tag_name"] as string) };
        foreach (Dictionary<string, object> file in (IEnumerable)about["assets"])
        {
            if (file["name"] as string != "Cursors.exe") continue;
            release.Program = new Uri((string)file["browser_download_url"]);
            if (file.TryGetValue("digest", out var digest) && digest is string sum && sum.StartsWith("sha256:")) release.Sha256 = sum.Substring(7);
        }
        return release;
    }

    /// <summary>"v2.1" and "2.1.0" alike; null for anything that isn't a version.</summary>
    public static Version Read(string text) => Version.TryParse(text?.TrimStart('v', 'V'), out var version) ? Tidy(version) : null;

    private static Version Tidy(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));

    /// <summary>Whether this copy can be replaced: it's in a folder that may be written to.</summary>
    public static bool CanInstall(Release release)
    {
        if (release.Program == null || release.Sha256 == null) return false;
        try
        {
            using (File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "update.tmp"), 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Downloads a release, checks it, and puts it in the place of this copy.</summary>
    public static void Install(Release release, Action<float> progress)
    {
        Directory.CreateDirectory(Work);
        string file = Path.Combine(Work, "Cursors.exe");
        LinkImport.Download(release.Program, file, MostBytes, progress);
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(file))
            if (!BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("not what was released");

        // Closing the window ends a download, but not this.
        Thread.CurrentThread.IsBackground = false;
        try
        {
            PutInPlace(file);
        }
        finally
        {
            Thread.CurrentThread.IsBackground = true;
        }
    }

    /// <summary>A program that's running can't be overwritten but renamed.</summary>
    private static void PutInPlace(string file)
    {
        string me = Application.ExecutablePath;
        File.Copy(file, me + ".new", true);
        File.Delete(me + ".old");
        File.Move(me, me + ".old");
        try
        {
            File.Move(me + ".new", me);
        }
        catch
        {
            File.Move(me + ".old", me);
            throw;
        }
    }

    /// <summary>Starts the new version, which waits for this one to close.</summary>
    public static void StartNew() => Process.Start(Application.ExecutablePath, "--after " + Process.GetCurrentProcess().Id);

    public static void WaitFor(string process)
    {
        try
        {
            using var before = Process.GetProcessById(int.Parse(process));
            before.WaitForExit(15000);
        }
        catch (Exception) { } // it's gone already
    }

    /// <summary>Takes away what an update leaves behind.</summary>
    public static void TidyUp()
    {
        string before = Application.ExecutablePath + ".old";
        try
        {
            if (File.Exists(before)) Bundle.TakeOver(new DirectoryInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Packs")));
            File.Delete(before);
            File.Delete(Application.ExecutablePath + ".new");
            if (Directory.Exists(Work)) Directory.Delete(Work, true);
        }
        catch (Exception) { } // next time
    }
}

/// <summary>The yellow key that's only there when there's a newer version. One click gets it.</summary>
internal sealed partial class MainWindow
{
    private float _newsDone = -1; // how much of it is here, or -1

    /// <summary>Asks GitHub once a day. Nobody who writes updates=0 into settings.ini is asked.</summary>
    private void LookForUpdate()
    {
        ThreadPool.QueueUserWorkItem(_ => Updates.TidyUp());
        string Setting(string key) => _settings.TryGetValue(key, out var value) ? value : null;
        if (Setting("updates") == "0") return;
        ShowNews(Updates.Read(Setting("newest")));
        string today = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Setting("looked") == today) return;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                var newest = Updates.Newest().Version;
                Post(() =>
                {
                    _settings["looked"] = today;
                    _settings["newest"] = newest?.ToString();
                    ShowNews(newest);
                });
            }
            catch (Exception) { } // no connection; it asks again the next time it's opened
        });
    }

    private void ShowNews(Version newest)
    {
        bool has = newest != null && newest > Updates.Current;
        if (has == _hasNews) return;
        _hasNews = has;
        LayOutStrip();
        InvalidateStrip();
    }

    private void GetUpdate()
    {
        if (_newsDone >= 0) return;
        _newsDone = 0;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            bool done = false, can = true;
            try
            {
                var release = Updates.Newest();
                can = Updates.CanInstall(release);
                if (can)
                {
                    Updates.Install(release, share => Post(() =>
                    {
                        _newsDone = share;
                        InvalidateStrip();
                    }));
                    done = true;
                }
            }
            catch (Exception) { }
            Post(() => OnUpdate(done, can));
        });
    }

    private void OnUpdate(bool done, bool can)
    {
        _newsDone = -1;
        InvalidateStrip();
        if (done)
        {
            Updates.StartNew();
            Close();
        }
        else if (can) Say("the update didn't get through, try it again later");
        else Process.Start(Updates.Page);
    }

    private void PutNews()
    {
        var place = _news.Place;
        Put(_onTop, _stamps.Pill(place.Width, place.Height, Theme.Update).At(place.X, place.Y));
        int step = (int)(_newsDone * 60);
        if (step > 0)
        {
            var part = _stamps.Draw("news " + step + " " + place.Width, place.Width, place.Height, g =>
            {
                g.SetClip(new RectangleF(0, 0, place.Width * step / 60f, place.Height));
                using var path = Theme.RoundedRect(new RectangleF(0, 0, place.Width, place.Height), place.Height / 2f);
                using var ink = new SolidBrush(Color.FromArgb(56, Theme.OnUpdate));
                g.FillPath(ink, path);
            });
            Put(_onTop, part.At(place.X, place.Y));
        }
        else if (_news.Lit.Value > 0) Put(_onTop, _stamps.Pill(place.Width, place.Height, Theme.White(0.35f)).At(place.X, place.Y, _news.Lit.Value));
        Put(_onTop, _stamps.Text(_news.Text, Voice.Word, Theme.OnUpdate).At(place.X + 16 * S, place.Y + place.Height / 2f));
    }
}
