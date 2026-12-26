// Estilos compartidos, base de los paneles, panel rápido (volumen, brillo, Wi-Fi, Bluetooth) y lista de ventanas abiertas.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Radios = global::Windows.Devices.Radios;

static class Theme
{
    static string Hex(Brush b) { return ((SolidColorBrush)b).Color.ToString(CultureInfo.InvariantCulture); }
    public static ResourceDictionary Make(Palette P)
    {
        string x = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Style x:Key='Tile' TargetType='Button'>
  <Setter Property='Foreground' Value='$INK'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
   <Grid><Border x:Name='O' CornerRadius='16' Background='$TER' Opacity='0'/><Border x:Name='B' CornerRadius='16' Background='Transparent' BorderThickness='2' BorderBrush='Transparent'><ContentPresenter/></Border></Grid>
   <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='O' Storyboard.TargetProperty='Opacity' To='1' Duration='0:0:0.14'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='O' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:0.28'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='$ACC'/></Trigger>
    <Trigger Property='IsPressed' Value='True'><Setter TargetName='B' Property='Background' Value='$MID'/></Trigger>
   </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style x:Key='Main' TargetType='Button'>
  <Setter Property='Foreground' Value='$ONACC'/><Setter Property='Background' Value='$ACC'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
   <Border x:Name='B' CornerRadius='12' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center'/></Border>
   <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Opacity' Value='.88'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='B' Property='Opacity' Value='.5'/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ScrollBar'>
  <Setter Property='Width' Value='8'/><Setter Property='MinWidth' Value='8'/><Setter Property='Background' Value='Transparent'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
   <Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='4' Background='$MID'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='Slider'>
  <Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
   <Grid Height='40' Background='Transparent'><Border Height='12' CornerRadius='6' Background='$PRIM'/>
    <Track x:Name='PART_Track'>
     <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'><Border Height='12' CornerRadius='6,0,0,6' Background='$ACC' Margin='0,0,-8,0'/></Grid></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
     <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
     <Track.Thumb><Thumb Width='22' Height='30'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border x:Name='H' CornerRadius='9' Background='$ACC' BorderBrush='$SURF' BorderThickness='3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    </Track>
    <Border x:Name='F' CornerRadius='10' BorderThickness='2' BorderBrush='Transparent' Margin='-4,2' IsHitTestVisible='False'/>
   </Grid>
   <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='F' Property='BorderBrush' Value='$ACC'/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ToolTip'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border CornerRadius='8' Background='$INK' Padding='10,6'><ContentPresenter TextElement.Foreground='$SURF' TextElement.FontSize='12'/></Border></ControlTemplate></Setter.Value></Setter></Style>
 <Style TargetType='ContextMenu'><Setter Property='Foreground' Value='$INK'/><Setter Property='FontSize' Value='14'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'>
  <Border CornerRadius='16' Background='$SURF' BorderBrush='$MID' BorderThickness='1' Padding='6'><StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/></Border></ControlTemplate></Setter.Value></Setter></Style>
 <Style TargetType='MenuItem'><Setter Property='Foreground' Value='$INK'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'>
  <Border x:Name='B' CornerRadius='10' Background='Transparent' Padding='10,8,18,8' Cursor='Hand'><StackPanel Orientation='Horizontal'><TextBlock x:Name='C' Text='&#xE73E;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' Width='24' VerticalAlignment='Center' Opacity='0'/><ContentPresenter ContentSource='Header'/></StackPanel></Border>
  <ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='B' Property='Background' Value='$PRIM'/></Trigger><Trigger Property='IsChecked' Value='True'><Setter TargetName='C' Property='Opacity' Value='1'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
 <Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'><Border Height='1' Background='$MID' Margin='10,5'/></ControlTemplate></Setter.Value></Setter></Style>
</ResourceDictionary>";
        x = x.Replace("$ONACC", Hex(P.OnAcc)).Replace("$ACC", Hex(P.Acc)).Replace("$INK", Hex(P.Ink)).Replace("$TER", Hex(P.Ter)).Replace("$MID", Hex(P.TerMid)).Replace("$PRIM", Hex(P.Prim)).Replace("$SURF", Hex(P.Surf));
        return (ResourceDictionary)XamlReader.Parse(x);
    }
}

// Base de Inicio y del panel rápido: se abren sobre la barra y se cierran al hacer clic fuera o con Esc
abstract class Pop
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool on);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    protected const double Shadow = 24;
    protected readonly App app; protected readonly bool test; protected Window w; protected Palette P; DateTime shownAt; DispatcherTimer watch;
    protected Pop(App a, bool testing) { app = a; test = testing; }
    bool open; int turn;
    // Tamaño elegido, sin pasarse de la pantalla
    protected static double Z { get { var a = App.Area; return Math.Max(.6, Math.Min(Sizes.Get("tamPaneles"), Math.Min((a.Width - 16) / 720, (a.Height - App.BarSpace - 12) / 440))); } }
    public bool IsOpen { get { return open; } }
    public Window Win { get { return w; } }
    protected abstract string Title { get; }
    protected abstract FrameworkElement Body();
    protected abstract void Place();
    protected virtual Point Origin { get { return new Point(.5, 1); } }   // punto desde donde crece
    protected virtual IEnumerable<FrameworkElement> Parts() { return null; }   // piezas que entran en cascada; si no hay, el panel crece completo
    protected virtual void Opening() { }
    protected virtual void Opened() { }
    protected virtual void Closed() { }
    protected virtual void Hook() { }

    public void Toggle() { if (IsOpen) Hide(); else Show(); }
    public void Hide()
    {
        if (!open) return; open = false; if (watch != null) watch.Stop(); Closed(); int my = ++turn;
        if (test || !Motion.On) { w.Hide(); return; }
        var g = (FrameworkElement)w.Content; var s = Size(g); g.CacheMode = new BitmapCache(Motion.Dpi(g)); Motion.Go(s, ScaleTransform.ScaleXProperty, .95, 150, Motion.In); Motion.Go(s, ScaleTransform.ScaleYProperty, .95, 150, Motion.In); Motion.Go(Motion.Move(g), TranslateTransform.YProperty, 16, 150, Motion.In);
        Motion.Go(g, UIElement.OpacityProperty, 0, 130, Motion.In, 20, null, () => { if (my == turn) w.Hide(); });
    }
    static ScaleTransform Size(FrameworkElement g) { Motion.Move(g); var tg = (TransformGroup)g.RenderTransform; var s = tg.Children.OfType<ScaleTransform>().FirstOrDefault(); if (s == null) { s = new ScaleTransform(1, 1); tg.Children.Insert(0, s); } return s; }
    public void Move() { if (IsOpen) Place(); }
    public void Refresh() { Refresh(null); }
    // reveal: punto (dentro de la ventana) desde donde se abre el círculo al cambiar de tema
    // Los paneles cerrados se rehacen después, para no frenar la transición
    bool stale; 
    public void Refresh(Func<Window, Point> reveal)
    {
        if (w == null) return; if (IsOpen) { Build(reveal != null ? (Point?)reveal(w) : null); w.UpdateLayout(); Place(); return; }
        stale = true; if (reveal == null) { Renew(); return; } var t = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromMilliseconds(900) }; t.Tick += (s, e) => { t.Stop(); Renew(); }; t.Start();
    }
    void Renew() { if (stale) Build(null); }
    void Build(Point? center)
    {
        stale = false; P = app.Colors; var root = new Open { Margin = new Thickness(Shadow) }; Motion.Zoom(root, Z); Border shadow;
        root.Children.Add(shadow = new Card { CornerRadius = new CornerRadius(28), Background = P.Surf, Blur = 24, Depth = 4, Dim = .35 });
        root.Children.Add(new Border { CornerRadius = new CornerRadius(28), Background = P.Surf, Child = Body() }); Motion.Swap(w, root, center);
    }
    public void Show()
    {
        if (w == null)
        {
            w = new Window { Title = Title, WindowStyle = WindowStyle.None, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, UseLayoutRounding = true, ShowActivated = !test, WindowStartupLocation = WindowStartupLocation.Manual, FontFamily = App.Ui };
            Glass.Apply(w);
            w.Closing += (s, e) => { if (Application.Current != null && !Application.Current.Dispatcher.HasShutdownStarted) { e.Cancel = true; Hide(); } };
            if (!test) w.Deactivated += (s, e) => Hide();
            Hook(); w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && !e.Handled) { Hide(); e.Handled = true; } };
            Build(null);
        }
        Renew(); turn++; open = true; Opening(); var g = (FrameworkElement)w.Content; if (!test && Motion.On) { g.BeginAnimation(UIElement.OpacityProperty, null); g.Opacity = 0; }
        Place(); w.Show(); w.UpdateLayout(); Place(); if (test) w.Left = -20000; shownAt = DateTime.Now;
        if (test) return;
        Animate(g); Activate(); Opened();
        if (watch == null)
        {
            watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            watch.Tick += (s, e) => { if ((DateTime.Now - shownAt).TotalMilliseconds > 700 && GetForegroundWindow() != new WindowInteropHelper(w).Handle) Hide(); };
        }
        watch.Start();
    }
    // Crece desde la barra con un resorte, o sus piezas entran en cascada
    void Animate(FrameworkElement g)
    {
        if (!Motion.On) { g.Opacity = 1; return; }
        var s = Size(g); var parts = Parts(); Motion.Go(g, UIElement.OpacityProperty, 1, 150, Motion.Out, 0, 0); g.CacheMode = null;
        if (parts != null) { foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) { s.BeginAnimation(p, null); s.SetValue(p, 1.0); } var m = Motion.Move(g); m.BeginAnimation(TranslateTransform.YProperty, null); m.Y = 0; Motion.Cascade(parts, 0, 44, 20, 0); return; }
        g.RenderTransformOrigin = Origin; g.CacheMode = new BitmapCache(Motion.Dpi(g)); int my = turn;   // se mueve como una sola imagen: alcanza la tasa de la pantalla
        Motion.Go(s, ScaleTransform.ScaleXProperty, 1, 560, Motion.Soft, 0, .86); Motion.Go(s, ScaleTransform.ScaleYProperty, 1, 560, Motion.Soft, 0, .82); Motion.Go(Motion.Move(g), TranslateTransform.YProperty, 0, 560, Motion.Soft, 0, 46, () => { if (my == turn) g.CacheMode = null; });
    }
    void Activate()
    {
        IntPtr h = new WindowInteropHelper(w).Handle; w.Activate(); if (GetForegroundWindow() == h) return;
        uint me = GetCurrentThreadId(), it = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
        if (it == 0 || it == me) { SetForegroundWindow(h); return; }
        AttachThreadInput(me, it, true); try { SetForegroundWindow(h); w.Activate(); } finally { AttachThreadInput(me, it, false); }
    }
    // Botón de texto e interruptor, iguales en todos los paneles
    protected Button Chip(string t, bool on, Action a) { var b = new Button { Content = t, Style = Res("Main"), Padding = new Thickness(16, 10, 16, 10), FontSize = 13.5, Margin = new Thickness(8, 0, 0, 0), Background = on ? P.Acc : P.TerMid, Foreground = on ? P.OnAcc : P.InkT }; b.Click += (s, e) => a(); return b; }
    protected FrameworkElement Switch(bool on, string name, Action<bool> set)
    {
        var dot = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(6, 0, 0, 0), RenderTransform = new TranslateTransform() }; var box = new Border { Width = 54, Height = 32, CornerRadius = new CornerRadius(16), Child = dot };
        Action<bool> paint = go => { box.Background = on ? P.Acc : P.TerMid; dot.Background = on ? P.OnAcc : P.InkT; Motion.Go(dot.RenderTransform, TranslateTransform.XProperty, on ? 22 : 0, go ? 380 : 1, Motion.Soft); }; paint(false);
        return App.Clickable(box, name, () => { on = !on; paint(true); set(on); }, 1.04);
    }
    protected static Style Res(string k) { return (Style)Application.Current.FindResource(k); }
    protected void Go(string target) { Hide(); App.Open(target); }
}

// Volumen general de Windows
static class Audio
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerator { [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr p); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr p); [PreserveSig] int UnregisterControlChangeNotify(IntPtr p); [PreserveSig] int GetChannelCount(out uint n);
        [PreserveSig] int SetMasterVolumeLevel(float v, ref Guid g); [PreserveSig] int SetMasterVolumeLevelScalar(float v, ref Guid g); [PreserveSig] int GetMasterVolumeLevel(out float v); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
        [PreserveSig] int SetChannelVolumeLevel(uint c, float v, ref Guid g); [PreserveSig] int SetChannelVolumeLevelScalar(uint c, float v, ref Guid g); [PreserveSig] int GetChannelVolumeLevel(uint c, out float v); [PreserveSig] int GetChannelVolumeLevelScalar(uint c, out float v);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    static bool Use(Func<IVolume, bool> f)
    {
        object en = null, vol = null; IDevice d = null;
        try
        {
            en = new Enumerator(); if (((IEnumerator)en).GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) return false;
            Guid iid = typeof(IVolume).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out vol) != 0) return false;
            return f((IVolume)vol);
        }
        catch (COMException) { return false; }
        finally { if (vol != null) Marshal.ReleaseComObject(vol); if (d != null) Marshal.ReleaseComObject(d); if (en != null) Marshal.ReleaseComObject(en); }
    }
    static Guid none = Guid.Empty;
    public static bool Get(out float v, out bool mute) { float a = 0; bool m = false; bool ok = Use(x => x.GetMasterVolumeLevelScalar(out a) == 0 && x.GetMute(out m) == 0); v = a; mute = m; return ok; }
    public static bool Set(float v) { return Use(x => x.SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(1, v)), ref none) == 0); }
    public static bool Mute(bool m) { return Use(x => x.SetMute(m, ref none) >= 0); }
    public static int Glyph(float v, bool mute) { return mute || v <= 0 ? 0xE74F : v < .34 ? 0xE993 : v < .67 ? 0xE994 : 0xE995; }
}

// Brillo de la pantalla integrada
static class Bright
{
    static int wanted = -1; static bool busy; static readonly object Gate = new object();
    public static int Get()
    {
        try { using (var s = new ManagementObjectSearcher(@"root\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE")) foreach (ManagementObject o in s.Get()) return Convert.ToInt32(o["CurrentBrightness"]); } catch (Exception) { }
        return -1;
    }
    public static void Set(int v)
    {
        lock (Gate) { wanted = Math.Max(1, Math.Min(100, v)); if (busy) return; busy = true; }
        ThreadPool.QueueUserWorkItem(_ =>
        {
            while (true)
            {
                int n; lock (Gate) { n = wanted; wanted = -1; if (n < 0) { busy = false; return; } }
                try { using (var s = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE")) foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, (byte)n }); } catch (Exception) { }
            }
        });
    }
}

class QuickPanel : Pop
{
    const double W = 372;
    Border mediaBox, art, wifi, blue, dark; Grid artHost; TextBlock title, artist, play, vIcon, vPct, bPct, bat; Slider vol, bri; FrameworkElement briRow; bool syncing; ImageSource shown; string shownApp; bool artInit; int brightness = -2;
    Radios.Radio rWifi, rBlue;
    public QuickPanel(App a, bool t) : base(a, t) { }
    protected override string Title { get { return "Panel rápido de PastelDesk"; } }
    protected override Point Origin { get { return new Point(.8, 1); } }
    protected override IEnumerable<FrameworkElement> Parts() { var c = ((StackPanel)briRow.Parent).Children.OfType<FrameworkElement>().ToList(); return c.Take(1).Concat(tiles.Children.OfType<FrameworkElement>()).Concat(c.Skip(2)); }
    System.Windows.Controls.Primitives.UniformGrid tiles; public UIElement DarkTile { get { return dark; } }
    public Slider Volume { get { return vol; } }
    public int Brightness { get { return brightness; } }
    public string RadioState { get { return "Wi-Fi " + (rWifi == null ? "no encontrado" : rWifi.State.ToString()) + ", Bluetooth " + (rBlue == null ? "no encontrado" : rBlue.State.ToString()); } }

    protected override FrameworkElement Body()
    {
        // Música
        artHost = new Grid(); art = App.Card(52, 52, 14, P.Prim, artHost); artInit = false; title = App.L("", 14, P.Ink, FontWeights.SemiBold); artist = App.L("", 12, P.Sub, FontWeights.Normal); play = App.Icon(0xE768, 17, P.OnAcc);
        var info = App.Col(title, artist); info.Width = 126; info.VerticalAlignment = VerticalAlignment.Center;
        mediaBox = new Border { Height = 60, Margin = new Thickness(0, 0, 0, 14), Child = App.Row(art, App.M(info, 12, 0, 8, 0), app.MediaButtons(play)), Visibility = Visibility.Collapsed };
        // Botones
        wifi = Toggle(0xE701, "Wi-Fi", () => Flip(rWifi, "ms-settings:network-wifi")); blue = Toggle(0xE702, "Bluetooth", () => Flip(rBlue, "ms-settings:bluetooth")); dark = Toggle(0xE708, "Modo oscuro", app.ToggleDark);
        tiles = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(-4, 0, -4, 10) };
        foreach (var b in new[] { wifi, blue, dark, Toggle(0xEC05, "Elegir red", () => Go("ms-availablenetworks:")), Toggle(0xE7A8, "Recortar", () => Go("ms-screenclip:")), Toggle(0xF08C, "Luz nocturna", () => Go("ms-settings:nightlight")) }) tiles.Children.Add(b);
        Paint(dark, app.IsDark);
        // Brillo y volumen
        bri = new Slider { Minimum = 1, Maximum = 100, SmallChange = 5, LargeChange = 10 }; System.Windows.Automation.AutomationProperties.SetName(bri, "Brillo"); bPct = App.T("", 13, P.Ink, FontWeights.SemiBold);
        bri.ValueChanged += (s, e) => { bPct.Text = (int)bri.Value + "%"; if (!syncing) { brightness = (int)bri.Value; Bright.Set(brightness); } };
        vol = new Slider { Maximum = 100, SmallChange = 2, LargeChange = 10 }; System.Windows.Automation.AutomationProperties.SetName(vol, "Volumen"); vPct = App.T("", 13, P.Ink, FontWeights.SemiBold); vIcon = App.Icon(0xE767, 17, P.Ink);
        vol.ValueChanged += (s, e) => { vPct.Text = (int)Math.Round(vol.Value) + "%"; if (!syncing) { Audio.Set((float)(vol.Value / 100)); Audio.Mute(false); Sync(); } };
        var mute = App.Clickable(new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = vIcon }, "Silenciar o activar el sonido", () => { float v; bool m; if (Audio.Get(out v, out m)) { Audio.Mute(!m); Sync(); } });
        briRow = Line(new Border { Width = 40, Height = 40, Child = App.Icon(0xE706, 17, P.Ink) }, bri, bPct); briRow.Visibility = brightness > 0 ? Visibility.Visible : Visibility.Collapsed;
        // Pie
        bat = App.L("", 13, P.Sub, FontWeights.SemiBold); var foot = new Grid { Height = 44, Margin = new Thickness(6, 10, 0, 0) };
        var r = App.Row(App.Btn(40, 0xE771, P.Prim, P.Ink, "Fondos", app.ShowWalls), App.Btn(40, 0xE712, P.Prim, P.Ink, "Más opciones de Windows", () => { Hide(); Native.Keys(0x5B, 0x41); }), App.Btn(40, 0xE713, P.Prim, P.Ink, "Configuración", () => Go("ms-settings:"))); r.HorizontalAlignment = HorizontalAlignment.Right; foot.Children.Add(bat); foot.Children.Add(r);
        var body = App.M(App.Col(mediaBox, tiles, briRow, Line(mute, vol, vPct), foot), 20, 20, 20, 16);
        if (brightness > 0) { syncing = true; bri.Value = brightness; bPct.Text = brightness + "%"; syncing = false; }   // conserva el brillo al volver a dibujar
        Sync(true); ShowMedia(app.media.Info); PaintRadios(); return body;
    }
    FrameworkElement Line(FrameworkElement icon, Slider s, TextBlock pct)
    {
        var g = new Grid { Height = 48 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
        s.VerticalAlignment = VerticalAlignment.Center; icon.HorizontalAlignment = HorizontalAlignment.Left; pct.HorizontalAlignment = HorizontalAlignment.Right; Grid.SetColumn(s, 1); Grid.SetColumn(pct, 2); g.Children.Add(icon); g.Children.Add(s); g.Children.Add(pct); return g;
    }
    Border Toggle(int glyph, string text, Action act)
    {
        var b = new Border { Height = 74, CornerRadius = new CornerRadius(20), Background = P.Prim, Margin = new Thickness(4), Child = null };
        var i = App.Icon(glyph, 20, P.Ink); var t = App.T(text, 12, P.Ink, FontWeights.SemiBold); var c = App.Col(i, App.M(t, 0, 8, 0, 0)); c.VerticalAlignment = VerticalAlignment.Center; b.Child = c; App.Clickable(b, text, act, 1.03); return b;
    }
    void Paint(Border b, bool on) { b.Background = on ? P.Acc : P.Prim; foreach (TextBlock t in ((StackPanel)b.Child).Children) t.Foreground = on ? P.OnAcc : P.Ink; }
    void PaintRadios() { if (wifi == null) return; Paint(wifi, rWifi != null && rWifi.State == Radios.RadioState.On); Paint(blue, rBlue != null && rBlue.State == Radios.RadioState.On); }
    bool flipping; public bool Flipping { get { return flipping; } }
    async void Flip(Radios.Radio r, string settings)
    {
        if (flipping) return; if (r == null) { Go(settings); return; }
        flipping = true; var kind = r.Kind; var tile = kind == Radios.RadioKind.WiFi ? wifi : blue; var goal = r.State == Radios.RadioState.On ? Radios.RadioState.Off : Radios.RadioState.On; bool ok = false;
        try
        {
            Paint(tile, goal == Radios.RadioState.On); tile.Opacity = .65;
            if (await Media.Wait(r.SetStateAsync(goal)) == Radios.RadioAccessStatus.Allowed)
                for (int i = 0; i < 20 && !ok; i++) { await Task.Delay(200); var now = (await Media.Wait(Radios.Radio.GetRadiosAsync())).FirstOrDefault(x => x.Kind == kind); if (now == null) continue; if (kind == Radios.RadioKind.WiFi) rWifi = now; else rBlue = now; ok = now.State == goal; }
        }
        catch (Exception) { }
        flipping = false; wifi.Opacity = blue.Opacity = 1; PaintRadios(); if (!ok) Go(settings);   // si Windows no lo permitió, abre su página de ajustes
    }
    protected override void Opening() { Sync(true); var _ = LoadState(); }
    async Task LoadState()
    {
        try
        {
            int b = await Task.Run(() => Bright.Get()); brightness = b; briRow.Visibility = b > 0 ? Visibility.Visible : Visibility.Collapsed; if (b > 0) { syncing = true; bri.Value = b; bPct.Text = b + "%"; syncing = false; }
            if (rWifi == null && rBlue == null && await Media.Wait(Radios.Radio.RequestAccessAsync()) == Radios.RadioAccessStatus.Allowed)
                foreach (var r in await Media.Wait(Radios.Radio.GetRadiosAsync())) { if (r.Kind == Radios.RadioKind.WiFi) rWifi = r; else if (r.Kind == Radios.RadioKind.Bluetooth) rBlue = r; }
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
        if (force || flipping) return; PaintRadios();
    }
    public void ShowMedia(MediaInfo m)
    {
        if (mediaBox == null) return;
        var vis = m.Active && !string.IsNullOrEmpty(m.Title) ? Visibility.Visible : Visibility.Collapsed; bool moved = vis != mediaBox.Visibility; mediaBox.Visibility = vis;
        title.Text = m.Title ?? ""; artist.Text = m.Artist ?? ""; play.Text = char.ConvertFromUtf32(m.Playing ? 0xE769 : 0xE768);
        if (!artInit || !ReferenceEquals(shown, m.Art) || shownApp != m.App) { shown = m.Art; shownApp = m.App; artInit = true; ((FrameworkElement)title.Parent).Width = 126 - app.Cover(art, artHost, m, 52); }
        if (moved && IsOpen) { w.UpdateLayout(); Place(); }
    }
    protected override void Place()
    {
        var wa = App.Area; w.Width = W * Z + Shadow * 2; w.SizeToContent = SizeToContent.Height;
        double right = app.Dock != null && app.Dock.ActualWidth > 0 ? app.DockRight : wa.Right - 20;
        w.Left = test ? -20000 : Math.Min(right, wa.Right - 12) - W * Z - Shadow; w.Top = wa.Bottom - App.BarSpace - 6 - w.ActualHeight + Shadow;
    }
}

// Ventanas abiertas, para mostrarlas en la barra
class OpenWindow
{
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, System.Text.StringBuilder s, ref int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h, ref int n, System.Text.StringBuilder s);
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT p);
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct PROPERTYKEY { public Guid f; public uint id; }
    [StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public ushort vt, a, b, c; public IntPtr p, q; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PROPERTYKEY k); [PreserveSig] int GetValue(ref PROPERTYKEY k, out PROPVARIANT v); }

    public IntPtr Handle; public string Title, Aumid = "", Exe = ""; uint pid;
    static Dictionary<IntPtr, OpenWindow> seen = new Dictionary<IntPtr, OpenWindow>(); static readonly Dictionary<string, AppEntry> loose = new Dictionary<string, AppEntry>(StringComparer.OrdinalIgnoreCase);
    static readonly uint Me = (uint)Process.GetCurrentProcess().Id;
    // Una ventana minimizada puede seguir contando como activa para Windows; aquí no, para que otro clic la vuelva a abrir
    public static IntPtr Foreground() { IntPtr h = GetForegroundWindow(); return IsIconic(h) ? IntPtr.Zero : h; }
    public bool Minimized { get { return IsIconic(Handle); } }

    public static List<OpenWindow> Read()
    {
        var list = new List<OpenWindow>(); var sb = new System.Text.StringBuilder(300);
        EnumWindows((h, l) =>
        {
            if (!IsWindowVisible(h)) return true;
            int ex = Native.GetWindowLong(h, -20); bool appWin = (ex & 0x40000) != 0; if (!appWin && ((ex & 0x80) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return true;
            int cloaked; if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
            sb.Length = 0; if (GetWindowText(h, sb, sb.Capacity) == 0) return true;
            uint pid; GetWindowThreadProcessId(h, out pid); if (pid == Me) return true;
            OpenWindow o; if (!seen.TryGetValue(h, out o) || o.pid != pid) { o = new OpenWindow { Handle = h, pid = pid }; o.Identify(); }
            o.Title = sb.ToString(); list.Add(o); return true;
        }, IntPtr.Zero);
        seen = list.ToDictionary(o => o.Handle, o => o); return list;
    }
    void Identify()
    {
        Guid iid = typeof(IPropertyStore).GUID; IPropertyStore st;
        if (SHGetPropertyStoreForWindow(Handle, ref iid, out st) == 0 && st != null)
        {
            var k = new PROPERTYKEY { f = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), id = 5 }; PROPVARIANT v;
            if (st.GetValue(ref k, out v) == 0) { if (v.vt == 31) Aumid = Marshal.PtrToStringUni(v.p) ?? ""; PropVariantClear(ref v); }
            Marshal.ReleaseComObject(st);
        }
        IntPtr p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return;
        var s = new System.Text.StringBuilder(1024); int n = s.Capacity; if (QueryFullProcessImageName(p, 0, s, ref n)) Exe = s.ToString();
        if (Aumid == "") { s.Length = 0; n = s.Capacity; if (GetApplicationUserModelId(p, ref n, s) == 0) Aumid = s.ToString(); }
        CloseHandle(p);
    }
    public AppEntry Match(List<AppEntry> apps)
    {
        const StringComparison ic = StringComparison.OrdinalIgnoreCase; AppEntry a = null;
        if (Aumid != "") a = apps.FirstOrDefault(x => string.Equals(x.Id, Aumid, ic));
        if (a == null && Exe.EndsWith(@"\explorer.exe", ic)) a = apps.FirstOrDefault(x => string.Equals(x.Id, "Microsoft.Windows.Explorer", ic));
        if (a == null && Exe != "")
        {
            a = apps.FirstOrDefault(x => string.Equals(x.Target, Exe, ic));
            if (a == null) a = apps.Where(x => x.Folder != null && Exe.StartsWith(x.Folder, ic)).OrderByDescending(x => x.Folder.Length).FirstOrDefault();
        }
        if (a != null) return a;
        string key = Exe != "" ? Exe : Aumid != "" ? Aumid : Title;
        if (loose.TryGetValue(key, out a)) return a;
        string name = Title; try { if (Exe != "") { var d = FileVersionInfo.GetVersionInfo(Exe).FileDescription; name = string.IsNullOrWhiteSpace(d) ? Path.GetFileNameWithoutExtension(Exe) : d; } } catch (IOException) { }
        a = loose[key] = new AppEntry { Name = name, Target = Exe };
        if (Exe != "") { var e = a; var t = new Thread(() => { try { e.Icon = AppCatalog.IconOf(e.Target); } catch (Exception) { } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); }
        return a;
    }
    public void Activate() { if (IsIconic(Handle)) ShowWindowAsync(Handle, 9); SetForegroundWindow(Handle); }
    public void Minimize() { ShowWindowAsync(Handle, 6); }
    public void Close() { PostMessage(Handle, 0x10, IntPtr.Zero, IntPtr.Zero); }
}
