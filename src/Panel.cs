// Estilos compartidos, base de los paneles, volumen, brillo y lista de ventanas abiertas.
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
    protected virtual bool Held { get { return false; } }   // sigue abierto aunque otra ventana tome el foco

    [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; } [StructLayout(LayoutKind.Sequential)] struct RC { public int l, t, r, b; }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); [DllImport("user32.dll")] static extern bool GetCursorPos(out PT p); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RC r);
    bool OverBar(int x, int y) { RC r; return app.Dock.IsVisible && GetWindowRect(new WindowInteropHelper(app.Dock).Handle, out r) && x >= r.l && x < r.r && y >= r.t && y < r.b; }
    // Con un clic en la barra, el panel espera: el botón decide si se cierra. Un toque del panel táctil es tan corto que ya terminó cuando se pierde el foco
    DateTime touched; bool AtBar { get { PT p; return GetCursorPos(out p) && OverBar(p.x, p.y); } }
    bool Pressing { get { if (!AtBar) return false; if (Mouse.LeftButton == MouseButtonState.Pressed || (GetAsyncKeyState(1) & 0x8000) != 0) touched = DateTime.Now; return (DateTime.Now - touched).TotalMilliseconds < 200; } }
    // La orilla del panel solo es sombra: los clics que caen ahí pasan al botón de la barra que está debajo
    IntPtr Edge(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled)
    {
        if (msg != 0x84) return IntPtr.Zero; int v = unchecked((int)lp.ToInt64()), x = (short)v, y = (short)(v >> 16); RC r; if (!GetWindowRect(h, out r)) return IntPtr.Zero; double m = Shadow * Motion.Dpi(w);
        if (x >= r.l + m && x < r.r - m && y >= r.t + m && y < r.b - m || !OverBar(x, y)) return IntPtr.Zero; handled = true; return (IntPtr)(-1);
    }
    public void Toggle() { if (IsOpen) Hide(); else Show(); }
    public void Hide()
    {
        if (!open) return; open = false; if (watch != null) watch.Stop(); Closed(); app.PanelClosed(); int my = ++turn;
        if (test || !Motion.On) { w.Hide(); return; }
        var g = (FrameworkElement)w.Content; var s = Size(g); g.CacheMode = new BitmapCache(Motion.Dpi(g)); if (App.Peeking) { Together(g, s, false, () => { if (my == turn) w.Hide(); }); return; } Motion.Go(s, ScaleTransform.ScaleXProperty, .95, 150, Motion.In); Motion.Go(s, ScaleTransform.ScaleYProperty, .95, 150, Motion.In); Motion.Go(Motion.Move(g), TranslateTransform.YProperty, 16, 150, Motion.In);
        Motion.Go(g, UIElement.OpacityProperty, 0, 130, Motion.In, 20, null, () => { if (my == turn) w.Hide(); });
    }
    // En pantalla completa se mueve igual que la barra, como si fueran una sola pieza
    static void Together(FrameworkElement g, ScaleTransform s, bool on, Action done)
    {
        g.RenderTransformOrigin = new Point(.5, 1); foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Motion.Go(s, p, on ? 1 : .97, on ? 460 : 220, on ? Motion.Out : Motion.In);
        Motion.Go(g, UIElement.OpacityProperty, on ? 1 : 0, on ? 120 : 110, on ? Motion.Out : null, on ? 0 : 110); Motion.Go(Motion.Move(g), TranslateTransform.YProperty, on ? 0 : 60, on ? 460 : 220, on ? Motion.Out : Motion.In, 0, null, done);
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
            w.SourceInitialized += (s, e) => HwndSource.FromHwnd(new WindowInteropHelper(w).Handle).AddHook(Edge);
            if (!test) w.Deactivated += (s, e) => { if (Held) return; if (AtBar) touched = DateTime.Now; else Hide(); };
            Hook(); w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && !e.Handled) { Hide(); e.Handled = true; } };
            Build(null);
        }
        Renew(); turn++; open = true; Opening(); var g = (FrameworkElement)w.Content; bool back = w.IsVisible; if (!test && Motion.On && !back) { g.BeginAnimation(UIElement.OpacityProperty, null); g.Opacity = 0; }
        Place(); w.Show(); w.UpdateLayout(); Place(); if (test) w.Left = -20000; shownAt = DateTime.Now;
        if (test) return;
        Animate(g, back); Activate(); Opened();
        if (watch == null)
        {
            watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            watch.Tick += (s, e) => { if (!Held && !Pressing && (DateTime.Now - shownAt).TotalMilliseconds > 700 && GetForegroundWindow() != new WindowInteropHelper(w).Handle) Hide(); };
        }
        watch.Start();
    }
    // Crece desde la barra con un resorte, o sus piezas entran en cascada
    void Animate(FrameworkElement g, bool back)
    {
        if (!Motion.On) { g.Opacity = 1; return; }
        var s = Size(g); if (back) { int at = turn; Motion.Go(g, UIElement.OpacityProperty, 1, 120, Motion.Out); Motion.Go(s, ScaleTransform.ScaleXProperty, 1, 300, Motion.Out); Motion.Go(s, ScaleTransform.ScaleYProperty, 1, 300, Motion.Out); Motion.Go(Motion.Move(g), TranslateTransform.YProperty, 0, 300, Motion.Out, 0, null, () => { if (at == turn) g.CacheMode = null; }); return; }   // se abrió otra vez mientras se cerraba: sigue desde donde iba
        var parts = Parts(); if (App.Peeking && parts == null) { int at = turn; foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) { s.BeginAnimation(p, null); s.SetValue(p, .97); } var y = Motion.Move(g); y.BeginAnimation(TranslateTransform.YProperty, null); y.Y = 60; g.CacheMode = new BitmapCache(Motion.Dpi(g)); Together(g, s, true, () => { if (at == turn) g.CacheMode = null; }); return; }
        Motion.Go(g, UIElement.OpacityProperty, 1, 150, Motion.Out, 0, 0); g.CacheMode = null;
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
            en = Sound.Devices(); if (((IEnumerator)en).GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) return false;
            Guid iid = typeof(IVolume).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out vol) != 0) return false;
            return f((IVolume)vol);
        }
        catch (COMException) { return false; }
        finally { if (vol != null) Marshal.ReleaseComObject(vol); if (d != null) Marshal.ReleaseComObject(d); }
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

    static int count; public readonly int Born = ++count; public IntPtr Handle; public string Title, Aumid = "", Exe = ""; uint pid;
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
