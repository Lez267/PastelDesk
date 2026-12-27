// Clima por horas y de los próximos días. Se abre desde el widget del clima.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Shape = System.Windows.Shapes.Path;

// Datos de Open-Meteo, con las horas de la ciudad elegida
class Forecast
{
    public class Hour { public DateTime At; public double Temp, Rain; public int Code; public bool Day; }
    public class Day { public DateTime At; public double Max, Min, Rain; public int Code; }
    public double Temp, Feels, Wet, Wind; public int Code; public bool IsDay; public TimeSpan Zone; public DateTime Got = DateTime.Now; public List<Hour> Hours = new List<Hour>(); public List<Day> Days = new List<Day>();
    public DateTime Now { get { return DateTime.UtcNow + Zone; } }
    // La hora en curso y las que siguen, aunque los datos ya tengan un rato
    public List<Hour> Next { get { var n = Now; return Hours.Where(h => h.At > n.AddHours(-1)).Take(25).ToList(); } }
    public const string Query = "&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code,is_day&hourly=temperature_2m,weather_code,precipitation_probability,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&forecast_days=7&forecast_hours=28&timezone=auto";
    static double N(object o) { return o == null ? 0 : Convert.ToDouble(o, CultureInfo.InvariantCulture); }
    static object[] L(Dictionary<string, object> d, string k) { return (object[])d[k]; }
    static DateTime T(object o) { return DateTime.Parse((string)o, CultureInfo.InvariantCulture); }
    public static Forecast Parse(Dictionary<string, object> j)
    {
        var c = (Dictionary<string, object>)j["current"]; var h = (Dictionary<string, object>)j["hourly"]; var d = (Dictionary<string, object>)j["daily"];
        var f = new Forecast { Temp = N(c["temperature_2m"]), Feels = N(c["apparent_temperature"]), Wet = N(c["relative_humidity_2m"]), Wind = N(c["wind_speed_10m"]), Code = (int)N(c["weather_code"]), IsDay = N(c["is_day"]) == 1, Zone = TimeSpan.FromSeconds(N(j["utc_offset_seconds"])) };
        object[] ht = L(h, "time"), hv = L(h, "temperature_2m"), hc = L(h, "weather_code"), hr = L(h, "precipitation_probability"), hd = L(h, "is_day"); for (int i = 0; i < ht.Length; i++) if (hv[i] != null) f.Hours.Add(new Hour { At = T(ht[i]), Temp = N(hv[i]), Code = (int)N(hc[i]), Rain = N(hr[i]), Day = N(hd[i]) == 1 });
        object[] dt = L(d, "time"), dc = L(d, "weather_code"), dx = L(d, "temperature_2m_max"), dn = L(d, "temperature_2m_min"), dr = L(d, "precipitation_probability_max"); for (int i = 0; i < dt.Length; i++) if (dx[i] != null && dn[i] != null) f.Days.Add(new Day { At = T(dt[i]), Max = N(dx[i]), Min = N(dn[i]), Code = (int)N(dc[i]), Rain = N(dr[i]) });
        return f;
    }
}

class ForecastPanel : Pop
{
    const double W = 560, L = 480; static readonly CultureInfo Es = new CultureInfo("es-MX"); static readonly bool H24 = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H"); TextBlock tell; Border shown; readonly List<FrameworkElement> bars = new List<FrameworkElement>(); Canvas plot;
    public ForecastPanel(App a, bool t) : base(a, t) { }
    public string Told { get { return tell == null ? "" : tell.Text; } } public Canvas Plot { get { return plot; } }
    protected override string Title { get { return "Clima"; } }
    protected override Point Origin { get { return new Point(.8, .4); } }
    // Al abrir, la línea se dibuja de izquierda a derecha y las barras crecen
    protected override void Opening() { if (!Motion.On) return; if (shown != null) Motion.Go(shown, FrameworkElement.WidthProperty, L + 16, 900, Motion.Out, 120, 0); int i = 0; foreach (var b in bars) Motion.Go(b.RenderTransform, ScaleTransform.ScaleXProperty, 1, 620, Motion.Out, 160 + 45 * i++, 0); }

    static string Deg(double t) { double r = Math.Round(t); return (r == 0 ? 0 : r).ToString("0", CultureInfo.InvariantCulture) + "°"; }
    static string At(DateTime t) { return H24 ? t.ToString("H:00", CultureInfo.InvariantCulture) : t.ToString("h tt", CultureInfo.InvariantCulture); }
    static string Cap(string s) { return s == "" ? s : char.ToUpper(s[0], Es) + s.Substring(1); }
    static FrameworkElement Sky(int code, bool day, double size, Brush b) { return new Viewbox { Width = size, Height = size, Child = App.WeatherIcon(App.WeatherKind(code, day), b) }; }

    protected override FrameworkElement Body()
    {
        var f = app.Sky; shown = null; plot = null; tell = null; bars.Clear(); string kind = f == null ? "nube" : App.WeatherKind(f.Code, f.IsDay);
        var name = App.L(Config.Get("ciudad", "Clima"), 20, P.Ink, FontWeights.SemiBold); name.MaxWidth = 300; name.TextTrimming = TextTrimming.CharacterEllipsis; var sub = App.L(f == null ? "Sin conexión" : App.WeatherText(kind) + (f.Days.Count > 0 ? ", " + Deg(f.Days[0].Min) + " a " + Deg(f.Days[0].Max) : ""), 13, P.Sub, FontWeights.Normal);
        var top = App.Row(App.Card(48, 48, 16, P.Ter, new Viewbox { Width = 30, Height = 30, Child = App.WeatherIcon(kind, P.InkT) }), App.M(App.Col(name, sub), 14, 0, 0, 0)); top.HorizontalAlignment = HorizontalAlignment.Left;
        var change = Chip("Cambiar ciudad", false, () => app.ChangeCity()); change.Padding = new Thickness(13, 7, 13, 7); change.FontSize = 13; change.VerticalAlignment = VerticalAlignment.Center; change.Margin = new Thickness(0, 0, 5, 0);
        var acts = App.Row(change, App.Btn(34, 0xE711, P.Prim, P.Ink, "Cerrar", Hide)); acts.HorizontalAlignment = HorizontalAlignment.Right; acts.VerticalAlignment = VerticalAlignment.Top; var head = new Grid(); head.Children.Add(top); head.Children.Add(acts);
        if (f == null || f.Hours.Count == 0)
        {
            var say = App.L("No se pudo leer el clima. Revisa tu conexión a internet.", 14, P.Sub, FontWeights.Normal); var again = Chip("Intentar otra vez", true, () => app.LoadSky()); again.HorizontalAlignment = HorizontalAlignment.Left; again.Margin = new Thickness(0, 12, 0, 0);
            return App.M(App.Col(head, App.M(say, 6, 22, 0, 0), App.M(again, 6, 12, 0, 6)), 22, 22, 22, 22);
        }
        var big = App.T(Deg(f.Temp), 52, P.Ink, FontWeights.Light); big.VerticalAlignment = VerticalAlignment.Center; Func<string, string, FrameworkElement> fact = (a, b) => { var c = App.Col(App.L(a, 12.5, P.Sub, FontWeights.Normal), App.M(App.L(b, 15, P.Ink, FontWeights.SemiBold), 0, 2, 0, 0)); c.VerticalAlignment = VerticalAlignment.Center; return App.M(c, 30, 0, 0, 0); };
        var facts = App.Row(fact("Sensación", Deg(f.Feels)), fact("Humedad", Math.Round(f.Wet) + " %"), fact("Viento", Math.Round(f.Wind) + " km/h")); facts.HorizontalAlignment = HorizontalAlignment.Right; facts.Margin = new Thickness(0, 0, 12, 0); big.HorizontalAlignment = HorizontalAlignment.Left; var now = new Grid { Margin = new Thickness(6, 6, 0, 8) }; now.Children.Add(big); now.Children.Add(facts);
        var from = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Clima: Open-Meteo.com (CC BY 4.0)")) { Foreground = P.Sub }; from.Click += (s, e) => App.Open("https://open-meteo.com/"); var foot = App.L("", 12.5, P.Sub, FontWeights.Normal); foot.Inlines.Add(from); foot.Inlines.Add(" · " + AgendaPanel.Clock(f.Got));
        return App.M(App.Col(head, now, Hours(f), Days(f), App.M(foot, 6, 10, 0, 0)), 22, 22, 22, 16);
    }

    // ---------- Por horas ----------
    FrameworkElement Hours(Forecast f)
    {
        var l = f.Next; bool wet = l.Any(h => h.Rain >= 5); Func<Forecast.Hour, string> fall = h => h.Temp <= 1 ? "nieve " : "lluvia "; double lo = l.Min(h => h.Temp), hi = l.Max(h => h.Temp), span = Math.Max(4, hi - lo), mid = (lo + hi) / 2, top = 60, high = 44, rain = 132, tall = wet ? 176 : 138; int n = l.Count; double step = n > 1 ? L / (n - 1) : L;
        Func<int, double> X = i => i * step, Y = i => top + (.5 - (l[i].Temp - mid) / span) * high; var pts = Enumerable.Range(0, n).Select(i => new Point(X(i), Y(i))).ToList(); plot = new Canvas { Width = L, Height = tall, Background = Brushes.Transparent, Margin = new Thickness(8, 10, 8, 0) };
        // La línea va dentro de un marco que se abre al mostrar el panel
        var acc = ((SolidColorBrush)P.Acc).Color; Color a0 = acc, a1 = acc; a0.A = 56; a1.A = 0; var ink = new Canvas { Width = L + 16, Height = tall }; ink.Children.Add(new Shape { Data = Curve(pts, 118), Fill = new LinearGradientBrush(a0, a1, 90) }); ink.Children.Add(new Shape { Data = Curve(pts, 0), Stroke = P.Acc, StrokeThickness = 2.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round }); foreach (FrameworkElement e in ink.Children) Canvas.SetLeft(e, 8);
        shown = new Border { Width = L + 16, Height = tall, ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left, Child = ink, IsHitTestVisible = false }; ink.HorizontalAlignment = HorizontalAlignment.Left; Canvas.SetLeft(shown, -8); plot.Children.Add(shown);
        Action<FrameworkElement, double, double> put = (e, x, y) => { e.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); Canvas.SetLeft(e, Math.Max(-8, Math.Min(L + 8 - e.DesiredSize.Width, x - e.DesiredSize.Width / 2))); Canvas.SetTop(e, y); e.IsHitTestVisible = false; plot.Children.Add(e); };
        for (int i = 0; i < n; i += 3)
        {
            put(Sky(l[i].Code, l[i].Day, 22, P.Ink), X(i), 0); put(App.T(Deg(l[i].Temp), 12.5, P.Ink, FontWeights.SemiBold), X(i), Y(i) - 24);
            put(App.T(i == 0 ? "Ahora" : At(l[i].At), 12, P.Sub, FontWeights.Normal), X(i), tall - 16);
        }
        // La lluvia, en su propia franja: cada barra es la probabilidad de esa hora
        if (wet) for (int i = 0; i < n; i++) { double h = Math.Round(l[i].Rain / 100 * 24); if (h < 1) continue; var b = new Border { Width = Math.Min(10, step - 4), Height = h, CornerRadius = new CornerRadius(Math.Min(3, h), Math.Min(3, h), 0, 0), Background = P.InkT, Opacity = .7 }; put(b, X(i), rain + 20 - h); }
        var dot = new System.Windows.Shapes.Ellipse { Width = 12, Height = 12, Fill = P.Acc, Stroke = P.Prim, StrokeThickness = 2.5, Visibility = Visibility.Collapsed, IsHitTestVisible = false }; var hair = new Border { Width = 1.5, Background = P.Sub, Opacity = .45, Visibility = Visibility.Collapsed, IsHitTestVisible = false }; plot.Children.Insert(0, hair); plot.Children.Add(dot);
        var most = l.OrderByDescending(h => h.Rain).First(); string rest = "Próximas 24 horas, " + (wet ? fall(most) + "hasta " + Math.Round(most.Rain) + " %" : "sin lluvia"); tell = App.L(rest, 13.5, P.Ink, FontWeights.SemiBold); System.Windows.Automation.AutomationProperties.SetName(plot, rest);
        plot.MouseMove += (s, e) => { int i = Math.Max(0, Math.Min(n - 1, (int)Math.Round(e.GetPosition(plot).X / step))); var h = l[i]; tell.Text = (i == 0 ? "Ahora" : (h.At.Date != f.Now.Date ? "Mañana, " : "") + At(h.At)) + " · " + Deg(h.Temp) + " · " + App.WeatherText(App.WeatherKind(h.Code, h.Day)) + (h.Rain >= 1 ? " · " + fall(h) + Math.Round(h.Rain) + " %" : ""); dot.Visibility = hair.Visibility = Visibility.Visible; Canvas.SetLeft(dot, X(i) - 6); Canvas.SetTop(dot, Y(i) - 6); Canvas.SetLeft(hair, X(i) - .75); Canvas.SetTop(hair, 26); hair.Height = tall - 46; };
        plot.MouseLeave += (s, e) => { tell.Text = rest; dot.Visibility = hair.Visibility = Visibility.Collapsed; };
        return new Border { CornerRadius = new CornerRadius(20), Background = P.Prim, Padding = new Thickness(10, 14, 10, 12), Child = App.Col(App.M(tell, 6, 0, 0, 0), plot) };
    }
    // Curva suave que no se pasa de los valores reales
    static Geometry Curve(List<Point> p, double floor)
    {
        int n = p.Count; var g = new StreamGeometry(); var m = new double[n]; var d = new double[Math.Max(1, n - 1)]; for (int i = 0; i < n - 1; i++) d[i] = (p[i + 1].Y - p[i].Y) / (p[i + 1].X - p[i].X);
        for (int i = 0; i < n; i++) m[i] = i == 0 ? d[0] : i == n - 1 ? d[n - 2] : d[i - 1] * d[i] <= 0 ? 0 : 2 * d[i - 1] * d[i] / (d[i - 1] + d[i]);
        using (var c = g.Open())
        {
            if (floor > 0) { c.BeginFigure(new Point(p[0].X, floor), true, true); c.LineTo(p[0], false, false); } else c.BeginFigure(p[0], false, false);
            for (int i = 0; i < n - 1; i++) { double h = (p[i + 1].X - p[i].X) / 3; c.BezierTo(new Point(p[i].X + h, p[i].Y + m[i] * h), new Point(p[i + 1].X - h, p[i + 1].Y - m[i + 1] * h), p[i + 1], true, true); }
            if (floor > 0) c.LineTo(new Point(p[n - 1].X, floor), false, false);
        }
        g.Freeze(); return g;
    }

    // ---------- Próximos días ----------
    FrameworkElement Days(Forecast f)
    {
        const double Track = 176; var today = f.Now.Date; var l = f.Days.Where(d => d.At.Date >= today).ToList(); int fit = (int)Math.Floor(((App.Area.Height - App.BarSpace) / Z - 474) / 38); l = l.Take(Math.Max(3, Math.Min(7, fit))).ToList(); if (l.Count == 0) return new StackPanel();
        double lo = l.Min(d => d.Min), hi = l.Max(d => d.Max), span = Math.Max(1, hi - lo); var c = new StackPanel { Margin = new Thickness(6, 10, 6, 0) };
        foreach (var d in l)
        {
            int k = (d.At.Date - today).Days; var g = new Grid { Height = 38 }; Action<FrameworkElement, double, bool> put = (e, x, right) => { e.HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left; e.VerticalAlignment = VerticalAlignment.Center; e.Margin = right ? new Thickness(0, 0, x, 0) : new Thickness(x, 0, 0, 0); g.Children.Add(e); };
            put(App.L(k == 0 ? "Hoy" : k == 1 ? "Mañana" : Cap(d.At.ToString("dddd d", Es)), 14, P.Ink, FontWeights.SemiBold), 0, false); var sky = Sky(d.Code, true, 24, P.Ink); sky.ToolTip = App.WeatherText(App.WeatherKind(d.Code, true)); put(sky, 122, false);
            if (d.Rain >= 10) { var r = App.Row(Glyph.Drop(13, P.Sub), App.M(App.T(Math.Round(d.Rain) + " %", 12.5, P.Sub, FontWeights.Normal), 4, 0, 0, 0)); r.ToolTip = "Probabilidad de lluvia"; put(r, 160, false); }
            var bar = new Border { Width = Math.Max(10, (d.Max - d.Min) / span * Track), Height = 8, CornerRadius = new CornerRadius(4), Background = P.Acc, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(Math.Min(Track - 10, (d.Min - lo) / span * Track), 0, 0, 0), RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = new Point(0, .5) }; bars.Add(bar);
            var road = new Grid { Width = Track, Height = 8 }; road.Children.Add(new Border { CornerRadius = new CornerRadius(4), Background = P.Prim }); road.Children.Add(bar); put(road, 44, true);
            put(App.T(Deg(d.Max), 14, P.Ink, FontWeights.SemiBold), 0, true); put(App.T(Deg(d.Min), 14, P.Sub, FontWeights.Normal), 44 + Track + 12, true); c.Children.Add(g);
        }
        return c;
    }
    protected override void Place() { var wa = App.Area; w.Width = W * Z + Shadow * 2; w.SizeToContent = SizeToContent.Height; w.Left = test ? -20000 : wa.Left + (wa.Width - w.Width) / 2; w.Top = wa.Top + Math.Max(-Shadow + 4, (wa.Height - App.BarSpace - w.ActualHeight) / 2); }
}