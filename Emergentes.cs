// Avisos emergentes e indicador de volumen y brillo con el diseño de PastelDesk.
// Los de Windows siguen funcionando, solo se vuelven invisibles; no se cambia ninguna configuración.
// Si aparece algo que aquí no se puede reemplazar (llamadas, alarmas, modo avión), se muestra el original.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using WF = System.Windows.Forms;

// Encuentra las ventanas emergentes de Windows y las hace invisibles o visibles
static class Veil
{
    delegate void EventProc(IntPtr hook, int ev, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int key, byte alpha, int f);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(int min, int max, IntPtr mod, EventProc p, uint pid, uint thread, int f);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr h, string n, IntPtr v);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h, string n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr h, string n);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    const string Mark = "PastelDesk.Estilo", Island = "XamlExplorerHostIslandWindow";
    static readonly string[] Titles = { "New notification", "Nueva notificación", "Notificación nueva", "Nova notificação", "Nouvelle notification" };
    static readonly EventProc Keep = OnEvent; static readonly List<IntPtr> hooks = new List<IntPtr>(); static uint shell;
    public static Action ToastShown; public static Action<IntPtr> OsdShown;
    public static bool On { get; private set; }

    public static IntPtr Toast() { foreach (string t in Titles) { IntPtr h = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Windows.UI.Core.CoreWindow", t); if (h != IntPtr.Zero) return h; } return IntPtr.Zero; }
    public static bool ToastVisible { get { int c; IntPtr h = Toast(); return h != IntPtr.Zero && DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c == 0; } }
    public static bool Visible(IntPtr h) { return IsWindowVisible(h); }
    static IEnumerable<IntPtr> Islands() { IntPtr h = IntPtr.Zero; while ((h = FindWindowEx(IntPtr.Zero, h, Island, null)) != IntPtr.Zero) yield return h; }
    // El indicador de Windows es una píldora pequeña, sin título y centrada en la pantalla
    static bool IsOsd(IntPtr h)
    {
        var s = new StringBuilder(64); GetClassName(h, s, 64); if (s.ToString() != Island) return false; s.Length = 0; if (GetWindowText(h, s, 64) > 0) return false;
        RECT r; GetWindowRect(h, out r); var b = WF.Screen.PrimaryScreen.Bounds; double k = b.Height / SystemParameters.PrimaryScreenHeight; int w = r.r - r.l, y = r.b - r.t;
        return w > 60 * k && w < 420 * k && y > 30 * k && y < 110 * k && Math.Abs((r.l + r.r) / 2 - (b.Left + b.Right) / 2) < 12 * k;
    }
    // Guarda el estilo original en la propia ventana, para poder devolverlo aunque PastelDesk se cierre de golpe
    public static void Hide(IntPtr h)
    {
        if (h == IntPtr.Zero) return; int ex = Native.GetWindowLong(h, -20); if (GetProp(h, Mark) == IntPtr.Zero) SetProp(h, Mark, new IntPtr((long)(uint)ex | 0x100000000L));
        if ((ex & 0x80020) != 0x80020) Native.SetWindowLong(h, -20, ex | 0x80020); SetLayeredWindowAttributes(h, 0, 0, 2);
    }
    public static void Reveal(IntPtr h)
    {
        IntPtr old = h == IntPtr.Zero ? h : GetProp(h, Mark); if (old == IntPtr.Zero) return;
        SetLayeredWindowAttributes(h, 0, 255, 2); Native.SetWindowLong(h, -20, unchecked((int)(uint)(old.ToInt64() & 0xFFFFFFFFL))); RemoveProp(h, Mark);
    }
    public static bool Hidden(IntPtr h) { return h != IntPtr.Zero && GetProp(h, Mark) != IntPtr.Zero; }
    public static void RevealAll() { Reveal(Toast()); foreach (var h in Islands()) Reveal(h); }

    public static void Start() { On = true; Check(); }
    public static void Stop() { On = false; foreach (var h in hooks) UnhookWinEvent(h); hooks.Clear(); shell = 0; RevealAll(); }
    // Vuelve a engancharse si el Explorador de Windows se reinició
    public static void Check()
    {
        if (!On) return; uint pid = 0; IntPtr tray = Tray.Real(); if (tray != IntPtr.Zero) GetWindowThreadProcessId(tray, out pid);
        if (pid != 0 && pid != shell) { shell = pid; foreach (var h in hooks) UnhookWinEvent(h); hooks.Clear(); hooks.Add(SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, Keep, pid, 0, 0)); hooks.Add(SetWinEventHook(0x8018, 0x8018, IntPtr.Zero, Keep, 0, 0, 0)); foreach (var h in Islands()) if (!Visible(h) && IsOsd(h)) Hide(h); }
        if (!ToastVisible) Hide(Toast());
    }
    static void OnEvent(IntPtr hook, int ev, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (!On || obj != 0 || h == IntPtr.Zero) return;
        if (ev == 0x8018) { if (h == Toast() && ToastShown != null) ToastShown(); }
        else if ((Hidden(h) || IsOsd(h)) && h != Toast() && OsdShown != null) OsdShown(h);
    }
    // Ventana que se ve encima de todo, sin quitar el foco
    public static Window Make(string title, bool clicks)
    {
        var w = new Window { Title = title, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, UseLayoutRounding = true, FontFamily = App.Ui };
        w.SourceInitialized += (s, e) => { IntPtr h = new WindowInteropHelper(w).Handle; Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x80 | 0x08000000 | (clicks ? 0 : 0x20)); };
        return w;
    }
    public static Border Shade(Palette p, double r) { return new Card { CornerRadius = new CornerRadius(r), Background = p.Surf, Blur = 20, Depth = 3, Dim = .35 }; }
}

// Indicador de volumen y brillo
class Osd
{
    const double TrackW = 122, BoxW = 236, BoxH = 48; double zoom; readonly App app; Window w; Grid root; Border fill; TextBlock icon, num; Palette P; IntPtr src; string kind; float v0 = -1; bool m0, open; int turn, shownAt; DispatcherTimer watch; ManagementEventWatcher wmi;
    static volatile int bright = -1, brightAt = -100000;
    public Osd(App a) { app = a; }
    public string Kind { get { return kind; } } public bool IsOpen { get { return open; } } public Window Win { get { return w; } } public string Text { get { return num == null ? "" : num.Text; } }
    static int Since(int t) { return unchecked(Environment.TickCount - t); }

    public void Start()
    {
        Audio.Get(out v0, out m0); Veil.OsdShown = Shown;
        Task.Run(() => { try { wmi = new ManagementEventWatcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessEvent"); wmi.EventArrived += (s, e) => { bright = Convert.ToInt32(e.NewEvent["Brightness"]); brightAt = Environment.TickCount; }; wmi.Start(); } catch (Exception) { wmi = null; } });
    }
    public void Stop() { Veil.OsdShown = null; if (watch != null) watch.Stop(); Close(); if (wmi != null) { try { wmi.Stop(); wmi.Dispose(); } catch (Exception) { } wmi = null; } }
    // Se llama cada segundo para recordar el volumen actual
    public void Note(float v, bool m) { if (watch == null || !watch.IsEnabled) { v0 = v; m0 = m; } }

    void Shown(IntPtr h)
    {
        if (WinKey.FullScreen()) { Veil.Reveal(h); return; }
        Veil.Hide(h); src = h; kind = null; shownAt = Environment.TickCount;
        if (watch == null) { watch = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(25) }; watch.Tick += (s, e) => Look(); }
        watch.Start(); Look();
    }
    void Look()
    {
        if (!Veil.Visible(src)) { watch.Stop(); Close(); Veil.Hide(src); return; }
        float v; bool m; if (!Audio.Get(out v, out m)) { v = v0; m = m0; } bool moved = Math.Abs(v - v0) > .002f || m != m0; v0 = v; m0 = m; bool key = Since(WinKey.VolumeKey) < 600;
        if (moved || key) kind = "volumen"; else if (Since(brightAt) < 500) kind = "brillo";
        if (kind == null) { if (Since(shownAt) > 280) { kind = "otro"; Close(); Veil.Reveal(src); } return; }   // modo avión u otra cosa: se ve el de Windows
        if (kind == "otro") return; if (!Veil.Hidden(src)) Veil.Hide(src);
        if (app.QuickOpen) { app.SyncQuick(); return; }   // el panel rápido ya lo está mostrando
        if (kind == "volumen") Paint(m ? 0 : v, char.ConvertFromUtf32(Audio.Glyph(v, m)), m ? "Mudo" : (int)Math.Round(v * 100) + ""); else Paint(bright / 100.0, "\uE706", bright + "");
    }
    double shown = -1; string text = "";
    public void Paint(double v, string glyph, string t)
    {
        if (w == null) { w = Veil.Make("Indicador de PastelDesk", false); }
        if (!ReferenceEquals(P, app.Colors) || zoom != Sizes.Get("tamVolumen")) Build();
        double to = 10 + (TrackW - 10) * Math.Max(0, Math.Min(1, v)); bool first = !open; if (first) Enter();
        if (icon.Text != glyph) { icon.Text = glyph; var s = (ScaleTransform)icon.RenderTransform; Motion.Go(s, ScaleTransform.ScaleXProperty, 1, 460, Motion.Bouncy, 0, .6); Motion.Go(s, ScaleTransform.ScaleYProperty, 1, 460, Motion.Bouncy, 0, .6); }
        if (to != shown) { Motion.Go(fill, FrameworkElement.WidthProperty, to, first && shown < 0 ? 1 : 340, Motion.Out); shown = to; }
        if (t != text) { num.Text = text = t; }
    }
    void Build()
    {
        P = app.Colors; shown = -1; text = "";
        icon = App.Icon(0xE995, 14.5, P.OnAcc); icon.RenderTransform = new ScaleTransform(1, 1); icon.RenderTransformOrigin = new Point(.5, .5); num = App.T("", 13.5, P.Ink, FontWeights.SemiBold); num.Width = 42; num.TextAlignment = TextAlignment.Center;
        fill = new Border { Height = 10, Width = 10, CornerRadius = new CornerRadius(5), Background = P.Acc, HorizontalAlignment = HorizontalAlignment.Left };
        var track = new Grid { Width = TrackW, Height = 10, VerticalAlignment = VerticalAlignment.Center }; track.Children.Add(new Border { CornerRadius = new CornerRadius(5), Background = P.Prim }); track.Children.Add(fill);
        var row = App.Row(App.Card(32, 32, 11, P.Acc, icon), App.M(track, 11, 0, 3, 0), num); row.HorizontalAlignment = HorizontalAlignment.Center;
        root = new Grid { Width = BoxW, Height = BoxH, Margin = new Thickness(20, 26, 20, 26), RenderTransformOrigin = new Point(.5, 1) }; zoom = Sizes.Get("tamVolumen"); Motion.Zoom(root, zoom); w.Width = BoxW * zoom + 40; w.Height = BoxH * zoom + 52; root.Children.Add(Veil.Shade(P, 18)); root.Children.Add(row);
        var g = new TransformGroup(); g.Children.Add(new ScaleTransform(1, 1)); g.Children.Add(new TranslateTransform()); root.RenderTransform = g; w.Content = root;
    }
    void Enter()
    {
        turn++; open = true; var wa = App.Area; w.Left = wa.Left + (wa.Width - w.Width) / 2; w.Top = wa.Bottom - App.BarSpace - w.Height + 14; bool again = w.IsVisible; if (!again) { root.Opacity = 0; w.Show(); }
        var g = (TransformGroup)root.RenderTransform; Func<double, double?> from = x => again ? (double?)null : x;   // si todavía se estaba yendo, regresa desde donde iba
        Motion.Go(g.Children[0], ScaleTransform.ScaleXProperty, 1, 560, Motion.Bouncy, 0, from(.7)); Motion.Go(g.Children[0], ScaleTransform.ScaleYProperty, 1, 520, Motion.Bouncy, 0, from(.6)); Motion.Go(g.Children[1], TranslateTransform.YProperty, 0, 520, Motion.Soft, 0, from(26)); Motion.Go(root, UIElement.OpacityProperty, 1, 120, Motion.Out);
    }
    public void Close()
    {
        if (!open) return; open = false; int my = ++turn; var g = (TransformGroup)root.RenderTransform;
        Motion.Go(g.Children[0], ScaleTransform.ScaleXProperty, .85, 200, Motion.In); Motion.Go(g.Children[0], ScaleTransform.ScaleYProperty, .8, 200, Motion.In); Motion.Go(g.Children[1], TranslateTransform.YProperty, 22, 200, Motion.In); Motion.Go(root, UIElement.OpacityProperty, 0, 180, Motion.In, 20, null, () => { if (my == turn) w.Hide(); });
    }
}

// Avisos que aparecen al llegar una notificación
class Toasts
{
    class Item { public Notice N; public FrameworkElement Box; public Border Card; public DispatcherTimer Life; public bool Leaving; }
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(int a, int b, out int v, int f);
    const double W = 384; readonly App app; Window w; StackPanel stack; readonly List<Item> items = new List<Item>(); readonly HashSet<uint> known = new HashSet<uint>(); DispatcherTimer watch; int since, lastNew; bool found, busy, revealed; int seconds = 5;
    public Toasts(App a) { app = a; }
    public int Count { get { return items.Count(i => !i.Leaving); } } public Window Win { get { return w; } }
    static int Since(int t) { return unchecked(Environment.TickCount - t); }

    // Solo se activa si Windows deja leer las notificaciones; si no, se quedan las suyas
    public async Task<bool> Start()
    {
        try { if (Veil.Toast() == IntPtr.Zero || !await Notices.Allowed(false)) return false; foreach (var n in await Notices.Read()) known.Add(n.Id); } catch (Exception) { return false; }
        SystemParametersInfo(0x2016, 0, out seconds, 0); seconds = Math.Max(5, seconds); Veil.ToastShown = Shown; return true;
    }
    public void Stop() { Veil.ToastShown = null; if (watch != null) watch.Stop(); Clear(); }
    public void Clear() { foreach (var i in items.ToList()) Leave(i, 0); }

    void Shown()
    {
        if (WinKey.FullScreen()) { Veil.Reveal(Veil.Toast()); return; }
        since = lastNew = Environment.TickCount; found = revealed = false; Veil.Hide(Veil.Toast());
        if (watch == null) { watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; watch.Tick += (s, e) => { var _ = Look(); }; }
        watch.Start(); var __ = Look();
    }
    async Task Look()
    {
        if (busy) return; busy = true;
        try
        {
            if (!Veil.ToastVisible) { watch.Stop(); Veil.Hide(Veil.Toast()); return; }
            foreach (var n in (await Notices.Read()).Where(n => known.Add(n.Id)).OrderBy(n => n.When)) { found = true; lastNew = Environment.TickCount; if (!app.NoticesOpen) Add(n); else app.LoadNotices(); }
            // Windows lo deja fijo (llamada, alarma) o no se pudo leer: se muestra el original
            if (!revealed && Since(lastNew) > (found ? (seconds + 3) * 1000 : 1200)) { revealed = true; Clear(); Veil.Reveal(Veil.Toast()); }
        }
        catch (Exception) { Veil.Reveal(Veil.Toast()); }
        finally { busy = false; }
    }
    public void Add(Notice n)
    {
        if (w == null) { stack = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom }; w = Veil.Make("Avisos de PastelDesk", true); w.Content = stack; } double z = Sizes.Get("tamAvisos"); Motion.Zoom(stack, z); w.Width = (W + 48) * z; w.Height = Math.Min(560 * z, App.Area.Height - App.BarSpace);
        foreach (var old in items.Where(x => !x.Leaving && !x.N.Stay).Take(Math.Max(0, Count - 2)).ToList()) Leave(old, 0);
        var i = new Item { N = n }; i.Box = Card(i); stack.Children.Add(i.Box); items.Add(i); var wa = App.Area; w.Left = wa.Right - w.Width + 24 * z - 16; w.Top = wa.Bottom - w.Height - App.BarSpace + 8; w.Show(); w.UpdateLayout();
        i.Life = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds + 1) }; i.Life.Tick += (s, e) => { if (!i.Box.IsMouseOver) Leave(i, 0); }; if (!n.Stay) i.Life.Start();
        // Los de arriba suben y el nuevo entra desde la derecha
        double h = i.Box.ActualHeight; if (Motion.On && h > 0) { Motion.Go(i.Box, FrameworkElement.HeightProperty, h, 380, Motion.Out, 0, 0, () => { if (!i.Leaving) { i.Box.BeginAnimation(FrameworkElement.HeightProperty, null); i.Box.Height = double.NaN; } }); }
        var m = Motion.Move(i.Card); Motion.Go(m, TranslateTransform.XProperty, 0, 680, Motion.Soft, 0, 150); Motion.Go(i.Card, UIElement.OpacityProperty, 1, 220, Motion.Out, 0, 0);
    }
    public bool Has(string key) { return items.Any(i => !i.Leaving && i.N.Key == key); }
    static TextBlock Wrap(string s, double size, Brush b, int lines) { return new TextBlock { Text = s, FontSize = size, Foreground = b, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = Math.Ceiling(size * 1.36 * lines) }; }
    FrameworkElement Card(Item i)
    {
        var P = app.Colors; var n = i.N; var a = app.FindApp(n.Aumid);
        FrameworkElement ic = a != null && a.Icon != null ? new Image { Width = 30, Height = 30, Source = a.Icon } : (FrameworkElement)App.Icon(0xEA8F, 19, P.InkT); var tile = App.Card(48, 48, 16, P.Ter, ic); tile.VerticalAlignment = VerticalAlignment.Top;
        var head = App.L(n.App, 12.5, P.Sub, FontWeights.SemiBold); head.MaxWidth = 170; var t = Wrap(n.Title, 15, P.Ink, 2); t.FontWeight = FontWeights.SemiBold; var text = App.Col(head, App.M(t, 0, 3, 0, 0)); if (n.Body != "") text.Children.Add(App.M(Wrap(n.Body, 13.5, P.Sub, 3), 0, 2, 0, 0));
        var more = App.Btn(28, 0xE712, Brushes.Transparent, P.Sub, "Ver el original de Windows, con sus botones", () => { Leave(i, 0); if (Veil.ToastVisible) { revealed = true; Veil.Reveal(Veil.Toast()); } else Native.Keys(0x5B, 0x4E); });
        var x = App.Btn(28, 0xE711, Brushes.Transparent, P.Sub, "Quitar", () => { if (n.Id != 0) Notices.Remove(n.Id); Leave(i, 0); if (n.Closed != null) n.Closed(); app.LoadNotices(); }); var acts = App.Row(more, x); acts.HorizontalAlignment = HorizontalAlignment.Right; acts.VerticalAlignment = VerticalAlignment.Top; acts.Margin = new Thickness(0, -6, -6, 0);
        if (n.Key != null) more.Visibility = Visibility.Collapsed;
        if (n.Acts != null) { var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 12, 0, 0) }; bool main = true; foreach (var k0 in n.Acts) { var k = k0; var b = new Button { Content = k.Key, Style = (Style)Application.Current.FindResource("Main"), Padding = new Thickness(15, 8, 15, 8), FontSize = 13, Margin = new Thickness(8, 0, 0, 0), Background = main ? P.Acc : P.TerMid, Foreground = main ? P.OnAcc : P.InkT }; main = false; b.Click += (s, e) => { Leave(i, 0); k.Value(); }; chips.Children.Add(b); } text.Children.Add(chips); }
        var g = new Grid { Margin = new Thickness(16) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); App.M(text, 14, 0, 4, 0); Grid.SetColumn(text, 1); Grid.SetColumnSpan(acts, 2); g.Children.Add(tile); g.Children.Add(text); g.Children.Add(acts);
        var face = new Grid(); face.Children.Add(Veil.Shade(P, 24)); face.Children.Add(g); i.Card = new Border { Width = W, Child = face, Background = Brushes.Transparent, Cursor = Cursors.Hand }; i.Card.ToolTip = a != null ? "Abrir " + n.App : null;
        i.Card.MouseLeftButtonUp += (s, e) => { Leave(i, 0); if (n.Click != null) n.Click(); else if (a != null) App.OpenApp(a); else app.OpenNotices(); };
        return new Border { Child = i.Card, Padding = new Thickness(24, 6, 24, 10), ClipToBounds = false };
    }
    void Leave(Item i, double delay)
    {
        if (i.Leaving) return; i.Leaving = true; i.Life.Stop(); double h = i.Box.ActualHeight;
        Motion.Go(Motion.Move(i.Card), TranslateTransform.XProperty, 170, 260, Motion.In, delay); Motion.Go(i.Card, UIElement.OpacityProperty, 0, 230, Motion.In, delay);
        Motion.Go(i.Box, FrameworkElement.HeightProperty, 0, 320, Motion.Out, delay + 210, h, () => { stack.Children.Remove(i.Box); items.Remove(i); if (items.Count == 0) w.Hide(); });
    }
}
