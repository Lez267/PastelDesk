// Animaciones: resortes, entradas en cascada, formas que cambian y transición circular de tema.
// Siguen la tasa de refresco de la pantalla y respetan la opción de Windows "Efectos de animación".
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

// Movimiento de resorte: llega, se pasa un poco y se asienta
class Spring : EasingFunctionBase
{
    readonly double damp, freq, end;
    public Spring() : this(6.5, 9) { }
    public Spring(double d, double f) { damp = d; freq = f; EasingMode = EasingMode.EaseIn; end = Raw(1); }
    double Raw(double t) { return 1 - Math.Exp(-damp * t) * (Math.Cos(freq * t) + damp / freq * Math.Sin(freq * t)); }
    protected override double EaseInCore(double t) { return Raw(t) / end; }
    protected override Freezable CreateInstanceCore() { return new Spring(damp, freq); }
}

static class Motion
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEVMODE { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public short a, b, size, extra; public int fields, x, y, orient, fixedOut; public short c, d, e, f, g; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string form; public short log; public int bpp, w, h, flags, hz, i1, i2, i3, i4, i5, i6, i7, i8; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string dev, int mode, ref DEVMODE m);
    public static int Hz = 60;
    public static bool On { get { return !Off && SystemParameters.ClientAreaAnimation; } }
    public static bool Off;
    public static readonly IEasingFunction Soft = new Spring(7, 7.5), Bouncy = new Spring(5.6, 11.5), Out = new QuinticEase { EasingMode = EasingMode.EaseOut }, In = new CubicEase { EasingMode = EasingMode.EaseIn };

    // Los cuadros por segundo de la pantalla donde está la barra; se vuelve a leer si cambia la pantalla o su frecuencia
    public static void Refresh() { var m = new DEVMODE(); m.size = (short)Marshal.SizeOf(typeof(DEVMODE)); if (EnumDisplaySettings(System.Windows.Forms.Screen.PrimaryScreen.DeviceName, -1, ref m) && m.hz > 1) Hz = m.hz; }
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
    public static void Setup()
    {
        Refresh(); if (Environment.GetEnvironmentVariable("PASTEL_RELOJ") != "0") timeBeginPeriod(1);
        Timeline.DesiredFrameRateProperty.OverrideMetadata(typeof(Timeline), new FrameworkPropertyMetadata(Hz));
    }
    public static void Go(IAnimatable o, DependencyProperty p, double to, double ms, IEasingFunction ease = null, double delay = 0, double? from = null, Action done = null)
    {
        if (!On) { o.BeginAnimation(p, null); ((DependencyObject)o).SetValue(p, to); if (done != null) done(); return; }
        var a = new DoubleAnimation { To = to, Duration = TimeSpan.FromMilliseconds(ms), EasingFunction = ease ?? Out, BeginTime = TimeSpan.FromMilliseconds(delay) }; Timeline.SetDesiredFrameRate(a, Hz);
        if (from.HasValue) { a.From = from; ((DependencyObject)o).SetValue(p, from.Value); }
        if (done != null) a.Completed += (s, e) => done();
        o.BeginAnimation(p, a);
    }

    // Desplazamiento adicional sin perder la transformación que ya tenga el elemento
    static readonly DependencyProperty MoveProperty = DependencyProperty.RegisterAttached("Move", typeof(TranslateTransform), typeof(Motion));
    public static TranslateTransform Move(FrameworkElement e)
    {
        var t = (TranslateTransform)e.GetValue(MoveProperty); if (t != null) return t;
        t = new TranslateTransform(); var g = new TransformGroup(); if (e.RenderTransform != null && e.RenderTransform != Transform.Identity) g.Children.Add(e.RenderTransform); g.Children.Add(t); e.RenderTransform = g; e.SetValue(MoveProperty, t); return t;
    }
    public static double Dpi(Visual v) { var s = PresentationSource.FromVisual(v); return (s != null && s.CompositionTarget != null ? s.CompositionTarget.TransformToDevice.M11 : 1) * (double)v.GetValue(ZoomProperty); }
    // Tamaño elegido por la persona; lo heredan las piezas para dibujarse con la nitidez correcta
    static readonly DependencyProperty ZoomProperty = DependencyProperty.RegisterAttached("Zoom", typeof(double), typeof(Motion), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.Inherits));
    public static void Zoom(FrameworkElement e, double z) { e.LayoutTransform = z == 1 ? Transform.Identity : new ScaleTransform(z, z); e.SetValue(ZoomProperty, z); }

    // Entrada en cascada: cada pieza sube y aparece un poco después que la anterior
    public static void Cascade(IEnumerable<FrameworkElement> list, double dx, double dy, double step, double start = 0)
    {
        if (!On) return; int i = 0;
        foreach (var x in list)
        {
            var e = x; double d = start + step * i++; var m = Move(e); e.CacheMode = new BitmapCache(Dpi(e));   // se mueve como imagen: mucho más fluido
            if (dx != 0) Go(m, TranslateTransform.XProperty, 0, 620, Soft, d, dx); if (dy != 0) Go(m, TranslateTransform.YProperty, 0, 620, Soft, d, dy);
            Go(e, UIElement.OpacityProperty, 1, 260, Out, d, 0, () => { e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 1; });
            Go(m, SettledProperty, 1, 640, null, d, 0, () => e.CacheMode = null);
        }
    }
    static readonly DependencyProperty SettledProperty = DependencyProperty.RegisterAttached("Settled", typeof(double), typeof(Motion));

    // Esquinas animadas
    static readonly DependencyProperty RadiusProperty = DependencyProperty.RegisterAttached("Radius", typeof(double), typeof(Motion), new PropertyMetadata(0.0, (o, e) => ((Border)o).CornerRadius = new CornerRadius(Math.Max(0, (double)e.NewValue))));
    public static void Radius(Border b, double to, double ms, IEasingFunction ease) { Go(b, RadiusProperty, to, ms, ease, 0, b.CornerRadius.TopLeft); }

    // Valor animado para dibujos propios (anillos)
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(double), typeof(Motion), new PropertyMetadata(0.0, (o, e) => { var f = ((FrameworkElement)o).Tag as Action<double>; if (f != null) f((double)e.NewValue); }));

    // Salto al abrir una app desde la barra
    public static void Jump(FrameworkElement e)
    {
        if (!On) return; var k = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(900) };
        var up = new CubicEase { EasingMode = EasingMode.EaseOut }; var dn = new CubicEase { EasingMode = EasingMode.EaseIn }; double[] y = { -15, 0, -7, 0, -2, 0 }, t = { 170, 360, 500, 640, 720, 800 };
        for (int i = 0; i < y.Length; i++) k.KeyFrames.Add(new EasingDoubleKeyFrame(y[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(t[i])), i % 2 == 0 ? up : dn));
        Move(e).BeginAnimation(TranslateTransform.YProperty, k);
    }
    // Cambia un texto con un pequeño giro vertical
    public static void Text(TextBlock t, string s)
    {
        if (t.Text == s) return; if (!On || t.Text == "" || !t.IsLoaded) { t.Text = s; return; }
        var m = Move(t); Go(t, UIElement.OpacityProperty, 0, 130, In); Go(m, TranslateTransform.YProperty, -12, 130, In, 0, null, () => { t.Text = s; Go(t, UIElement.OpacityProperty, 1, 240); Go(m, TranslateTransform.YProperty, 0, 520, Soft, 0, 14); });
    }

    // Cambia el contenido de una ventana: lo nuevo aparece en un círculo que crece desde "center"
    public static void Swap(Window w, FrameworkElement next, Point? center)
    {
        var old = w.Content as FrameworkElement;
        if (!On || !center.HasValue || old == null || old.ActualWidth < 1 || !w.IsVisible) { w.Content = next; return; }
        double k = Dpi(w), ow = w.ActualWidth, oh = w.ActualHeight; var shot = new RenderTargetBitmap((int)Math.Ceiling(ow * k), (int)Math.Ceiling(oh * k), 96 * k, 96 * k, PixelFormats.Pbgra32); shot.Render(old); shot.Freeze();
        var c = center.Value; double r = new[] { new Point(0, 0), new Point(ow, 0), new Point(0, oh), new Point(ow, oh) }.Max(p => (p - c).Length) * 1.15 + 20;
        var mask = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = c, GradientOrigin = c, RadiusX = 1, RadiusY = 1 }; mask.GradientStops.Add(new GradientStop(Colors.Transparent, .88)); mask.GradientStops.Add(new GradientStop(Colors.Black, 1));   // borde suave
        var img = new Image { Source = shot, Width = ow, Height = oh, IsHitTestVisible = false, OpacityMask = mask };
        var over = new Canvas { IsHitTestVisible = false }; over.Children.Add(img); var g = new Grid(); g.Children.Add(next); g.Children.Add(over); w.Content = g; next.CacheMode = new BitmapCache(k * (double)next.GetValue(ZoomProperty));
        var ease = new CubicEase { EasingMode = EasingMode.EaseInOut }; Go(mask, RadialGradientBrush.RadiusXProperty, r, 560, ease); Go(mask, RadialGradientBrush.RadiusYProperty, r, 560, ease, 0, null, () => { g.Children.Remove(over); next.CacheMode = null; });
    }

    // Desplazamiento con peso: arranca y frena suave (amortiguado, sin rebotar en medio), y en los extremos cede un poco y regresa.
    // La rueda del mouse avanza por pasos, así que se suaviza más; el panel táctil casi va pegado a los dedos y Windows ya le da su inercia.
    // Mientras se mueve solo se desliza la imagen de la lista; la posición real se fija al detenerse. Recalcular en cada paso dejaba la mitad de los cuadros.
    static readonly DependencyProperty MovingProperty = DependencyProperty.RegisterAttached("Moving", typeof(Action<double>), typeof(Motion));
    public static void SmoothScroll(ScrollViewer s)
    {
        const double Give = 46; double goal = 0, pos = 0, vel = 0, om = 20, k = 1, held = 0; bool run = false, own = false; DateTime touch = DateTime.MinValue; TimeSpan last = TimeSpan.Zero; EventHandler step = null; TranslateTransform list = null, knob = null; double travel = 0; s.Background = Brushes.Transparent;
        Action<double> put = y =>
        {
            if (list == null) return; list.Y = Math.Round((held - y) * k) / k; double max = s.ScrollableHeight, at = Math.Max(0, Math.Min(max, y)); if (knob != null) knob.Y = max > 0 ? (at - held) / max * travel : 0;
            var f = s.GetValue(MovingProperty) as Action<double>; if (f != null) f(at);
        };
        Action begin = () =>
        {
            k = Dpi(s); held = pos = goal = s.VerticalOffset; vel = 0; last = TimeSpan.Zero; run = true; list = Move((FrameworkElement)s.Content); list.BeginAnimation(TranslateTransform.YProperty, null); knob = null;
            var sb = s.Template == null ? null : s.Template.FindName("PART_VerticalScrollBar", s) as System.Windows.Controls.Primitives.ScrollBar; if (sb != null && sb.Track != null && sb.Track.Thumb != null) { var th = sb.Track.Thumb; travel = Math.Max(0, sb.Track.ActualHeight - th.ActualHeight); knob = th.RenderTransform as TranslateTransform; if (knob == null || knob.IsFrozen) th.RenderTransform = knob = new TranslateTransform(); }
            CompositionTarget.Rendering += step;
        };
        Action<bool> end = keep =>
        {
            if (!run) return; CompositionTarget.Rendering -= step; run = false; vel = 0; own = true; if (keep) { s.ScrollToVerticalOffset(Math.Max(0, Math.Min(s.ScrollableHeight, pos))); s.UpdateLayout(); } own = false; list.Y = 0; if (knob != null) knob.Y = 0; list = null;
        };
        var rest = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) };
        // Mientras se desplaza, lo que pasa debajo del mouse no reacciona
        rest.Tick += (o, e) => { if (run) return; rest.Stop(); var c = s.Content as UIElement; if (c != null) c.IsHitTestVisible = true; };
        step = (o, e) =>
        {
            var t = ((RenderingEventArgs)e).RenderingTime; if (t == last) return; double dt = last == TimeSpan.Zero ? 1.0 / Hz : Math.Min(.034, (t - last).TotalSeconds), max = s.ScrollableHeight; last = t;
            double back = Math.Exp(-dt * 13); if (goal < 0) goal = goal > -.3 ? 0 : goal * back; else if (goal > max) goal = goal < max + .3 ? max : max + (goal - max) * back;
            double x = pos - goal, c = vel + om * x, ex = Math.Exp(-om * dt); pos = goal + (x + c * dt) * ex; vel = (vel - om * c * dt) * ex;
            if (Math.Abs(pos - goal) < .35 && Math.Abs(vel) < 9 && goal >= 0 && goal <= max) { pos = goal; end(true); } else put(pos);
        };
        // La lista ya dibujada se guarda como imagen; con contenidos enormes no conviene
        Action cache = () => { var c = s.Content as FrameworkElement; if (c == null || !On) return; double z = Dpi(s); bool fit = s.ScrollableHeight > 0 && c.ActualHeight * z < 7600; if (fit != (c.CacheMode != null)) c.CacheMode = fit ? new BitmapCache(z) { SnapsToDevicePixels = true } : null; };
        s.ScrollChanged += (o, e) => { if (e.ExtentHeightChange != 0 || e.ViewportHeightChange != 0) cache(); if (run && !own && (e.VerticalChange != 0 || !ReferenceEquals(list, Move((FrameworkElement)s.Content)))) end(false); };
        s.PreviewMouseDown += (o, e) => end(true); s.Unloaded += (o, e) => end(true);
        s.PreviewMouseWheel += (o, e) =>
        {
            double max = s.ScrollableHeight; if (max <= 0 || !(s.Content is FrameworkElement)) return; e.Handled = true; ((UIElement)s.Content).IsHitTestVisible = false; rest.Stop(); rest.Start();
            int lines = SystemParameters.WheelScrollLines; double d = -e.Delta / 120.0 * (lines < 0 ? s.ViewportHeight * .9 : lines * 36); if (!On) { s.ScrollToVerticalOffset(s.VerticalOffset + d); return; }
            if (e.Delta % 120 != 0) touch = DateTime.UtcNow; om = (DateTime.UtcNow - touch).TotalMilliseconds < 500 ? 58 : 21; if (!run) begin();
            if (d < 0 != goal - pos < 0 && Math.Abs(goal - pos) > 1) goal = pos;   // al cambiar de dirección responde de inmediato
            double g = goal + d, over = g < 0 ? -g : g > max ? g - max : 0; if (over > 0) { double had = goal < 0 ? -goal : goal > max ? goal - max : 0, add = (over - had) * .38 * Math.Max(0, 1 - had / Give); over = Math.Min(Give, had + add); g = g < 0 ? -over : max + over; } goal = g;
        };
    }
    // Las orillas de una lista se desvanecen en lugar de cortarse
    public static Grid Edges(ScrollViewer s, Brush surf)
    {
        var c = ((SolidColorBrush)surf).Color; var z = c; z.A = 0; Func<bool, Border> edge = top => new Border { Height = 26, VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 12, 0), IsHitTestVisible = false, Background = new LinearGradientBrush(top ? c : z, top ? z : c, 90) };
        Border a = edge(true), b = edge(false); a.Opacity = 0; var g = new Grid(); g.Children.Add(s); g.Children.Add(a); g.Children.Add(b); Action<double> at = y => { double u = Math.Min(1, y / 24), v = Math.Max(0, Math.Min(1, (s.ScrollableHeight - y) / 24)); if (a.Opacity != u) a.Opacity = u; if (b.Opacity != v) b.Opacity = v; };
        s.SetValue(MovingProperty, at); s.ScrollChanged += (o, e) => at(s.VerticalOffset); return g;
    }
}

// Tamaños que se pueden cambiar en Personalizar. 1 es el normal
static class Sizes
{
    public static readonly string[] Keys = { "tamBarra", "escala", "tamPaneles", "tamAvisos", "tamVolumen" }, Names = { "Barra", "Widgets del escritorio", "Menú Inicio y paneles", "Notificaciones que aparecen", "Volumen y batería" }; public const double Min = .7, Max = 1.4;
    public static double Get(string k) { double v = k == "escala" ? Config.Num(k, .85) / .85 : Config.Num(k, 1); return Math.Max(k == "escala" ? .5 : Min, Math.Min(k == "escala" ? 2.4 : Max, v)); }
    public static void Set(string k, double v) { Config.Set(k, Math.Round(k == "escala" ? v * .85 : v, 3)); }
}

// Tarjeta con sombra ya dibujada como imagen. El efecto de sombra de WPF se recalcula en cada cuadro y dejaba las ventanas a la mitad de los cuadros
class Card : Border
{
    static readonly Dictionary<string, BitmapSource> made = new Dictionary<string, BitmapSource>(); public double Blur, Depth, Dim;
    static BitmapSource Shadow(double w, double h, double r, double blur)
    {
        string key = (int)w + "|" + (int)h + "|" + (int)r + "|" + (int)blur; BitmapSource b; if (made.TryGetValue(key, out b)) return b; if (made.Count > 40) made.Clear();
        int pw = (int)Math.Ceiling((w + 2 * blur) / 2), ph = (int)Math.Ceiling((h + 2 * blur) / 2); double kx = (w + 2 * blur) / pw, ky = (h + 2 * blur) / ph, s = blur / 2.7; var px = new byte[pw * ph * 4];   // a mitad de tamaño: es borrosa, no se nota
        for (int y = 0; y < ph; y++) for (int x = 0; x < pw; x++)
        {
            double qx = Math.Abs((x + .5) * kx - blur - w / 2) - w / 2 + r, qy = Math.Abs((y + .5) * ky - blur - h / 2) - h / 2 + r, d = Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) + Math.Max(qy, 0) * Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - r;
            double edge = Math.Max(0, 1 - Math.Max(0, d) / blur); px[(y * pw + x) * 4 + 3] = (byte)(255 * edge / (1 + Math.Exp(1.7 * d / s)));
        }
        b = BitmapSource.Create(pw, ph, 96, 96, PixelFormats.Pbgra32, null, px, pw * 4); b.Freeze(); return made[key] = b;
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; if (w > 1 && h > 1 && Dim > 0) { dc.PushOpacity(Dim); dc.DrawImage(Shadow(w, h, Math.Min(CornerRadius.TopLeft, Math.Min(w, h) / 2), Blur), new Rect(-Blur, Depth - Blur, w + 2 * Blur, h + 2 * Blur)); dc.Pop(); } base.OnRender(dc);
    }
}

// Transparencia dibujada por la tarjeta gráfica; las ventanas "AllowsTransparency" de WPF son más lentas
static class Glass
{
    [StructLayout(LayoutKind.Sequential)] struct MARGINS { public int l, r, t, b; }
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref MARGINS m);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    public static void Apply(Window w)
    {
        w.SourceInitialized += (s, e) =>
        {
            IntPtr h = new WindowInteropHelper(w).Handle; HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent;
            var m = new MARGINS { l = -1, r = -1, t = -1, b = -1 }; DwmExtendFrameIntoClientArea(h, ref m);
            int one = 1, none = unchecked((int)0xFFFFFFFE); DwmSetWindowAttribute(h, 33, ref one, 4); DwmSetWindowAttribute(h, 34, ref none, 4); DwmSetWindowAttribute(h, 3, ref one, 4);
        };
    }
}
