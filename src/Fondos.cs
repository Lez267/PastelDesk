// Fondos propios (ver Escenas.cs): crear, poner, elegir color, tamaño y movimiento.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF = System.Windows.Forms;

static class Wall
{
    static readonly string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fondos"), Before = Path.Combine(Folder, "anterior.jpg"); static readonly object Gate = new object(); static int round;
    public static volatile bool Busy;   // se está cambiando el fondo desde aquí
    public static bool HasBefore { get { return File.Exists(Before); } }
    public static bool Animated { get { return Config.Get("animado", "0") == "1"; } }

    // Tamaño de la imagen: el de la pantalla, o uno mayor con la misma proporción
    public static int[] Size() { var s = WF.Screen.PrimaryScreen.Bounds; int w = (int)Config.Num("resolucion", 0); return w > 0 ? new[] { w, (int)Math.Round((double)w * s.Height / s.Width) } : new[] { s.Width, s.Height }; }
    static string Name(Look k) { var s = Size(); return Path.Combine(Folder, "pastel-" + k.Style + "-" + k.Seed + "-" + (int)k.Hue + (k.Dark ? "-oscuro-" : "-claro-") + s[0] + "x" + s[1] + ".png"); }
    // Reconoce si el fondo puesto es de PastelDesk
    public static Look Current()
    {
        string f = Path.GetFileNameWithoutExtension(Native.Wallpaper()); var m = Regex.Match(f, @"^pastel-(\d)-(\d+)-(\d+)-(claro|oscuro)-");
        if (m.Success) return new Look { Style = int.Parse(m.Groups[1].Value), Seed = int.Parse(m.Groups[2].Value), Hue = int.Parse(m.Groups[3].Value), Dark = m.Groups[4].Value == "oscuro" };
        m = Regex.Match(f, @"^fondo-(\w+)-(\d+)-(\d+)$"); int i = m.Success ? m.Groups[1].Value == "esferas" ? 0 : Array.IndexOf(new[] { "burbujas", "aurora", "", "", "recortes", "neón", "ondas" }, m.Groups[1].Value) : -1;   // nombres de la versión anterior
        return i < 0 ? null : new Look { Style = i, Seed = int.Parse(m.Groups[2].Value), Hue = int.Parse(m.Groups[3].Value) };
    }
    static bool Fits { get { var k = Current(); return k == null || string.Equals(Name(k), Native.Wallpaper(), StringComparison.OrdinalIgnoreCase); } }

    public static BitmapSource Make(Look k, int w, int h, int ss, bool fast = true) { using (var g = new Gpu(fast)) return g.Image(k, w, h, ss); }
    public static void SaveImage(BitmapSource b, string file)
    {
        BitmapEncoder e = file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? (BitmapEncoder)new JpegBitmapEncoder { QualityLevel = 96 } : new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(b)); using (var f = File.Create(file)) e.Save(f);
    }
    static string Ensure(Look k)
    {
        lock (Gate)
        {
            Directory.CreateDirectory(Folder); string f = Name(k); if (File.Exists(f)) return f;
            var s = Size(); string t = f + ".tmp"; var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Make(k, s[0], s[1], s[0] > 4000 ? 3 : 4))); using (var o = File.Create(t)) e.Save(o); File.Move(t, f); return f;
        }
    }
    // Pone el fondo y prepara su otra versión (clara u oscura) para que el cambio sea inmediato
    public static async Task Apply(Look k)
    {
        int my = ++round; Busy = true; var was = Current();
        try
        {
            bool cover = was != null && !Slow && ((was.SameScene(k) && was.Dark != k.Dark) || (Animated && !was.Same(k))); if (cover) Live.Change(was, k); else if (Animated) Live.Set(k);
            await Task.Run(() =>
            {
                string now = Native.Wallpaper(), f = Ensure(k); if (my != round) return; if (File.Exists(now) && !now.StartsWith(Folder, StringComparison.OrdinalIgnoreCase)) File.Copy(now, Before, true);   // copia del que tenías, para poder regresar
                if (cover) Live.Covered.WaitOne(2500); if (now != f) Native.SetWallpaper(f);
            });
        }
        finally { if (my == round) Busy = false; }
        var other = new Look { Style = k.Style, Seed = k.Seed, Hue = k.Hue, Dark = !k.Dark };
        var _ = Task.Run(() => { try { if (my != round) return; string a = Name(k), b = Ensure(other); lock (Gate) if (my == round) foreach (var f in Directory.GetFiles(Folder, "pastel-*.png*")) if (f != a && f != b) File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } });
    }
    static bool Slow { get { return !Motion.On || WinKey.FullScreen(); } }
    // Ajusta el fondo al modo claro u oscuro y al tamaño de la pantalla
    public static Task Match(bool dark) { var k = Current(); if (k == null || (k.Dark == dark && Fits)) return null; k.Dark = dark; return Apply(k); }
    public static bool NeedsMatch(bool dark) { var k = Current(); return k != null && (k.Dark != dark || !Fits); }
    public static void Restore() { if (HasBefore) { round++; Live.Set(null); Native.SetWallpaper(Before); } }
    // Al desinstalar: regresa el fondo que había antes; se copia a Imágenes porque esta carpeta se borra
    public static void Leave()
    {
        try
        {
            string now = Native.Wallpaper(); if (!now.StartsWith(Folder, StringComparison.OrdinalIgnoreCase)) return; string from = HasBefore ? Before : now; if (!File.Exists(from)) return;
            string dir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), to; int i = 1; do to = Path.Combine(dir, "Fondo de escritorio" + (i > 1 ? " " + i : "") + Path.GetExtension(from)); while (File.Exists(to) && i++ < 99); File.Copy(from, to, true); Native.SetWallpaper(to);
        }
        catch (Exception) { }
    }
    public static void SyncLive() { Live.Fps = Math.Max(10, (int)Config.Num("vivoFps", 30)); Live.OnBattery = Config.Get("vivoBateria", "0") == "1"; Live.Set(Animated ? Current() : null); }
}

// Fondos y colores: galería, color y movimiento
class WallPanel : Pop
{
    const double W = 672; static readonly double[] Hues = { 262, 225, 195, 165, 120, 42, 18, 338 }; static readonly string[] Tabs = { "Fondos", "Colores", "Tamaños", "Carpetas", "Ajustes" };
    int tab, round; int seed = 3; double hue = -1; bool busy; string say; TextBlock msg, state; ScrollViewer view; Border foot; double tall; static readonly string[] Hints = { "Haz clic en uno para ponerlo. Cambia solo con el modo claro y oscuro.", "Toca un color, o arrastra la barra para elegir cualquier tono.", "Arrastra para hacer más chica o más grande cada cosa.", "Elige un diseño para las carpetas de tu escritorio.", "Inicio con Windows, barra, tus ajustes y movimiento del fondo." }; readonly Border[] tabs = new Border[5]; Image[] imgs = new Image[9]; readonly ImageSource[] cache = new ImageSource[9]; string drawn; DispatcherTimer watch;
    public int Ready { get { return cache.Count(c => c != null); } } public int Tab { get { return tab; } set { tab = value; Page(); } }
    public WallPanel(App a, bool t) : base(a, t) { Updater.Said += Say; }
    protected override string Title { get { return "Fondos y colores de PastelDesk"; } }
    double Hue { get { if (hue < 0) { var k = Wall.Current(); hue = k != null ? k.Hue : 262; } return hue; } }
    void Say(string s) { say = s; if (msg != null) msg.Text = s; }

    protected override FrameworkElement Body()
    {
        msg = App.L(say ?? Hints[tab], 13, P.Sub, FontWeights.Normal);
        var bar = App.Row(); for (int i = 0; i < 5; i++) { int k = i; tabs[i] = new Border { Height = 38, CornerRadius = new CornerRadius(14), Padding = new Thickness(13, 0, 13, 0), Child = App.T(Tabs[i], 13.5, P.Ink, FontWeights.SemiBold) }; bar.Children.Add(App.Clickable(tabs[i], Tabs[i], () => { tab = k; say = null; msg.Text = Hints[k]; Page(); }, 1.02)); }
        var pill = new Border { CornerRadius = new CornerRadius(17), Background = P.Prim, Padding = new Thickness(3), Child = bar, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var head = new Grid { Margin = new Thickness(6, 0, 3, 12) }; head.Children.Add(App.L("Personalizar", 20, P.Ink, FontWeights.SemiBold)); head.Children.Add(pill);
        tall = Math.Max(200, Math.Min(442, (App.Area.Height - App.BarSpace) / Z - 216)); view = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; Motion.SmoothScroll(view); foot = new Border(); Page();
        return App.M(App.Col(head, App.M(msg, 6, -4, 6, 10), view, foot), 20, 20, 20, 12);
    }
    void Page()
    {
        if (view == null) return; for (int i = 0; i < 5; i++) { tabs[i].Background = i == tab ? P.Acc : Brushes.Transparent; ((TextBlock)tabs[i].Child).Foreground = i == tab ? P.OnAcc : P.Ink; }
        state = null; foot.Child = null; view.ScrollToTop(); var c = tab == 0 ? Gallery() : tab == 1 ? Colors() : tab == 2 ? SizePage() : tab == 3 ? FolderPage() : Motions(); foot.Height = foot.Child != null ? 58 : 0; view.Height = tall + 58 - foot.Height; if (say == null) msg.Text = Hints[tab]; view.Content = c; if (IsOpen) { Motion.Go(c, UIElement.OpacityProperty, 1, 260, Motion.Out, 0, 0); Motion.Go(Motion.Move(c), TranslateTransform.YProperty, 0, 420, Motion.Out, 0, 14); }
        if (tab == 0 && (IsOpen || test)) Draw();
    }
    protected override void Opening() { var k = Wall.Current(); if (k != null) hue = k.Hue; if (tab == 0) Draw(); if (watch == null) { watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; watch.Tick += (s, e) => PaintState(); } watch.Start(); }
    protected override void Closed() { watch.Stop(); say = null; }

    // ---------- Galería ----------
    FrameworkElement Gallery()
    {
        var grid = new UniformGrid { Columns = 3 };
        for (int i = 0; i < 9; i++)
        {
            int k = i; imgs[i] = new Image { Width = 196, Height = 110, Stretch = Stretch.UniformToFill, Source = cache[i], Clip = new RectangleGeometry(new Rect(0, 0, 196, 110), 16, 16) }; RenderOptions.SetBitmapScalingMode(imgs[i], BitmapScalingMode.HighQuality);
            var b = new Button { Style = Res("Tile"), Height = 144, Margin = new Thickness(1), Content = App.Col(App.M(new Border { Width = 196, Height = 110, CornerRadius = new CornerRadius(16), Background = P.Prim, Child = imgs[i] }, 0, 3, 0, 0), App.M(App.T(Scenes.Names[i], 13, P.Ink, FontWeights.SemiBold), 0, 4, 0, 0)) };
            System.Windows.Automation.AutomationProperties.SetName(b, "Poner fondo " + Scenes.Names[i]); b.Click += (s, e) => Use(new Look { Style = k, Seed = seed, Hue = Hue, Dark = app.IsDark }); grid.Children.Add(b);
        }
        var left = App.Row(Switch(Wall.Animated, "Fondo animado", Animate), App.M(App.T("Animado", 14, P.Ink, FontWeights.SemiBold), 10, 0, 0, 0)); left.HorizontalAlignment = HorizontalAlignment.Left;
        var right = App.Row(Chip("Regresar al anterior", false, Back), Chip("Otros diseños", true, () => { seed++; Draw(); })); right.HorizontalAlignment = HorizontalAlignment.Right; right.VerticalAlignment = VerticalAlignment.Center;
        var f = new Grid { Margin = new Thickness(6, 4, 0, 0) }; f.Children.Add(left); f.Children.Add(right); foot.Child = f; return grid;
    }
    async void Draw()
    {
        string key = seed + "|" + (int)Hue + "|" + app.IsDark; if (key == drawn && Ready == 9) { for (int i = 0; i < 9; i++) if (imgs[i] != null) imgs[i].Source = cache[i]; return; }
        int my = ++round, sd = seed; double h = Hue, k0 = Motion.Dpi(w) * Z; bool dk = app.IsDark; int tw = (int)Math.Ceiling(196 * k0), th = (int)Math.Ceiling(110 * k0); if (key != drawn) for (int i = 0; i < 9; i++) if (drawn != null) cache[i] = null; drawn = key;
        try
        {
            var g = await Task.Run(() => { Gpu.Warm(); return new Gpu(false); });
            try { for (int i = 0; i < 9; i++) { int k = i; var b = await Task.Run(() => g.Image(new Look { Style = k, Seed = sd, Hue = h, Dark = dk }, tw, th, 3)); if (my != round) return; cache[k] = b; if (imgs[k] != null) { imgs[k].Source = b; Motion.Go(imgs[k], UIElement.OpacityProperty, 1, 320, null, 0, 0); } } } finally { g.Dispose(); }
        }
        catch (Exception ex) { drawn = null; Say("No se pudieron dibujar las muestras: " + ex.Message); }
    }
    async void Use(Look k)
    {
        if (busy) return; busy = true; var s = Wall.Size(); Say("Creando tu fondo de " + s[0] + " x " + s[1] + "..."); bool colors = Wall.Current() == null || Wall.Current().Hue != k.Hue;
        try { await Wall.Apply(k); say = "Listo: " + Scenes.Names[k.Style] + ", " + s[0] + " x " + s[1] + "."; if (colors) app.WallpaperChanged(); else app.WallDone(); Say(say); } catch (Exception ex) { Say("No se pudo poner: " + ex.Message); } finally { busy = false; }
    }
    void Back()
    {
        if (!Wall.HasBefore) { Say("Todavía no has cambiado el fondo desde aquí."); return; }
        Wall.Restore(); say = "Regresó tu fondo anterior."; app.WallpaperChanged();
    }

    // ---------- Colores ----------
    FrameworkElement Section(string t, string s, params UIElement[] e)
    {
        var tx = App.L(s, 13, P.Sub, FontWeights.Normal); tx.TextWrapping = TextWrapping.Wrap; var c = App.Col(App.L(t, 16, P.Ink, FontWeights.SemiBold), App.M(tx, 0, 2, 0, 12)); foreach (var x in e) c.Children.Add(x); return new Border { CornerRadius = new CornerRadius(20), Background = P.Prim, Padding = new Thickness(18, 14, 18, 16), Margin = new Thickness(0, 0, 0, 10), Child = c };
    }
    FrameworkElement Colors()
    {
        string c = Config.Get("color", ""); double own; bool num = double.TryParse(c, NumberStyles.Float, CultureInfo.InvariantCulture, out own);
        var a = App.Row(Chip("Igual que el fondo", c == "", () => Main("")), Chip("Gris", c == "gris", () => Main("gris"))); a.Margin = new Thickness(-8, 0, 0, 12);
        return App.Col(Section("Color principal", "El de la barra, las tarjetas, los paneles y los avisos.", a, Dots(num ? own : -1, h => Main(((int)h).ToString())), Bar(num ? own : Hue, h => Main(((int)h).ToString()))),
            Section("Color del fondo", Wall.Current() != null ? "Se aplica al fondo que tienes puesto y a las muestras." : "Cambia las muestras de la galería.", Dots(Hue, Tint), Bar(Hue, Tint)));
    }
    void Main(string v) { Config.Set("color", v); app.Recolor(); }
    void Tint(double h) { hue = Math.Round(h) % 360; drawn = null; var k = Wall.Current(); if (k == null) { Page(); say = null; Say("Elige un fondo en la primera pestaña para verlo con este color."); return; } k.Hue = hue; k.Dark = app.IsDark; Use(k); }
    FrameworkElement Dots(double on, Action<double> pick)
    {
        var r = App.Row(); r.Margin = new Thickness(-4, 0, 0, 6);
        foreach (var h0 in Hues) { double h = h0; r.Children.Add(App.M(App.Clickable(new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Palette.Hsl(h, .72, .60)), BorderThickness = new Thickness(3), BorderBrush = Math.Abs(h - on) < 1 ? P.Ink : Brushes.Transparent }, "Usar este color", () => pick(h)), 4, 0, 6, 0)); }
        return r;
    }
    // Barra con todos los tonos
    FrameworkElement Bar(double at, Action<double> done)
    {
        const double L = 588; var g = new Grid { Width = L, Height = 38, HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, Cursor = Cursors.Hand, Focusable = true, FocusVisualStyle = null, ToolTip = "Arrastra para elegir cualquier tono" }; var stops = new GradientStopCollection(); for (int i = 0; i <= 12; i++) stops.Add(new GradientStop(Palette.Hsl(i * 30, .72, .60), i / 12.0));
        g.Children.Add(new Border { Height = 16, CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(stops, 0) }); double v = ((at % 360) + 360) % 360; var th = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(4), BorderBrush = P.Ink, HorizontalAlignment = HorizontalAlignment.Left }; g.Children.Add(th);
        Action paint = () => { th.Margin = new Thickness(v / 360 * (L - 28), 0, 0, 0); th.Background = new SolidColorBrush(Palette.Hsl(v, .72, .60)); }; paint(); Action<MouseEventArgs> to = e => { v = Math.Max(0, Math.Min(359, (e.GetPosition(g).X - 14) / (L - 28) * 360)); paint(); };
        System.Windows.Automation.AutomationProperties.SetName(g, "Tono"); g.MouseLeftButtonDown += (s, e) => { g.CaptureMouse(); g.Focus(); to(e); e.Handled = true; }; g.MouseMove += (s, e) => { if (g.IsMouseCaptured) to(e); }; g.MouseLeftButtonUp += (s, e) => { if (!g.IsMouseCaptured) return; g.ReleaseMouseCapture(); done(v); };
        g.KeyDown += (s, e) => { if (e.Key == Key.Left || e.Key == Key.Right) { v = (v + (e.Key == Key.Right ? 5 : 355)) % 360; paint(); e.Handled = true; } else if (e.Key == Key.Enter) { done(v); e.Handled = true; } }; return g;
    }

    // ---------- Tamaños ----------
    FrameworkElement SizePage()
    {
        var c = new StackPanel(); bool same = true;
        for (int i = 0; i < Sizes.Keys.Length; i++)
        {
            string key = Sizes.Keys[i]; double now = Sizes.Get(key); same &= Math.Abs(now - 1) < .004; var pct = App.T("", 14, P.Ink, FontWeights.SemiBold); pct.HorizontalAlignment = HorizontalAlignment.Right; Action<double> tell = v => pct.Text = Math.Round(v * 100) + "%"; tell(now);
            var s = Gauge(Sizes.Names[key == "" ? 0 : i], now, tell, v => { Sizes.Set(key, v); app.Resized(key); }); s.Margin = new Thickness(0, 0, 58, 0); s.HorizontalAlignment = HorizontalAlignment.Right;
            c.Children.Add(Line(Sizes.Names[i], s, pct));
        }
        double up = App.TabHeight; same &= up == App.TabUp; var px = App.T(up + " px", 14, P.Ink, FontWeights.SemiBold); px.HorizontalAlignment = HorizontalAlignment.Right; var h = Gauge("Altura de la pestaña", up, v => { px.Text = v + " px"; app.SetTabHeight(v); }, v => { }, 0, 40, App.TabUp, 1); h.Margin = new Thickness(0, 0, 58, 0); h.HorizontalAlignment = HorizontalAlignment.Right; c.Children.Add(Line("Altura de la pestaña", h, px));
        var b = Chip("Todo en tamaño normal", same, () => { foreach (var k in Sizes.Keys) Config.Set(k, ""); app.SetTabHeight(App.TabUp); app.Resized(""); }); b.HorizontalAlignment = HorizontalAlignment.Right; b.VerticalAlignment = VerticalAlignment.Center; var t = Chip("Acomodar widgets", false, () => { Hide(); app.OpenArrange(); }); t.HorizontalAlignment = HorizontalAlignment.Left; t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(-6, 0, 0, 0); var f = new Grid { Margin = new Thickness(6, 4, 0, 0) }; f.Children.Add(t); f.Children.Add(b); foot.Child = f; return c;
    }
    Border Line(string name, UIElement s, UIElement at) { var g = new Grid { Height = 60 }; g.Children.Add(App.L(name, 14.5, P.Ink, FontWeights.SemiBold)); g.Children.Add(s); g.Children.Add(at); return new Border { CornerRadius = new CornerRadius(18), Background = P.Prim, Padding = new Thickness(18, 0, 18, 0), Margin = new Thickness(0, 0, 0, 9), Child = g }; }
    // Control deslizante
    FrameworkElement Gauge(string name, double at, Action<double> move, Action<double> done, double lo = Sizes.Min, double hi = Sizes.Max, double mark = 1, double step = .05)
    {
        const double L = 300, D = 24; double v = Math.Max(lo, Math.Min(hi, at)); var g = new Grid { Width = L, Height = 40, Background = Brushes.Transparent, Cursor = Cursors.Hand, Focusable = true, FocusVisualStyle = null }; System.Windows.Automation.AutomationProperties.SetName(g, name);
        g.Children.Add(new Border { Height = 10, CornerRadius = new CornerRadius(5), Background = P.Surf }); var fill = new Border { Height = 10, CornerRadius = new CornerRadius(5), Background = P.Acc, HorizontalAlignment = HorizontalAlignment.Left }; g.Children.Add(fill); g.Children.Add(new Border { Width = 3, Height = 18, CornerRadius = new CornerRadius(1.5), Background = P.Sub, Opacity = .5, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(D / 2 + (mark - lo) / (hi - lo) * (L - D) - 1.5, 0, 0, 0) });
        var th = new Border { Width = D, Height = D, CornerRadius = new CornerRadius(D / 2), Background = P.Acc, BorderBrush = P.Surf, BorderThickness = new Thickness(4), HorizontalAlignment = HorizontalAlignment.Left }; g.Children.Add(th);
        Action paint = () => { double x = (v - lo) / (hi - lo) * (L - D); th.Margin = new Thickness(x, 0, 0, 0); fill.Width = x + D / 2; }; paint(); Action<MouseEventArgs> to = e => { v = Math.Max(lo, Math.Min(hi, Math.Round((lo + (e.GetPosition(g).X - D / 2) / (L - D) * (hi - lo)) / step) * step)); paint(); move(v); };
        g.MouseLeftButtonDown += (s, e) => { g.CaptureMouse(); g.Focus(); to(e); e.Handled = true; }; g.MouseMove += (s, e) => { if (g.IsMouseCaptured) to(e); }; g.MouseLeftButtonUp += (s, e) => { if (!g.IsMouseCaptured) return; g.ReleaseMouseCapture(); done(v); };
        g.KeyDown += (s, e) => { if (e.Key != Key.Left && e.Key != Key.Right) return; v = Math.Max(lo, Math.Min(hi, Math.Round((v + (e.Key == Key.Right ? step : -step)) / step) * step)); paint(); move(v); done(v); e.Handled = true; }; return g;
    }

    // ---------- Carpetas ----------
    FrameworkElement FolderPage()
    {
        int on = Folders.Style; var grid = new UniformGrid { Columns = 3 };
        for (int i = 0; i < Folders.Names.Length; i++)
        {
            int k = i; double s = Math.Max(1, Motion.Dpi(w) * Z); var im = new Image { Width = 104, Height = 104, Source = Folders.Image(i, P, "", (int)Math.Round(104 * s)) }; var box = new Border { Width = 196, Height = 126, CornerRadius = new CornerRadius(16), Background = P.Prim, BorderThickness = new Thickness(3), BorderBrush = i == on ? P.Acc : Brushes.Transparent, Child = im };
            var b = new Button { Style = Res("Tile"), Height = 164, Margin = new Thickness(1), Content = App.Col(App.M(box, 0, 5, 0, 0), App.M(App.T(Folders.Names[i], 13, P.Ink, FontWeights.SemiBold), 0, 5, 0, 0)) }; System.Windows.Automation.AutomationProperties.SetName(b, "Usar carpetas " + Folders.Names[i]); b.Click += (x, e) => SetFolders(k); grid.Children.Add(b);
        }
        var tx = App.L("Se aplica a las carpetas de tu escritorio y cambia con el color del tema. No toca lo que tienen adentro; las que ya tienen su propio icono se respetan.", 13, P.Sub, FontWeights.Normal); tx.TextWrapping = TextWrapping.Wrap; tx.Width = 420;
        var c = Chip("Volver a las normales", on < 0, () => SetFolders(-1)); c.HorizontalAlignment = HorizontalAlignment.Right; c.VerticalAlignment = VerticalAlignment.Center; tx.VerticalAlignment = VerticalAlignment.Center; var f = new Grid { Margin = new Thickness(6, 4, 0, 0) }; f.Children.Add(tx); f.Children.Add(c); foot.Child = f; grid.VerticalAlignment = VerticalAlignment.Top; return App.M(grid, 0, 12, 0, 0);
    }
    async void SetFolders(int style)
    {
        Config.Set("carpetas", style < 0 ? "" : style.ToString()); Page(); if (style < 0) { int n = await Task.Run(() => Folders.Remove()); Say(n == 0 ? "Tus carpetas ya son las normales." : "Listo: " + n + (n == 1 ? " carpeta volvió" : " carpetas volvieron") + " a la normal."); return; }
        Say("Cambiando tus carpetas..."); var ui = Dispatcher.CurrentDispatcher; Folders.Apply(P, n => ui.BeginInvoke(new Action(() => Say(n == 0 ? "No hay carpetas en tu escritorio; las que crees tendrán este diseño." : "Listo: " + n + (n == 1 ? " carpeta" : " carpetas") + " con el diseño " + Folders.Names[style] + "."))));
    }

    // ---------- Movimiento y tamaño ----------
    FrameworkElement Motions()
    {
        state = App.L("", 13, P.Sub, FontWeights.Normal); int fps = (int)Config.Num("vivoFps", 30); bool bat = Config.Get("vivoBateria", "0") == "1"; int res = (int)Config.Num("resolucion", 0); var s = WF.Screen.PrimaryScreen.Bounds;
        var f = App.Row(); foreach (int n0 in new[] { 30, 60, Motion.Hz }.Distinct()) { int n = n0; f.Children.Add(Chip(n + " cuadros", fps == n, () => { Config.Set("vivoFps", n); Wall.SyncLive(); Page(); })); } f.Margin = new Thickness(-8, 12, 0, 0);
        var move = Section("Fondo animado", "Se mueve despacio y se detiene solo con juegos, pantalla completa o cuando las ventanas tapan el escritorio. Más cuadros se ven más fluidos, pero gastan más.", Line("Activado", Wall.Animated, Animate), App.M(Line("También cuando uso la batería", bat, on => { Config.Set("vivoBateria", on ? "1" : "0"); Wall.SyncLive(); }), 0, 8, 0, 0), f, App.M(state, 0, 12, 0, 0));
        var sizes = new WrapPanel { Margin = new Thickness(-8, 0, 0, -8) }; sizes.Children.Add(Chip("La de mi pantalla (" + s.Width + " x " + s.Height + ")", res == 0, () => Resize(0)));
        foreach (var r in new[] { new { n = "2K", w = 2560 }, new { n = "4K", w = 3840 }, new { n = "5K", w = 5120 }, new { n = "8K", w = 7680 } }) { var r1 = r; if (r.w > s.Width) sizes.Children.Add(Chip(r.n + " (" + r.w + " x " + (int)Math.Round((double)r.w * s.Height / s.Width) + ")", res == r.w, () => Resize(r1.w))); }
        foreach (FrameworkElement x in sizes.Children) x.Margin = new Thickness(8, 0, 0, 8);
        var still = Section("Tamaño de la imagen", "La de tu pantalla es la más nítida en esta PC. Una mayor sirve si vas a conectar un monitor 4K; pesa más y tarda más en crearse.", sizes); var boot = Section("Inicio de Windows", "Para que tu escritorio ya esté listo al encender la PC.", Line("Abrir PastelDesk al iniciar Windows", Boot.On, async on => { bool ok = await Boot.Set(on); Say(!ok ? "Windows no dejó cambiarlo." : on ? "Se abrirá solo al encender la PC." : "Ya no se abrirá solo."); }));
        var peek = Section("Barra", "Al dejar el mouse sobre una app abierta se ven sus ventanas; ahí las abres o las cierras.", Line("Vista previa de las ventanas", Peeks.On, on => Config.Set("vistas", on ? "1" : "0"))); 
        var files = new WrapPanel { Margin = new Thickness(-8, 0, 0, -8) }; files.Children.Add(Chip("Guardar en un archivo", true, SaveFile)); files.Children.Add(Chip("Usar un archivo", false, OpenFile)); if (File.Exists(Backup.Last)) files.Children.Add(Chip("Volver a los de antes", false, () => Load(Backup.Last, true))); foreach (FrameworkElement x in files.Children) x.Margin = new Thickness(8, 0, 0, 8);
        var keep = Section("Tus ajustes", "Guárdalos en un archivo para dejar igual otra PC. Tus notas no se incluyen.", files); 
        var fresh = new WrapPanel { Margin = new Thickness(-8, 12, 0, 0) }; var up = Updater.Found; if (up != null) { fresh.Children.Add(Chip(Updater.Installed ? "Actualizar a la " + up.Number : "Descargar la " + up.Number, true, app.UpdateNow)); fresh.Children.Add(Chip("Ver cambios", false, () => Go(up.Page))); } else fresh.Children.Add(Chip("Buscar ahora", false, Look));
        var news = Section("Versión " + Updater.Now, up != null ? "Ya salió la " + up.Number + "." : "Se pregunta a GitHub una vez al día. Nada se instala sin que lo aceptes.", Line("Avisar cuando haya una nueva", Updater.On, on => Config.Set("actualizar", on ? "1" : "0")), fresh);
        PaintState(); return up != null ? App.Col(news, boot, peek, keep, move, still) : App.Col(boot, peek, keep, news, move, still);
    }
    async void Look() { if (busy) return; busy = true; Say("Buscando..."); bool ok = await Updater.Check(); busy = false; string s = !ok ? "No se pudo preguntar. Revisa tu conexión a internet." : Updater.Found == null ? "Tienes la más nueva." : "Hay una versión nueva: " + Updater.Found.Number + "."; if (tab == 4 && IsOpen) Page(); Say(s); }
    public void OpenAt(int page) { tab = page; if (!IsOpen) say = null; if (view != null) Page(); }
    // El panel espera mientras se elige el archivo
    bool asking; protected override bool Held { get { return asking; } }
    string Ask(Microsoft.Win32.FileDialog d) { d.Filter = "Ajustes de PastelDesk|*" + Backup.Ext; d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); asking = true; try { return d.ShowDialog(w) == true ? d.FileName : null; } finally { asking = false; w.Activate(); } }
    void SaveFile()
    {
        string f = Ask(new Microsoft.Win32.SaveFileDialog { Title = "Guardar mis ajustes", FileName = "Mis ajustes" + Backup.Ext, AddExtension = true }); if (f == null) return;
        try { Backup.Write(f, app.MySettings(false)); Say("Listo: guardados en " + Path.GetFileName(f) + ". Ábrelo desde aquí en la otra PC."); } catch (IOException e) { Say("No se pudo guardar: " + e.Message); } catch (UnauthorizedAccessException e) { Say("No se pudo guardar: " + e.Message); }
    }
    void OpenFile() { string f = Ask(new Microsoft.Win32.OpenFileDialog { Title = "Usar un archivo de ajustes" }); if (f != null) Load(f, false); }
    internal async void Load(string file, bool restore)
    {
        if (busy) return; string why; var d = Backup.Read(file, out why); if (d == null) { Say(why); return; } busy = true; Say("Aplicando los ajustes...");
        try { var was = app.MySettings(true); await app.UseSettings(d, restore); try { Backup.Write(Backup.Last, was); } catch (IOException) { } catch (UnauthorizedAccessException) { } int no = app.Missing(); Say((restore ? "Listo: regresaron los de antes." : "Listo: ya son los tuyos.") + (no > 0 ? " " + no + (no == 1 ? " app fijada no está" : " apps fijadas no están") + " en esta PC." : "")); if (tab == 4) { string t = say; Page(); Say(t); } }
        catch (Exception e) { Say("No se pudieron aplicar todos: " + e.Message); } finally { busy = false; }
    }
    async void Resize(int w)
    {
        Config.Set("resolucion", w == 0 ? "" : w.ToString()); var s = Wall.Size(); say = Wall.Current() == null ? "Se usará al poner un fondo de la galería." : "Creando tu fondo de " + s[0] + " x " + s[1] + "..."; Page(); Say(say);
        try { var t = Wall.Match(app.IsDark); if (t != null) { await t; app.WallDone(); Say("Listo: tu fondo ahora mide " + s[0] + " x " + s[1] + "."); } } catch (Exception ex) { Say("No se pudo crear: " + ex.Message); }
    }
    void Animate(bool on)
    {
        Config.Set("animado", on ? "1" : "0"); Wall.SyncLive(); Say(!on ? "Fondo quieto." : Wall.Current() == null ? "Elige uno de estos fondos para verlo en movimiento." : "Fondo animado. Se detiene solo cuando juegas."); PaintState();
    }
    void PaintState() { if (state != null) state.Text = !Wall.Animated ? "Ahora: quieto" : Wall.Current() == null ? "Ahora: tienes una foto tuya; elige un fondo de la galería" : "Ahora: " + Live.State + (Live.Measured > 0 ? " (" + Live.Measured + " por segundo)" : ""); }

    // ---------- Piezas ----------
    FrameworkElement Line(string t, bool on, Action<bool> set) { var s = Switch(on, t, set); s.HorizontalAlignment = HorizontalAlignment.Right; var g = new Grid(); g.Children.Add(App.L(t, 14, P.Ink, FontWeights.Normal)); g.Children.Add(s); return g; }
    protected override void Place()
    {
        var wa = App.Area; w.Width = W * Z + Shadow * 2; w.SizeToContent = SizeToContent.Height;
        w.Left = test ? -20000 : wa.Left + (wa.Width - w.Width) / 2; w.Top = wa.Bottom - App.BarSpace - 6 - w.ActualHeight + Shadow;
    }
}
