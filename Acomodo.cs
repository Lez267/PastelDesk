// Acomodo de los widgets: cada uno se mueve por separado, se quita o se vuelve a poner.
// Al soltarlo cae siempre alineado con los demás o con la orilla, con la misma separación, sin encimarse ni salirse.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF = System.Windows.Forms;

// Contenedores que no recortan: con algunos tamaños WPF redondea y rebanaba las orillas de lo que crece al pasar el mouse
class Stack : StackPanel { protected override Geometry GetLayoutClip(Size s) { return ClipToBounds ? base.GetLayoutClip(s) : null; } }
class Open : Grid { protected override Geometry GetLayoutClip(Size s) { return ClipToBounds ? base.GetLayoutClip(s) : null; } }
class Board : Panel
{
    public readonly Dictionary<UIElement, Point> At = new Dictionary<UIElement, Point>();
    public void Put(UIElement e, double x, double y) { At[e] = new Point(x, y); Children.Add(e); }
    protected override Size MeasureOverride(Size a) { double w = 0, h = 0; foreach (UIElement e in Children) { e.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); var p = At[e]; w = Math.Max(w, p.X + e.DesiredSize.Width); h = Math.Max(h, p.Y + e.DesiredSize.Height); } return new Size(w, h); }
    protected override Size ArrangeOverride(Size s) { foreach (UIElement e in Children) e.Arrange(new Rect(At[e], e.DesiredSize)); return s; }
    protected override Geometry GetLayoutClip(Size s) { return null; }
}

class Spot { public string Key, Name; public double W, H, X, Y; }

static class Layouts
{
    public const double Gap = 12, Edge = 24, Wide = 420, Tall = 708;
    // Tamaño de cada uno y su lugar de fábrica
    public static readonly Spot[] All = { new Spot { Key = "reloj", Name = "Reloj", W = 420, H = 164 }, new Spot { Key = "clima", Name = "Clima", W = 204, H = 156, Y = 176 }, new Spot { Key = "pc", Name = "Tu PC", W = 204, H = 156, X = 216, Y = 176 }, new Spot { Key = "calendario", Name = "Calendario", W = 256, H = 240, Y = 344 }, new Spot { Key = "proximos", Name = "Próximos", W = 152, H = 240, X = 268, Y = 344 }, new Spot { Key = "musica", Name = "Música", W = 420, H = 112, Y = 596 } };
    public static bool Custom { get { return Config.Get("acomodo", "") != ""; } }
    public static Dictionary<string, Point> Factory() { return All.ToDictionary(s => s.Key, s => new Point(s.X, s.Y)); }
    // Lugares guardados; los que faltan están quitados
    public static Dictionary<string, Point> Read()
    {
        var o = new Dictionary<string, Point>(); foreach (var p in Config.Get("acomodo", "").Split(';')) { var a = p.Split(':', ','); double x, y; if (a.Length == 3 && All.Any(s => s.Key == a[0]) && double.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) && double.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) o[a[0]] = new Point(x, y); } return o;
    }
    public static string Text(Dictionary<string, Point> d) { return d.Count == 0 ? "nada" : string.Join(";", d.Select(k => k.Key + ":" + Math.Round(k.Value.X, 2).ToString(CultureInfo.InvariantCulture) + "," + Math.Round(k.Value.Y, 2).ToString(CultureInfo.InvariantCulture)).ToArray()); }

    // Pantalla donde está un punto, sin el espacio de la barra
    public static Rect Screen(Point p)
    {
        double k = WF.Screen.PrimaryScreen.Bounds.Width / SystemParameters.PrimaryScreenWidth; foreach (var s in WF.Screen.AllScreens) { var b = s.WorkingArea; var r = new Rect(b.X / k, b.Y / k, b.Width / k, b.Height / k); if (!s.Primary && r.Contains(p)) return r; }
        var a = App.Area; return new Rect(a.X, a.Y, a.Width, Math.Max(100, a.Height - App.BarSpace));
    }
    static bool Fits(Rect r, List<Rect> others, Rect area, double gap)
    {
        if (r.Left < area.Left - .5 || r.Top < area.Top - .5 || r.Right > area.Right + .5 || r.Bottom > area.Bottom + .5) return false;
        foreach (var o in others)
        {
            double dx = Math.Max(o.Left - r.Right, r.Left - o.Right), dy = Math.Max(o.Top - r.Bottom, r.Top - o.Bottom); if (dx < gap - .6 && dy < gap - .6) return false;
            // Vecinos: o quedan a la separación de siempre o claramente aparte; nada de quedar casi alineados
            if (dy < gap - .6 && dx > gap + .6 && dx < gap * 2.6) return false; if (dx < gap - .6 && dy > gap + .6 && dy < gap * 2.6) return false;
            if (Math.Abs(dy - gap) < .7 && dx < 0 && Near(r.Left, o.Left, gap) && Near(r.Right, o.Right, gap)) return false; if (Math.Abs(dx - gap) < .7 && dy < 0 && Near(r.Top, o.Top, gap) && (Near(r.Bottom, o.Bottom, gap) || Math.Abs(r.Height - o.Height) < gap)) return false;
        }
        return true;
    }
    static bool Near(double a, double b, double gap) { double d = Math.Abs(a - b); return d > .7 && d < gap; }
    static IEnumerable<KeyValuePair<double, double>> Lines(double from, double to, double size, double gap, double step, IEnumerable<KeyValuePair<double, double>> others)
    {
        yield return new KeyValuePair<double, double>(from, 0); yield return new KeyValuePair<double, double>(to - size, 0); yield return new KeyValuePair<double, double>((from + to - size) / 2, gap);
        foreach (var o in others) { yield return new KeyValuePair<double, double>(o.Key, 0); yield return new KeyValuePair<double, double>(o.Value - size, 0); yield return new KeyValuePair<double, double>(o.Value + gap, 0); yield return new KeyValuePair<double, double>(o.Key - gap - size, 0); }
        for (double v = from + step; v < to - size; v += step) yield return new KeyValuePair<double, double>(v, gap * 1.5);   // líneas de la cuadrícula, para los lugares vacíos
    }
    static List<Rect> Spots(Rect want, List<Rect> others, Rect area, double sc, Func<Rect, double> cost, int most)
    {
        double gap = Gap * sc; var xs = Lines(area.Left, area.Right, want.Width, gap, 108 * sc, others.Select(o => new KeyValuePair<double, double>(o.Left, o.Right))).ToList(); var ys = Lines(area.Top, area.Bottom, want.Height, gap, 84 * sc, others.Select(o => new KeyValuePair<double, double>(o.Top, o.Bottom))).ToList();
        return xs.SelectMany(x => ys.Select(y => new { r = new Rect(x.Key, y.Key, want.Width, want.Height), extra = x.Value + y.Value })).Select(c => new { c.r, d = cost(c.r) + c.extra }).Where(c => !double.IsInfinity(c.d)).OrderBy(c => c.d).Where(c => Fits(c.r, others, area, gap)).Take(most).Select(c => c.r).ToList();
    }
    // El lugar bueno más cercano, o null si no cabe
    public static Rect? Snap(Rect want, IEnumerable<Rect> others, Rect screen, double sc)
    {
        var area = Inner(screen, sc); var l = Spots(want, others.ToList(), area, sc, r => (r.TopLeft - want.TopLeft).Length, 1); return l.Count > 0 ? (Rect?)l[0] : null;
    }
    // Con las flechas: el siguiente lugar bueno hacia ese lado
    public static Rect? Step(Rect now, IEnumerable<Rect> others, Rect screen, double sc, int dx, int dy)
    {
        var l = Spots(now, others.ToList(), Inner(screen, sc), sc, r => { double a = dx != 0 ? (r.X - now.X) * dx : (r.Y - now.Y) * dy, b = Math.Abs(dx != 0 ? r.Y - now.Y : r.X - now.X); return a > 2 ? a + b * 3 : double.PositiveInfinity; }, 1); return l.Count > 0 ? (Rect?)l[0] : null;
    }
    public static bool Valid(Rect r, IEnumerable<Rect> others, Rect screen, double sc) { return Fits(r, others.ToList(), Inner(screen, sc), Gap * sc); }
    static Rect Inner(Rect s, double sc) { double e = Edge * Math.Min(1, sc); return new Rect(s.X + e, s.Y + e, Math.Max(10, s.Width - 2 * e), Math.Max(10, s.Height - 2 * e)); }

    // Lugares en pantalla del acomodo guardado. Si cambió la pantalla o el tamaño, cada uno se mueve lo menos posible; null si no caben
    public static Dictionary<string, Rect> Settle(Dictionary<string, Point> units, Point origin, double sc)
    {
        var screen = Screen(origin); var o = new Dictionary<string, Rect>(); foreach (var k in units.OrderBy(u => u.Value.Y).ThenBy(u => u.Value.X)) { var s = All.First(a => a.Key == k.Key); var r = new Rect(origin.X + k.Value.X * sc, origin.Y + k.Value.Y * sc, s.W * sc, s.H * sc); if (!Valid(r, o.Values, screen, sc)) { var n = Snap(r, o.Values, screen, sc); if (n == null) return null; r = n.Value; } o[k.Key] = r; } return o;
    }
}

// Pantalla para acomodar
class Arrange
{
    readonly App app; Window w; Canvas area; Border ghost; StackPanel chips; TextBlock hint; Rect screen; double sc; Palette P; readonly Dictionary<string, Rect> at = new Dictionary<string, Rect>(); readonly Dictionary<string, Grid> view = new Dictionary<string, Grid>(); Func<string, BitmapSource> photo; bool factory; int front = 1; Action<Dictionary<string, Rect>> done;
    public Arrange(App a) { app = a; }
    public bool IsOpen { get { return w != null; } } public Window Win { get { return w; } } public Dictionary<string, Rect> Rects { get { return at; } }
    internal static Func<MouseEventArgs, IInputElement, Point> Pos = (e, r) => e.GetPosition(r);
    const string Hint = "Arrastra un widget para moverlo.";

    public void Show(Rect where, double scale, Dictionary<string, Rect> now, bool isFactory, Func<string, BitmapSource> pic, BitmapSource wall, Action<Dictionary<string, Rect>> save, bool test = false)
    {
        if (w != null) { w.Activate(); return; } P = app.Colors; screen = where; sc = scale; photo = pic; done = save; factory = isFactory; at.Clear(); view.Clear(); double tall = where.Height + (where.Bottom < SystemParameters.PrimaryScreenHeight && where.Top >= 0 ? App.BarSpace : 0);
        w = new Window { Title = "Acomodar widgets", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Background = P.Surf, FontFamily = App.Ui, Left = test ? -20000 : where.X, Top = where.Y, Width = where.Width, Height = tall, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = !test, UseLayoutRounding = true };
        var g = new Grid(); if (wall != null) g.Children.Add(new Image { Source = wall, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }); g.Children.Add(new Border { Background = Brushes.Black, Opacity = .34 });
        area = new Canvas(); g.Children.Add(area); ghost = new Border { CornerRadius = new CornerRadius(24 * sc), BorderBrush = Brushes.White, BorderThickness = new Thickness(2), Background = new SolidColorBrush(Color.FromArgb(56, 255, 255, 255)), Opacity = 0, IsHitTestVisible = false, RenderTransform = new TranslateTransform() }; area.Children.Add(ghost);
        hint = App.L(Hint, 14, P.Ink, FontWeights.SemiBold); chips = new Stack { Orientation = Orientation.Horizontal }; var tools = App.Row(App.M(hint, 10, 0, 14, 0), chips, Chip("Acomodo original", false, Reset), Chip("Cancelar", false, () => Close()), Chip("Listo", true, Save));
        g.Children.Add(new Border { CornerRadius = new CornerRadius(24), Background = P.Surf, Padding = new Thickness(12, 10, 12, 10), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 12), Child = tools }); w.Content = g;
        foreach (var k in now) Add(k.Key, k.Value, false); Chips(); w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } }; w.Closed += (s, e) => { w = null; };
        if (Motion.On && !test) { g.Opacity = 0; w.ContentRendered += (s, e) => Motion.Go(g, UIElement.OpacityProperty, 1, 180, Motion.Out, 0, 0); } w.Show(); if (!test) w.Activate();
    }
    Button Chip(string t, bool on, Action a) { var b = new Button { Content = t, Style = (Style)Application.Current.FindResource("Main"), Padding = new Thickness(16, 10, 16, 10), FontSize = 13.5, Margin = new Thickness(8, 0, 0, 0), Background = on ? P.Acc : P.TerMid, Foreground = on ? P.OnAcc : P.InkT }; b.Click += (s, e) => a(); return b; }
    void Chips() { chips.Children.Clear(); foreach (var s0 in Layouts.All.Where(x => !at.ContainsKey(x.Key))) { var s = s0; var b = Chip("+ " + s.Name, false, () => Restore(s.Key)); b.Background = P.Prim; b.Foreground = P.Ink; System.Windows.Automation.AutomationProperties.SetName(b, "Poner " + s.Name); chips.Children.Add(b); } }
    IEnumerable<Rect> Others(string key) { return at.Where(k => k.Key != key).Select(k => k.Value); }

    void Add(string key, Rect r, bool pop)
    {
        var spec = Layouts.All.First(s => s.Key == key); var c = new Open { Width = r.Width, Height = r.Height, Cursor = Cursors.SizeAll, Focusable = true, FocusVisualStyle = null, Background = Brushes.Transparent }; System.Windows.Automation.AutomationProperties.SetName(c, spec.Name);
        var im = new Image { Source = photo(key), Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); c.Children.Add(im); var line = new Border { CornerRadius = new CornerRadius(24 * sc), BorderBrush = Brushes.White, BorderThickness = new Thickness(2), Margin = new Thickness(-4), Opacity = 0, IsHitTestVisible = false }; c.Children.Add(line);
        var x = App.Clickable(new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(10), Background = P.Surf, BorderBrush = P.TerMid, BorderThickness = new Thickness(1.5), Child = App.Icon(0xE711, 10, P.Ink), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -9, -9, 0) }, "Quitar " + spec.Name, () => Remove(key), 1.12); c.Children.Add(x);
        c.GotKeyboardFocus += (s, e) => line.Opacity = 1; c.LostKeyboardFocus += (s, e) => line.Opacity = 0; c.RenderTransformOrigin = new Point(.5, .5); view[key] = c; at[key] = r; area.Children.Add(c); Put(c, r);
        bool down = false, moved = false; Point grab = new Point(); Rect from = r; Rect? goal = null; string swap = null;
        c.MouseLeftButtonDown += (s, e) => { c.Focus(); down = true; moved = false; grab = Pos(e, c); from = at[key]; goal = null; swap = null; Panel.SetZIndex(c, ++front); c.CaptureMouse(); e.Handled = true; };
        c.MouseMove += (s, e) =>
        {
            if (!down) return; var p = Pos(e, area); var want = new Rect(screen.X + p.X - grab.X, screen.Y + p.Y - grab.Y, from.Width, from.Height); if (!moved && (want.TopLeft - from.TopLeft).Length < 4) return;
            if (!moved) { moved = true; hint.Text = Hint; Stop(c); Motion.Go(ghost, UIElement.OpacityProperty, 1, 140); } Canvas.SetLeft(c, want.X - screen.X); Canvas.SetTop(c, want.Y - screen.Y); Rect? was = goal; goal = Target(key, from, want, new Point(screen.X + p.X, screen.Y + p.Y), out swap); if (goal.HasValue && goal != was) Ghost(goal.Value, was.HasValue);
        };
        Action drop = () => { if (!down) return; down = false; if (!moved) return; var to = goal ?? from; if (swap != null) { Set(swap, from); } Motion.Go(ghost, UIElement.OpacityProperty, 0, 200); Set(key, to); };
        c.MouseLeftButtonUp += (s, e) => { c.ReleaseMouseCapture(); drop(); }; c.LostMouseCapture += (s, e) => drop();
        c.KeyDown += (s, e) =>
        {
            if (e.Key == Key.Delete) { Remove(key); e.Handled = true; return; } int dx = e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 : 0, dy = e.Key == Key.Up ? -1 : e.Key == Key.Down ? 1 : 0; if (dx == 0 && dy == 0) return; e.Handled = true; var to = Layouts.Step(at[key], Others(key), screen, sc, dx, dy); if (to.HasValue) { Panel.SetZIndex(c, ++front); Set(key, to.Value); }
        };
        if (pop && Motion.On) { var st = new ScaleTransform(1, 1); c.RenderTransform = st; Motion.Go(st, ScaleTransform.ScaleXProperty, 1, 480, Motion.Bouncy, 0, .7); Motion.Go(st, ScaleTransform.ScaleYProperty, 1, 480, Motion.Bouncy, 0, .7); Motion.Go(c, UIElement.OpacityProperty, 1, 160, Motion.Out, 0, 0); }
    }
    // Sobre otro del mismo tamaño se intercambian; si no, el lugar libre más cercano
    public Rect? Target(string key, Rect from, Rect want, Point mouse, out string swap)
    {
        swap = null; foreach (var o in at) if (o.Key != key && o.Value.Contains(mouse) && Math.Abs(o.Value.Width - from.Width) < 1 && Math.Abs(o.Value.Height - from.Height) < 1) { swap = o.Key; return o.Value; } return Layouts.Snap(want, Others(key), screen, sc);
    }
    static void Stop(FrameworkElement c) { double x = Canvas.GetLeft(c), y = Canvas.GetTop(c); c.BeginAnimation(Canvas.LeftProperty, null); c.BeginAnimation(Canvas.TopProperty, null); Canvas.SetLeft(c, x); Canvas.SetTop(c, y); }
    void Put(FrameworkElement c, Rect r) { c.BeginAnimation(Canvas.LeftProperty, null); c.BeginAnimation(Canvas.TopProperty, null); Canvas.SetLeft(c, r.X - screen.X); Canvas.SetTop(c, r.Y - screen.Y); }
    public void Set(string key, Rect r) { if (at[key] != r) factory = false; at[key] = r; var c = view[key]; if (!Motion.On) { Put(c, r); return; } Motion.Go(c, Canvas.LeftProperty, r.X - screen.X, 420, Motion.Soft); Motion.Go(c, Canvas.TopProperty, r.Y - screen.Y, 420, Motion.Soft); }
    void Ghost(Rect r, bool slide) { var t = (TranslateTransform)ghost.RenderTransform; ghost.Width = r.Width; ghost.Height = r.Height; double x = r.X - screen.X, y = r.Y - screen.Y; Motion.Go(t, TranslateTransform.XProperty, x, slide ? 200 : 1, Motion.Out); Motion.Go(t, TranslateTransform.YProperty, y, slide ? 200 : 1, Motion.Out); }
    public void Remove(string key) { var c = view[key]; view.Remove(key); at.Remove(key); factory = false; c.IsHitTestVisible = false; Motion.Go(c, UIElement.OpacityProperty, 0, 160, Motion.In, 0, null, () => area.Children.Remove(c)); Chips(); }
    public bool Restore(string key)
    {
        var s = Layouts.All.First(a => a.Key == key); var d = Default(); var r = Layouts.Snap(d[key], at.Values, screen, sc); if (r == null) { hint.Text = "No cabe. Quita o mueve otro primero."; return false; } factory = false; hint.Text = Hint; Add(key, r.Value, true); Panel.SetZIndex(view[key], ++front); Chips(); return true;
    }
    Dictionary<string, Rect> Default() { var o = App.Home(screen, sc); return Layouts.All.ToDictionary(s => s.Key, s => new Rect(o.X + s.X * sc, o.Y + s.Y * sc, s.W * sc, s.H * sc)); }
    public void Reset() { hint.Text = Hint; foreach (var k in Default()) if (at.ContainsKey(k.Key)) Set(k.Key, k.Value); else Add(k.Key, k.Value, true); Chips(); factory = true; }
    public void Save() { done(factory ? null : new Dictionary<string, Rect>(at)); Close(); }
    public void Close() { if (w != null) w.Close(); }
}
