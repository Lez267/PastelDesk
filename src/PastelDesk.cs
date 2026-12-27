// PastelDesk: widgets, barra y fondos para el escritorio de Windows.
// Se compila con el compilador que ya trae Windows (ver compilar.bat).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using WMC = global::Windows.Media.Control;
using WF = System.Windows.Forms;
using IOPath = System.IO.Path;

[assembly: AssemblyTitle("PastelDesk")]

static class Native
{
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(int a, int b, System.Text.StringBuilder s, int f);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool LockWorkStation();
    [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(int msg, ref APPBARDATA d);

    [StructLayout(LayoutKind.Sequential)]
    public struct APPBARDATA { public int cbSize; public IntPtr hWnd; public int msg; public int edge; public int l, t, r, b; public IntPtr lParam; }
    [StructLayout(LayoutKind.Sequential)]
    public struct WINDOWPOS { public IntPtr hwnd, after; public int x, y, cx, cy; public uint flags; }

    public static void Keys(params byte[] k)
    {
        foreach (byte b in k) keybd_event(b, 0, 0, UIntPtr.Zero);
        foreach (byte b in k.Reverse()) keybd_event(b, 0, 2, UIntPtr.Zero);
    }
    public static bool AutoHide
    {
        get { var d = New(); return ((int)SHAppBarMessage(4, ref d) & 1) != 0; }
        set { var d = New(); d.lParam = (IntPtr)(value ? 1 : 2); SHAppBarMessage(10, ref d); }
    }
    static APPBARDATA New() { var d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(typeof(APPBARDATA)); return d; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SystemParametersInfoW")] static extern bool SetWall(int a, int b, string s, int f);
    public static void SetWallpaper(string file) { SetWall(20, 0, file, 3); }
    public static string Wallpaper()
    {
        var s = new System.Text.StringBuilder(520);
        SystemParametersInfo(0x73, s.Capacity, s, 0);
        return s.ToString();
    }
}

// Configuración simple clave=valor, junto al programa
static class Config
{
    static readonly string File1 = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.txt");
    static readonly Dictionary<string, string> D = new Dictionary<string, string>();
    public static bool ReadOnly;
    public static void Load()
    {
        if (!File.Exists(File1)) return;
        foreach (string l in File.ReadAllLines(File1))
        {
            int i = l.IndexOf('=');
            if (i > 0) D[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
        }
    }
    public static string Get(string k, string def) { string v; return D.TryGetValue(k, out v) ? v : def; }
    public static double Num(string k, double def)
    {
        double v; return double.TryParse(Get(k, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
    }
    public static void Set(string k, object v)
    {
        Put(new Dictionary<string, string> { { k, Convert.ToString(v, CultureInfo.InvariantCulture) } });
    }
    // Varios a la vez; con null se quita el ajuste y vale el de fábrica
    public static void Put(Dictionary<string, string> all)
    {
        foreach (var p in all) if (p.Value == null) D.Remove(p.Key); else D[p.Key] = p.Value;
        if (ReadOnly) return;   // primero en un archivo aparte: si se va la luz a la mitad, no se pierde lo que tenías
        string t = File1 + ".tmp"; try { File.WriteAllLines(t, D.Select(p => p.Key + "=" + p.Value).ToArray()); if (File.Exists(File1)) File.Replace(t, File1, null); else File.Move(t, File1); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

// Colores sacados del fondo de pantalla
class Palette
{
    public Brush Surf, Glass, Prim, Ter, TerMid, Ink, InkT, Sub, Acc, AccSoft, OnAcc; public double H1, H2, K; public bool Dark;
    public static Color Hsl(double h, double s, double l)
    {
        h = ((h % 360) + 360) % 360;
        double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2, r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
        return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }
    public static Palette From(BitmapSource img, bool dark)
    {
        double h1 = 222, h2 = 315;
        if (img != null)
        {
            var small = new FormatConvertedBitmap(new TransformedBitmap(img, new ScaleTransform(64.0 / img.PixelWidth, 64.0 / img.PixelHeight)), PixelFormats.Bgr32, null, 0);
            int w = small.PixelWidth, hh = small.PixelHeight;
            var px = new byte[w * hh * 4]; small.CopyPixels(px, w * 4, 0);
            var bins = new double[36];
            for (int i = 0; i < px.Length; i += 4)
            {
                double b = px[i] / 255.0, g = px[i + 1] / 255.0, r = px[i + 2] / 255.0;
                double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
                if (d < 0.08) continue;
                double hue = mx == r ? 60 * ((g - b) / d) : mx == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
                bins[(int)(((hue + 360) % 360) / 10) % 36] += d;
            }
            var sm = new double[36];
            for (int i = 0; i < 36; i++) sm[i] = bins[i] + 0.6 * (bins[(i + 1) % 36] + bins[(i + 35) % 36]);
            double best = sm.Max();
            if (best > 4)
            {
                int a = Array.IndexOf(sm, best); h1 = a * 10 + 5;
                double b2 = 0; int k = -1;
                for (int i = 0; i < 36; i++)
                {
                    int dist = Math.Min(Math.Abs(i - a), 36 - Math.Abs(i - a));
                    if (dist >= 5 && sm[i] > b2) { b2 = sm[i]; k = i; }
                }
                h2 = b2 > best * 0.06 ? k * 10 + 5 : h1 + 70;
            }
        }
        return Make(h1, h2, dark, 1);
    }
    // k: cuánta intensidad de color (menos de 1 para el tono gris)
    public static Palette Make(double h1, double h2, bool dark, double k)
    {
        Func<double, double, double, Brush> B = (h, s, l) => { var b = new SolidColorBrush(Hsl(h, s * k, l)); b.Freeze(); return b; }; var p = new Palette { H1 = h1, H2 = h2, K = k, Dark = dark };
        if (dark)
        {
            p.Surf = B(h1, .22, .11); p.Prim = B(h1, .24, .19); p.Ter = B(h2, .26, .20); p.TerMid = B(h2, .30, .31);
            p.Ink = B(h1, .35, .94); p.InkT = B(h2, .60, .90); p.Sub = B(h1, .20, .74); p.Acc = B(h1, .75, .78); p.OnAcc = B(h1, .60, .13); p.AccSoft = B(h1, .45, .64);
        }
        else
        {
            p.Surf = B(h1, .42, .965); p.Prim = B(h1, .52, .89); p.Ter = B(h2, .62, .91); p.TerMid = B(h2, .48, .82);
            p.Ink = B(h1, .45, .15); p.InkT = B(h2, .48, .19); p.Sub = B(h1, .20, .34); p.Acc = B(h1, .62, .29); p.OnAcc = B(h1, .60, .97); p.AccSoft = B(h1, .42, .42);
        }
        var gl = ((SolidColorBrush)p.Surf).Color; gl.A = 0xEE; p.Glass = new SolidColorBrush(gl); p.Glass.Freeze();
        return p;
    }
}

class MediaInfo { public string Title = "", Artist = "", App = ""; public ImageSource Art; public bool Playing, Active; public double Progress; }

class Media
{
    WMC.GlobalSystemMediaTransportControlsSessionManager mgr;
    WMC.GlobalSystemMediaTransportControlsSession session;
    string key = null; byte[] last; DateTime again = DateTime.MaxValue;
    // Quita las franjas negras que algunos videos traen arriba y abajo o a los lados
    public static BitmapSource Trim(BitmapSource b)
    {
        int w = b.PixelWidth, h = b.PixelHeight; var f = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); var p = new byte[w * h * 4]; f.CopyPixels(p, w * 4, 0); Func<int, int, bool> dark = (x, y) => { int i = (y * w + x) * 4; return p[i] < 22 && p[i + 1] < 22 && p[i + 2] < 22; };
        Func<int, bool> row = y => { for (int x = 0; x < w; x += 2) if (!dark(x, y)) return false; return true; }, col = x => { for (int y = 0; y < h; y += 2) if (!dark(x, y)) return false; return true; };
        int t = 0, d = 0, l = 0, r = 0; while (t < h / 3 && row(t)) t++; while (d < h / 3 && row(h - 1 - d)) d++; while (l < w / 3 && col(l)) l++; while (r < w / 3 && col(w - 1 - r)) r++;
        if (Math.Min(t, d) < h * .04 || Math.Abs(t - d) > h * .05) t = d = 0; if (Math.Min(l, r) < w * .04 || Math.Abs(l - r) > w * .05) l = r = 0; if (t + d + l + r == 0 || t >= h / 3 || l >= w / 3) return b; var c = new CroppedBitmap(b, new Int32Rect(l, t, w - l - r, h - t - d)); c.Freeze(); return c;
    }
    public MediaInfo Info = new MediaInfo();
    internal static Task<R> Wait<R>(global::Windows.Foundation.IAsyncOperation<R> op)
    {
        var tcs = new TaskCompletionSource<R>();
        op.Completed = (o, st) =>
        {
            try { if (st == global::Windows.Foundation.AsyncStatus.Completed) tcs.TrySetResult(o.GetResults()); else tcs.TrySetException(o.ErrorCode ?? new OperationCanceledException()); }
            catch (Exception e) { tcs.TrySetException(e); }
        };
        return tcs.Task;
    }
    static bool IsPlaying(WMC.GlobalSystemMediaTransportControlsSession s) { try { var p = s.GetPlaybackInfo(); return p != null && p.PlaybackStatus == WMC.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; } catch (Exception) { return false; } }
    public async Task Refresh()
    {
        if (mgr == null) mgr = await Wait(WMC.GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        session = mgr.GetCurrentSession(); if (session == null || !IsPlaying(session)) session = mgr.GetSessions().FirstOrDefault(IsPlaying) ?? session;   // la que está sonando, si hay varias
        if (session == null) { Info = new MediaInfo(); key = null; return; }
        var pb = session.GetPlaybackInfo();
        bool playing = pb != null && pb.PlaybackStatus == WMC.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        var props = await Wait(session.TryGetMediaPropertiesAsync());
        string k = session.SourceAppUserModelId + "|" + props.Title + "|" + props.Artist + "|" + (props.Thumbnail != null);
        // Algunas apps avisan la canción antes que su portada: se vuelve a leer un poco después
        bool fresh = k != key; if (fresh || DateTime.UtcNow > again)
        {
            again = fresh ? DateTime.UtcNow.AddSeconds(1.8) : DateTime.MaxValue; var n = new MediaInfo { Title = props.Title, Artist = props.Artist, App = session.SourceAppUserModelId, Active = true };
            if (props.Thumbnail != null)
            {
                try
                {
                    using (var ras = await Wait(props.Thumbnail.OpenReadAsync()))
                    using (var rd = new global::Windows.Storage.Streams.DataReader(ras.GetInputStreamAt(0)))
                    {
                        uint size = await Wait(rd.LoadAsync((uint)Math.Min(ras.Size, 8000000UL)));
                        var data = new byte[size]; rd.ReadBytes(data); if (last != null && Info.Art != null && data.SequenceEqual(last)) n.Art = Info.Art; else { var ms = new MemoryStream(data);
                        var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = 400; bi.StreamSource = ms; bi.EndInit(); bi.Freeze();
                        n.Art = Trim(bi); last = data; }
                    }
                }
                catch (Exception) { }   // sin portada
            }
            Info = n; key = k;
        }
        Info.Playing = playing;
        var t = session.GetTimelineProperties();
        double total = (t.EndTime - t.StartTime).TotalSeconds, pos = (t.Position - t.StartTime).TotalSeconds;
        if (playing && t.LastUpdatedTime.Year > 2000) pos += (DateTimeOffset.Now - t.LastUpdatedTime).TotalSeconds;
        Info.Progress = total > 0 ? Math.Max(0, Math.Min(1, pos / total)) : 0;
    }
    public async void Do(string what)
    {
        try
        {
            if (session == null) { if (what == "play") Native.Keys(0xB3); return; }
            if (what == "prev") await Wait(session.TrySkipPreviousAsync());
            else if (what == "next") await Wait(session.TrySkipNextAsync());
            else await Wait(session.TryTogglePlayPauseAsync());
        }
        catch (Exception) { }
    }
}
