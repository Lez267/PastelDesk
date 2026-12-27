// Vista previa: al dejar el mouse sobre una app abierta, sus ventanas se ven en miniatura arriba de la barra.
// Las imágenes las dibuja Windows en vivo dentro de esta ventana; PastelDesk no las lee ni las guarda.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

class Peeks
{
    [StructLayout(LayoutKind.Sequential)] struct RC { public int l, t, r, b; } [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct PROPS { public int flags; public RC dest, src; public byte opacity; [MarshalAs(UnmanagedType.Bool)] public bool visible, client; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr to, IntPtr from, out IntPtr id);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr id);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr id, ref PROPS p);
    [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr id, out PT size);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RC r);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out PT p);

    // Una miniatura: la ventana real, el hueco donde se dibuja y su tamaño
    class Shot { public OpenWindow Win; public IntPtr Id; public int W, H; public bool Small; public Border Hole, Card; public TextBlock Name; public DateTime Shut; public double Ratio { get { return H > 0 ? (double)W / H : 1.6; } } }
    const double Shade = 24, Tall = 124; readonly App app; Window w; Palette P; readonly List<Shot> shots = new List<Shot>(); AppEntry now, next; Rect spot, nextSpot; Rect? quiet; bool open, moving; int turn, beat, had; DateTime away, shutAt; readonly DispatcherTimer wait = new DispatcherTimer(), watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) }, calm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
    public static bool On { get { return Config.Get("vistas", "1") == "1"; } }
    public bool IsOpen { get { return open; } } public Window Win { get { return w; } }
    public Peeks(App a)
    {
        app = a; watch.Tick += (s, e) => Watch(); calm.Tick += (s, e) => { if (quiet.HasValue && quiet.Value.Contains(Cursor)) return; quiet = null; calm.Stop(); };
        wait.Tick += (s, e) => { wait.Stop(); if (next != null && nextSpot.Contains(Cursor) && !app.Busy) Show(next, nextSpot); };
    }
    static Point Cursor { get { PT p; GetCursorPos(out p); return new Point(p.x, p.y); } }

    public void Over(FrameworkElement g, AppEntry a)
    {
        wait.Stop(); next = null; if (!On || app.WindowsOf(a).Count == 0) return; var c = Cursor; if (quiet.HasValue && quiet.Value.Contains(c)) return;
        if (open && now == a) return; var p = g.PointToScreen(new Point(0, 0)); var q = g.PointToScreen(new Point(g.ActualWidth, g.ActualHeight)); next = a; nextSpot = new Rect(p, q); wait.Interval = TimeSpan.FromMilliseconds(open ? 90 : 400); wait.Start();
    }
    // Tras un clic no vuelve a salir hasta que el mouse se quita del icono
    public void Quiet(FrameworkElement g) { quiet = new Rect(g.PointToScreen(new Point(-2, -8)), g.PointToScreen(new Point(g.ActualWidth + 2, g.ActualHeight + 8))); calm.Start(); Hide(); }
    public void Hide()
    {
        wait.Stop(); next = null; if (!open) return; open = false; now = null; watch.Stop(); int my = ++turn; var g = (FrameworkElement)w.Content; Follow();
        Motion.Go(Motion.Move(g), TranslateTransform.YProperty, 8, 120, Motion.In); Motion.Go(g, UIElement.OpacityProperty, 0, 110, null, 0, null, () => { if (my != turn) return; w.Hide(); Clear(); });
    }
    void Clear() { foreach (var s in shots) if (s.Id != IntPtr.Zero) DwmUnregisterThumbnail(s.Id); shots.Clear(); }

    void Show(AppEntry a, Rect at)
    {
        if (w == null)
        {
            w = new Window { Title = "Ventanas de PastelDesk", WindowStyle = WindowStyle.None, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, UseLayoutRounding = true, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual, FontFamily = App.Ui, Left = -20000 }; Glass.Apply(w);
            w.Closing += (s, e) => { if (Application.Current != null && !Application.Current.Dispatcher.HasShutdownStarted) { e.Cancel = true; Hide(); } };
            w.SourceInitialized += (s, e) => { IntPtr h = new WindowInteropHelper(w).Handle; Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x80 | 0x08000000); HwndSource.FromHwnd(h).AddHook(Edge); }; new WindowInteropHelper(w).EnsureHandle();
        }
        bool back = open && w.IsVisible; double side = back ? Math.Sign(at.X - spot.X) : 0; bool same = back && now == a; turn++; now = a; spot = at; open = true; away = DateTime.MinValue; if (!Fill()) { Hide(); return; }
        var g = (FrameworkElement)w.Content; if (!same) { Motion.Go(g, UIElement.OpacityProperty, 1, back ? 150 : 170, Motion.Out, 0, back ? .35 : 0); if (back) Motion.Go(Motion.Move(g), TranslateTransform.XProperty, 0, 380, Motion.Out, 0, 34 * side); else Motion.Go(Motion.Move(g), TranslateTransform.YProperty, 0, 420, Motion.Out, 0, 18); }
        w.Show(); w.UpdateLayout(); Place(); Follow(); watch.Start();
    }
    bool Fill()
    {
        var wins = app.WindowsOf(now); if (wins.Count == 0) return false; had = wins.Count; P = app.Colors; var old = shots.ToDictionary(s => s.Win.Handle, s => s.Shut); Clear(); var wa = App.Area; double z = Math.Max(.7, Math.Min(1.4, Sizes.Get("tamPaneles"))), room = (wa.Width - 40) / z - 32;
        IntPtr front = OpenWindow.Foreground(); var rows = new StackPanel(); StackPanel row = null; double used = 0; int count = 0;
        foreach (var o in wins.OrderBy(x => x.Born))   // siempre en el mismo orden, aunque cambie cuál está al frente
        {
            var s = Take(o); DateTime shut; if (old.TryGetValue(o.Handle, out shut)) s.Shut = shut; double wide = Math.Round(Math.Max(136, Math.Min(224, Tall * s.Ratio)));
            if (row == null || used + wide + 22 > room) { if (rows.Children.Count == 2) { if (s.Id != IntPtr.Zero) DwmUnregisterThumbnail(s.Id); break; } rows.Children.Add(row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }); used = 0; }
            used += wide + 22; count++; row.Children.Add(Make(s, wide, o.Handle == front)); shots.Add(s);
        }
        if (count < wins.Count) rows.Children.Add(App.M(App.T((wins.Count - count) + " más con clic derecho en el icono", 12.5, P.Sub, FontWeights.Normal), 0, 4, 0, 8));
        var root = new Open { Margin = new Thickness(Shade) }; Motion.Zoom(root, z); root.Children.Add(new Card { CornerRadius = new CornerRadius(24), Background = P.Surf, Blur = 24, Depth = 4, Dim = .35 }); root.Children.Add(new Border { CornerRadius = new CornerRadius(24), Background = P.Surf, Padding = new Thickness(6), Child = rows });
        w.Content = root; w.UpdateLayout(); return true;
    }
    Shot Take(OpenWindow o)
    {
        var s = new Shot { Win = o, Small = o.Minimized }; if (DwmRegisterThumbnail(new WindowInteropHelper(w).Handle, o.Handle, out s.Id) != 0) { s.Id = IntPtr.Zero; return s; }
        PT z; if (DwmQueryThumbnailSourceSize(s.Id, out z) != 0 || z.x < 8 || z.y < 8) { DwmUnregisterThumbnail(s.Id); s.Id = IntPtr.Zero; return s; }
        s.W = z.x; s.H = z.y; return s;
    }
    FrameworkElement Make(Shot s, double wide, bool front)
    {
        var o = s.Win; var ic = new Image { Width = 18, Height = 18, Source = now.Icon, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(ic, BitmapScalingMode.HighQuality);
        s.Name = App.T(o.Title, 12.5, P.Ink, FontWeights.SemiBold); s.Name.TextTrimming = TextTrimming.CharacterEllipsis; s.Name.Width = wide - 18 - 26 - 10; s.Name.Margin = new Thickness(8, 0, 2, 0); s.Name.TextAlignment = TextAlignment.Left; s.Name.VerticalAlignment = VerticalAlignment.Center;
        var x = App.Clickable(new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, Child = App.Icon(0xE711, 10, P.Ink) }, "Cerrar ventana", () => Shut(s), 1.1); var xb = (Border)x; x.MouseEnter += (q, e) => xb.Background = P.TerMid; x.MouseLeave += (q, e) => xb.Background = Brushes.Transparent;
        s.Hole = new Border { Width = wide, Height = Tall, CornerRadius = new CornerRadius(10), Background = P.Prim, Margin = new Thickness(0, 6, 0, 0) };
        if (s.Id == IntPtr.Zero) { var big = new Image { Width = 44, Height = 44, Source = now.Icon }; RenderOptions.SetBitmapScalingMode(big, BitmapScalingMode.HighQuality); var c = App.Col(big); if (s.Small) c.Children.Add(App.M(App.T("Minimizada", 12, P.Sub, FontWeights.Normal), 0, 8, 0, 0)); c.VerticalAlignment = VerticalAlignment.Center; s.Hole.Child = c; }
        Brush rest = front ? P.Ter : Brushes.Transparent; var card = s.Card = new Border { CornerRadius = new CornerRadius(18), Background = rest, Padding = new Thickness(8), Margin = new Thickness(3), Cursor = Cursors.Hand, Child = App.Col(App.Row(ic, s.Name, x), s.Hole) }; System.Windows.Automation.AutomationProperties.SetName(card, o.Title);
        card.MouseEnter += (q, e) => card.Background = P.TerMid; card.MouseLeave += (q, e) => card.Background = rest; card.MouseLeftButtonUp += (q, e) => { Hide(); o.Activate(); }; card.MouseDown += (q, e) => { if (e.ChangedButton == MouseButton.Middle) Shut(s); };
        if (s.Shut != DateTime.MinValue) card.Opacity = .4; return card;
    }
    // Si la app pregunta algo antes de cerrar, la miniatura regresa
    void Shut(Shot s) { if (s.Shut != DateTime.MinValue) return; s.Shut = shutAt = DateTime.Now; Motion.Go(s.Card, UIElement.OpacityProperty, .4, 140); Follow(); s.Win.Close(); }

    void Watch()
    {
        if (!open) return; var c = Cursor; double k = Scale; var box = new Rect(w.Left * k, w.Top * k, w.ActualWidth * k, w.ActualHeight * k); var way = new Rect(new Point(spot.Left, Math.Min(spot.Top, box.Bottom)), spot.BottomRight);
        if (box.Contains(c) || way.Contains(c)) away = DateTime.MinValue; else if (away == DateTime.MinValue) away = DateTime.Now; else if ((DateTime.Now - away).TotalMilliseconds > ((DateTime.Now - shutAt).TotalSeconds < 2.2 ? 1500 : 260)) {   // al cerrar una se encoge y puede quedar lejos del mouse
                Hide(); return; }
        if (++beat % 4 != 0) return; bool redo = false; var live = OpenWindow.Read().Where(o => shots.Any(s => s.Win.Handle == o.Handle)).ToDictionary(o => o.Handle);
        foreach (var s in shots) { OpenWindow o; if (!live.TryGetValue(s.Win.Handle, out o) || o.Minimized != s.Small) { redo = true; continue; } if (s.Name.Text != o.Title) s.Name.Text = o.Title; if (s.Shut != DateTime.MinValue && (DateTime.Now - s.Shut).TotalSeconds > 1.8) { s.Shut = DateTime.MinValue; Motion.Go(s.Card, UIElement.OpacityProperty, 1, 200); Follow(); } }
        if (!redo && app.WindowsOf(now).Count == had) return; app.RefreshDock(); if (!Fill()) { Hide(); return; } w.UpdateLayout(); Place(); Follow();
    }

    double Scale { get { var s = PresentationSource.FromVisual(w); return s != null && s.CompositionTarget != null ? s.CompositionTarget.TransformToDevice.M11 : 1; } }
    void Place()
    {
        var wa = App.Area; double k = Scale, mid = (spot.Left + spot.Width / 2) / k; w.Left = Math.Max(wa.Left + 8 - Shade, Math.Min(wa.Right - 8 + Shade - w.ActualWidth, mid - w.ActualWidth / 2)); w.Top = wa.Bottom - App.BarSpace - 6 - w.ActualHeight + Shade;
    }
    // Las miniaturas siguen a su tarjeta mientras algo se mueve o cambia de opacidad
    void Follow() { Sync(); until = DateTime.Now.AddMilliseconds(520); if (moving) return; moving = true; CompositionTarget.Rendering += Frame; }
    DateTime until; void Frame(object s, EventArgs e) { Sync(); if (DateTime.Now < until) return; CompositionTarget.Rendering -= Frame; moving = false; }
    void Sync()
    {
        if (w == null || !w.IsVisible) return; var g = (FrameworkElement)w.Content; double k = Scale;
        foreach (var s in shots)
        {
            if (s.Id == IntPtr.Zero || s.Hole.ActualWidth < 1) continue; var r = s.Hole.TransformToAncestor(w).TransformBounds(new Rect(0, 0, s.Hole.ActualWidth, s.Hole.ActualHeight)); double f = Math.Min(r.Width * k / s.W, r.Height * k / s.H), dw = s.W * f, dh = s.H * f, x = r.X * k + (r.Width * k - dw) / 2, y = r.Y * k + (r.Height * k - dh) / 2;
            var p = new PROPS { flags = 0x1D, visible = true, opacity = (byte)Math.Round(255 * Math.Max(0, Math.Min(1, g.Opacity * s.Card.Opacity))), dest = new RC { l = (int)Math.Round(x), t = (int)Math.Round(y), r = (int)Math.Round(x + dw), b = (int)Math.Round(y + dh) } }; DwmUpdateThumbnailProperties(s.Id, ref p);
        }
    }
    // La orilla es solo sombra: el clic pasa a la barra
    IntPtr Edge(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool done)
    {
        if (msg != 0x84) return IntPtr.Zero; int v = unchecked((int)lp.ToInt64()), x = (short)v, y = (short)(v >> 16); RC r; if (!GetWindowRect(h, out r)) return IntPtr.Zero; double m = Shade * Scale; if (x >= r.l + m && x < r.r - m && y >= r.t + m && y < r.b - m) return IntPtr.Zero; done = true; return (IntPtr)(-1);
    }
}