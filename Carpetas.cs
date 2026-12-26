// Iconos de carpeta con el color del tema. Solo cambia las carpetas que están en el escritorio, y solo si se activa.
// Windows guarda el icono de cada carpeta en un archivo oculto (desktop.ini) dentro de ella; al desactivarlo queda como estaba.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

static class Folders
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SETTINGS { public int size, mask; public IntPtr vid; public string tpl; public int cTpl; public string ver, tip; public int cTip; public IntPtr clsid; public int flags; public IntPtr icon; public int cIcon, index; public string logo; public int cLogo; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetSetFolderCustomSettings(ref SETTINGS s, string path, int rw);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int ev, int flags, string a, IntPtr b);
    public static readonly string[] Names = { "Pastel", "Cristal", "Bolsillo", "Burbuja", "Capas", "Línea" };
    static readonly string Base = AppDomain.CurrentDomain.BaseDirectory, Icons = Path.Combine(Base, "carpetas"), List = Path.Combine(Icons, "lista.txt"); static readonly object Gate = new object();
    public static string Desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    public static int Style { get { return (int)Config.Num("carpetas", -1); } }
    public static volatile string Error = "";

    // Un dibujo en el centro según el nombre de la carpeta
    static readonly string[][] Signs = { new[] { "\uE7FC", "juego", "game", "steam", "epic" }, new[] { "\uEC4F", "music", "músic", "cancion", "song" }, new[] { "\uE91B", "foto", "imagen", "picture", "photo", "wallpaper", "fondo", "captura" }, new[] { "\uE714", "video", "pelicula", "movie", "serie" }, new[] { "\uE896", "descarga", "download" }, new[] { "\uE8A5", "documento", "document", "archivo", "pdf" }, new[] { "\uE821", "trabajo", "work", "proyecto", "project", "oficina" }, new[] { "\uE7BE", "escuela", "tarea", "school", "universidad", "clase" }, new[] { "\uE943", "codigo", "code", "program", "github", "dev" } };
    static string Sign(string name) { var ci = CultureInfo.InvariantCulture.CompareInfo; var s = Signs.FirstOrDefault(x => x.Skip(1).Any(k => ci.IndexOf(name, k, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)); return s == null ? "" : s[0]; }

    // ---------- Dibujo (cuadro de 256 x 256) ----------
    static LinearGradientBrush Down(Color a, Color b) { return new LinearGradientBrush(a, b, 90); }
    static Color A(Color c, double a) { c.A = (byte)(a * 255); return c; }
    static void Put(ContainerVisual to, Action<DrawingContext> draw, double blur = 0, double depth = 0, double op = 0, Color? color = null)
    {
        var v = new DrawingVisual(); if (op > 0) v.Effect = new DropShadowEffect { BlurRadius = blur, ShadowDepth = depth, Direction = 270, Opacity = op, Color = color ?? Colors.Black, RenderingBias = RenderingBias.Quality }; using (var c = v.RenderOpen()) draw(c); to.Children.Add(v);
    }
    const string Back = "M20,70 A22,22 0 0 1 42,48 H96 C106,48 111,51 117,58 L124,66 C128,71 132,74 140,74 H214 A22,22 0 0 1 236,96 V194 A26,26 0 0 1 210,220 H46 A26,26 0 0 1 20,194 Z";
    public static DrawingVisual Draw(int style, Palette p, string sign, bool small)
    {
        double h = p.H1, k = p.K; bool dk = p.Dark; Func<double, double, double, Color> C = (dh, s, l) => Palette.Hsl(h + dh, s * k, l); var root = new DrawingVisual(); Geometry back = Geometry.Parse(Back); Color sh = C(-10, .6, .10), white = Colors.White; Color ink = C(-8, .62, .24);
        Action<double, double, double, double, Color, double> paper = (x, y, w, turn, c, depth) => Put(root, d => { d.PushTransform(new RotateTransform(turn, x + w / 2, y + 60)); d.DrawRoundedRectangle(Down(c, A(c, .96)), null, new Rect(x, y, w, 120), 14, 14); d.Pop(); }, 8, depth, .22, sh);
        var front = new Rect(20, 96, 216, 124); Pen rim = new Pen(Down(A(white, .85), A(white, .05)), 3);
        if (style == 0)
        {
            Put(root, d => d.DrawGeometry(Down(C(-6, .62, dk ? .42 : .54), C(-10, .60, dk ? .32 : .46)), null, back), 14, 5, .30, sh); if (!small) { paper(46, 66, 164, 0, C(60, .7, .93), 1); paper(38, 78, 180, 0, white, 1); }
            Put(root, d => { d.DrawRoundedRectangle(Down(C(8, .82, dk ? .72 : .82), C(-4, .70, dk ? .55 : .67)), null, front, 28, 28); d.DrawRoundedRectangle(null, rim, new Rect(21.5, 97.5, 213, 121), 27, 27); }, 10, -3, .26, sh);
        }
        else if (style == 1)
        {
            Put(root, d => d.DrawGeometry(Down(C(66, .85, .70), C(20, .75, .52)), null, back), 14, 5, .30, sh); if (!small) { paper(44, 64, 90, -5, C(-50, .85, .74), 1); paper(116, 70, 94, 5, C(40, .9, .82), 1); }
            Put(root, d => { d.DrawRoundedRectangle(new LinearGradientBrush(A(C(-10, .8, .93), .90), A(C(0, .75, .70), .74), 60), null, front, 30, 30); d.PushClip(new RectangleGeometry(front, 30, 30)); d.DrawGeometry(new LinearGradientBrush(A(white, .55), A(white, .02), 90), null, Geometry.Parse("M20,96 H236 V120 C190,150 90,128 20,172 Z")); d.Pop(); d.DrawRoundedRectangle(null, new Pen(Down(A(white, .95), A(white, .35)), 3.5), new Rect(22, 98, 212, 120), 28, 28); }, 12, -2, .22, sh);
        }
        else if (style == 2)
        {
            Put(root, d => d.DrawGeometry(Down(C(-8, .55, dk ? .30 : .40), C(-12, .55, dk ? .22 : .32)), null, back), 14, 5, .30, sh); if (!small) { paper(42, 62, 172, -2, C(66, .85, .84), 1); paper(48, 74, 160, 2, white, 1); }
            Put(root, d => { var g = Geometry.Parse("M20,124 A26,26 0 0 1 46,98 H78 C98,98 100,128 128,128 C156,128 158,98 178,98 H210 A26,26 0 0 1 236,124 V192 A28,28 0 0 1 208,220 H48 A28,28 0 0 1 20,192 Z"); d.DrawGeometry(Down(C(4, .74, dk ? .64 : .74), C(-6, .66, dk ? .48 : .58)), null, g); if (!small) d.DrawGeometry(null, new Pen(new SolidColorBrush(A(white, .55)), 2.6) { DashStyle = new DashStyle(new[] { 3.2, 2.6 }, 0), DashCap = PenLineCap.Round }, Geometry.Parse("M32,128 A18,18 0 0 1 50,110 H74 C92,110 94,140 128,140 C162,140 164,110 182,110 H206 A18,18 0 0 1 224,128 V190 A18,18 0 0 1 206,208 H50 A18,18 0 0 1 32,190 Z")); }, 10, -2, .30, sh);
        }
        else if (style == 3)
        {
            Put(root, d => d.DrawGeometry(Down(C(40, .78, .66), C(20, .70, .46)), null, Geometry.Parse("M20,86 A38,38 0 0 1 58,48 H88 C108,48 112,74 134,74 H200 A36,36 0 0 1 236,110 V176 A44,44 0 0 1 192,220 H64 A44,44 0 0 1 20,176 Z")), 16, 6, .32, sh);
            Put(root, d => { var r = new Rect(16, 92, 224, 130); d.DrawRoundedRectangle(new RadialGradientBrush { Center = new Point(.32, .14), GradientOrigin = new Point(.26, .06), RadiusX = .95, RadiusY = 1.25, GradientStops = { new GradientStop(C(-40, .95, .90), 0), new GradientStop(C(4, .84, dk ? .70 : .76), .38), new GradientStop(C(-4, .68, dk ? .46 : .54), .86), new GradientStop(C(30, .85, .66), 1.12) } }, null, r, 50, 50); if (!small) { d.DrawRoundedRectangle(Down(A(white, .85), A(white, .05)), null, new Rect(44, 101, 104, 20), 10, 10); d.DrawEllipse(new SolidColorBrush(A(white, .75)), null, new Point(168, 111), 8, 6.5); } }, 12, -3, .28, sh);
        }
        else if (style == 4)
        {
            double[] dh = { 72, 48, 22, -4 }, l = { .84, .74, .62, dk ? .42 : .50 }; Put(root, d => d.DrawGeometry(Down(C(74, .85, .90), C(70, .85, .82)), null, back), 14, 5, .28, sh);
            string[] e = { "M20,98 C70,78 110,122 160,100 C196,86 220,92 236,100", "M20,124 C62,112 96,146 146,128 C190,112 214,124 236,130", "M20,152 C74,136 108,176 158,156 C196,142 220,150 236,158", "M20,182 C66,170 112,202 164,184 C200,172 222,180 236,186" };
            for (int i = 0; i < 4; i++) { int j = i; Put(root, d => { d.PushClip(new RectangleGeometry(new Rect(20, 60, 216, 160), 26, 26)); d.DrawGeometry(Down(C(dh[j], .82, l[j]), C(dh[j] - 10, .76, l[j] - .08)), null, Geometry.Parse(e[j] + " V220 H20 Z")); d.DrawGeometry(null, new Pen(new SolidColorBrush(A(white, .55)), 2.4), Geometry.Parse(e[j])); d.Pop(); }, 9, -3, small ? .12 : .30, sh); }
        }
        else
        {
            Put(root, d => { d.DrawGeometry(Down(A(C(4, .7, dk ? .20 : .97), .94), A(C(-6, .7, dk ? .14 : .90), .94)), new Pen(Down(C(30, .85, dk ? .78 : .56), C(-20, .78, dk ? .66 : .44)), small ? 17 : 12) { LineJoin = PenLineJoin.Round }, Geometry.Parse("M28,74 A20,20 0 0 1 48,54 H94 C103,54 107,58 112,64 L119,73 C123,78 127,80 134,80 H208 A20,20 0 0 1 228,100 V192 A22,22 0 0 1 206,214 H50 A22,22 0 0 1 28,192 Z")); if (!small) d.DrawLine(new Pen(new SolidColorBrush(C(66, .9, .72)), 12) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(56, 108), new Point(104, 108)); }, 12, 4, .28, sh); ink = C(10, .8, dk ? .80 : .46);
        }
        if (sign != "" && !small)
        {
#pragma warning disable 618
            var ft = new FormattedText(sign, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(App.Ico, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 62, Brushes.White); var g = ft.BuildGeometry(new Point(128 - ft.Width / 2, 164 - ft.Height / 2));
#pragma warning restore 618
            var b = new SolidColorBrush(style == 4 ? white : ink); Put(root, d => d.DrawGeometry(b, new Pen(b, 2.5) { LineJoin = PenLineJoin.Round }, g));
        }
        return root;
    }
    public static BitmapSource Image(int style, Palette p, string sign, int px)
    {
        var v = Draw(style, p, sign, px <= 28); var host = new ContainerVisual(); host.Children.Add(v); int big = px < 100 ? px * 4 : px; host.Transform = new ScaleTransform(big / 256.0, big / 256.0); var r = new RenderTargetBitmap(big, big, 96, 96, PixelFormats.Pbgra32); r.Render(host); if (big == px) { r.Freeze(); return r; }
        // Los tamaños chicos se dibujan al cuádruple y se promedian: bordes limpios
        var s = new byte[big * big * 4]; r.CopyPixels(s, big * 4, 0); var o = new byte[px * px * 4]; for (int y = 0; y < px; y++) for (int x = 0; x < px; x++) for (int c = 0; c < 4; c++) { int t = 0; for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) t += s[((y * 4 + j) * big + x * 4 + i) * 4 + c]; o[(y * px + x) * 4 + c] = (byte)(t / 16); } var b = BitmapSource.Create(px, px, 96, 96, PixelFormats.Pbgra32, null, o, px * 4); b.Freeze(); return b;
    }
    static byte[] Ico(int style, Palette p, string sign)
    {
        int[] sizes = { 256, 128, 96, 64, 60, 48, 40, 32, 24, 20, 16 }; var parts = new List<byte[]>();
        foreach (int n in sizes)
        {
            var im = Image(style, p, sign, n); var ms = new MemoryStream(); if (n >= 128) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(im)); e.Save(ms); parts.Add(ms.ToArray()); continue; }
            var px = new byte[n * n * 4]; new FormatConvertedBitmap(im, PixelFormats.Bgra32, null, 0).CopyPixels(px, n * 4, 0); var w = new BinaryWriter(ms); w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32); w.Write(new byte[24]); for (int y = n - 1; y >= 0; y--) w.Write(px, y * n * 4, n * 4); w.Write(new byte[(n + 31) / 32 * 4 * n]); w.Flush(); parts.Add(ms.ToArray());
        }
        var o = new MemoryStream(); var bw = new BinaryWriter(o); bw.Write((short)0); bw.Write((short)1); bw.Write((short)sizes.Length); int at = 6 + 16 * sizes.Length;
        for (int i = 0; i < sizes.Length; i++) { bw.Write((byte)(sizes[i] % 256)); bw.Write((byte)(sizes[i] % 256)); bw.Write((short)0); bw.Write((short)1); bw.Write((short)32); bw.Write(parts[i].Length); bw.Write(at); at += parts[i].Length; } foreach (var b in parts) bw.Write(b); bw.Flush(); return o.ToArray();
    }

    // ---------- Poner y quitar ----------
    static string IconOf(string dir)
    {
        IntPtr buf = Marshal.AllocHGlobal(1040); try { Marshal.WriteInt16(buf, 0); var s = new SETTINGS { size = Marshal.SizeOf(typeof(SETTINGS)), mask = 0x10, icon = buf, cIcon = 520 }; return SHGetSetFolderCustomSettings(ref s, dir, 1) == 0 ? Marshal.PtrToStringUni(buf) ?? "" : ""; } finally { Marshal.FreeHGlobal(buf); }
    }
    static bool Ours(string icon) { return icon.StartsWith(Icons, StringComparison.OrdinalIgnoreCase) || icon.IndexOf(@"\carpetas\carpeta-", StringComparison.OrdinalIgnoreCase) >= 0; }   // también las puestas cuando el programa estaba en otra carpeta
    static IEnumerable<string> Dirs() { return new DirectoryInfo(Desk).GetDirectories().Where(d => (d.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) == 0).Select(d => d.FullName); }
    static List<string> Read() { return File.Exists(List) ? File.ReadAllLines(List).Where(x => x != "").ToList() : new List<string>(); }
    static void Tell(string dir) { SHChangeNotify(0x2000, 0x1005, dir, IntPtr.Zero); }
    static string seen = "";
    // Revisa si hay carpetas nuevas en el escritorio
    public static void Check(Palette p) { if (Style < 0) return; try { string key = string.Join("|", Dirs()); if (key != seen) Apply(p); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    public static void Apply(Palette p, Action<int> done = null)
    {
        int style = Style; if (style < 0) return;
        var t = new Thread(() =>
        {
            int n = 0; lock (Gate)
            {
                try
                {
                    Directory.CreateDirectory(Icons); seen = string.Join("|", Dirs()); var list = Read(); var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string tag = style + "-" + (int)p.H1 + "-" + (int)(p.K * 100) + (p.Dark ? "-o" : "-c");
                    foreach (var dir in Dirs())
                    {
                        try
                        {
                            string now = IconOf(dir); if (now != "" && !Ours(now)) continue;   // ya tenía un icono elegido por la persona
                            string sign = Sign(Path.GetFileName(dir)), f = Path.Combine(Icons, "carpeta-" + tag + (sign == "" ? "" : "-" + ((int)sign[0]).ToString("x")) + ".ico"); used.Add(f); if (!File.Exists(f)) File.WriteAllBytes(f, Ico(style, p, sign)); n++; if (string.Equals(now, f, StringComparison.OrdinalIgnoreCase)) continue;
                            if (!list.Any(x => x.Substring(2).Equals(dir, StringComparison.OrdinalIgnoreCase))) { list.Add(((File.GetAttributes(dir) & FileAttributes.ReadOnly) != 0 ? "1|" : "0|") + dir); File.WriteAllLines(List, list.ToArray()); }
                            IntPtr s0 = Marshal.StringToHGlobalUni(f); try { var s = new SETTINGS { size = Marshal.SizeOf(typeof(SETTINGS)), mask = 0x10, icon = s0, cIcon = 0 }; int hr = SHGetSetFolderCustomSettings(ref s, dir, 2); if (hr < 0) Marshal.ThrowExceptionForHR(hr); } finally { Marshal.FreeHGlobal(s0); } Tell(dir);
                        }
                        catch (Exception ex) { Error = ex.Message; }
                    }
                    foreach (var f in Directory.GetFiles(Icons, "carpeta-*.ico")) if (!used.Contains(f)) try { File.Delete(f); } catch (IOException) { }
                }
                catch (Exception ex) { Error = ex.Message; }
            }
            if (done != null) done(n);
        }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }
    // Deja cada carpeta como estaba
    public static int Remove()
    {
        lock (Gate)
        {
            int n = 0; seen = ""; var left = new List<string>();
            foreach (var x in Read())
            {
                string dir = x.Substring(2), ini = Path.Combine(dir, "desktop.ini"); if (!Directory.Exists(dir)) continue;
                try
                {
                    if (Ours(IconOf(dir)) && File.Exists(ini))
                    {
                        Encoding enc; string text; using (var r = new StreamReader(ini, Encoding.Default, true)) { text = r.ReadToEnd(); enc = r.CurrentEncoding; }
                        var keep = text.Replace("\r\n", "\n").Split('\n').Where(l => !(l.StartsWith("IconResource=", StringComparison.OrdinalIgnoreCase) || l.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase) || l.StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase))).ToList(); File.SetAttributes(ini, FileAttributes.Normal);
                        if (keep.All(l => l.Trim() == "" || l.Trim().Equals("[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase))) { File.Delete(ini); if (x[0] == '0') File.SetAttributes(dir, File.GetAttributes(dir) & ~FileAttributes.ReadOnly); }
                        else { File.WriteAllText(ini, string.Join("\r\n", keep), enc); File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System); }
                        Tell(dir); n++;
                    }
                }
                catch (Exception ex) { Error = ex.Message; left.Add(x); }
            }
            if (Directory.Exists(Icons)) { if (left.Count > 0) File.WriteAllLines(List, left.ToArray()); else if (File.Exists(List)) File.Delete(List); } return n;
        }
    }
}
