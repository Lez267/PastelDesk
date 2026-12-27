// Elegir la ciudad del clima, e iconos propios de la barra.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Shape = System.Windows.Shapes.Path;

class CityPanel : Pop
{
    const double W = 440; TextBox q; TextBlock hint, note; StackPanel list; DispatcherTimer wait; int round; List<Dictionary<string, object>> found = new List<Dictionary<string, object>>();
    public CityPanel(App a, bool t) : base(a, t) { }
    public TextBox Query { get { return q; } } public int Results { get { return found.Count; } } public string Note { get { return note.Text; } }
    protected override string Title { get { return "Ciudad para el clima"; } }
    protected override Point Origin { get { return new Point(.5, .4); } }
    protected override void Hook() { w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter && q.IsKeyboardFocused && found.Count > 0) { Pick(found[0]); e.Handled = true; } else if (e.Key == Key.Down && q.IsKeyboardFocused && list.Children.Count > 0) { ((UIElement)list.Children[0]).Focus(); e.Handled = true; } }; }
    protected override void Opening() { q.Text = ""; found.Clear(); Fill(); }
    protected override void Opened() { q.Focus(); Keyboard.Focus(q); }

    protected override FrameworkElement Body()
    {
        string text = q == null ? "" : q.Text, now = Config.Get("ciudad", "");
        var top = App.Row(App.Card(48, 48, 16, P.Ter, Glyph.Pin(26, P.InkT)), App.M(App.Col(App.L("Tu ciudad", 20, P.Ink, FontWeights.SemiBold), App.L(now == "" ? "Para mostrar el clima en tu escritorio" : "Ahora: " + now, 13, P.Sub, FontWeights.Normal)), 14, 0, 0, 0)); top.HorizontalAlignment = HorizontalAlignment.Left;
        var x = App.Btn(36, 0xE711, P.Prim, P.Ink, "Cerrar", Hide); x.HorizontalAlignment = HorizontalAlignment.Right; x.VerticalAlignment = VerticalAlignment.Top; var head = new Grid(); head.Children.Add(top); head.Children.Add(x);
        q = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = P.Ink, CaretBrush = P.Ink, FontSize = 17, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null, MaxLength = 60 }; System.Windows.Automation.AutomationProperties.SetName(q, "Buscar ciudad");
        hint = new TextBlock { Text = "Escribe el nombre", FontSize = 17, Foreground = P.Sub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0), IsHitTestVisible = false }; var box = new Grid(); box.Children.Add(hint); box.Children.Add(q);
        var lens = App.M(App.Icon(0xE721, 18, P.Ink), 18, 0, 14, 0); DockPanel.SetDock(lens, Dock.Left); var line = new DockPanel(); line.Children.Add(lens); line.Children.Add(box); var search = new Border { Height = 54, CornerRadius = new CornerRadius(18), Background = P.Prim, Child = line, Margin = new Thickness(0, 18, 0, 8) };
        list = new StackPanel(); note = App.L("", 13, P.Sub, FontWeights.Normal); note.TextWrapping = TextWrapping.Wrap; q.TextChanged += (s, e) => Typed(); Fill(); q.Text = text; return App.M(App.Col(head, search, list, App.M(note, 6, 8, 6, 0)), 22, 22, 22, 18);
    }
    void Typed()
    {
        hint.Visibility = q.Text == "" ? Visibility.Visible : Visibility.Collapsed; if (wait == null) { wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(320) }; wait.Tick += (s, e) => { wait.Stop(); Find(); }; }
        wait.Stop(); round++; if (q.Text.Trim().Length < 2) { found.Clear(); Fill(); } else wait.Start();
    }
    async void Find()
    {
        int my = ++round; string t = q.Text.Trim(), err = null; var l = new List<Dictionary<string, object>>();
        try { var j = await App.Json("https://geocoding-api.open-meteo.com/v1/search?count=5&language=es&name=" + Uri.EscapeDataString(t)); object r; if (j.TryGetValue("results", out r)) l = ((object[])r).Cast<Dictionary<string, object>>().ToList(); } catch (Exception) { err = "No se pudo buscar. Revisa tu conexión a internet."; }
        if (my != round) return; l = l.GroupBy(c => Get(c, "name") + "|" + Get(c, "admin1") + "|" + Get(c, "country")).Select(g => g.First()).ToList(); found = l; Fill(err ?? (l.Count == 0 ? "No encontré esa ciudad. Revisa cómo está escrita." : null));
    }
    static string Get(Dictionary<string, object> c, string k) { object o; return c.TryGetValue(k, out o) && o != null ? Convert.ToString(o, CultureInfo.InvariantCulture) : ""; }
    void Fill(string say = null)
    {
        list.Children.Clear(); int i = 0;
        foreach (var c0 in found)
        {
            var c = c0; string where = string.Join(", ", new[] { Get(c, "admin1"), Get(c, "country") }.Where(s => s != "").Distinct().ToArray()); var tx = App.Col(App.L(Get(c, "name"), 15, P.Ink, FontWeights.SemiBold), App.L(where, 12.5, P.Sub, FontWeights.Normal)); tx.VerticalAlignment = VerticalAlignment.Center;
            var pin = Glyph.Pin(20, P.Sub); var b = new Button { Style = Res("Tile"), Height = 56, Content = App.Row(App.M(pin, 18, 0, 16, 0), tx) }; System.Windows.Automation.AutomationProperties.SetName(b, Get(c, "name") + ", " + where); b.Click += (s, e) => Pick(c); list.Children.Add(b); Motion.Go(b, UIElement.OpacityProperty, 1, 240, Motion.Out, i * 40, 0); Motion.Go(Motion.Move(b), TranslateTransform.YProperty, 0, 420, Motion.Soft, i++ * 40, 12);
        }
        note.Inlines.Clear(); if (say != null) note.Inlines.Add(say + "\n"); var from = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Clima: Open-Meteo.com (CC BY 4.0)")) { Foreground = P.Sub }; from.Click += (s, e) => App.Open("https://open-meteo.com/"); note.Inlines.Add(from); if (IsOpen) { w.UpdateLayout(); Place(); }
    }
    void Pick(Dictionary<string, object> c) { Hide(); app.SetCity(Get(c, "name"), Get(c, "latitude"), Get(c, "longitude")); }
    protected override void Place() { var wa = App.Area; w.Width = W * Z + Shadow * 2; w.SizeToContent = SizeToContent.Height; w.Left = test ? -20000 : wa.Left + (wa.Width - w.Width) / 2; w.Top = wa.Top + Math.Max(0, wa.Height * .2 - Shadow); }
}

// Dibujos de trazo grueso y redondeado: se ven nítidos aunque la pantalla tenga poca resolución
static class Glyph
{
    static FrameworkElement Draw(double size, Brush b, string line, string fill, double thick)
    {
        var c = new Canvas { Width = 24, Height = 24 };
        if (fill != null) c.Children.Add(new Shape { Data = Geometry.Parse(fill), Fill = b, Stroke = b, StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round });
        if (line != null) c.Children.Add(new Shape { Data = Geometry.Parse(line), Stroke = b, StrokeThickness = thick, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
        return new Viewbox { Width = size, Height = size, Child = c, VerticalAlignment = VerticalAlignment.Center };
    }
    const double Side = 17.6, Thin = 1.95;   // trazo de casi 2 píxeles a 125 %: delgado, pero sin verse borroso
    const string Waves = "M3,9.6 A12.8,12.8 0 0 1 21,9.6 M6.4,13.3 A8,8 0 0 1 17.6,13.3";
    public static FrameworkElement Net(string kind, Brush b)
    {
        if (kind == "cable") return Draw(Side, b, "M12,8.6 V15.4 M5.6,15.4 V12 H18.4 V15.4 M9.2,3 H14.8 V8.6 H9.2 Z M3,15.4 H8.2 V20.6 H3 Z M15.8,15.4 H21 V20.6 H15.8 Z".Replace("V15.4 M5.6","V12 M5.6"), null, Thin);
        return kind == "wifi" ? Draw(Side, b, Waves, "M12,16.8 A1.1,1.1 0 1 1 11.9,16.8 Z", Thin) : Draw(Side, b, "M4.5,4 L19.5,20 M3,9.6 A12.8,12.8 0 0 1 6.4,7.2 M12,6.2 A12.8,12.8 0 0 1 21,9.6", "M12,16.8 A1.1,1.1 0 1 1 11.9,16.8 Z", Thin);
    }
    public static FrameworkElement Volume(int level, Brush b) { string box = "M2.8,9.4 H6.6 L11.6,5 V19 L6.6,14.6 H2.8 Z "; return Draw(Side, b, box + (level == 0 ? "M16.6,9.6 L21.2,14.4 M21.2,9.6 L16.6,14.4" : level == 1 ? "M16.2,9.6 A4,4 0 0 1 16.2,14.4" : "M16.2,9.6 A4,4 0 0 1 16.2,14.4 M18.6,6.4 A8,8 0 0 1 18.6,17.6"), null, Thin); }
    public static FrameworkElement Drop(double size, Brush b) { return Draw(size, b, null, "M12,3.4 C15.8,8.4 18,11.4 18,14.6 A6,6 0 0 1 6,14.6 C6,11.4 8.2,8.4 12,3.4 Z", 0); }
    public static FrameworkElement Pin(double size, Brush b) { return Draw(size, b, "M12,21 C7.2,15.8 5.2,12.8 5.2,9.6 A6.8,6.8 0 0 1 18.8,9.6 C18.8,12.8 16.8,15.8 12,21 Z", "M12,8 A1.7,1.7 0 1 1 11.9,8 Z", 2.1); }
}
