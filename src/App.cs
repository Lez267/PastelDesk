// Widgets, barra y arranque de PastelDesk.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;
using Shape = System.Windows.Shapes.Path;
using IOPath = System.IO.Path;

// Anillo de avance (día, procesador, memoria, batería)
class Ring
{
    public readonly Grid Root; readonly Shape arc; readonly TextBlock txt; readonly double size, th;
    public Ring(double s, double t, Brush track, Brush color, Brush ink, double font)
    {
        size = s; th = t; Root = new Grid { Width = s, Height = s };
        Root.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = track, StrokeThickness = t });
        arc = new Shape { Stroke = color, StrokeThickness = t, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        txt = App.T("", font, ink, FontWeights.SemiBold); Root.Children.Add(arc); Root.Children.Add(txt); Root.Tag = new Action<double>(Draw);
    }
    double at = -1;
    // Los cambios grandes se animan; los pequeños no, para no gastar batería
    public void Set(double v, string s)
    {
        txt.Text = s; double was = at; at = v; if (was == v) return; if (was >= 0 && Math.Abs(v - was) < .04 || !Motion.On) { Root.BeginAnimation(Motion.ValueProperty, null); Root.SetValue(Motion.ValueProperty, v); Draw(v); return; }
        var a = new DoubleAnimation(Math.Max(0, was), v, TimeSpan.FromMilliseconds(was < 0 ? 1100 : 450)) { EasingFunction = Motion.Out }; if (was >= 0) Timeline.SetDesiredFrameRate(a, 30); Root.BeginAnimation(Motion.ValueProperty, a);
    }
    void Draw(double v)
    {
        v = Math.Max(0.002, Math.Min(.9995, v)); double r = (size - th) / 2, a = v * 2 * Math.PI;
        var g = new StreamGeometry();
        using (var c = g.Open()) { c.BeginFigure(new Point(size / 2, th / 2), false, false); c.ArcTo(new Point(size / 2 + r * Math.Sin(a), size / 2 - r * Math.Cos(a)), new Size(r, r), 0, v > .5, SweepDirection.Clockwise, true, false); }
        g.Freeze(); arc.Data = g;
    }
}

static class Sys
{
    [StructLayout(LayoutKind.Sequential)] struct MEM { public uint len, load; public ulong total, avail, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    static long i0, t0;
    public static double Cpu()
    {
        long i, k, u; if (!GetSystemTimes(out i, out k, out u)) return 0; long t = k + u, dt = t - t0, di = i - i0; bool first = t0 == 0; t0 = t; i0 = i;
        return first || dt <= 0 ? 0 : Math.Max(0, Math.Min(1, 1 - (double)di / dt));
    }
    public static double Ram() { var m = new MEM(); m.len = (uint)Marshal.SizeOf(typeof(MEM)); return GlobalMemoryStatusEx(ref m) ? m.load / 100.0 : 0; }
}

partial class App
{
    internal static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-MX");
    internal static readonly FontFamily Ui = new FontFamily("Segoe UI Variable Text, Segoe UI"), Big = new FontFamily("Segoe UI Variable Display, Segoe UI"), Ico = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    static readonly FontWeight Thin = FontWeight.FromOpenTypeWeight(350);
    const double CardW = 420, Gap = 12;
    Palette P; Window widgets, bar; StartMenu startMenu; QuickPanel quick; WallPanel walls; NoticePanel notices; CityPanel city; Osd osd; Toasts toasts;
    internal readonly Media media = new Media(); internal Palette Colors { get { return P; } } internal bool IsDark { get { return dark; } } internal Window Dock { get { return bar; } }
    bool dark, demo, mediaBusy; string wallKey = "", testFile;
    TextBlock tTime, tAmPm, tHello, tDate, tTemp, tCity, tDesc, tMonth, tTitle, tArtist, tPlay, tClock, tDay, tBatPct; Border tBatIcon, tVol, tNet; BatteryIcon battery; BatteryCard batteryCard; Ring rDay, rCpu, rRam, rBat;
    Grid weatherHost, calHost, artHost; StackPanel events, dockApps; Border art, prog; Grid track; int monthOff; double progMax;
    double? temp, tMax, tMin; int code = -1; bool isDay = true;

    [STAThread]
    static int Main(string[] a)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var app = new App();
        if (a.Length >= 2 && a[0] == "--vista") { Config.ReadOnly = true; app.Preview(a[1], a.Contains("oscuro")); return 0; }
        if (a.Length >= 2 && a[0] == "--prueba") { Config.ReadOnly = true; if (a.Contains("oscuro")) Config.Set("oscuro", "1"); app.testFile = a[1]; app.Run(); return 0; }
        if (a.Length >= 7 && a[0] == "--fondo") { Wall.SaveImage(Wall.Make(new Look { Style = int.Parse(a[1]), Seed = int.Parse(a[2]), Hue = double.Parse(a[3]), Dark = a.Contains("oscuro") }, int.Parse(a[4]), int.Parse(a[5]), 3), a[6]); return 0; }
        if (a.Length == 1 && a[0] == "--preparar") { Gpu.Warm(); return 0; }
        if (a.Length == 1 && a[0] == "--limpiar") { Boot.Forget(); Folders.Remove(); Wall.Leave(); return 0; }   // lo usa el desinstalador
        if (a.Length == 2 && a[0] == "--inicio") { bool ok = Boot.Set(a[1] == "si").Result; return ok ? 0 : 1; }
        if (a.Length == 1 && a[0] == "--cerrar") { EventWaitHandle c; if (EventWaitHandle.TryOpenExisting("PastelDesk.Cerrar", out c)) c.Set(); return 0; }
        if (a.Length == 2 && a[0] == "--vigila") { Solo.Guard(int.Parse(a[1])); return 0; }
        bool first; using (var m = new Mutex(true, "PastelDesk.Unico", out first))
        {
            if (!first) return 0;
            Config.Load(); if (Config.Get("diseno", "") != "2") { Config.Set("x", ""); Config.Set("y", ""); Config.Set("diseno", "2"); }   // el acomodo cambió: empieza en su lugar nuevo
            try { File.Delete(IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "PastelDesk.anterior.exe")); } catch (Exception) { }
            Quick(); app.Run(); GC.KeepAlive(m);
        }
        return 0;
    }

    // Windows recuerda qué partes del programa se usan al abrir y las prepara en paralelo la siguiente vez
    static void Quick() { try { string dir = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "fondos", "preparados"); Directory.CreateDirectory(dir); System.Runtime.ProfileOptimization.SetProfileRoot(dir); System.Runtime.ProfileOptimization.StartProfile("inicio.perfil"); } catch (Exception) { } }
    void Run()
    {
        Motion.Setup(); Motion.Off = testFile != null;
        var wpf = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        // Un error suelto se anota y el programa sigue; si se repite sin parar, se cierra y la barra de Windows regresa
        int faults = 0; wpf.DispatcherUnhandledException += (s, e) => { try { File.AppendAllText(IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "errores.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + e.Exception + "\r\n"); } catch (Exception) { } e.Handled = ++faults < 20; };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(wpf.Dispatcher));   // clima y música regresan siempre al hilo de la ventana
        dark = Config.Get("oscuro", "0") == "1"; LoadPalette();
        widgets = MakeWindow(); bar = MakeWindow();
        startMenu = new StartMenu(this, testFile != null); quick = new QuickPanel(this, testFile != null); walls = new WallPanel(this, testFile != null); notices = new NoticePanel(this, testFile != null); city = new CityPanel(this, testFile != null); forecast = new ForecastPanel(this, testFile != null); Agenda.Load(); agenda = new AgendaPanel(this, testFile != null); more = new TrayPanel(this, testFile != null); peeks = new Peeks(this); Tray.Changed += () => wpf.Dispatcher.BeginInvoke(new Action(() => { more.Fill(); ShowMore(); }));
        Rebuild();
        widgets.SourceInitialized += (s, e) => Pin(widgets, () => false);
        bar.SourceInitialized += (s, e) => { Pin(bar, () => OnTop); HwndSource.FromHwnd(new WindowInteropHelper(bar).Handle).AddHook((IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool done) => { Solo.Message(msg); return IntPtr.Zero; }); };
        widgets.MouseLeftButtonDown += (s, e) => { if (Fixed) return; double x0 = widgets.Left, y0 = widgets.Top; widgets.DragMove(); if (Math.Abs(widgets.Left - x0) + Math.Abs(widgets.Top - y0) > 3) { Config.Set("x", widgets.Left); Config.Set("y", widgets.Top); home = null; Place(); Config.Set("x", widgets.Left); Config.Set("y", widgets.Top); } };
        bar.SizeChanged += (s, e) => { PlaceBar(); quick.Move(); notices.Move(); };
        widgets.Show(); bar.Show(); Place(); bar.Topmost = OnTop;
        if (BarHidden) { Park(); Gone(); ShowTab(true); }
        if (testFile == null) { if (Config.Get("soloBarra", "0") == "1") { Solo.Enable(SoloChanged); SyncTray(); } else Solo.Repair(); }
        if (testFile == null && UseWinKey) WinKey.Start(WinTap);
        osd = new Osd(this); batteryCard = new BatteryCard(this); PowerModeChangedEventHandler power = (s, e) => { if (e.Mode == PowerModes.StatusChange) wpf.Dispatcher.BeginInvoke(new Action(Tick)); }; SystemEvents.PowerModeChanged += power; toasts = new Toasts(this); if (testFile == null) { Solo.StartGuard(); var boot = Boot.Check(); if (OwnToasts) { var _ = SetToasts(true); } StartUpdates(); }
        notices.StartPolling(); Enter();
        SystemEvents.DisplaySettingsChanged += (s, e) => wpf.Dispatcher.BeginInvoke(new Action(() => { Motion.Refresh(); Rebuild(); widgets.UpdateLayout(); Place(); }));
        Timer(1, Tick); Timer(900, () => { var _ = Weather(); }); Timer(10, () => { if (!Wall.Busy) { if (WallKey() != wallKey) WallpaperChanged(); else if (testFile == null && !Solo.FullScreen && !WinKey.FullScreen() && Wall.NeedsMatch(dark)) MatchWall(); } if (testFile == null) Folders.Check(P); Place(); Veil.Check(); if (testFile == null) Settle(); });
        if (testFile == null) { Live.Start(); Wall.SyncLive(); if (Wall.NeedsMatch(dark)) MatchWall(); var end = new EventWaitHandle(false, EventResetMode.AutoReset, "PastelDesk.Cerrar"); ThreadPool.RegisterWaitForSingleObject(end, (o, late) => wpf.Dispatcher.BeginInvoke(new Action(wpf.Shutdown)), null, -1, true); }
        var w = Weather();
        wpf.Exit += (s, e) => { WinKey.Stop(); Veil.Stop(); osd.Stop(); Live.Stop(); Solo.Disable(); };
        wpf.SessionEnding += (s, e) => Solo.Disable();
        if (testFile != null) TestShots();
        OnReady();
        wpf.Run();
    }
    // Si PastelDesk abrió antes que el escritorio de Windows, aquí termina de conectarse
    int tries; void Settle() { if (tries++ > 12) return; if (OwnToasts && !Veil.On) { var _ = SetToasts(true); } if (Wall.Animated && Live.State.StartsWith("no disponible")) Wall.SyncLive(); if (startMenu.Apps.Count == 0) startMenu.Reload(); }
    partial void OnReady();
    // Modo de prueba: abre, guarda imágenes solo de sus propias ventanas y se cierra
    void TestShots()
    {
        startMenu.Show(); quick.Show(); walls.Show(); notices.Show(); city.Show();
        Timer(7, () =>
        {
            foreach (var p in new Dictionary<string, Window> { { "widgets", widgets }, { "barra", bar }, { "inicio", startMenu.Win }, { "panel", quick.Win }, { "fondos", walls.Win }, { "avisos", notices.Win }, { "ciudad", city.Win } })
            {
                var r = new RenderTargetBitmap((int)Math.Ceiling(p.Value.ActualWidth * 1.25), (int)Math.Ceiling(p.Value.ActualHeight * 1.25), 120, 120, PixelFormats.Pbgra32); r.Render((Visual)p.Value.Content);
                var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(testFile + "-" + p.Key + ".png")) enc.Save(f);
            }
            Application.Current.Shutdown();
        });
    }
    static void Timer(double sec, Action act) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) }; t.Tick += (s, e) => act(); t.Start(); }
    static bool OnTop { get { return peek || !Solo.FullScreen && (Solo.On || Config.Get("barraVisible", "0") == "1"); } }
    // Esconder la barra: queda solo una pestaña en la orilla para volver a sacarla
    Window tab; static bool BarHidden { get { return Config.Get("barraEscondida", "0") == "1"; } } internal static double BarSpace { get { return BarHidden && !peek ? 24 : 78 * barZoom; } } static double barZoom = 1; Grid barRoot;
    void HideBar(bool on)
    {
        if (on == BarHidden) return; if (peek) { peekWatch.Stop(); peek = leaving = false; } Config.Set("barraEscondida", on ? "1" : "0"); CloseOthers(null); if (on) { BarOut(Gone); ShowTab(true, 150); } else { ShowTab(false); BarIn(); }
    }
    // La barra entra y sale por la orilla como una sola imagen. Cuando está guardada queda abajo y transparente:
    // así, al volver, el primer cuadro ya está vacío y no aparece de golpe
    int slide; bool down; double Below { get { return bar.ActualHeight / barZoom + 6; } }
    void Park()
    {
        ++slide; down = true; var e = (FrameworkElement)bar.Content; var m = Motion.Move(e); m.BeginAnimation(TranslateTransform.YProperty, null); m.Y = Below; e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 0; e.CacheMode = null;
    }
    void BarOut(Action done)
    {
        peeks.Hide(); int my = ++slide; down = true; var e = (FrameworkElement)bar.Content; var m = Motion.Move(e); e.CacheMode = new BitmapCache(Motion.Dpi(e)); Motion.Go(e, UIElement.OpacityProperty, 0, 90, null, 130);
        Motion.Go(m, TranslateTransform.YProperty, Below, 220, Motion.In, 0, null, () => { if (my != slide) return; Park(); done(); });
    }
    void BarIn()
    {
        if (!down && !bar.IsVisible) Park(); int my = ++slide; down = false; var e = (FrameworkElement)bar.Content; var m = Motion.Move(e);
        bar.Show(); ApplyTop(); PlaceBar(); if (Motion.On) e.CacheMode = new BitmapCache(Motion.Dpi(e)); Motion.Go(e, UIElement.OpacityProperty, 1, 120, Motion.Out);
        Motion.Go(m, TranslateTransform.YProperty, 0, 460, Motion.Out, 0, null, () => { if (my == slide) e.CacheMode = null; });
    }
    // Se oculta después de dibujar el último cuadro, ya vacío
    void Gone() { int my = slide; bar.Dispatcher.BeginInvoke(new Action(() => { if (my == slide && BarHidden && !peek) bar.Hide(); }), DispatcherPriority.ApplicationIdle); }
    // Detrás de un juego o video queda guardada; al salir de él vuelve a subir
    void Rest() { if (peek || BarHidden || bar.Content == null) return; if (Solo.FullScreen) { if (!down) Park(); } else if (down) BarIn(); }
    // En pantalla completa no se ve nada; la tecla Windows saca la barra con su menú y se van juntos
    static bool peek; internal static bool Peeking { get { return peek; } } bool leaving; DispatcherTimer peekWatch; int peekIdle; static bool Full { get { return Solo.FullScreen || WinKey.FullScreen(); } }
    void WinTap() { widgets.Dispatcher.BeginInvoke(new Action(() => { if (Solo.CheckFull()) SoloChanged(); if (startMenu.IsOpen) { startMenu.Hide(); if (peek) Peek(false); return; } CloseOthers(startMenu); if ((!peek || leaving) && Full) Peek(true); startMenu.Show(); Beside(); })); }
    Pop OpenPop { get { return new Pop[] { startMenu, quick, walls, notices, city, forecast, agenda, more }.FirstOrDefault(p => p.IsOpen); } } bool AnyOpen { get { return OpenPop != null; } }
    // Windows puede dejar la barra detrás del juego o video aunque el menú sí salga: se pone pegada al menú
    void Beside() { var p = OpenPop; if (peek && !leaving && p != null && p.Win != null) Native.SetWindowPos(new WindowInteropHelper(bar).Handle, new WindowInteropHelper(p.Win).Handle, 0, 0, 0, 0, 0x13); }
    // Al cerrarse el menú o un panel, la barra se va con él, a menos que el mouse esté sobre ella
    internal void PanelClosed() { if (peek && !leaving) widgets.Dispatcher.BeginInvoke(new Action(() => { if (peek && !leaving && !AnyOpen && !bar.IsMouseOver) Peek(false); })); }
    void Peek(bool on)
    {
        if (on == (peek && !leaving)) return; if (peekWatch == null) { peekWatch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; peekWatch.Tick += (s, e) => { if (AnyOpen || peeks.IsOpen) { Beside(); peekIdle = 0; return; } if (!Full) { Peek(false); return; } peekIdle = bar.IsMouseOver ? 0 : peekIdle + 1; if (peekIdle > 6) Peek(false); }; }
        if (on) { peek = true; leaving = false; peekIdle = 0; peekWatch.Start(); if (tab != null) tab.Hide(); BarIn(); return; }
        peekWatch.Stop(); if (!BarHidden && !Full) { peek = leaving = false; ApplyTop(); return; }   // ya no hay pantalla completa: se queda
        leaving = true; BarOut(() => { peek = leaving = false; if (BarHidden) { Gone(); ShowTab(true); } else { ApplyTop(); Rest(); } });
    }
    // Fijos: un clic accidental no los mueve. En "Acomodar widgets" siempre se puede
    static bool Fixed { get { return Config.Get("widgetsFijos", "1") == "1"; } }
    // Distancia de la pestaña a la orilla de la pantalla
    internal const double TabUp = 4; internal static double TabHeight { get { return Math.Max(0, Math.Min(40, Config.Num("altoPestana", TabUp))); } }
    internal void SetTabHeight(double v) { Config.Set("altoPestana", v); if (tab != null) { tab.Content = Tab(); tab.UpdateLayout(); PlaceTab(); } }
    FrameworkElement Tab() { return new Border { Padding = new Thickness(8, 6, 8, TabHeight), VerticalAlignment = VerticalAlignment.Bottom, Child = Clickable(new Border { Width = 76, Height = 18, CornerRadius = new CornerRadius(9), Background = P.Acc, Child = Icon(0xE70E, 11, P.OnAcc) }, "Mostrar la barra", () => HideBar(false), 1.08) }; }
    void ShowTab(bool on, double delay = 0)
    {
        if (!on) { if (tab != null && tab.IsVisible) Motion.Go(Motion.Move((FrameworkElement)tab.Content), TranslateTransform.YProperty, 24 + TabHeight, 130, Motion.In, 0, null, () => { if (!BarHidden) tab.Hide(); }); return; }
        if (tab == null) { tab = MakeWindow(); tab.SourceInitialized += (s, e) => Pin(tab, () => OnTop); tab.SizeChanged += (s, e) => PlaceTab(); }
        tab.Content = Tab(); tab.Show(); PlaceTab(); ApplyTop(); Motion.Go(Motion.Move((FrameworkElement)tab.Content), TranslateTransform.YProperty, 0, 560, Motion.Bouncy, delay, 24 + TabHeight);
    }
    void PlaceTab() { var wa = Area; tab.Left = wa.Left + (wa.Width - tab.ActualWidth) / 2; tab.Top = wa.Bottom - tab.ActualHeight; }
    // Zona donde se acomoda todo; en modo de una sola barra se usa la pantalla completa
    internal static Rect Area { get { return Solo.On ? new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight) : SystemParameters.WorkArea; } }
    void ApplyTop() { foreach (var w in new[] { bar, tab }) if (w != null) { w.Topmost = OnTop; Native.SetWindowPos(new WindowInteropHelper(w).Handle, new IntPtr(OnTop ? -1 : 1), 0, 0, 0, 0, 0x13); } }
    void SoloChanged() { if (Application.Current == null || Application.Current.Dispatcher.HasShutdownStarted) return; ApplyTop(); Place(); Rest(); }
    void SetSolo(bool on) { Config.Set("soloBarra", on ? "1" : "0"); if (on) Solo.Enable(SoloChanged); else { Solo.Disable(); Config.Set("barraWindowsAntes", ""); } SyncTray(); }
    // Con la barra de Windows a la vista, sus iconos ya se ven ahí
    TrayPanel more; internal FrameworkElement moreAt; void SyncTray() { if (Tray.Wanted && Config.Get("soloBarra", "0") == "1") Tray.Start(); else Tray.Stop(); ShowMore(); }
    void ShowMore() { if (moreAt == null) return; var v = Tray.On && Tray.Items.Count > 0 ? Visibility.Visible : Visibility.Collapsed; if (moreAt.Visibility == v) return; moreAt.Visibility = v; if (v != Visibility.Visible) more.Hide(); }
    void ToggleMore() { CloseOthers(more); more.Toggle(); }
    TextBlock moreIcon; internal void TurnMore(bool open) { if (moreIcon != null) Motion.Go(moreIcon.RenderTransform, RotateTransform.AngleProperty, open ? 180 : 0, 420, Motion.Soft); }   // la flechita apunta hacia abajo cuando sirve para cerrar
    void PeekWindowsBar() { Solo.Disable(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) }; t.Tick += (s, e) => { t.Stop(); if (Config.Get("soloBarra", "0") == "1") Solo.Enable(SoloChanged); }; t.Start(); }
    // Avisos e indicador de volumen propios
    static bool OwnToasts { get { return Config.Get("avisosPropios", "1") == "1"; } }
    internal bool QuickOpen { get { return quick.IsOpen; } } internal bool NoticesOpen { get { return notices.IsOpen; } }
    internal void SyncQuick() { quick.Sync(); } internal void LoadNotices() { var _ = notices.Load(); } internal void OpenNotices() { if (!notices.IsOpen) ToggleNotices(); }
    async Task SetToasts(bool on) { if (!on) { osd.Stop(); toasts.Stop(); Veil.Stop(); return; } if (Veil.On || !await toasts.Start()) return; osd.Start(); Veil.Start(); }
    static bool UseWinKey { get { return Config.Get("teclaWindows", "1") == "1"; } }
    void ToggleStart() { widgets.Dispatcher.BeginInvoke(new Action(() => { CloseOthers(startMenu); startMenu.Toggle(); })); }
    void CloseOthers(Pop keep) { peeks.Hide(); foreach (var p in new Pop[] { startMenu, quick, walls, notices, city, forecast, agenda, more }) if (p != keep) p.Hide(); }
    void ToggleNotices() { CloseOthers(notices); toasts.Clear(); Badge(0); notices.Toggle(); }
    internal void Badge(int n) { if (badge != null) { bool on = n > 0; if (on != (badge.Tag != null)) { badge.Tag = on ? "si" : null; Motion.Go(badge.RenderTransform, ScaleTransform.ScaleXProperty, on ? 1 : 0, on ? 480 : 160, on ? Motion.Bouncy : Motion.In); Motion.Go(badge.RenderTransform, ScaleTransform.ScaleYProperty, on ? 1 : 0, on ? 480 : 160, on ? Motion.Bouncy : Motion.In); } } }
    internal AppEntry FindApp(string aumid) { return string.IsNullOrEmpty(aumid) ? null : startMenu.Apps.FirstOrDefault(a => string.Equals(a.Id, aumid, StringComparison.OrdinalIgnoreCase)); }
    internal AppEntry FindExe(string exe) { return string.IsNullOrEmpty(exe) ? null : startMenu.Apps.FirstOrDefault(a => string.Equals(a.Target, exe, StringComparison.OrdinalIgnoreCase)) ?? startMenu.Apps.Where(a => a.Folder != null && exe.StartsWith(a.Folder, StringComparison.OrdinalIgnoreCase)).OrderByDescending(a => a.Folder.Length).FirstOrDefault(); }
    // Temporizador de enfoque: se ve en el reloj de la barra
    internal DateTime? FocusEnd; internal void Focus(int minutes) { FocusEnd = minutes > 0 ? DateTime.Now.AddMinutes(minutes) : (DateTime?)null; Tick(); }
    void FocusTick() { if (!FocusEnd.HasValue) return; if (DateTime.Now >= FocusEnd.Value) { FocusEnd = null; System.Media.SystemSounds.Exclamation.Play(); if (!notices.IsOpen) ToggleNotices(); } notices.PaintFocus(); }
    // Entrada al abrir el programa: las tarjetas llegan desde la derecha y la barra sube
    void Enter()
    {
        if (!Motion.On) return; var rows = ((Board)widgets.Content).Children.OfType<FrameworkElement>(); Motion.Cascade(rows, 70, 0, 70, 120);
        Motion.Cascade(dockRow.Children.OfType<FrameworkElement>(), 0, 40, 55, 200);
    }
    void ToggleQuick() { CloseOthers(quick); quick.Toggle(); }
    internal void ShowWalls() { CloseOthers(walls); widgets.Dispatcher.BeginInvoke(new Action(walls.Show)); }
    internal void WallpaperChanged() { Recolor(); if (testFile == null) Wall.SyncLive(); }
    internal void Recolor() { LoadPalette(); Rebuild(true); if (testFile == null) Folders.Apply(P); }
    internal void WallDone() { wallKey = WallKey(); }
    async void MatchWall() { try { var t = Wall.Match(dark); if (t != null) await t; } catch (Exception) { } WallDone(); }

    static Window MakeWindow()
    {
        return new Window { Title = "PastelDesk", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, SizeToContent = SizeToContent.WidthAndHeight, UseLayoutRounding = true, FontFamily = Ui };
    }
    // Sin foco, fuera de Alt+Tab y detrás de las demás ventanas
    static void Pin(Window w, Func<bool> onTop)
    {
        IntPtr h = new WindowInteropHelper(w).Handle;
        Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x80 | 0x08000000);
        HwndSource.FromHwnd(h).AddHook((IntPtr hw, int msg, IntPtr wp, IntPtr lp, ref bool handled) =>
        {
            if (msg == 0x46 && !onTop())
            {
                var p = (Native.WINDOWPOS)Marshal.PtrToStructure(lp, typeof(Native.WINDOWPOS));
                p.after = new IntPtr(1); p.flags &= ~4u; Marshal.StructureToPtr(p, lp, false);
            }
            return IntPtr.Zero;
        });
        Native.SetWindowPos(h, new IntPtr(onTop() ? -1 : 1), 0, 0, 0, 0, 0x13);
    }
    void PlaceBar()
    {
        var wa = Area; double free = bar.ActualWidth / barZoom, z = free > 0 ? Math.Min(Sizes.Get("tamBarra"), (wa.Width - 4) / free) : barZoom; if (Math.Abs(z - barZoom) > .004) { barZoom = z; Motion.Zoom(barRoot, z); bar.UpdateLayout(); }   // con muchas apps abiertas se reduce para caber
        bar.Left = wa.Left + (wa.Width - bar.ActualWidth) / 2; bar.Top = wa.Bottom - bar.ActualHeight; }
    const double BarSide = 18; internal double DockRight { get { return bar.Left + bar.ActualWidth - BarSide * barZoom; } }
    const double Air = 14; double air; AgendaPanel agenda;
    void Place()
    {
        PlaceBar(); if (tab != null) PlaceTab(); var wa = Area;
        double x = Config.Num("x", double.NaN), y = Config.Num("y", double.NaN), vl = SystemParameters.VirtualScreenLeft, vt = SystemParameters.VirtualScreenTop;
        if (home.HasValue) { x = home.Value.X; y = home.Value.Y; }
        if (double.IsNaN(x) || x < vl - 50 || x > vl + SystemParameters.VirtualScreenWidth - 80) x = Home(Layouts.Screen(new Point(1, 1)), zoom).X - air;
        if (double.IsNaN(y) || y < vt - 50 || y > vt + SystemParameters.VirtualScreenHeight - 80) y = Home(Layouts.Screen(new Point(1, 1)), zoom).Y - air;
        var sr = Layouts.Screen(new Point(x + widgets.ActualWidth / 2, y + widgets.ActualHeight / 2)); x = Math.Max(sr.Left - air + 8, Math.Min(sr.Right + air - 8 - widgets.ActualWidth, x)); y = Math.Max(sr.Top - air + 8, Math.Min(sr.Bottom + air - widgets.ActualHeight, y));   // completos dentro de la pantalla
        if (Mouse.LeftButton != MouseButtonState.Pressed) { widgets.Left = x; widgets.Top = y; }
    }
    // Lugar de fábrica: a la derecha y centrados a lo alto
    internal static Point Home(Rect s, double k) { return new Point(s.Right - Layouts.Wide * k - 28, s.Top + Math.Max(12, (s.Height - Layouts.Tall * k) / 2)); }
    Point? home; double zoom = .85; Arrange arrange; readonly Dictionary<string, FrameworkElement> cards = new Dictionary<string, FrameworkElement>(); Dictionary<string, Rect> spots = new Dictionary<string, Rect>();
    // Abre la pantalla para mover, quitar y poner cada widget
    internal void OpenArrange()
    {
        CloseOthers(null); Place(); if (arrange == null) arrange = new Arrange(this); if (arrange.IsOpen) return; widgets.UpdateLayout(); double k = zoom; var now = new Dictionary<string, Rect>(); var b = (Board)widgets.Content; foreach (var c in cards) if (b.At.ContainsKey(c.Value)) { var p = b.At[c.Value]; var s = Layouts.All.First(a => a.Key == c.Key); now[c.Key] = new Rect(widgets.Left + air + p.X * k, widgets.Top + air + p.Y * k, s.W * k, s.H * k); }
        var scr = Layouts.Screen(now.Count > 0 ? new Point(now.Values.Average(r => r.X + r.Width / 2), now.Values.Average(r => r.Y + r.Height / 2)) : new Point(1, 1)); BitmapSource wall = null; try { wall = LoadImage(Native.Wallpaper(), (int)(scr.Width * Motion.Dpi(bar))); } catch (Exception) { }
        arrange.Show(scr, k, now, !Layouts.Custom && Config.Get("x", "") == "", Photo, wall, SaveArrange, testFile != null);
    }
    void SaveArrange(Dictionary<string, Rect> r)
    {
        if (r == null) { Config.Set("acomodo", ""); Config.Set("x", ""); Config.Set("y", ""); }
        else { double l = r.Count > 0 ? r.Values.Min(a => a.Left) : 0, t = r.Count > 0 ? r.Values.Min(a => a.Top) : 0; Config.Set("acomodo", Layouts.Text(r.ToDictionary(a => a.Key, a => new Point((a.Value.Left - l) / zoom, (a.Value.Top - t) / zoom)))); if (r.Count > 0) { Config.Set("x", l - air); Config.Set("y", t - air); } }
        Rebuild(); widgets.UpdateLayout(); Place();
    }
    // Imagen de un widget tal como se ve
    BitmapSource Photo(string key)
    {
        var e = cards[key]; var s = Layouts.All.First(a => a.Key == key); double k = Motion.Dpi(bar) / Math.Max(.01, (double)barZoom) * zoom; if (!e.IsVisible) { e.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); e.Arrange(new Rect(new Point(), e.DesiredSize)); e.UpdateLayout(); }
        var v = new DrawingVisual(); using (var c = v.RenderOpen()) c.DrawRectangle(new VisualBrush(e) { Stretch = Stretch.Fill }, null, new Rect(0, 0, s.W, s.H)); var o = new RenderTargetBitmap((int)Math.Ceiling(s.W * k), (int)Math.Ceiling(s.H * k), 96 * k, 96 * k, PixelFormats.Pbgra32); o.Render(v); o.Freeze(); return o;
    }
    void Rebuild(bool animate = false)
    {
        peeks.Hide();
        // El color nuevo crece desde el botón que se tocó, y pasa por la barra y los widgets
        var from = animate && quick.IsOpen && quick.DarkTile != null && quick.DarkTile.IsVisible ? quick.DarkTile.PointToScreen(new Point(40, 37)) : bar.IsVisible ? bar.PointToScreen(new Point(bar.ActualWidth / 2, 20)) : new Point();
        Func<Window, Point> at = animate ? new Func<Window, Point>(w => w.PointFromScreen(from)) : null;
        double sc = Math.Max(.4, Math.Min(Math.Max(.5, Math.Min(2, Config.Num("escala", .85))), (Area.Height - BarSpace - 24) / 708));   // en pantallas chicas o con mucho zoom, se reducen para caber
        zoom = sc; air = Air * sc; var g = Widgets(); g.Margin = new Thickness(Air); Motion.Zoom(g, sc);   // espacio alrededor para que no se corte lo que crece al pasar el mouse
        Motion.Swap(widgets, g, animate ? (Point?)at(widgets) : null); Motion.Swap(bar, Bar(), animate && !down ? (Point?)at(bar) : null); UpdateDock(); bar.UpdateLayout(); PlaceBar(); if (down) Park();   // la barra debe tener su tamaño final antes de acomodar los paneles
        if (tab != null) tab.Content = Tab(); widgets.ContextMenu = Menu(); bar.ContextMenu = Menu();
        startMenu.Refresh(at); quick.Refresh(at); walls.Refresh(at); notices.Refresh(at); city.Refresh(at); forecast.Refresh(at); agenda.Refresh(at); more.Refresh(at); Tick();
    }
    // Aplica un tamaño nuevo; los avisos se muestran un momento para ver cómo quedan
    DispatcherTimer sample;
    internal void Resized(string key)
    {
        if (key == "tamAvisos") { toasts.Add(new Notice { App = "PastelDesk", Title = "Así se ven tus notificaciones", Body = "Este es el tamaño que elegiste.", When = DateTime.Now }); return; }
        if (key == "tamVolumen") { float v; bool m; Audio.Get(out v, out m); osd.Paint(v, char.ConvertFromUtf32(Audio.Glyph(v, m)), (int)Math.Round(v * 100) + ""); if (sample == null) { sample = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) }; sample.Tick += (s, e) => { sample.Stop(); osd.Close(); }; } sample.Stop(); sample.Start(); return; }
        Rebuild(); widgets.UpdateLayout(); Place(); walls.Move();
    }
    static string WallKey() { string w = Native.Wallpaper(); try { return w + "|" + (File.Exists(w) ? File.GetLastWriteTimeUtc(w).Ticks : 0); } catch (IOException) { return w; } }
    void LoadPalette()
    {
        wallKey = WallKey(); BitmapSource img = null; string own = Config.Get("color", ""); double h = Config.Num("color", -1); var look = Wall.Current();
        // Color elegido por la persona, el de un fondo de PastelDesk o el sacado de su foto
        if (own == "gris") P = Palette.Make(look != null ? look.Hue : 230, look != null ? look.Hue : 230, dark, .09); else if (h >= 0) P = Palette.Make(h, h + 68, dark, 1); else if (look != null) P = Palette.Make(look.Hue, look.Hue + 68, dark, 1);
        else {
        try { string w = Native.Wallpaper(); if (File.Exists(w)) img = LoadImage(w); } catch (Exception) { }
        P = Palette.From(img, dark); }
        Application.Current.Resources = Theme.Make(P);
    }
    static BitmapSource LoadImage(string f, int wide = 256)
    {
        var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.CreateOptions = BitmapCreateOptions.IgnoreImageCache; bi.DecodePixelWidth = wide; bi.UriSource = new Uri(f); bi.EndInit(); bi.Freeze(); return bi;
    }

    // ---------- Piezas de dibujo ----------
    internal static TextBlock T(string s, double size, Brush b, FontWeight w, FontFamily f = null)
    {
        return new TextBlock { Text = s, FontSize = size, Foreground = b, FontWeight = w, FontFamily = f ?? Ui, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    }
    internal static TextBlock L(string s, double size, Brush b, FontWeight w, FontFamily f = null) { var t = T(s, size, b, w, f); t.HorizontalAlignment = HorizontalAlignment.Left; return t; }
    internal static TextBlock Icon(int glyph, double size, Brush b) { return T(char.ConvertFromUtf32(glyph), size, b, FontWeights.Normal, Ico); }
    internal static Border Card(double w, double h, double r, Brush b, UIElement c) { return new Border { Width = w, Height = h, CornerRadius = new CornerRadius(r), Background = b, Child = c }; }
    internal static StackPanel Row(params UIElement[] e) { var s = new Stack { Orientation = Orientation.Horizontal }; foreach (var x in e) s.Children.Add(x); return s; }
    internal static StackPanel Col(params UIElement[] e) { var s = new Stack(); foreach (var x in e) s.Children.Add(x); return s; }
    internal static T0 M<T0>(T0 e, double l, double t, double r, double b) where T0 : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }

    internal static FrameworkElement Clickable(FrameworkElement e, string tip, Action act, double grow = 1.06)
    {
        var st = new ScaleTransform(1, 1); e.RenderTransform = st; e.RenderTransformOrigin = new Point(.5, .5); e.Cursor = Cursors.Hand; e.ToolTip = tip;
        System.Windows.Automation.AutomationProperties.SetName(e, tip);
        // Al pasar el mouse crece y se redondea; al presionar se aplasta y al soltar rebota
        var b = e as Border; double r0 = b != null ? b.CornerRadius.TopLeft : 0; bool morph = r0 > 0 && !double.IsNaN(e.Height) && e.Height <= 80; double full = morph ? Math.Min(e.Height / 2, r0 * 1.5) : 0;
        Action<double, double, double, IEasingFunction> to = (v, r, ms, ease) => { Motion.Go(st, ScaleTransform.ScaleXProperty, v, ms, ease); Motion.Go(st, ScaleTransform.ScaleYProperty, v, ms, ease); if (morph) Motion.Radius(b, r, ms, ease); };
        e.MouseEnter += (s, a) => to(grow, full, 480, Motion.Bouncy); e.MouseLeave += (s, a) => to(1, r0, 420, Motion.Soft);
        e.MouseLeftButtonDown += (s, a) => { to(grow > 1.001 ? .92 : 1, r0 * .6, 110, Motion.Out); a.Handled = true; };
        e.MouseLeftButtonUp += (s, a) => { to(grow, full, 620, Motion.Bouncy); a.Handled = true; act(); };
        return e;
    }
    internal static FrameworkElement Btn(double s, int glyph, Brush bg, Brush fg, string tip, Action a) { return M(Clickable(Card(s, s, s * .32, bg, Icon(glyph, s * .4, fg)), tip, a), 3, 0, 3, 0); }

    // ---------- Widgets: una columna de tarjetas ----------
    FrameworkElement Widgets()
    {
        // Hora, saludo y avance del día
        tHello = L("", 15, P.OnAcc, FontWeights.SemiBold); tTime = L("", 74, P.OnAcc, Thin, Big); tAmPm = L("", 20, P.OnAcc, FontWeights.SemiBold); tAmPm.VerticalAlignment = VerticalAlignment.Bottom; M(tAmPm, 8, 0, 0, 15);
        tDate = L("", 15, P.OnAcc, FontWeights.Normal); M(tTime, -3, -10, 0, 0); M(tDate, 0, -6, 0, 0);
        rDay = new Ring(84, 8, P.AccSoft, P.OnAcc, P.OnAcc, 18); var dayCol = Col(rDay.Root, M(T("del día", 12, P.OnAcc, FontWeights.Normal), 0, 6, 0, 0)); dayCol.HorizontalAlignment = HorizontalAlignment.Right; dayCol.VerticalAlignment = VerticalAlignment.Center;
        var hero = new Grid { Margin = new Thickness(24, 0, 24, 0) }; var left = Col(tHello, Row(tTime, tAmPm), tDate); left.VerticalAlignment = VerticalAlignment.Center; hero.Children.Add(left); hero.Children.Add(dayCol);
        // Clima
        weatherHost = new Grid(); var wv = new Viewbox { Width = 58, Height = 58, Child = weatherHost, HorizontalAlignment = HorizontalAlignment.Left };
        tTemp = T("", 42, P.InkT, Thin, Big); tTemp.HorizontalAlignment = HorizontalAlignment.Right; var wt = new Grid(); wt.Children.Add(wv); wt.Children.Add(tTemp);
        tCity = L("", 15, P.InkT, FontWeights.SemiBold); tDesc = L("", 13, P.InkT, FontWeights.Normal); tDesc.TextWrapping = TextWrapping.Wrap; M(tCity, 0, 10, 0, 1);
        var wea = Clickable(Card(204, 156, 24, P.Ter, M(Col(wt, tCity, tDesc), 18, 16, 18, 0)), "Clima", OpenSky, 1.02); skyCard = wea; ToolTipService.SetPlacement(wea, System.Windows.Controls.Primitives.PlacementMode.Top); ToolTipService.SetVerticalOffset(wea, -6);
        // Estado de la PC
        rCpu = new Ring(50, 6, P.Prim, P.Acc, P.Ink, 13); rRam = new Ring(50, 6, P.Prim, P.Acc, P.Ink, 13); rBat = new Ring(50, 6, P.Prim, P.InkT, P.Ink, 13);
        Func<Ring, string, UIElement> cell = (r, s) => { var c = Col(r.Root, M(T(s, 12, P.Sub, FontWeights.Normal), 0, 8, 0, 0)); c.Width = 58; return c; };
        var pcs = Row(cell(rCpu, "CPU"), cell(rRam, "Memoria"), cell(rBat, HasBattery ? "Batería" : "Disco")); pcs.HorizontalAlignment = HorizontalAlignment.Center;
        var pc = Clickable(Card(204, 156, 24, P.Glass, M(Col(L("Tu PC", 15, P.Ink, FontWeights.SemiBold), M(pcs, 0, 16, 0, 0)), 14, 16, 14, 0)), "Abrir el Administrador de tareas", () => Open("taskmgr.exe"), 1.02); ToolTipService.SetPlacement(pc, System.Windows.Controls.Primitives.PlacementMode.Top); ToolTipService.SetVerticalOffset(pc, -6);
        // Calendario del mes
        tMonth = L("", 16, P.Ink, FontWeights.SemiBold); calHost = new Grid(); monthOff = 0; shownDay = DateTime.MinValue;
        var nav = Row(Btn(26, 0xE76B, P.Prim, P.Ink, "Mes anterior", () => { monthOff--; Month(); }), Btn(26, 0xE76C, P.Prim, P.Ink, "Mes siguiente", () => { monthOff++; Month(); })); nav.HorizontalAlignment = HorizontalAlignment.Right;
        var ch = new Grid { Height = 28 }; ch.Children.Add(Clickable(tMonth, "Volver al mes actual", () => { monthOff = 0; Month(); }, 1)); ch.Children.Add(nav);
        var cal = Card(256, 240, 24, P.Glass, M(Col(ch, M(calHost, 0, 6, 0, 0)), 16, 14, 16, 0));
        events = new Stack(); var plus = Btn(26, 0xE710, P.TerMid, P.InkT, "Agregar nota o recordatorio", () => OpenAgenda(DateTime.Today)); plus.HorizontalAlignment = HorizontalAlignment.Right; var eh = new Grid { Height = 28 }; eh.Children.Add(L("Próximos", 15, P.Ink, FontWeights.SemiBold)); eh.Children.Add(plus);
        var ev = Clickable(Card(152, 240, 24, P.Prim, M(Col(eh, events), 16, 14, 10, 0)), "Ver mis notas y recordatorios", () => OpenAgenda(DateTime.Today), 1.02); ToolTipService.SetPlacement(ev, System.Windows.Controls.Primitives.PlacementMode.Top); ToolTipService.SetVerticalOffset(ev, -6);
        // Música
        artHost = new Grid(); art = Card(80, 80, 16, P.Prim, artHost); shownArt = null; artInit = false;
        tTitle = L("", 15, P.Ink, FontWeights.SemiBold); tArtist = L("", 13, P.Sub, FontWeights.Normal); tPlay = Icon(0xE768, 17, P.OnAcc); progMax = 144;
        prog = new Border { Background = P.Acc, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 6 };
        track = new Grid { Height = 6, Width = progMax, HorizontalAlignment = HorizontalAlignment.Left }; track.Children.Add(new Border { Background = P.Prim, CornerRadius = new CornerRadius(3) }); track.Children.Add(prog);
        var info = Col(tTitle, M(tArtist, 0, 1, 0, 9), track); info.Width = progMax; info.VerticalAlignment = VerticalAlignment.Center;
        var mus = Card(CardW, 112, 24, P.Glass, Row(M(art, 16, 0, 16, 0), info, M(MediaButtons(tPlay), 12, 0, 0, 0)));
        cards.Clear(); cards["reloj"] = Card(CardW, 164, 28, P.Acc, hero); cards["clima"] = wea; cards["pc"] = pc; cards["calendario"] = cal; cards["proximos"] = ev; cards["musica"] = mus;
        // Cada uno en su lugar; si el acomodo guardado ya no cabe en la pantalla, se usa el de fábrica
        var at = Layouts.Factory(); home = null; if (Layouts.Custom && !demo) { var u = Layouts.Read(); var o = new Point(Config.Num("x", 0) + air, Config.Num("y", 0) + air); if (u.Count == 0) at = u; else { var r = Layouts.Settle(u, o, zoom); if (r != null) { double l = r.Values.Min(a => a.Left), t = r.Values.Min(a => a.Top); at = r.ToDictionary(a => a.Key, a => new Point((a.Value.Left - l) / zoom, (a.Value.Top - t) / zoom)); home = new Point(l - air, t - air); } } }
        var board = new Board(); foreach (var s in Layouts.All) if (at.ContainsKey(s.Key)) board.Put(cards[s.Key], at[s.Key].X, at[s.Key].Y); return board;
    }
    internal FrameworkElement MediaButtons(TextBlock play)
    {
        var r = Row(Btn(36, 0xE892, P.Prim, P.Ink, "Anterior", () => media.Do("prev")), M(Clickable(Card(48, 48, 16, P.Acc, play), "Reproducir o pausar", () => media.Do("play")), 3, 0, 3, 0), Btn(36, 0xE893, P.Prim, P.Ink, "Siguiente", () => media.Do("next")));
        r.VerticalAlignment = VerticalAlignment.Center; return r;
    }

    // ---------- Barra ----------
    FrameworkElement Bar()
    {
        var logo = new Shape { Width = 24, Height = 24, Fill = P.OnAcc, Data = Geometry.Parse("M4,0 H6.4 A4,4 0 0 1 10.4,4 V6.4 A4,4 0 0 1 6.4,10.4 H4 A4,4 0 0 1 0,6.4 V4 A4,4 0 0 1 4,0 Z M18.8,0 A5.2,5.2 0 1 1 18.7,0 Z M4,13.6 H6.4 A4,4 0 0 1 10.4,17.6 V20 A4,4 0 0 1 6.4,24 H4 A4,4 0 0 1 0,20 V17.6 A4,4 0 0 1 4,13.6 Z M17.6,13.6 H20 A4,4 0 0 1 24,17.6 V20 A4,4 0 0 1 20,24 H17.6 A4,4 0 0 1 13.6,20 V17.6 A4,4 0 0 1 17.6,13.6 Z"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var start = Clickable(Card(48, 48, 16, P.Acc, logo), "Inicio", ToggleStart);
        dockApps = new Stack { Orientation = Orientation.Horizontal }; dockKey = null; lifted = null;
        tNet = new Border { Tag = netNow, Child = Glyph.Net(netNow, P.Ink) }; tVol = new Border { Tag = volNow + "", Child = Glyph.Volume(volNow, P.Ink) }; battery = new BatteryIcon(P); tBatIcon = new Border { Child = battery.Root }; tBatPct = T("", 12, P.Ink, FontWeights.SemiBold);
        var tray = Clickable(new Border { Height = 48, CornerRadius = new CornerRadius(16), Background = P.Prim, Padding = new Thickness(14, 0, 14, 0), Child = Row(tNet, M(tVol, 10, 0, 10, 0), tBatIcon, M(tBatPct, 7, 0, 0, 0)) }, "Volumen, brillo, Wi-Fi y más", ToggleQuick, 1.03);
        tClock = T("", 14, P.Ink, FontWeights.SemiBold); tDay = T("", 12, P.Sub, FontWeights.Normal); var cl = Col(tClock, tDay); cl.VerticalAlignment = VerticalAlignment.Center;
        var clock = Clickable(new Border { Height = 48, MinWidth = 96, CornerRadius = new CornerRadius(16), Background = Brushes.Transparent, Padding = new Thickness(18, 0, 18, 0), Child = cl }, "Notificaciones", ToggleNotices, 1.03);
        badge = new System.Windows.Shapes.Ellipse { Width = 9.6, Height = 9.6, UseLayoutRounding = false, Fill = P.Acc, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 11.2, 4, 0), IsHitTestVisible = false, RenderTransform = new ScaleTransform(0, 0), RenderTransformOrigin = new Point(.5, .5) }; var clockBox = new Grid(); clockBox.Children.Add(clock); clockBox.Children.Add(badge);
        Func<UIElement> line = () => new Border { Width = 2, Height = 26, CornerRadius = new CornerRadius(1), Background = P.TerMid, Margin = new Thickness(8, 0, 8, 0) };
        moreIcon = Icon(0xE70E, 12, P.Ink); moreIcon.RenderTransformOrigin = new Point(.5, .5); moreIcon.RenderTransform = new RotateTransform(more != null && more.IsOpen ? 180 : 0);
        moreAt = M(Clickable(new Border { Width = 34, Height = 48, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = moreIcon }, "Apps en segundo plano", ToggleMore, 1.1), 0, 0, 4, 0); moreAt.Visibility = Tray.On && Tray.Items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        var row = Row(start, line(), dockApps, line(), moreAt, tray, M(clockBox, 4, 0, 0, 0), M(Clickable(new Border { Width = 30, Height = 48, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = Icon(0xE70D, 12, P.Sub) }, "Esconder la barra", () => HideBar(true), 1.1), 2, 0, 0, 0)); trayAt = tray;
        // Margen para la sombra y para que los rebotes no se corten en la orilla de la ventana
        dockRow = row; var box = new Open { Height = 64, Margin = new Thickness(BarSide, 18, BarSide, 8) }; box.Children.Add(new Card { CornerRadius = new CornerRadius(24), Background = P.Glass, Blur = 16, Depth = 2, Dim = .30 }); box.Children.Add(new Border { Padding = new Thickness(8), Child = row }); barRoot = new Open { Children = { box } }; Motion.Zoom(barRoot, barZoom); return barRoot;
    }
    internal FrameworkElement trayAt; StackPanel dockRow; string dockKey; FrameworkElement badge; Dictionary<string, double> dots = new Dictionary<string, double>(); HashSet<string> had = new HashSet<string>();

    // Apps fijadas y abiertas; se vuelve a dibujar solo cuando algo cambia
    class DockItem { public AppEntry App; public bool Pinned; public List<OpenWindow> Wins = new List<OpenWindow>(); public bool Front; }
    void UpdateDock()
    {
        if (demo || startMenu == null || dockApps == null || lifted != null) return;
        var apps = startMenu.Apps; var items = new List<DockItem>();
        foreach (var id in DockPins()) { var a = apps.FirstOrDefault(x => x.Id == id); if (a != null) items.Add(new DockItem { App = a, Pinned = true }); }
        IntPtr front = OpenWindow.Foreground();
        foreach (var w in OpenWindow.Read())
        {
            var a = w.Match(apps); var it = items.FirstOrDefault(x => x.App == a);
            if (it == null) items.Add(it = new DockItem { App = a });
            it.Wins.Add(w); if (w.Handle == front) it.Front = true;
        }
        int max = Math.Max(4, (int)((Area.Width - 460) / Slot)); items = InOrder(items).Take(max).ToList();
        string key = DockKey(items);
        if (key == dockKey) { for (int j = 0; j < items.Count; j++) dockShown[j].Wins = items[j].Wins; return; }   // mismos iconos, pero puede haber más ventanas
        dockKey = key; dockShown = items; dockApps.Children.Clear();
        var next = new Dictionary<string, double>(); bool firstTime = had.Count == 0;
        foreach (var i in items)
        {
            var g = DockButton(i); dockApps.Children.Add(g); string id = i.App.Id ?? i.App.Target ?? i.App.Name; var dot = (Border)((Grid)g).Children[1]; double wide = i.Wins.Count > 0 ? dot.Width : 0, was; next[id] = wide;
            if (dots.TryGetValue(id, out was) && was != wide && wide > 0) Motion.Go(dot, FrameworkElement.WidthProperty, wide, 420, Motion.Soft, 0, was);   // el indicador se estira al cambiar de ventana
            if (!firstTime && !had.Contains(id)) { var st = (ScaleTransform)g.RenderTransform; Motion.Go(st, ScaleTransform.ScaleXProperty, 1, 560, Motion.Bouncy, 0, .2); Motion.Go(st, ScaleTransform.ScaleYProperty, 1, 560, Motion.Bouncy, 0, .2); }
        }
        dots = next; had = new HashSet<string>(next.Keys);
        if (items.Count == 0) dockApps.Children.Add(T("Cargando apps...", 13, P.Sub, FontWeights.Normal));
    }
    FrameworkElement DockButton(DockItem i)
    {
        var img = new Image { Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); img.SetBinding(Image.SourceProperty, new Binding("Icon") { Source = i.App });
        var dot = new Border { Width = i.Front ? 18 : i.Wins.Count > 1 ? 10 : 5, Height = 4, CornerRadius = new CornerRadius(2), Background = i.Front ? P.Acc : P.Sub, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 3), Visibility = i.Wins.Count > 0 ? Visibility.Visible : Visibility.Hidden };
        var g = new Grid { Width = 48, Height = 48, Background = Brushes.Transparent, Margin = new Thickness(2, 0, 2, 0) }; g.Children.Add(img); g.Children.Add(dot);
        Clickable(g, i.App.Name, () => { Motion.Jump(img); DockClick(i); }, 1.1);
        Draggable(g); g.MouseEnter += (s, e) => peeks.Over(g, i.App); g.PreviewMouseDown += (s, e) => peeks.Quiet(g); g.ToolTipOpening += (s, e) => e.Handled = i.Wins.Count > 0 && Peeks.On; g.MouseEnter += (s, e) => Motion.Go(Motion.Move(img), TranslateTransform.YProperty, -5, 460, Motion.Bouncy); g.MouseLeave += (s, e) => Motion.Go(Motion.Move(img), TranslateTransform.YProperty, 0, 420, Motion.Soft);
        var m = new ContextMenu(); m.Items.Add(new MenuItem());
        m.Opened += (s, e) =>
        {
            m.Items.Clear();
            foreach (var w in i.Wins) { var w1 = w; m.Items.Add(MI(w.Title.Length > 46 ? w.Title.Substring(0, 45) + "…" : w.Title, w1.Activate)); }
            if (i.Wins.Count > 0) m.Items.Add(new Separator());
            m.Items.Add(MI(i.Wins.Count > 0 ? "Abrir otra ventana" : "Abrir", () => OpenApp(i.App)));
            if (i.App.Id != null) m.Items.Add(MI(i.Pinned ? "Quitar de la barra" : "Fijar en la barra", () => PinDock(i.App.Id, !i.Pinned)));
            if (i.Wins.Count > 0) m.Items.Add(MI(i.Wins.Count > 1 ? "Cerrar sus " + i.Wins.Count + " ventanas" : "Cerrar ventana", () => { foreach (var w in i.Wins) w.Close(); }));
        };
        g.ContextMenu = m; return g;
    }
    // Lo que necesita la vista previa de las ventanas
    Peeks peeks; internal bool Busy { get { return AnyOpen || lifted != null || dockApps.Children.OfType<FrameworkElement>().Any(e => e.ContextMenu != null && e.ContextMenu.IsOpen); } } internal void RefreshDock() { UpdateDock(); }
    internal List<OpenWindow> WindowsOf(AppEntry a) { var i = dockShown.FirstOrDefault(x => x.App == a); return i != null ? i.Wins : new List<OpenWindow>(); }
    void DockClick(DockItem i)
    {
        CloseOthers(null);
        if (i.Wins.Count == 0) { OpenApp(i.App); return; }
        int at = i.Wins.FindIndex(w => w.Handle == OpenWindow.Foreground());
        if (at < 0) i.Wins[0].Activate(); else if (i.Wins.Count == 1) i.Wins[0].Minimize(); else i.Wins[i.Wins.Count - 1].Activate();
    }
    List<string> DockPins()
    {
        string s = Config.Get("barra", null);
        return s != null ? s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList() : startMenu.Pins().Take(7).ToList();
    }

    internal bool InDock(string id) { return DockPins().Contains(id); }
    internal void PinDock(string id, bool on) { var l = DockPins(); l.Remove(id); if (on) l.Add(id); Config.Set("barra", string.Join("|", l.ToArray())); UpdateDock(); }

    internal static void OpenApp(AppEntry a) { if (a.Id == null) Open(a.Target); else Start("explorer.exe", "\"shell:AppsFolder\\" + a.Id + "\""); }
    internal static void Open(string cmd) { Start(cmd, null); }
    static void Start(string file, string args) { try { Process.Start(new ProcessStartInfo(file, args ?? "") { UseShellExecute = true }); } catch (Exception ex) { MessageBox.Show("No se pudo abrir: " + ex.Message, "PastelDesk"); } }

    // ---------- Menús ----------
    internal static MenuItem MI(string h, Action a, bool? chk = null) { var m = new MenuItem { Header = new TextBlock { Text = h } }; m.Tag = h; if (chk.HasValue) m.IsChecked = chk.Value; m.Click += (s, e) => a(); return m; }
    ContextMenu Menu()
    {
        var m = new ContextMenu();
        m.Opened += (s, e) =>
        {
            m.Items.Clear();
            m.Items.Add(MI("Modo oscuro", ToggleDark, dark));
            m.Items.Add(MI("Personalizar...", ShowWalls));
            m.Items.Add(MI("Fondo animado", () => { Config.Set("animado", Wall.Animated ? "0" : "1"); Wall.SyncLive(); if (Wall.Animated && Wall.Current() == null) ShowWalls(); }, Wall.Animated));
            m.Items.Add(MI("Notas y recordatorios...", () => OpenAgenda(DateTime.Today)));
            m.Items.Add(MI("Elegir ciudad para el clima...", AskCity));
            m.Items.Add(MI("Widgets más grandes", () => Scale(.1))); m.Items.Add(MI("Widgets más chicos", () => Scale(-.1)));
            m.Items.Add(MI("Fijar widgets", () => Config.Set("widgetsFijos", Fixed ? "0" : "1"), Fixed));
            m.Items.Add(MI("Acomodar widgets...", OpenArrange));
            m.Items.Add(new Separator());
            m.Items.Add(MI("Esconder la barra", () => HideBar(!BarHidden), BarHidden));
            m.Items.Add(MI("Usar solo esta barra", () => SetSolo(!Solo.On), Solo.On));
            if (Solo.On) m.Items.Add(MI("Ver la barra de Windows 15 segundos", PeekWindowsBar));
            else { bool top = OnTop; m.Items.Add(MI("Barra siempre visible", () => { Config.Set("barraVisible", top ? "0" : "1"); ApplyTop(); }, top)); }
            m.Items.Add(MI("Abrir este Inicio con la tecla Windows", () => { bool on = !UseWinKey; Config.Set("teclaWindows", on ? "1" : "0"); if (on) WinKey.Start(WinTap); else WinKey.Stop(); }, UseWinKey));
            m.Items.Add(MI("Avisos y volumen con este diseño", () => { bool on = !OwnToasts; Config.Set("avisosPropios", on ? "1" : "0"); var _ = SetToasts(on); }, OwnToasts));
            if (Solo.On) m.Items.Add(MI("Mostrar apps en segundo plano", () => { Config.Set("bandeja", Tray.Wanted ? "0" : "1"); SyncTray(); }, Tray.Wanted));
            m.Items.Add(MI("Abrir al iniciar Windows", () => { var _ = Boot.Set(!Boot.On); }, Boot.On));
            m.Items.Add(new Separator());
            m.Items.Add(MI("Cerrar PastelDesk", () => Application.Current.Shutdown()));
        };
        m.Items.Add(new MenuItem()); return m;
    }
    void Scale(double d) { Config.Set("escala", Math.Round(Math.Max(.5, Math.Min(2, Config.Num("escala", .85) + d)), 2)); Rebuild(); widgets.UpdateLayout(); Place(); }
    internal void ToggleDark() { dark = !dark; Config.Set("oscuro", dark ? "1" : "0"); Recolor(); if (testFile == null) MatchWall(); }
    internal void PowerMenu()
    {
        var m = new ContextMenu();
        m.Items.Add(MI("Bloquear", () => Native.LockWorkStation()));
        m.Items.Add(MI("Suspender", () => WF.Application.SetSuspendState(WF.PowerState.Suspend, false, false)));
        m.Items.Add(MI("Reiniciar...", () => Off("/r", "¿Reiniciar la PC ahora?")));
        m.Items.Add(MI("Apagar...", () => Off("/s", "¿Apagar la PC ahora?")));
        m.PlacementTarget = bar; m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; m.IsOpen = true;
    }
    static void Off(string arg, string q)
    {
        if (MessageBox.Show(q + "\nGuarda tu trabajo antes de continuar.", "PastelDesk", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo("shutdown.exe", arg + " /t 0") { CreateNoWindow = true, UseShellExecute = false });
    }

    // ---------- Clima (open-meteo.com; solo si eliges ciudad) ----------
    internal static async Task<Dictionary<string, object>> Json(string url)
    {
        using (var wc = new WebClient { Encoding = System.Text.Encoding.UTF8 })
            return (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(await wc.DownloadStringTaskAsync(url));
    }
    Forecast sky; internal Forecast Sky { get { return sky; } } int skyTurn; bool fromSky; ForecastPanel forecast; FrameworkElement skyCard;
    internal void LoadSky() { var _ = Weather(); }
    void OpenSky() { if (Config.Get("lat", "") == "") { AskCity(); return; } CloseOthers(forecast); if (sky == null || (DateTime.Now - sky.Got).TotalMinutes > 16) LoadSky(); forecast.Refresh(); widgets.Dispatcher.BeginInvoke(new Action(forecast.Show)); }
    internal void ChangeCity() { AskCity(); fromSky = true; }
    async Task Weather()
    {
        int my = ++skyTurn; string la = Config.Get("lat", ""), lo = Config.Get("lon", ""); if (la == "" || lo == "") return;
        try
        {
            var j = await Json("https://api.open-meteo.com/v1/forecast?latitude=" + la + "&longitude=" + lo + "" + Forecast.Query); if (my != skyTurn) return;   // ya se eligió otra ciudad
            sky = Forecast.Parse(j); temp = sky.Temp; code = sky.Code; isDay = sky.IsDay; if (sky.Days.Count > 0) { tMax = sky.Days[0].Max; tMin = sky.Days[0].Min; }
            shownWeather = null; Tick(); forecast.Refresh();
        }
        catch (Exception) { }   // sin internet: se queda el último dato
    }
    void AskCity() { fromSky = false; CloseOthers(city); widgets.Dispatcher.BeginInvoke(new Action(city.Show)); }
    internal async void SetCity(string name, string lat, string lon) { Config.Set("ciudad", name); Config.Set("lat", lat); Config.Set("lon", lon); sky = null; temp = tMax = tMin = null; code = -1; bool back = fromSky; fromSky = false; Tick(); await Weather(); if (back) OpenSky(); }
    string shownWeather;
    internal static FrameworkElement WeatherIcon(string k, Brush b)
    {
        var c = new Canvas { Width = 100, Height = 100 };
        Action<string> path = d => c.Children.Add(new Shape { Data = Geometry.Parse(d), Stroke = b, StrokeThickness = 7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
        const string cloud = "M28,66 A16,16 0 0 1 30,34 A22,22 0 0 1 71,38 A14,14 0 0 1 72,66 Z";
        if (k == "sol") { path("M50,34 A16,16 0 1 1 49.9,34 Z"); path("M50,10 V18 M50,82 V90 M10,50 H18 M82,50 H90 M22,22 L27,27 M73,73 L78,78 M22,78 L27,73 M73,27 L78,22"); }
        else if (k == "luna") path("M58,18 A34,34 0 1 0 82,62 A28,28 0 0 1 58,18 Z");
        else if (k == "niebla") path("M16,34 H84 M26,50 H74 M16,66 H84");
        else
        {
            path(cloud);
            if (k == "nieve") path("M34,82 V82.1 M50,88 V88.1 M66,82 V82.1"); else if (k == "rayo") path("M52,72 L44,84 H56 L48,95"); else if (k == "lluvia") path("M34,78 L30,90 M52,78 L48,90 M70,78 L66,90");
        }
        return c;
    }
    string WeatherKind() { return WeatherKind(code, isDay); }
    internal static string WeatherKind(int code, bool isDay)
    {
        if (code >= 95) return "rayo"; if ((code >= 71 && code <= 77) || code == 85 || code == 86) return "nieve"; if (code >= 51) return "lluvia"; if (code >= 45) return "niebla"; if (code >= 2) return "nube";
        return code < 0 ? "nube" : isDay ? "sol" : "luna";
    }
    internal static string WeatherText(string k) { return k == "sol" ? "Despejado" : k == "luna" ? "Noche despejada" : k == "nube" ? "Nublado" : k == "niebla" ? "Niebla" : k == "nieve" ? "Nieve" : k == "rayo" ? "Tormenta" : "Lluvia"; }

    // ---------- Actualización ----------
    static DateTime Nth(int y, int m, DayOfWeek d, int n) { var f = new DateTime(y, m, 1); return f.AddDays(((int)d - (int)f.DayOfWeek + 7) % 7 + 7 * (n - 1)); }
    static IEnumerable<KeyValuePair<DateTime, string>> Holidays(int y)
    {
        Func<DateTime, string, KeyValuePair<DateTime, string>> h = (d, s) => new KeyValuePair<DateTime, string>(d, s);
        return new[] { h(new DateTime(y,1,1),"Año Nuevo"), h(new DateTime(y,1,6),"Día de Reyes"), h(new DateTime(y,2,2),"La Candelaria"), h(Nth(y,2,DayOfWeek.Monday,1),"Día de la Constitución"), h(new DateTime(y,2,14),"San Valentín"),
            h(Nth(y,3,DayOfWeek.Monday,3),"Benito Juárez"), h(new DateTime(y,4,30),"Día del Niño"), h(new DateTime(y,5,1),"Día del Trabajo"), h(new DateTime(y,5,10),"Día de las Madres"), h(Nth(y,6,DayOfWeek.Sunday,3),"Día del Padre"),
            h(new DateTime(y,9,16),"Independencia"), h(new DateTime(y,11,2),"Día de Muertos"), h(Nth(y,11,DayOfWeek.Monday,3),"Revolución"), h(new DateTime(y,12,12),"Virgen de Guadalupe"), h(new DateTime(y,12,24),"Nochebuena"), h(new DateTime(y,12,25),"Navidad"), h(new DateTime(y,12,31),"Fin de año") };
    }
    static string Cap(string s) { return s.Length == 0 ? s : char.ToUpper(s[0], Es) + s.Substring(1); }
    static readonly bool H24 = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H");
    internal static bool HasBattery { get { return PowerNow.Read().Has; } }
    void Tick()
    {
        if (Solo.CheckFull()) SoloChanged();
        Update(DateTime.Now); UpdateDock(); if (quick != null) quick.Sync();
        if (!demo && !mediaBusy) { var _ = MediaTick(); }
    }
    async Task MediaTick()
    {
        mediaBusy = true;
        try { await media.Refresh(); ShowMedia(media.Info); quick.ShowMedia(media.Info); } catch (Exception) { } finally { mediaBusy = false; }
    }
    ImageSource shownArt; string shownApp; bool artInit;
    void ShowMedia(MediaInfo m)
    {
        Motion.Text(tTitle, m.Active && m.Title != "" ? m.Title : "Nada sonando"); tArtist.Text = m.Active ? (m.Artist ?? "") : "Pon algo de música"; tTitle.ToolTip = m.Active ? m.Title : null;
        tPlay.Text = char.ConvertFromUtf32(m.Playing ? 0xE769 : 0xE768);
        if (!artInit || !ReferenceEquals(shownArt, m.Art) || shownApp != m.App) { shownArt = m.Art; shownApp = m.App; artInit = true; progMax = 144 - Cover(art, artHost, m, 80); track.Width = ((FrameworkElement)track.Parent).Width = progMax; } prog.Width = Math.Max(6, progMax * m.Progress); prog.Visibility = m.Active ? Visibility.Visible : Visibility.Hidden;
    }
    // La portada se ve completa: cuadrada si es de un disco, ancha si es de un video. Regresa cuánto espacio extra ocupó
    internal double Cover(Border b, Grid host, MediaInfo m, double side)
    {
        var i = m.Art as BitmapSource; double r = i != null ? (double)i.PixelWidth / i.PixelHeight : 1; bool wide = r > 1.15; double w = wide ? side * 1.45 : r < .87 ? side * Math.Max(.6, r) : side; b.Width = w; b.Height = wide ? w / Math.Min(r, 2.4) : side; b.CornerRadius = new CornerRadius(wide ? side * .14 : side * .2);
        host.Children.Clear(); b.Background = i != null ? (Brush)new ImageBrush(i) { Stretch = Stretch.UniformToFill } : P.Prim; if (i == null) { var a = FindApp(m.App); host.Children.Add(a != null && a.Icon != null ? new Image { Source = a.Icon, Width = side * .55, Height = side * .55 } : (UIElement)Icon(0xEC4F, side * .35, P.Ink)); }   // sin portada: el icono de la app
        return w - side;
    }
    internal static string BatteryText(out int pct, out bool ac)
    {
        var ps = PowerNow.Read(); ac = ps.Ac; pct = ps.Pct;
        return !HasBattery ? "Conectada a la corriente" : pct + "% · " + (ac ? (pct >= 100 ? "cargada" : "cargando") : pct <= 20 ? "batería baja" : "usando batería");
    }
    static bool Wired() { try { return NetworkInterface.GetAllNetworkInterfaces().Any(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType == NetworkInterfaceType.Ethernet && n.GetIPProperties().GatewayAddresses.Count > 0); } catch (NetworkInformationException) { return false; } }
    static void Sign(Border host, string key, Func<FrameworkElement> draw) { if ((string)host.Tag == key) return; host.Tag = key; host.Child = draw(); }
    DateTime shownDay; int slow, volNow = 2; string netNow = "wifi";
    void Update(DateTime n)
    {
        Motion.Text(tTime, n.ToString(H24 ? "HH:mm" : "h:mm", CultureInfo.InvariantCulture)); tAmPm.Text = H24 ? "" : n.ToString("tt", CultureInfo.InvariantCulture);
        tHello.Text = n.Hour < 5 ? "Buenas noches" : n.Hour < 12 ? "Buenos días" : n.Hour < 19 ? "Buenas tardes" : "Buenas noches"; tDate.Text = Cap(n.ToString("dddd d 'de' MMMM", Es));
        double day = n.TimeOfDay.TotalDays; rDay.Set(day, (int)(day * 100) + "%");
        tClock.Text = n.ToString(H24 ? "HH:mm" : "h:mm tt", CultureInfo.InvariantCulture); FocusTick(); tDay.Text = FocusEnd.HasValue ? "Enfoque " + (int)(FocusEnd.Value - n).TotalMinutes + ":" + Math.Max(0, (FocusEnd.Value - n).Seconds).ToString("00") : Cap(n.ToString("ddd d MMM", Es).Replace(".", ""));
        bool city = temp.HasValue; string k = WeatherKind();
        tTemp.Text = city ? Math.Round(temp.Value).ToString("0") + "°" : ""; tCity.Text = demo ? "Tu ciudad" : city ? Config.Get("ciudad", "") : "Clima";
        tDesc.Text = city ? WeatherText(k) + (tMax.HasValue ? "\n" + Math.Round(tMin.Value) + "° a " + Math.Round(tMax.Value) + "°" : "") : Config.Get("lat", "") != "" ? "Sin conexión" : "Haz clic para elegir tu ciudad";
        string about = Config.Get("lat", "") != "" ? "Ver el clima por horas" : "Elegir ciudad para el clima"; if (skyCard.ToolTip as string != about) { skyCard.ToolTip = about; System.Windows.Automation.AutomationProperties.SetName(skyCard, about); }
        if (k != shownWeather || weatherHost.Children.Count == 0) { weatherHost.Children.Clear(); weatherHost.Children.Add(WeatherIcon(k, P.InkT)); shownWeather = k; }
        double cpu = demo ? .23 : Sys.Cpu(), ram = demo ? .48 : Sys.Ram(); rCpu.Set(cpu, (int)Math.Round(cpu * 100) + "%"); rRam.Set(ram, (int)Math.Round(ram * 100) + "%");
        int pct; bool ac; BatteryText(out pct, out ac); bool has = demo || HasBattery; if (demo) { pct = 86; ac = false; }
        if (has) { rBat.Set(pct / 100.0, pct + "%"); tBatPct.Text = pct + "%"; battery.Set(demo ? new PowerNow { Has = true, Pct = pct } : PowerNow.Read()); }
        else { tBatPct.Text = ""; tBatIcon.Visibility = Visibility.Collapsed; tVol.Margin = new Thickness(10, 0, 0, 0); }
        if (batteryCard != null) batteryCard.Update(PowerNow.Read());
        if (slow++ % 3 == 0 && !demo)
        {
            float v; bool mute; if (Audio.Get(out v, out mute)) { int lv = mute || v <= 0 ? 0 : v < .5 ? 1 : 2; volNow = lv; Sign(tVol, lv + "", () => Glyph.Volume(lv, P.Ink)); if (osd != null) osd.Note(v, mute); } string net = !NetworkInterface.GetIsNetworkAvailable() ? "nada" : Wired() ? "cable" : "wifi"; netNow = net; Sign(tNet, net, () => Glyph.Net(net, P.Ink));
            if (!has) { try { var d = new DriveInfo(IOPath.GetPathRoot(Environment.SystemDirectory)); double u = 1 - (double)d.TotalFreeSpace / d.TotalSize; rBat.Set(u, (int)(u * 100) + "%"); } catch (IOException) { } }
        }
        Remind(n); var own = Agenda.Next(n).Take(3).ToList(); string list = Agenda.Version + "|" + string.Join(",", own.Select(r => r.Id + "").ToArray()); if (shownDay == n.Date && list == shownList) return;
        shownDay = n.Date; shownList = list; Month(); events.Children.Clear();
        // Notas propias y días festivos, por fecha
        foreach (var h in Holidays(n.Year).Concat(Holidays(n.Year + 1)).Where(x => x.Key >= n.Date).Select(x => new { At = x.Key, Text = x.Value, Hour = "", Own = false }).Concat(own.Select(r => new { At = r.Due, Text = r.Text, Hour = r.Waiting ? ", " + AgendaPanel.Clock(r.Due) : "", Own = true })).OrderBy(x => x.At).Take(3))
        {
            var name = L(h.Text, 14, P.Ink, FontWeights.SemiBold); name.TextWrapping = TextWrapping.Wrap; name.MaxHeight = 38; int days = (h.At.Date - n.Date).Days; string at = h.Own && days < 2 ? Cap(AgendaPanel.Near(h.At)) + h.Hour : h.At.ToString("d MMM", Es).Replace(".", "") + (h.Hour != "" ? h.Hour : " · " + AgendaPanel.Near(h.At));
            var sub = L(at, 12, P.Sub, FontWeights.Normal); if (h.Own) { var s = Row(M(new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = P.Acc, VerticalAlignment = VerticalAlignment.Center }, 0, 1, 6, 0), sub); events.Children.Add(M(Col(name, s), 0, 13, 0, 0)); } else events.Children.Add(M(Col(name, sub), 0, 13, 0, 0));
        }
    }
    string shownList; bool rang;
    internal string Holiday(DateTime d) { return Holidays(d.Year).Where(h => h.Key == d.Date).Select(h => h.Value).FirstOrDefault(); }
    internal void OpenAgenda(DateTime d) { agenda.Go(d); if (agenda.IsOpen) return; CloseOthers(agenda); widgets.Dispatcher.BeginInvoke(new Action(agenda.Show)); }
    // Avisa lo que ya toca. En pantalla completa solo suena; el aviso se ve al salir. Se queda hasta que la persona lo cierra
    void Remind(DateTime n)
    {
        if (demo || agenda == null || toasts == null) return; var due = Agenda.Ready(n); if (due.Count == 0) { rang = false; return; } if (notices.IsOpen) return;
        if (Solo.FullScreen) { if (!rang) { rang = true; Agenda.Ring(); } return; } if (due.Count > 3 ? toasts.Has("varios") : due.All(r => toasts.Has("nota" + r.Id))) return; if (!rang) Agenda.Ring(); rang = false; Action<Reminder> done = r => { r.Done = true; Agenda.Save(); };
        if (due.Count > 3) { toasts.Clear(); toasts.Add(new Notice { Key = "varios", Stay = true, App = "Recordatorios", Title = "Tienes " + due.Count + " recordatorios pendientes", Body = string.Join("\n", due.Take(3).Select(r => r.Text).ToArray()), When = n, Closed = () => due.ForEach(done), Click = () => { due.ForEach(done); OpenAgenda(due[0].When); }, Acts = new List<KeyValuePair<string, Action>> { new KeyValuePair<string, Action>("Ver todos", () => { due.ForEach(done); OpenAgenda(due[0].When); }) } }); return; }
        foreach (var r0 in due.Where(r => !toasts.Has("nota" + r.Id))) { var r = r0; bool late = (n - r.Due).TotalMinutes > 2; toasts.Add(new Notice { Key = "nota" + r.Id, Stay = true, App = "Recordatorio", Title = r.Text, Body = (late ? "Era " + (r.When.Date == n.Date ? "hoy" : "el " + r.When.ToString("d MMM", Es).Replace(".", "")) + " a las " : "Son las ") + AgendaPanel.Clock(late ? r.When : n), When = n, Closed = () => done(r), Click = () => { done(r); OpenAgenda(r.When); }, Acts = new List<KeyValuePair<string, Action>> { new KeyValuePair<string, Action>("Listo", () => done(r)), new KeyValuePair<string, Action>("En 10 minutos", () => { r.Again = DateTime.Now.AddMinutes(10); Agenda.Save(); }) } }); }
    }
    void Month()
    {
        var today = DateTime.Today; var f = new DateTime(today.Year, today.Month, 1).AddMonths(monthOff); tMonth.Text = Cap(f.ToString("MMMM yyyy", Es));
        calHost.Children.Clear(); calHost.ColumnDefinitions.Clear(); calHost.RowDefinitions.Clear();
        for (int i = 0; i < 7; i++) calHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
        for (int i = 0; i < 7; i++) calHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(i == 0 ? 22 : 26) });
        Action<UIElement, int, int> put = (e, c, r) => { Grid.SetColumn(e, c); Grid.SetRow(e, r); calHost.Children.Add(e); };
        for (int i = 0; i < 7; i++) put(T("DLMMJVS".Substring(i, 1), 12, P.Sub, FontWeights.SemiBold), i, 0);
        var hol = Holidays(f.Year).Where(h => h.Key.Month == f.Month).ToDictionary(h => h.Key.Day, h => h.Value); int first = (int)f.DayOfWeek;
        var notes = Agenda.All.Where(r => r.When.Year == f.Year && r.When.Month == f.Month).GroupBy(r => r.When.Day).ToDictionary(g => g.Key, g => g.Count());
        for (int d = 1; d <= DateTime.DaysInMonth(f.Year, f.Month); d++)
        {
            int many; notes.TryGetValue(d, out many); var date = f.AddDays(d - 1); bool now = f.AddDays(d - 1) == today; string name; bool h = hol.TryGetValue(d, out name); int at = first + d - 1;
            var b = Card(26, 24, 9, now ? P.Acc : h ? P.TerMid : Brushes.Transparent, T(d.ToString(), 13, now ? P.OnAcc : h ? P.InkT : P.Ink, now || h ? FontWeights.SemiBold : FontWeights.Normal));
            if (many > 0) { var num = b.Child; b.Child = null; var both = new Grid(); both.Children.Add(num); both.Children.Add(new Border { Width = 10, Height = 3, CornerRadius = new CornerRadius(1.5), Background = now ? P.OnAcc : h ? P.InkT : P.Acc, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 1.5) }); b.Child = both; }   // raya: ese día tiene notas
            Clickable(b, date.ToString("d 'de' MMMM", Es) + (h ? ", " + name : "") + (many > 0 ? ", " + many + (many == 1 ? " nota" : " notas") : ""), () => OpenAgenda(date), 1.12); b.ToolTip = h ? name : null;
            put(b, at % 7, 1 + at / 7);
        }
    }

    // ---------- Fondo propio y vista previa ----------
    static void Save(FrameworkElement e, double w, double h, double scale, string file)
    {
        e.Measure(new Size(w, h)); e.Arrange(new Rect(0, 0, w, h)); e.UpdateLayout();
        var r = new RenderTargetBitmap((int)(w * scale), (int)(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32); r.Render(e);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(file)) enc.Save(f);
    }
    void Preview(string file, bool dk)
    {
        demo = true; dark = dk; double w = 1536, h = 864; temp = 24; tMin = 13; tMax = 26; code = 0; new Application();
        var r = Wall.Make(new Look { Style = 3, Seed = 3, Hue = 262, Dark = dk }, 1920, 1080, 3);
        P = Palette.Make(262, 330, dark, 1); Application.Current.Resources = Theme.Make(P);
        var root = new Grid { Width = w, Height = h }; root.Children.Add(new Image { Source = r, Stretch = Stretch.Fill });
        var g = Widgets(); g.LayoutTransform = new ScaleTransform(.95, .95); g.HorizontalAlignment = HorizontalAlignment.Right; g.VerticalAlignment = VerticalAlignment.Top; root.Children.Add(M(g, 0, 40, 40, 0));
        var b = (FrameworkElement)Bar(); b.HorizontalAlignment = HorizontalAlignment.Center; b.VerticalAlignment = VerticalAlignment.Bottom; root.Children.Add(M(b, 0, 0, 0, 12));
        foreach (int i in new[] { 0xE8B7, 0xE774, 0xEC4F, 0xE7FC, 0xE8BD, 0xE722 }) dockApps.Children.Add(M(Card(40, 40, 14, P.Ter, Icon(i, 18, P.InkT)), 5, 0, 5, 0));
        Update(DateTime.Now); ShowMedia(new MediaInfo { Title = "Canción de ejemplo", Artist = "Artista", Active = true, Playing = true, Progress = .38 });
        Save(root, w, h, 1.25, file);
    }
}
