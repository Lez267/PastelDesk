// Panel rápido: botones en dos páginas, brillo y volumen. Sonido, Wi-Fi y Bluetooth abren su propia página dentro del mismo panel.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Radios = global::Windows.Devices.Radios;
using RS = global::Windows.Devices.Radios.RadioState;

class QuickPanel : Pop
{
    const double W = 388, Rows = 164, Step = 176, Dots = 18;
    Border mediaBox, art, wifi, blue, dark, plane, spot, power; Grid artHost, host; TextBlock title, artist, play, vIcon, vPct, bPct, bat; Slider vol, bri; FrameworkElement briRow, home; bool syncing; ImageSource shown; string shownApp; bool artInit; int brightness = -2;
    readonly List<Radios.Radio> radios = new List<Radios.Radio>(); QuickPage page; string wifiName = "", blueName = ""; bool? spotOn; DispatcherTimer beat; int beats;
    public QuickPanel(App a, bool t) : base(a, t) { }
    protected override string Title { get { return "Panel rápido de PastelDesk"; } }
    protected override Point Origin { get { return new Point(.8, 1); } }
    protected override IEnumerable<FrameworkElement> Parts() { var c = ((StackPanel)home).Children.OfType<FrameworkElement>().ToList(); return c.Take(1).Concat(tiles[0].Children.OfType<FrameworkElement>()).Concat(c.Skip(2)); }
    readonly UniformGrid[] tiles = new UniformGrid[2]; public UIElement DarkTile { get { return page == null && at == 0 ? dark : null; } }
    public Slider Volume { get { return vol; } } public int Brightness { get { return brightness; } } public QuickPage Page { get { return page; } } public int TilePage { get { return at; } }
    Radios.Radio Find(Radios.RadioKind k) { return radios.FirstOrDefault(r => r.Kind == k); }
    bool IsOn(Radios.RadioKind k) { var r = Find(k); return r != null && r.State == RS.On; }
    public string RadioState { get { return "Wi-Fi " + (Find(Radios.RadioKind.WiFi) == null ? "no encontrado" : Find(Radios.RadioKind.WiFi).State.ToString()) + ", Bluetooth " + (Find(Radios.RadioKind.Bluetooth) == null ? "no encontrado" : Find(Radios.RadioKind.Bluetooth).State.ToString()); } }
    protected override void Hook() { w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && page != null) { Back(); e.Handled = true; } }; }

    protected override FrameworkElement Body()
    {
        // Música
        artHost = new Grid(); art = App.Card(52, 52, 14, P.Prim, artHost); artInit = false; title = App.L("", 14, P.Ink, FontWeights.SemiBold); artist = App.L("", 12, P.Sub, FontWeights.Normal); play = App.Icon(0xE768, 17, P.OnAcc);
        var info = App.Col(title, artist); info.Width = Wide; info.VerticalAlignment = VerticalAlignment.Center;
        mediaBox = new Border { Height = 60, Margin = new Thickness(0, 0, 0, 14), Child = App.Row(art, App.M(info, 12, 0, 8, 0), app.MediaButtons(play)), Visibility = Visibility.Collapsed };
        // Botones
        wifi = Toggle(0xE701, "Wi-Fi", "Prender o apagar el Wi-Fi", () => Flip(Radios.RadioKind.WiFi, "ms-settings:network-wifi"), "Ver las redes Wi-Fi", () => Open(new WifiPage())); blue = Toggle(0xE702, "Bluetooth", "Prender o apagar el Bluetooth", () => Flip(Radios.RadioKind.Bluetooth, "ms-settings:bluetooth"), "Ver los aparatos Bluetooth", () => Open(new BluePage()));
        plane = Toggle(0xE709, "Modo avión", null, Plane); dark = Toggle(0xE708, "Modo oscuro", null, app.ToggleDark); spot = Toggle(0xE88A, "Zona móvil", "Compartir el internet de esta PC", Spot);
        power = Toggle(0xE867, App.HasBattery ? "Batería" : "Energía", "Ver la batería y el ahorro de energía", () => Open(new PowerPage()), "Ver la batería y el ahorro de energía", () => Open(new PowerPage()));
        Fill(0, wifi, blue, plane, dark, Toggle(0xF08C, "Luz nocturna", null, () => Go("ms-settings:nightlight")), power);
        Fill(1, Toggle(0xE7F0, "Subtítulos", "Subtítulos en vivo de lo que suena", () => Press(0x5B, 0x11, 0x4C)), spot, Toggle(0xE72D, "Compartir", "Compartir con aparatos cercanos", () => Go("ms-settings:crossdevice")), Toggle(0xEC15, "Transmitir", "Mandar la imagen a una tele o pantalla inalámbrica", () => Press(0x5B, 0x4B)), Toggle(0xEBC6, "Proyectar", "Duplicar o extender la pantalla", () => Press(0x5B, 0x50)), Toggle(0xE776, "Accesibilidad", null, () => Go("ms-settings:easeofaccess")));
        Paint(dark, app.IsDark);
        // Brillo y volumen
        bri = new Slider { Minimum = 1, Maximum = 100, SmallChange = 5, LargeChange = 10 }; System.Windows.Automation.AutomationProperties.SetName(bri, "Brillo"); bPct = App.T("", 13, P.Ink, FontWeights.SemiBold);
        bri.ValueChanged += (s, e) => { bPct.Text = (int)bri.Value + "%"; if (!syncing) { brightness = (int)bri.Value; Bright.Set(brightness); } };
        vol = new Slider { Maximum = 100, SmallChange = 2, LargeChange = 10 }; System.Windows.Automation.AutomationProperties.SetName(vol, "Volumen"); vPct = App.T("", 13, P.Ink, FontWeights.SemiBold); vIcon = App.Icon(0xE767, 17, P.Ink);
        vol.ValueChanged += (s, e) => { vPct.Text = (int)Math.Round(vol.Value) + "%"; if (!syncing) { Audio.Set((float)(vol.Value / 100)); Audio.Mute(false); Sync(); } };
        var mute = App.Clickable(new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = vIcon }, "Silenciar o activar el sonido", () => { float v; bool m; if (Audio.Get(out v, out m)) { Audio.Mute(!m); Sync(); } });
        briRow = Line(new Border { Width = 40, Height = 40, Child = App.Icon(0xE706, 17, P.Ink) }, bri, bPct, null); briRow.Visibility = brightness > 0 ? Visibility.Visible : Visibility.Collapsed;
        // Pie
        bat = App.L("", 13, P.Sub, FontWeights.SemiBold); bat.MaxWidth = 152; bat.HorizontalAlignment = HorizontalAlignment.Left; var foot = new Grid { Height = 44, Margin = new Thickness(6, 10, 0, 0) };
        var r = App.Row(App.Btn(40, 0xE7A8, P.Prim, P.Ink, "Recortar la pantalla", () => Go("ms-screenclip:")), App.Btn(40, 0xE771, P.Prim, P.Ink, "Fondos", app.ShowWalls), App.Btn(40, 0xE712, P.Prim, P.Ink, "Más opciones de Windows", () => Press(0x5B, 0x41)), App.Btn(40, 0xE713, P.Prim, P.Ink, "Configuración", () => Go("ms-settings:"))); r.HorizontalAlignment = HorizontalAlignment.Right; foot.Children.Add(bat); foot.Children.Add(r);
        home = App.Col(mediaBox, Pager(), briRow, Line(mute, vol, vPct, App.Btn(34, 0xE9E9, P.Prim, P.Ink, "Salida de sonido y volumen de cada app", () => Open(new SoundPage()))), foot); host = new Open(); host.Children.Add(home);
        if (brightness > 0) { syncing = true; bri.Value = brightness; bPct.Text = brightness + "%"; syncing = false; }   // conserva el brillo al volver a dibujar
        Sync(true); ShowMedia(app.media.Info); PaintRadios(); PaintSpot(); PaintPower(); if (page != null) { home.Visibility = Visibility.Hidden; host.Children.Add(page.Make(this, app, P, Tall)); } return App.M(host, 20, 20, 20, 16);
    }
    const double Wide = 142;
    void Press(params byte[] keys) { Hide(); Native.Keys(keys); }
    FrameworkElement Line(FrameworkElement icon, Slider s, TextBlock pct, FrameworkElement end)
    {
        var g = new Grid { Height = 48 }; foreach (double x in new double[] { 48, 0, 50, 44 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(x) });
        s.VerticalAlignment = VerticalAlignment.Center; icon.HorizontalAlignment = HorizontalAlignment.Left; pct.HorizontalAlignment = HorizontalAlignment.Right; Grid.SetColumn(s, 1); Grid.SetColumn(pct, 2); g.Children.Add(icon); g.Children.Add(s); g.Children.Add(pct); if (end != null) { end.HorizontalAlignment = HorizontalAlignment.Right; end.VerticalAlignment = VerticalAlignment.Center; end.Margin = new Thickness(0); Grid.SetColumn(end, 3); g.Children.Add(end); } return g;
    }

    // ---------- Botones ----------
    void Fill(int n, params Border[] b) { tiles[n] = new UniformGrid { Columns = 3, Height = Rows, Width = W - 40 - Dots + 8, Margin = new Thickness(0, n * (Step - Rows), 0, 0) }; foreach (var x in b) tiles[n].Children.Add(x); }
    // El botón prende y apaga; si trae flechita, ella abre la lista
    Border Toggle(int glyph, string text, string tip, Action act, string moreTip = null, Action more = null)
    {
        var i = App.Icon(glyph, 20, P.Ink); var t = App.T(text, 12, P.Ink, FontWeights.SemiBold); t.Margin = new Thickness(6, 8, 6, 0); FrameworkElement top = i; var b = new Border { Height = 74, CornerRadius = new CornerRadius(20), Background = P.Prim, Margin = new Thickness(4) }; var ink = new List<TextBlock> { i, t };
        if (more != null) { var a = App.Icon(0xE76C, 12, P.Ink); ink.Add(a); var go = App.Clickable(new Border { Width = 30, Height = 28, CornerRadius = new CornerRadius(10), Background = P.TerMid, Child = a }, moreTip, more, 1.1); var row = App.Row(i, App.M(go, 12, 0, 0, 0)); row.HorizontalAlignment = HorizontalAlignment.Center; row.Margin = new Thickness(4, 0, 0, 0); t.Margin = new Thickness(6, 5, 6, 0); top = row; go.Tag = "flecha"; b.Tag = new object[] { ink, go, t }; } else b.Tag = new object[] { ink, null, t };
        var c = App.Col(top, t); c.VerticalAlignment = VerticalAlignment.Center; b.Child = c; App.Clickable(b, tip ?? text, act, 1.03); return b;
    }
    void Paint(Border b, bool on) { var x = (object[])b.Tag; b.Background = on ? P.Acc : P.Prim; foreach (var t in (List<TextBlock>)x[0]) t.Foreground = on ? P.OnAcc : P.Ink; var go = x[1] as Border; if (go != null) go.Background = on ? P.AccSoft : P.TerMid; }
    void Label(Border b, string s) { var t = (TextBlock)((object[])b.Tag)[2]; if (t.Text != s) t.Text = s; }
    void PaintRadios()
    {
        if (wifi == null) return; bool w1 = IsOn(Radios.RadioKind.WiFi), b1 = IsOn(Radios.RadioKind.Bluetooth); Paint(wifi, w1); Paint(blue, b1); Paint(plane, PlaneOn); Label(wifi, w1 && wifiName != "" ? wifiName : "Wi-Fi"); Label(blue, b1 && blueName != "" ? blueName : "Bluetooth"); if (page != null) page.Radio();
    }
    void PaintSpot() { if (spot != null) Paint(spot, spotOn == true); }
    internal void PaintPower() { if (power != null) Paint(power, Saver.On); }

    // Dos páginas de botones, que se pasan con la rueda, el panel táctil o los puntos
    int at; double turned; DateTime turnedAt = DateTime.MinValue, spun; FrameworkElement strip, up, down; Canvas view; int turns; readonly Ellipse[] dots = new Ellipse[2];
    FrameworkElement Pager()
    {
        var both = App.Col(tiles[0], tiles[1]); strip = both; view = new Canvas { Height = Rows, Width = W - 40 - Dots + 8, HorizontalAlignment = HorizontalAlignment.Left }; view.Children.Add(both); var g = new Open { Height = Rows, Margin = new Thickness(-4, 0, 0, 10), Background = Brushes.Transparent };
        var side = new StackPanel { Width = Dots, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, -5, 0) }; side.Children.Add(up = Arrow(0xE70E, "Botones anteriores", 0)); for (int i = 0; i < 2; i++) { int n = i; dots[i] = new Ellipse { Width = 8, Height = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; side.Children.Add(App.Clickable(new Border { Width = Dots, Height = 16, Background = Brushes.Transparent, Child = dots[i] }, "Página " + (i + 1), () => Turn(n), 1.2)); } side.Children.Add(down = Arrow(0xE70D, "Más botones", 1));
        g.Children.Add(view); g.Children.Add(side); g.PreviewMouseWheel += (s, e) => { e.Handled = true; var now = DateTime.UtcNow; if ((now - spun).TotalMilliseconds > 220) turned = 0; spun = now; turned += e.Delta; if (Math.Abs(turned) >= 60 && (now - turnedAt).TotalMilliseconds > 380) { turnedAt = now; Turn(turned < 0 ? 1 : 0); turned = 0; } };
        Show(at, false); return g;
    }
    FrameworkElement Arrow(int glyph, string tip, int to) { return App.Clickable(new Border { Width = Dots, Height = 20, Background = Brushes.Transparent, Child = App.Icon(glyph, 11, P.Ink) }, tip, () => Turn(to), 1.2); }
    internal void Turn(int n) { n = Math.Max(0, Math.Min(1, n)); if (n != at) Show(n, true); }
    void Show(int n, bool move)
    {
        at = n; int my = ++turns; Action rest = () => { if (my != turns) return; view.ClipToBounds = false; tiles[1 - n].Visibility = Visibility.Hidden; };   // quieta, solo existe la página a la vista: nada se corta al entrar ni al crecer
        tiles[0].Visibility = tiles[1].Visibility = Visibility.Visible; view.ClipToBounds = true; Motion.Go(Motion.Move(strip), TranslateTransform.YProperty, -n * Step, move ? 560 : 1, Motion.Soft, 0, null, rest); if (!move) rest(); for (int i = 0; i < 2; i++) { dots[i].Fill = i == n ? P.Acc : P.Sub; dots[i].Opacity = i == n ? 1 : .5; dots[i].Width = dots[i].Height = i == n ? 8 : 6; } up.Visibility = n > 0 ? Visibility.Visible : Visibility.Hidden; down.Visibility = n < 1 ? Visibility.Visible : Visibility.Hidden;
    }

    // ---------- Páginas dentro del panel ----------
    double Tall { get { return Math.Max(home.ActualHeight, 390); } }
    internal void Open(QuickPage p)
    {
        if (page != null) return; page = p; var e = p.Make(this, app, P, Tall); home.Visibility = Visibility.Hidden; host.Children.Add(e); Resize(); Slide(e, 44); beats = 1; First(p);
    }
    static async void First(QuickPage p) { try { await p.Load(0); } catch (Exception) { } }   // sin esperar al reloj
    internal void Back() { if (page == null) return; page.Stop(); page = null; host.Children.RemoveAt(1); home.Visibility = Visibility.Visible; Resize(); Slide(home, -44); }
    static void Slide(FrameworkElement e, double from) { if (!Motion.On) return; Motion.Go(e, UIElement.OpacityProperty, 1, 180, Motion.Out, 0, 0, () => { e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 1; }); Motion.Go(Motion.Move(e), TranslateTransform.XProperty, 0, 460, Motion.Soft, 0, from); }
    internal void Resize() { if (w != null && IsOpen) { w.UpdateLayout(); Place(); } }
    internal void Leave(string target) { Go(target); }

    // ---------- Radios ----------
    bool flipping; public bool Flipping { get { return flipping; } }
    async Task<bool> Switch(Radios.RadioKind kind, bool on)
    {
        var r = Find(kind); if (r == null || await Media.Wait(r.SetStateAsync(on ? RS.On : RS.Off)) != Radios.RadioAccessStatus.Allowed) return false;
        for (int i = 0; i < 20; i++) { await Task.Delay(200); await Reload(); if (IsOn(kind) == on) return true; } return false;
    }
    async Task Reload() { var now = await Media.Wait(Radios.Radio.GetRadiosAsync()); radios.Clear(); radios.AddRange(now); }
    internal bool RadioOn(bool wireless) { return IsOn(wireless ? Radios.RadioKind.WiFi : Radios.RadioKind.Bluetooth); }
    internal bool RadioOff(bool wireless) { var r = Find(wireless ? Radios.RadioKind.WiFi : Radios.RadioKind.Bluetooth); return r != null && r.State != RS.On; }
    internal void FlipRadio(bool wireless) { Flip(wireless ? Radios.RadioKind.WiFi : Radios.RadioKind.Bluetooth, wireless ? "ms-settings:network-wifi" : "ms-settings:bluetooth"); }
    async void Flip(Radios.RadioKind kind, string settings)
    {
        if (flipping) return; if (Find(kind) == null) { Go(settings); return; }
        flipping = true; var tile = kind == Radios.RadioKind.WiFi ? wifi : blue; bool goal = !IsOn(kind), ok = false; try { Paint(tile, goal); tile.Opacity = .65; ok = await Switch(kind, goal); } catch (Exception) { }
        flipping = false; wifi.Opacity = blue.Opacity = 1; PaintRadios(); if (!ok) Go(settings); else { beats = 0; Beat(); }   // si Windows no lo permitió, abre su página de ajustes
    }
    // Apaga todo lo inalámbrico y recuerda qué estaba prendido, para volver a dejarlo igual
    bool PlaneOn { get { return radios.Count > 0 && radios.All(r => r.State != RS.On); } }
    async void Plane()
    {
        if (flipping) return; if (radios.Count == 0) { Go("ms-settings:network-airplanemode"); return; } flipping = true; bool on = !PlaneOn, ok = true;
        try
        {
            Paint(plane, on); plane.Opacity = .65; if (on) Config.Set("avion", string.Join(",", radios.Where(r => r.State == RS.On).Select(r => r.Kind.ToString()).ToArray())); var had = Config.Get("avion", "").Split(',');
            foreach (var kind in radios.Select(r => r.Kind).ToList()) if (on ? IsOn(kind) : had[0] == "" || had.Contains(kind.ToString())) ok &= await Switch(kind, !on);
        }
        catch (Exception) { ok = false; }
        flipping = false; plane.Opacity = 1; PaintRadios(); if (!ok) Go("ms-settings:network-airplanemode");
    }
    async void Spot()
    {
        if (flipping) return; flipping = true; bool goal = spotOn != true; Paint(spot, goal); spot.Opacity = .65; bool ok = spotOn.HasValue && await Hotspot.Set(goal); flipping = false; spot.Opacity = 1; if (ok) spotOn = goal; PaintSpot(); if (!ok) Go("ms-settings:network-mobilehotspot");
    }

    // ---------- Al día mientras está abierto ----------
    protected override void Opening()
    {
        if (page != null) { page.Stop(); page = null; host.Children.RemoveAt(1); home.Visibility = Visibility.Visible; } Show(0, false); Sync(true); var _ = LoadState(); beats = 0; if (beat == null) { beat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; beat.Tick += (s, e) => Beat(); } beat.Start(); Beat();
    }
    protected override void Closed() { if (beat != null) beat.Stop(); if (page != null) page.Stop(); }
    bool beating;
    async void Beat()
    {
        if (beating) return; beating = true; int n = beats++;
        try
        {
            if (page != null) await page.Load(n);
            else { if (n % 2 == 0) wifiName = await global::Back.Run(() => Wifi.Current()); if (n % 6 == 0) Count(await Blue.Read()); if (n % 4 == 0 && !flipping) { spotOn = await global::Back.Run(() => Hotspot.State()); PaintSpot(); } if (!flipping) PaintRadios(); PaintPower(); }
        }
        catch (Exception) { }
        beating = false;
    }
    internal void Count(List<Gadget> all) { var on = all.Where(x => x.Now).ToList(); blueName = on.Count == 0 ? "" : on.Count == 1 ? on[0].Name : on.Count + " conectados"; }
    async Task LoadState()
    {
        try
        {
            int b = await Task.Run(() => Bright.Get()); brightness = b; briRow.Visibility = b > 0 ? Visibility.Visible : Visibility.Collapsed; if (b > 0) { syncing = true; bri.Value = b; bPct.Text = b + "%"; syncing = false; }
            if (radios.Count == 0 && await Media.Wait(Radios.Radio.RequestAccessAsync()) == Radios.RadioAccessStatus.Allowed) await Reload();
            PaintRadios();
        }
        catch (Exception) { }
        if (w != null) { w.UpdateLayout(); Place(); }
    }
    public void Sync() { Sync(false); }
    void Sync(bool force)
    {
        if (vol == null || !(force || IsOpen)) return;
        float v; bool m; if (Audio.Get(out v, out m)) { if (!vol.IsMouseCaptureWithin) { syncing = true; vol.Value = Math.Round(v * 100); syncing = false; } vPct.Text = m ? "Mudo" : (int)Math.Round(v * 100) + "%"; vIcon.Text = char.ConvertFromUtf32(Audio.Glyph(v, m)); }
        int p; bool ac; bat.Text = App.BatteryText(out p, out ac);
    }
    public void ShowMedia(MediaInfo m)
    {
        if (mediaBox == null) return;
        var vis = m.Active && !string.IsNullOrEmpty(m.Title) ? Visibility.Visible : Visibility.Collapsed; bool moved = vis != mediaBox.Visibility; mediaBox.Visibility = vis;
        title.Text = m.Title ?? ""; artist.Text = m.Artist ?? ""; play.Text = char.ConvertFromUtf32(m.Playing ? 0xE769 : 0xE768);
        if (!artInit || !ReferenceEquals(shown, m.Art) || shownApp != m.App) { shown = m.Art; shownApp = m.App; artInit = true; ((FrameworkElement)title.Parent).Width = Wide - app.Cover(art, artHost, m, 52); }
        if (moved && IsOpen && page == null) { w.UpdateLayout(); Place(); }
    }
    protected override void Place()
    {
        var wa = App.Area; w.Width = W * Z + Shadow * 2; w.SizeToContent = SizeToContent.Height;
        double right = app.Dock != null && app.Dock.ActualWidth > 0 ? app.DockRight : wa.Right - 20;
        w.Left = test ? -20000 : Math.Min(right, wa.Right - 12) - W * Z - Shadow; w.Top = wa.Bottom - App.BarSpace - 6 - w.ActualHeight + Shadow;
    }
}

// Una página del panel rápido: título, lista y un botón a los ajustes de Windows
abstract class QuickPage
{
    protected QuickPanel q; protected App app; protected Palette P; protected StackPanel list; protected bool live; ScrollViewer view;
    public abstract string Title { get; } protected abstract string MoreText { get; } protected abstract string MoreOpen { get; }
    protected virtual FrameworkElement Corner() { return null; } protected virtual FrameworkElement FootEnd() { return null; }
    protected abstract void Fill(); public abstract Task Load(int beat); public virtual void Radio() { }
    public StackPanel List { get { return list; } } public ScrollViewer View { get { return view; } }
    public void Stop() { live = false; }
    public FrameworkElement Make(QuickPanel panel, App a, Palette colors, double tall)
    {
        q = panel; app = a; P = colors; live = true; list = new StackPanel { Margin = new Thickness(0, 4, 0, 4) }; view = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = list, Focusable = false, Margin = new Thickness(0, 0, -10, 0), Padding = new Thickness(0, 0, 10, 0) }; Motion.SmoothScroll(view);
        var head = new Grid { Height = 44 }; var t = App.Row(App.Btn(36, 0xE72B, P.Prim, P.Ink, "Volver", q.Back), App.M(App.L(Title, 18, P.Ink, FontWeights.SemiBold), 10, 0, 0, 0)); t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(-3, 0, 0, 0); head.Children.Add(t); var c = Corner(); if (c != null) { c.HorizontalAlignment = HorizontalAlignment.Right; c.VerticalAlignment = VerticalAlignment.Center; head.Children.Add(c); }
        var foot = new Grid { Height = 44, Margin = new Thickness(0, 8, 0, 0) }; var m = App.Clickable(new Border { Height = 36, CornerRadius = new CornerRadius(12), Background = P.Prim, Padding = new Thickness(14, 0, 14, 0), HorizontalAlignment = HorizontalAlignment.Left, Child = App.T(MoreText, 13, P.Ink, FontWeights.SemiBold) }, MoreText, () => q.Leave(MoreOpen), 1.03); foot.Children.Add(m); var end = FootEnd(); if (end != null) { end.HorizontalAlignment = HorizontalAlignment.Right; foot.Children.Add(end); }
        var d = new DockPanel { Height = tall }; DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); d.Children.Add(head); d.Children.Add(foot); d.Children.Add(Motion.Edges(view, P.Surf)); Fill(); return d;
    }
    protected static Style Res(string k) { return (Style)Application.Current.FindResource(k); }
    // Lo que se abre debajo de un renglón siempre queda a la vista
    FrameworkElement last; protected void Mark() { last = (FrameworkElement)list.Children[list.Children.Count - 1]; } protected void Reveal(bool on) { if (!on || last == null) return; view.UpdateLayout(); double end = last.TranslatePoint(new Point(0, last.ActualHeight), list).Y + 34, y = end - view.ViewportHeight; if (y > view.VerticalOffset) view.ScrollToVerticalOffset(y); }
    protected TextBlock Head(string s) { var t = App.L(s, 13, P.Sub, FontWeights.SemiBold); t.Margin = new Thickness(10, 10, 0, 6); return t; }
    protected TextBlock Note(string s) { return new TextBlock { Text = s, FontSize = 13, Foreground = P.Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 8, 10, 8) }; }
    // Un renglón: icono, nombre, detalle y algo a la derecha
    protected Button Item(UIElement icon, string name, string sub, bool on, FrameworkElement end, Action act)
    {
        var g = new Grid(); foreach (var x in new[] { new GridLength(48), new GridLength(1, GridUnitType.Star), GridLength.Auto }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x });
        var tx = sub == null ? App.Col(App.L(name, 14, P.Ink, on ? FontWeights.SemiBold : FontWeights.Normal)) : App.Col(App.L(name, 14, P.Ink, FontWeights.SemiBold), App.L(sub, 12, P.Sub, FontWeights.Normal)); tx.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(tx, 1); g.Children.Add(icon); g.Children.Add(tx); if (end != null) { end.Margin = new Thickness(8, 0, 14, 0); end.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(end, 2); g.Children.Add(end); }
        var b = new Button { Style = Res("Tile"), Height = sub == null ? 44 : 54, Margin = new Thickness(0, 1, 0, 1), Content = new Border { CornerRadius = new CornerRadius(14), Background = on ? P.Prim : Brushes.Transparent, Child = g } }; System.Windows.Automation.AutomationProperties.SetName(b, sub == null ? name : name + ", " + sub); b.Click += (s, e) => act(); return b;
    }
    protected Button Do(string text, bool strong, Action a) { var b = new Button { Content = text, Style = Res("Main"), Padding = new Thickness(18, 9, 18, 9), FontSize = 13, Background = strong ? P.Acc : P.TerMid, Foreground = strong ? P.OnAcc : P.InkT, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 4, 8, 8) }; b.Click += (s, e) => a(); return b; }
    // Interruptor de Wi-Fi o Bluetooth en la esquina
    Border swBox, swDot; protected FrameworkElement RadioSwitch(bool wireless) { swDot = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(6, 0, 0, 0), RenderTransform = new TranslateTransform() }; swBox = new Border { Width = 50, Height = 30, CornerRadius = new CornerRadius(15), Child = swDot }; PaintSwitch(q.RadioOn(wireless), false); return App.Clickable(swBox, wireless ? "Prender o apagar el Wi-Fi" : "Prender o apagar el Bluetooth", () => { PaintSwitch(!q.RadioOn(wireless), true); q.FlipRadio(wireless); }, 1.04); }
    protected void PaintSwitch(bool on, bool move) { if (swBox == null) return; swBox.Background = on ? P.Acc : P.TerMid; swDot.Background = on ? P.OnAcc : P.InkT; Motion.Go(swDot.RenderTransform, TranslateTransform.XProperty, on ? 20 : 0, move ? 380 : 1, Motion.Soft); }
}

class SoundPage : QuickPage
{
    class Live1 { public Slider S; public TextBlock Pct; public FrameworkElement Icon; public bool Mute; }
    SoundState st; string key, say; readonly Dictionary<string, Live1> rows = new Dictionary<string, Live1>(); bool syncing, busy;
    public SoundState State { get { return st; } }
    public override string Title { get { return "Sonido"; } } protected override string MoreText { get { return "Más ajustes de sonido"; } } protected override string MoreOpen { get { return "ms-settings:sound"; } }
    static int Glyph(SoundOut o) { return o.Form == 3 ? 0xE7F6 : o.Form == 5 ? 0xE95B : o.Form == 9 || o.Form == 8 ? 0xE7F4 : 0xE7F5; }
    public override async Task Load(int beat)
    {
        if (busy) return; var s = await global::Back.Run(() => Sound.Read()); if (!live || busy) return; st = s;
        string k = string.Join("|", s.Outs.Select(o => o.Id + o.Now).Concat(s.Apps.Select(a => a.Key)).Concat(s.Spatial).ToArray()) + s.SpatialNow; if (k != key) { key = k; Fill(); return; }
        syncing = true; foreach (var a in s.Apps) { Live1 r; if (rows.TryGetValue(a.Key, out r) && !r.S.IsMouseCaptureWithin) { r.S.Value = Math.Round(a.Volume * 100); Show(r, a.Mute); } } syncing = false;
    }
    protected override void Fill()
    {
        list.Children.Clear(); rows.Clear(); if (st == null) { list.Children.Add(Note("Buscando...")); return; } if (say != null) list.Children.Add(Note(say));
        list.Children.Add(Head("Salida")); if (st.Outs.Count == 0) list.Children.Add(Note("No hay bocinas ni audífonos conectados."));
        foreach (var o0 in st.Outs) { var o = o0; list.Children.Add(Item(App.Icon(Glyph(o), 18, P.Ink), o.Name, null, o.Now, o.Now ? App.Icon(0xE73E, 14, P.Acc) : null, () => { if (!o.Now) Act(() => global::Back.Run(() => Sound.Use(o.Id)), "Windows no dejó cambiar la salida."); })); }
        if (st.Spatial.Count > 0)
        {
            list.Children.Add(Head("Sonido espacial")); foreach (var f0 in new[] { "" }.Concat(st.Spatial)) { string f = f0; bool on = f == st.SpatialNow; string n = f == "" ? "Apagado" : Sound.SpatialName(f); list.Children.Add(Item(App.Icon(f == "" ? 0xE711 : 0xF61F, f == "" ? 14 : 17, P.Ink), n, null, on, on ? App.Icon(0xE73E, 14, P.Acc) : null, () => { if (!on) Act(() => Sound.SetSpatial(f), n.StartsWith("Dolby") ? "Dolby Atmos necesita la app Dolby Access." : n.StartsWith("DTS") ? "DTS necesita la app DTS Sound Unbound." : "Windows no dejó cambiar el sonido espacial."); })); }
        }
        list.Children.Add(Head("Volumen de cada app")); if (st.Apps.Count == 0) list.Children.Add(Note("Aquí aparecen las apps cuando suenan.")); syncing = true; foreach (var a in st.Apps) list.Children.Add(Mixer(a)); syncing = false;
    }
    async void Act(Func<Task<bool>> f, string bad) { if (busy) return; busy = true; list.Opacity = .6; bool ok = false; try { ok = await f(); } catch (Exception) { } busy = false; list.Opacity = 1; say = ok ? null : bad; if (!live) return; key = null; await Load(0); q.Sync(); if (!ok) View.ScrollToTop(); }
    FrameworkElement Mixer(AppSound a)
    {
        var e = app.FindApp(a.Aumid) ?? app.FindExe(a.Exe); var src = e != null && e.Icon != null ? e.Icon : a.Icon; FrameworkElement ic = a.Windows || src == null ? (FrameworkElement)App.Icon(a.Windows ? 0xE770 : 0xE767, 18, P.Ink) : new Image { Source = src, Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(ic, BitmapScalingMode.HighQuality); string name = e != null ? e.Name : a.Name;
        var r = new Live1 { S = new Slider { Maximum = 100, SmallChange = 2, LargeChange = 10, Value = Math.Round(a.Volume * 100), Margin = new Thickness(0, -6, 0, 0) }, Pct = App.T("", 13, P.Ink, FontWeights.SemiBold), Icon = ic }; System.Windows.Automation.AutomationProperties.SetName(r.S, "Volumen de " + name); string k = a.Key; Show(r, a.Mute);
        r.S.ValueChanged += (s, x) => { if (syncing) return; Sound.Volume(k, (float)(r.S.Value / 100)); if (r.Mute) global::Back.Run(() => { Sound.Mute(k, false); return true; }); Show(r, false); };
        var mute = App.Clickable(new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = ic }, "Silenciar o activar " + name, () => { bool m = !r.Mute; Show(r, m); global::Back.Run(() => { Sound.Mute(k, m); return true; }); });
        var g = new Grid { Height = 62, Margin = new Thickness(4, 0, 6, 0) }; foreach (var x in new[] { new GridLength(48), new GridLength(1, GridUnitType.Star), new GridLength(50) }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x }); var c = App.Col(App.L(name, 13, P.Ink, FontWeights.SemiBold), r.S); c.VerticalAlignment = VerticalAlignment.Center; mute.HorizontalAlignment = HorizontalAlignment.Left; r.Pct.HorizontalAlignment = HorizontalAlignment.Right; Grid.SetColumn(c, 1); Grid.SetColumn(r.Pct, 2); g.Children.Add(mute); g.Children.Add(c); g.Children.Add(r.Pct); rows[k] = r; return g;
    }
    static void Show(Live1 r, bool mute) { r.Mute = mute; r.Pct.Text = mute ? "Mudo" : (int)Math.Round(r.S.Value) + "%"; r.Icon.Opacity = mute ? .35 : 1; }
}

class WifiPage : QuickPage
{
    NetState st; string key, open, say, busy; PasswordBox pass; public NetState State { get { return st; } }
    public override string Title { get { return "Wi-Fi"; } } protected override string MoreText { get { return "Más ajustes de Wi-Fi"; } } protected override string MoreOpen { get { return "ms-settings:network-wifi"; } }
    protected override FrameworkElement Corner() { return RadioSwitch(true); } protected override FrameworkElement FootEnd() { return App.Btn(36, 0xE72C, P.Prim, P.Ink, "Volver a buscar", () => global::Back.Run(() => { Wifi.Scan(); return true; })); }
    bool off; public override void Radio() { PaintSwitch(q.RadioOn(true), true); if (off != q.RadioOff(true)) { off = !off; Fill(); } }
    public override async Task Load(int beat)
    {
        if (busy != null) return; bool scan = beat % 10 == 0; var s = await global::Back.Run(() => { if (scan) Wifi.Scan(); return Wifi.Read(); }); if (!live || busy != null) return; st = s; if (pass != null && (pass.IsKeyboardFocused || pass.Password != "")) return;   // no interrumpe a quien está escribiendo
        string k = s.Denied + "" + s.None + q.RadioOn(true) + string.Join("|", s.List.Select(n => n.Name + n.Now + n.Known + Bars(n)).ToArray()); if (k != key) { key = k; Fill(); }
    }
    static int Bars(Net n) { return n.Signal < 25 ? 0xE872 : n.Signal < 50 ? 0xE873 : n.Signal < 75 ? 0xE874 : 0xE701; }
    public void Expand(string name) { open = open == name ? null : name; say = null; Fill(); if (pass != null) pass.Focus(); Reveal(open != null); }
    protected override void Fill()
    {
        string typed = pass != null ? pass.Password : ""; pass = null; list.Children.Clear(); if (st == null) { list.Children.Add(Note("Buscando redes...")); return; }
        if (st.None) { list.Children.Add(Note("Esta PC no tiene Wi-Fi.")); return; }
        if (st.Denied) { list.Children.Add(Note("Para ver las redes, Windows pide activar la ubicación para las apps de escritorio.")); list.Children.Add(Do("Abrir ese permiso", true, () => q.Leave("ms-settings:privacy-location"))); return; }
        if (q.RadioOff(true)) { list.Children.Add(Note("El Wi-Fi está apagado.")); return; } if (st.List.Count == 0) { list.Children.Add(Note("Buscando redes...")); return; }
        foreach (var n0 in st.List)
        {
            var n = n0; string sub = busy == n.Name ? "Un momento..." : n.Now ? "Conectada" : n.Known ? "Guardada" : n.Safe ? "Con contraseña" : "Abierta, sin contraseña"; list.Children.Add(Item(App.Icon(Bars(n), 18, P.Ink), n.Name, sub, n.Now, n.Safe && !n.Known ? App.Icon(0xE72E, 12, P.Sub) : null, () => { if (busy == null) Expand(n.Name); })); if (open != n.Name || busy != null) continue;
            if (say != null) list.Children.Add(Note(say));
            if (n.Now) { list.Children.Add(Do("Desconectar", false, () => Act(n, () => Wifi.Disconnect() ? null : "No se pudo desconectar."))); Mark(); continue; }
            if (!Wifi.Simple(n)) { list.Children.Add(Note("Esta red pide usuario o certificado.")); list.Children.Add(Do("Conectar desde Windows", true, () => q.Leave("ms-availablenetworks:"))); Mark(); continue; }
            if (!Wifi.NeedsKey(n)) { list.Children.Add(Do("Conectar", true, () => Act(n, () => Wifi.Connect(n, null)))); Mark(); continue; }
            var box = pass = new PasswordBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = P.Ink, CaretBrush = P.Ink, FontSize = 15, VerticalContentAlignment = VerticalAlignment.Center, MaxLength = 64, Password = typed, FocusVisualStyle = null }; System.Windows.Automation.AutomationProperties.SetName(box, "Contraseña de " + n.Name); var hint = App.L("Contraseña", 15, P.Sub, FontWeights.Normal); hint.IsHitTestVisible = false; hint.Margin = new Thickness(3, 0, 0, 0); hint.Visibility = typed == "" ? Visibility.Visible : Visibility.Collapsed; var gr = new Grid(); gr.Children.Add(hint); gr.Children.Add(box);
            var go = Do("Conectar", true, () => Join(n, box.Password)); go.IsEnabled = typed.Length >= 8; box.PasswordChanged += (s, e) => { hint.Visibility = box.Password == "" ? Visibility.Visible : Visibility.Collapsed; go.IsEnabled = box.Password.Length >= 8; }; box.KeyDown += (s, e) => { if (e.Key == Key.Enter && go.IsEnabled) { Join(n, box.Password); e.Handled = true; } };
            list.Children.Add(new Border { Height = 44, CornerRadius = new CornerRadius(14), Background = P.Prim, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(8, 6, 8, 4), Child = gr }); list.Children.Add(go); Mark();
        }
    }
    void Join(Net n, string key1) { Act(n, () => Wifi.Connect(n, key1)); }
    async void Act(Net n, Func<string> f)
    {
        busy = n.Name; say = null; Fill(); string bad; try { bad = await global::Back.Run(f); } catch (Exception) { bad = "No se pudo conectar."; } busy = null; say = bad; open = bad == null ? null : n.Name; key = null; if (live) { try { await Load(0); } catch (Exception) { } if (bad != null) Fill(); }
    }
}

class PowerPage : QuickPage
{
    string key, say; public override string Title { get { return App.HasBattery ? "Energía y batería" : "Energía"; } } protected override string MoreText { get { return "Más ajustes de energía"; } } protected override string MoreOpen { get { return "ms-settings:powersleep"; } }
    static string Time(int s) { int m = s / 60; return m < 60 ? m + " min" : m / 60 + " h" + (m % 60 > 0 ? " " + m % 60 + " min" : ""); }
    public override Task Load(int beat) { var n = PowerNow.Read(); string k = n.Has + "|" + n.Ac + n.Pct + "|" + n.Left / 60 + Saver.On; if (live && k != key) { key = k; Fill(); } return Task.FromResult(true); }
    protected override void Fill()
    {
        list.Children.Clear(); var n = PowerNow.Read(); bool on = Saver.On;
        if (n.Has)
        {
            string how = n.Ac ? n.Pct >= 100 ? "Cargada" : "Cargando" : n.Left > 60 ? "Quedan unas " + Time(n.Left) : "Usando batería"; if (!n.Ac && n.Left > 60 && n.Left < 3600) how = "Quedan unos " + Time(n.Left);
            var ic = new BatteryIcon(P); ic.Set(n); ((FrameworkElement)ic.Root).Height = 22; var tx = App.Col(App.L(n.Pct + "%", 24, P.Ink, FontWeights.SemiBold), App.L(how, 13, P.Sub, FontWeights.Normal)); tx.Margin = new Thickness(16, 0, 0, 0); tx.VerticalAlignment = VerticalAlignment.Center; var r = App.Row(ic.Root, tx); r.Margin = new Thickness(18, 0, 0, 0); r.VerticalAlignment = VerticalAlignment.Center;
            list.Children.Add(new Border { Height = 84, CornerRadius = new CornerRadius(20), Background = P.Prim, Margin = new Thickness(0, 6, 0, 10), Child = r });
        }
        var g = new Grid { Margin = new Thickness(0, 6, 0, 0) }; foreach (var x in new[] { new GridLength(48), new GridLength(1, GridUnitType.Star), GridLength.Auto }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x });
        var icon = App.Icon(0xE8BE, 19, P.Ink); icon.VerticalAlignment = VerticalAlignment.Center; var what = App.Col(App.L("Ahorro de energía", 14, P.Ink, FontWeights.SemiBold), new TextBlock { Text = n.Has ? "Gasta menos para que la batería dure más." : "Gasta menos electricidad.", FontSize = 12, Foreground = P.Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) }); what.VerticalAlignment = VerticalAlignment.Center;
        var dot = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(6, 0, 0, 0), RenderTransform = new TranslateTransform() }; var box = new Border { Width = 50, Height = 30, CornerRadius = new CornerRadius(15), Child = dot };
        Action<bool> paint = go => { box.Background = on ? P.Acc : P.TerMid; dot.Background = on ? P.OnAcc : P.InkT; Motion.Go(dot.RenderTransform, TranslateTransform.XProperty, on ? 20 : 0, go ? 380 : 1, Motion.Soft); }; paint(false);
        var sw = App.Clickable(box, "Prender o apagar el ahorro de energía", () => { bool want = !on; if (!Saver.Set(want)) { say = "Windows no dejó cambiarlo desde aquí. Abre los ajustes de energía."; Fill(); return; } on = want; say = null; paint(true); var m = PowerNow.Read(); key = m.Has + "|" + m.Ac + m.Pct + "|" + m.Left / 60 + Saver.On; q.PaintPower(); }, 1.04); sw.Margin = new Thickness(10, 0, 8, 0); sw.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(what, 1); Grid.SetColumn(sw, 2); g.Children.Add(icon); g.Children.Add(what); g.Children.Add(sw); list.Children.Add(g);
        if (say != null) list.Children.Add(Note(say));
    }
}

class BluePage : QuickPage
{
    List<Gadget> all; string key, say; Guid? open, busy; public List<Gadget> All { get { return all; } }
    public override string Title { get { return "Bluetooth"; } } protected override string MoreText { get { return "Agregar aparato y más ajustes"; } } protected override string MoreOpen { get { return "ms-settings:bluetooth"; } }
    protected override FrameworkElement Corner() { return RadioSwitch(false); } public override void Radio() { PaintSwitch(q.RadioOn(false), true); }
    static int Glyph(Gadget g) { string k = g.Kind; Func<string, bool> has = s => k.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0; return has("Gaming") ? 0xE7FC : has("Head") || has("Earbud") ? 0xE7F6 : has("Speaker") || g.Audio ? 0xE7F5 : has("Mouse") ? 0xE962 : has("Keyboard") ? 0xE92E : has("Phone") ? 0xE8EA : 0xE702; }
    public override async Task Load(int beat)
    {
        if (busy != null || beat % 3 != 0) return; var a = await Blue.Read(); if (!live || busy != null) return; all = a; q.Count(a); string k = q.RadioOn(false) + string.Join("|", a.Select(x => x.Box + x.Name + x.Now + x.Battery + x.Audio).ToArray()); if (k != key) { key = k; Fill(); }
    }
    public void Expand(Guid b) { open = open == b ? (Guid?)null : b; say = null; Fill(); Reveal(open != null); }
    protected override void Fill()
    {
        list.Children.Clear(); if (all == null) { list.Children.Add(Note("Buscando tus aparatos...")); return; } if (all.Count == 0) { list.Children.Add(Note("Todavía no hay aparatos emparejados.")); return; }
        foreach (var g0 in all)
        {
            var g = g0; FrameworkElement end = g.Now && g.Battery >= 0 ? App.T(g.Battery + "%", 13, g.Battery <= 20 ? P.InkT : P.Ink, FontWeights.SemiBold) : null; if (end != null) end.ToolTip = "Batería";
            list.Children.Add(Item(App.Icon(Glyph(g), 18, P.Ink), g.Name, busy == g.Box ? "Un momento..." : g.Now ? "Conectado" : "Sin conectar", g.Now, end, () => { if (busy == null) Expand(g.Box); })); if (open != g.Box || busy != null) continue;
            if (say != null) list.Children.Add(Note(say)); if (g.Audio) list.Children.Add(Do(g.Now ? "Desconectar" : "Conectar", !g.Now, () => Act(g))); else list.Children.Add(Note(g.Now ? "Para desconectarlo, apágalo." : "Se conecta solo al prenderlo.")); Mark();
        }
    }
    async void Act(Gadget g)
    {
        busy = g.Box; say = null; Fill(); bool ok = false; try { ok = await Blue.Link(g, !g.Now); } catch (Exception) { } busy = null; key = null; say = ok ? null : g.Now ? "No se pudo desconectar." : "No se pudo conectar. Revisa que esté prendido y cerca."; if (ok) open = null; if (live) { try { await Load(0); } catch (Exception) { } if (!ok) Fill(); }
    }
}
