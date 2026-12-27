// Batería: icono de la barra y animaciones al conectar, desconectar, cargar por completo o quedar poca carga.
// En una PC sin batería no aparece nada de esto.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Shape = System.Windows.Shapes.Path;
using WF = System.Windows.Forms;

struct PowerNow
{
    public bool Has, Ac; public int Pct, Left;   // Left: segundos que quedan, o -1
    public static PowerNow Read()
    {
        if (PowerTest.On) return PowerTest.Now; var p = WF.SystemInformation.PowerStatus;
        return new PowerNow { Has = (p.BatteryChargeStatus & WF.BatteryChargeStatus.NoSystemBattery) == 0 && p.BatteryLifePercent <= 1, Ac = p.PowerLineStatus == WF.PowerLineStatus.Online, Pct = (int)Math.Round(Math.Min(1, p.BatteryLifePercent) * 100), Left = p.BatteryLifeRemaining };
    }
}

// Ahorro de energía de Windows: el mismo interruptor que su panel rápido, sin pedir permisos de administrador
static class Saver
{
    [StructLayout(LayoutKind.Sequential)] struct Power { public byte Ac, Flag, Pct, Saving; public int Left, Full; }
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Power p);
    [DllImport("ntdll.dll")] static extern int NtQueryWnfStateData(ref ulong name, IntPtr type, IntPtr scope, out uint stamp, byte[] data, ref uint size);
    [DllImport("ntdll.dll")] static extern int NtUpdateWnfStateData(ref ulong name, byte[] data, int size, IntPtr type, IntPtr scope, uint match, uint check);
    static ulong name = 0x41C6013DA3BC3075;
    static int Choice() { try { uint st, n = 4; var b = new byte[4]; return NtQueryWnfStateData(ref name, IntPtr.Zero, IntPtr.Zero, out st, b, ref n) == 0 && n == 4 ? BitConverter.ToInt32(b, 0) : 0; } catch (EntryPointNotFoundException) { return 0; } }
    public static bool On { get { Power p; return Choice() == 1 || GetSystemPowerStatus(out p) && p.Saving == 1; } }
    // 1 lo prende y 2 lo apaga; devuelve si Windows lo aceptó
    public static bool Set(bool on) { int v = on ? 1 : 2; try { return NtUpdateWnfStateData(ref name, BitConverter.GetBytes(v), 4, IntPtr.Zero, IntPtr.Zero, 0, 0) == 0 && Choice() == v; } catch (EntryPointNotFoundException) { return false; } }
}

// Para probar cada caso sin tocar el cargador
static class PowerTest { public static bool On = false; public static PowerNow Now = new PowerNow(); }

// Icono de la barra: se llena según la carga real
class BatteryIcon
{
    const double Full = 19.4; readonly Border fill, glow, body, tip; readonly Shape bolt, check; readonly Brush ink, back, low; int pct = -1; bool ac; DateTime shone; public readonly FrameworkElement Root;
    public static Brush Low(Palette p) { var b = new SolidColorBrush(Palette.Hsl(4, p.Dark ? .92 : .74, p.Dark ? .72 : .50)); b.Freeze(); return b; }
    public double Level { get { return fill.Width / Full; } } public bool Bolt { get { return bolt.Opacity > .5; } } public bool Check { get { return check.Opacity > .5; } }
    public BatteryIcon(Palette p)
    {
        ink = p.Ink; back = p.Prim; low = Low(p); var c = new Canvas { Width = 30, Height = 24 }; Action<FrameworkElement, double, double> put = (e, x, y) => { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); };
        put(body = new Border { Width = 25, Height = 14.6, CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1.95), BorderBrush = ink }, 1, 4.7); put(tip = new Border { Width = 2.4, Height = 6, CornerRadius = new CornerRadius(1.2), Background = ink }, 27, 9);
        put(fill = new Border { Width = 3, Height = 9, CornerRadius = new CornerRadius(2.6), Background = ink, ClipToBounds = true, Child = glow = new Border { Width = 9, HorizontalAlignment = HorizontalAlignment.Left, Opacity = .75, RenderTransform = new TranslateTransform(-12, 0), Background = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Transparent, 0), new GradientStop(((SolidColorBrush)back).Color, .5), new GradientStop(Colors.Transparent, 1) }, 0) } }, 3.8, 7.5);
        Func<string, Brush, Brush, double, Shape> sh = (d, f, s, w) => new Shape { Data = Geometry.Parse(d), Fill = f, Stroke = s, StrokeThickness = w, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Opacity = 0, RenderTransform = new ScaleTransform(1, 1, 13.5, 12) };
        c.Children.Add(bolt = sh("M15.3,2.4 L8.4,13.1 H12.7 L11.7,21.6 L18.6,10.9 H14.3 Z", ink, back, 1.7)); c.Children.Add(check = sh("M9.4,12.2 L12.3,15 L17.6,9.4", null, back, 2.2)); Root = new Viewbox { Height = 17.6, Child = c, VerticalAlignment = VerticalAlignment.Center };
    }
    static void Pop(Shape s, bool on)
    {
        var t = (ScaleTransform)s.RenderTransform; Motion.Go(s, UIElement.OpacityProperty, on ? 1 : 0, on ? 140 : 180, Motion.Out);
        Motion.Go(t, ScaleTransform.ScaleXProperty, on ? 1 : .3, on ? 640 : 200, on ? Motion.Bouncy : Motion.In, 0, on ? (double?)0 : null); Motion.Go(t, ScaleTransform.ScaleYProperty, on ? 1 : .3, on ? 640 : 200, on ? Motion.Bouncy : Motion.In, 0, on ? (double?)0 : null);
    }
    public void Set(PowerNow n)
    {
        bool first = pct < 0, plug = n.Ac != ac; if (n.Pct != pct || plug)
        {
            pct = n.Pct; ac = n.Ac; bool few = !ac && pct <= 20; var b = few ? low : ink; body.BorderBrush = tip.Background = fill.Background = b; double w = Math.Max(3, Full * Math.Min(100, pct) / 100.0);
            Motion.Go(fill, FrameworkElement.WidthProperty, w, first ? 1 : plug && ac ? 900 : 500, plug && ac ? Motion.Soft : Motion.Out, 0, plug && ac && !first ? (double?)3 : null);   // al conectar se llena desde cero
            Pop(bolt, ac && pct < 100); Pop(check, ac && pct >= 100); if (few && !first) Blink();
        }
        if (ac && pct < 100 && (DateTime.Now - shone).TotalSeconds > 4) { shone = DateTime.Now; Motion.Go(glow.RenderTransform, TranslateTransform.XProperty, Full + 4, 1100, new CubicEase { EasingMode = EasingMode.EaseInOut }, 0, -12); }   // un brillo cada pocos segundos: se nota que carga y casi no gasta
    }
    void Blink() { if (!Motion.On) return; Root.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, .25, TimeSpan.FromMilliseconds(320)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(3), EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.Stop }); }
}

// Tarjeta que aparece un momento sobre la barra, con la carga dibujada como líquido
class BatteryCard
{
    readonly App app; Window w; Grid root; int turn; DispatcherTimer life; bool? was; int last = -1, warned = 101; bool filled;
    public string Shown = ""; public Window Win { get { return w; } } public bool IsOpen { get; private set; }
    public BatteryCard(App a) { app = a; }

    // Decide qué pasó desde la última vez
    public void Update(PowerNow n)
    {
        if (!n.Has) { was = null; return; } bool first = !was.HasValue, plug = !first && n.Ac != was.Value; was = n.Ac; if (n.Ac) warned = 101; string kind = null;
        if (!n.Ac || n.Pct < 97) filled = false; if (first) { filled = n.Ac && n.Pct >= 100; warned = n.Pct <= 20 ? n.Pct : 101; last = n.Pct; return; }
        if (n.Ac && n.Pct >= 100 && !filled) { filled = true; kind = "llena"; } else if (plug) kind = n.Ac ? "conectada" : "desconectada";
        if (!n.Ac) foreach (int m in new[] { 5, 10, 20 }) if (n.Pct <= m) { if (warned > m) { warned = m; if (kind == null || n.Pct <= 10) kind = "baja"; } break; }
        last = n.Pct; if (kind != null && !WinKey.FullScreen()) Show(kind, n);
    }
    static string Time(int s) { if (s <= 0 || s > 86400) return ""; int m = s / 60; return m < 60 ? m + " min" : m / 60 + " h" + (m % 60 > 0 ? " " + m % 60 + " min" : ""); }
    void Show(string kind, PowerNow n)
    {
        Shown = kind; if (w == null) { w = Veil.Make("Batería de PastelDesk", false); } double z = Sizes.Get("tamVolumen"); w.Width = 276 * z + 40; w.Height = 58 * z + 66; var P = app.Colors; int my = ++turn; bool low = kind == "baja", full = kind == "llena", on = kind == "conectada"; Brush c = low ? BatteryIcon.Low(P) : P.Acc, soft = low ? P.Prim : P.Prim;
        string t = full ? "Carga completa" : on ? "Cargando" : low ? "Queda poca batería" : "Usando la batería", left = Time(n.Left), s = full ? "Ya puedes desconectarla" : on ? "Conectada" : low ? left != "" ? "Conéctala, quedan " + left : "Conecta el cargador" : left != "" ? "Quedan cerca de " + left : "Sin cargador";
        // Batería grande con líquido
        const double BW = 84, BH = 46; var level = new TranslateTransform(0, on || full ? BH + 8 : (1 - n.Pct / 100.0) * (BH - 8)); var run = new TranslateTransform(); var g = new TransformGroup(); g.Children.Add(run); g.Children.Add(level);
        Func<double, double, Shape> wave = (y, o) => new Shape { Fill = c, Opacity = o, Data = Geometry.Parse("M-90,0 C-76,-5 -64,5 -45,0 C-30,-5 -18,5 0,0 C14,-5 26,5 45,0 C60,-5 72,5 90,0 C104,-5 116,5 135,0 C150,-5 162,5 180,0 V70 H-90 Z"), Margin = new Thickness(0, y, 0, 0), RenderTransform = g }; var liquid = new Canvas { Width = BW - 10, Height = BH - 10, Clip = new RectangleGeometry(new Rect(0, 0, BW - 10, BH - 10), 9, 9) }; liquid.Children.Add(wave(-3, .45)); liquid.Children.Add(wave(1, 1));
        var pic = new Grid { Width = BW + 8, Height = BH, VerticalAlignment = VerticalAlignment.Center }; pic.Children.Add(new Border { Width = BW, Height = BH, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(3), BorderBrush = c, Background = soft, HorizontalAlignment = HorizontalAlignment.Left, Child = liquid }); pic.Children.Add(new Border { Width = 4.5, Height = 17, CornerRadius = new CornerRadius(2.2), Background = c, HorizontalAlignment = HorizontalAlignment.Right });
        var sign = new Shape { Data = Geometry.Parse(full ? "M29,24 L38,33 L56,14" : low ? "M42,12 V26 M42,34 V34.1" : "M47,7 L31,26.5 H41.5 L38,39.5 L54,19.5 H43.5 Z"), Fill = full || low ? null : P.Surf, Stroke = low && n.Pct < 60 ? P.Ink : P.Surf, StrokeThickness = full || low ? 5 : 1.5, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = new ScaleTransform(1, 1, 42, 23), Visibility = kind == "desconectada" ? Visibility.Collapsed : Visibility.Visible }; if (on && n.Pct < 55) { sign.Fill = P.Ink; sign.Stroke = P.Surf; } pic.Children.Add(sign);
        var ring = new Border { Width = BW + 8, Height = BH + 8, CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(3), BorderBrush = c, Opacity = 0, RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = new Point(.5, .5) }; var art = new Grid { Width = 104, ClipToBounds = false }; art.Children.Add(ring); art.Children.Add(pic);
        var text = App.Col(App.L(t, 14, P.Ink, FontWeights.SemiBold), App.M(App.L(s, 12, P.Sub, FontWeights.Normal), 0, 1, 0, 0)); text.VerticalAlignment = VerticalAlignment.Center; var pc = App.T(n.Pct + "%", 16, low ? c : P.Ink, FontWeights.SemiBold); pc.HorizontalAlignment = HorizontalAlignment.Right; pc.Margin = new Thickness(0, 0, 16, 0); bool number = !low && !full && left == "";
        var row = App.Row(App.M(new Viewbox { Width = 72, Child = art, VerticalAlignment = VerticalAlignment.Center }, 9, 0, 10, 0), text); row.HorizontalAlignment = HorizontalAlignment.Left; text.MaxWidth = number ? 120 : 172; root = new Grid { Width = 276, Height = 58, Margin = new Thickness(20, 40, 20, 26), RenderTransformOrigin = new Point(.5, 1) }; Motion.Zoom(root, z); root.Children.Add(Veil.Shade(P, 21)); root.Children.Add(row); if (number) root.Children.Add(pc);
        var tg = new TransformGroup(); tg.Children.Add(new ScaleTransform(1, 1)); tg.Children.Add(new TranslateTransform()); root.RenderTransform = tg; root.Opacity = 0; w.Content = root; var wa = App.Area; w.Left = wa.Left + (wa.Width - w.Width) / 2; w.Top = wa.Bottom - App.BarSpace - w.Height + 14; w.Show(); IsOpen = true;
        Motion.Go(tg.Children[0], ScaleTransform.ScaleXProperty, 1, 600, Motion.Bouncy, 0, .72); Motion.Go(tg.Children[0], ScaleTransform.ScaleYProperty, 1, 560, Motion.Bouncy, 0, .62); Motion.Go(tg.Children[1], TranslateTransform.YProperty, 0, 560, Motion.Soft, 0, 30); Motion.Go(root, UIElement.OpacityProperty, 1, 130, Motion.Out);
        double goal = full ? -8 : (1 - n.Pct / 100.0) * (BH - 10); if (Motion.On) run.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, 90, TimeSpan.FromMilliseconds(on ? 1300 : 2300)) { RepeatBehavior = RepeatBehavior.Forever }); Motion.Go(level, TranslateTransform.YProperty, goal, on || full ? 1500 : 900, on || full ? Motion.Out : Motion.Soft, 160, on || full ? BH : Math.Max(-6, goal - 9));
        var st = (ScaleTransform)sign.RenderTransform; foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Motion.Go(st, p, 1, 720, Motion.Bouncy, full ? 760 : 240, 0);
        Action<double> pulse = d => { Motion.Go(ring, UIElement.OpacityProperty, 0, 900, Motion.Out, d, .8); foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Motion.Go(ring.RenderTransform, p, 1.24, 900, Motion.Out, d, 1); }; if (on) pulse(260); else if (full) pulse(900);
        if (low && Motion.On) sign.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, .2, TimeSpan.FromMilliseconds(380)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(5) });
        if (life == null) { life = new DispatcherTimer(); life.Tick += (x, e) => Close(); } life.Stop(); life.Interval = TimeSpan.FromSeconds(low ? 6 : 3.6); life.Start();
    }
    public void Close()
    {
        if (!IsOpen) return; IsOpen = false; life.Stop(); int my = ++turn; var g = (TransformGroup)root.RenderTransform; Motion.Go(g.Children[0], ScaleTransform.ScaleXProperty, .86, 220, Motion.In); Motion.Go(g.Children[0], ScaleTransform.ScaleYProperty, .8, 220, Motion.In); Motion.Go(g.Children[1], TranslateTransform.YProperty, 24, 220, Motion.In);
        Motion.Go(root, UIElement.OpacityProperty, 0, 200, Motion.In, 20, null, () => { if (my == turn) { w.Hide(); w.Content = null; } });   // al quitar el contenido se detiene el líquido
    }
}
