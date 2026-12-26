// Instalador y desinstalador de PastelDesk. Se instala solo para la persona que lo abre, sin permisos de administrador y sin internet.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("Instalador de PastelDesk")]
[assembly: AssemblyProduct("PastelDesk")]

// ---------- Lo que se hace en la PC ----------
static class Pack
{
    public static string Id = "PastelDesk", Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "PastelDesk"); public static bool Probe, Fresh;   // Probe: ensayo en otra carpeta
    // Si ya está instalado, se usa la carpeta donde quedó
    public static void Find() { try { using (var k = Registry.CurrentUser.OpenSubKey(UninstallKey + Id)) { var d = k == null ? null : k.GetValue("InstallLocation") as string; if (!string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "PastelDesk.exe"))) Dir = d; } } catch (Exception) { } }
    // El programa pesa poco; el resto es para los fondos que se guardan en alta resolución
    public static long Need = 300;
    static string Room(string dir) { var i = new DriveInfo(Path.GetPathRoot(dir)); long free = i.AvailableFreeSpace >> 20; return free >= Need ? null : "Falta espacio en el disco " + i.Name.TrimEnd('\\') + ". Se necesitan " + Need + " MB y quedan " + free + " MB."; }
    // Cambia la carpeta; devuelve por qué no se puede, o null
    public static string Pick(string dir)
    {
        string made = null;
        try
        {
            dir = Path.GetFullPath(dir).TrimEnd('\\'); if (!string.Equals(Path.GetFileName(dir), "PastelDesk", StringComparison.OrdinalIgnoreCase)) dir = Path.Combine(dir + "\\", "PastelDesk");
            if (dir.StartsWith("\\\\") || new DriveInfo(Path.GetPathRoot(dir)).DriveType != DriveType.Fixed) return "Elige una carpeta en un disco de esta PC.";
            if (!Directory.Exists(dir)) { Directory.CreateDirectory(dir); made = dir; } string t = Path.Combine(dir, "prueba-" + Guid.NewGuid().ToString("N") + ".tmp"); File.WriteAllText(t, ""); File.Delete(t); string few = Room(dir); if (few != null) return few; Dir = dir; return null;
        }
        catch (UnauthorizedAccessException) { return "No se puede escribir en esa carpeta. Elige otra."; } catch (Exception e) { return e.Message; }
        finally { if (made != null) try { Directory.Delete(made); } catch (Exception) { } }
    }
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";
    static readonly Assembly Me = Assembly.GetExecutingAssembly();
    public static string Version { get { var v = Me.GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; } }
    static string Exe { get { return Path.Combine(Dir, "PastelDesk.exe"); } } static string Remover { get { return Path.Combine(Dir, "Desinstalar.exe"); } }
    public static bool Installed { get { return File.Exists(Exe); } } static bool HasData { get { return File.Exists(Path.Combine(Dir, "config.txt")); } }
    static string StartLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Id + ".lnk"); } }
    static string DeskLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Id + ".lnk"); } }
    public static bool OnDesk { get { return File.Exists(DeskLink); } }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SystemParametersInfoW")] static extern bool GetWall(int a, int n, StringBuilder s, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SystemParametersInfoW")] static extern bool SetWall(int a, int n, string s, int f);

    // Por qué no se puede instalar aquí, o null
    public static string Problem()
    {
        if (!Environment.Is64BitOperatingSystem) return "PastelDesk necesita Windows de 64 bits.";
        using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { int b; if (k != null && int.TryParse(k.GetValue("CurrentBuildNumber") as string, out b) && b < 17763) return "PastelDesk necesita Windows 10 (versión 1809) o más nuevo."; } return null;
    }
    static int Run(string file, string args, int ms, out string said)
    {
        using (var p = Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })) { var r = p.StandardOutput.ReadToEndAsync(); if (!p.WaitForExit(ms)) { said = ""; return -1; } said = r.Result; return p.ExitCode; }
    }
    // La copia que abre con Windows, si hay
    static string Task_() { try { string t; if (Run("schtasks.exe", "/query /tn PastelDesk /xml", 8000, out t) == 0) { var m = Regex.Match(t, "<Command>(.*?)</Command>"); if (m.Success) return System.Net.WebUtility.HtmlDecode(m.Groups[1].Value); } using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) { var v = k == null ? null : k.GetValue("PastelDesk") as string; return v == null ? null : v.Trim('"'); } } catch (Exception) { return null; } }
    public static bool AtStart { get { return Task_() != null; } }
    static List<Process> Open(string dir)
    {
        var l = new List<Process>(); foreach (var p in Process.GetProcessesByName("PastelDesk")) { try { if (dir == null || string.Equals(Path.GetDirectoryName(p.MainModule.FileName), dir, StringComparison.OrdinalIgnoreCase)) l.Add(p); } catch (Exception) { } } return l;
    }
    // Otra copia de PastelDesk que ya se usaba en otra carpeta, para conservar lo que tiene
    public static string Old()
    {
        if (HasData || Fresh) return null; var l = new List<string>(); foreach (var p in Open(null)) try { l.Add(p.MainModule.FileName); } catch (Exception) { }
        l.Add(Task_()); return l.Where(f => !string.IsNullOrEmpty(f)).Select(f => Path.GetDirectoryName(f)).FirstOrDefault(d => !string.Equals(d, Dir, StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(d, "config.txt")));
    }
    static void Close()
    {
        string dir = Probe ? Dir : null; if (Open(dir).Count == 0) return; EventWaitHandle c; if (EventWaitHandle.TryOpenExisting("PastelDesk.Cerrar", out c)) using (c) c.Set();
        for (int i = 0; i < 60 && Open(dir).Count > 0; i++) Thread.Sleep(200); if (Open(dir).Count > 0) throw new IOException("PastelDesk sigue abierto. Ciérralo desde su menú y vuelve a intentar.");
    }
    static void Try(Action a) { for (int i = 0; ; i++) try { a(); return; } catch (IOException) { if (i > 14) throw; Thread.Sleep(200); } catch (UnauthorizedAccessException) { if (i > 14) throw; Thread.Sleep(200); } }
    static void Extract(string res, string file) { using (var s = Me.GetManifestResourceStream(res)) using (var o = File.Create(file)) s.CopyTo(o); }

    public static void Install(bool start, bool desk, bool only, Action<string, double> say)
    {
        foreach (var t0 in Directory.GetFiles(Path.GetTempPath(), "PastelDesk-desinstalar-*.exe")) try { File.Delete(t0); } catch (Exception) { }
        if (!Installed) { string few = Room(Dir); if (few != null) throw new IOException(few); } string old = Old(); bool had = HasData; say("Preparando...", .08); Close(); Directory.CreateDirectory(Dir);
        // El programa nuevo se escribe aparte y se cambia al final: si algo falla, queda el que había
        say("Copiando el programa...", .3); string fresh = Exe + ".nuevo", back = Path.Combine(Dir, "PastelDesk.anterior.exe"); Extract("app", fresh); File.Delete(back);
        if (File.Exists(Exe)) Try(() => File.Replace(fresh, Exe, back)); else Try(() => File.Move(fresh, Exe));
        try
        {
            string ready = Path.Combine(Dir, "fondos", "preparados"); Directory.CreateDirectory(ready); foreach (var r in Me.GetManifestResourceNames().Where(x => x.StartsWith("s/"))) Extract(r, Path.Combine(ready, r.Substring(2)));
            string me = Me.Location; if (!string.Equals(me, Remover, StringComparison.OrdinalIgnoreCase)) Try(() => File.Copy(me, Remover, true));
            if (old != null) { say("Pasando tus ajustes...", .55); Bring(old); } else if (!had) File.WriteAllLines(Path.Combine(Dir, "config.txt"), new[] { "diseno=2", "soloBarra=" + (only ? "1" : "0") });
            say("Creando los accesos...", .72); Link(StartLink); if (desk) Link(DeskLink); else Unlink(DeskLink); Register();
            say("Terminando...", .88); string t; if (!Probe) Run(Exe, "--inicio " + (start ? "si" : "no"), 15000, out t);
        }
        catch (Exception) { if (File.Exists(back)) try { File.Copy(back, Exe, true); } catch (Exception) { } throw; }
        try { File.Delete(back); } catch (Exception) { } say("Listo", 1);
    }
    // Copia (no mueve) lo personal de la otra carpeta
    static void Bring(string old)
    {
        Action<string, string> all = (sub, mask) => { string a = Path.Combine(old, sub), b = Path.Combine(Dir, sub); if (!Directory.Exists(a)) return; Directory.CreateDirectory(b); foreach (var f in Directory.GetFiles(a, mask)) File.Copy(f, Path.Combine(b, Path.GetFileName(f)), true); };
        foreach (var n in new[] { "recordatorios.txt" }) if (File.Exists(Path.Combine(old, n))) File.Copy(Path.Combine(old, n), Path.Combine(Dir, n), true);
        all("fondos", "pastel-*.png"); all("fondos", "anterior.jpg"); all("carpetas", "*.*"); File.Copy(Path.Combine(old, "config.txt"), Path.Combine(Dir, "config.txt"), true);
        // El fondo puesto pasa a ser el de la carpeta nueva
        string w = Wall(), f0 = Path.Combine(old, "fondos"), to = Path.Combine(Dir, "fondos", Path.GetFileName(w)); if (!Probe && w != "" && w.StartsWith(f0, StringComparison.OrdinalIgnoreCase) && File.Exists(to)) SetWall(20, 0, to, 3);
    }
    static string Wall() { var s = new StringBuilder(600); GetWall(0x73, s.Capacity, s, 0); return s.ToString(); }
    static object Shell(string link, out Type t) { t = Type.GetTypeFromProgID("WScript.Shell"); var sh = Activator.CreateInstance(t); return t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { link }); }
    static void Link(string link)
    {
        Type t; var s = Shell(link, out t); Action<string, object> set = (k, v) => s.GetType().InvokeMember(k, BindingFlags.SetProperty, null, s, new[] { v });
        set("TargetPath", Exe); set("WorkingDirectory", Dir); set("Description", "Personaliza tu escritorio"); s.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, s, null);
    }
    static void Unlink(string link) { if (!File.Exists(link)) return; Type t; var s = Shell(link, out t); var to = s.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, s, null) as string; if (string.Equals(to, Exe, StringComparison.OrdinalIgnoreCase)) File.Delete(link); }
    static void Register()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey + Id))
        {
            k.SetValue("DisplayName", Id); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", "PastelDesk"); k.SetValue("DisplayIcon", Exe); k.SetValue("InstallLocation", Dir);
            k.SetValue("UninstallString", "\"" + Remover + "\" --desinstalar"); k.SetValue("QuietUninstallString", "\"" + Remover + "\" --desinstalar --silencioso"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
            k.SetValue("EstimatedSize", (int)((new FileInfo(Exe).Length + new FileInfo(Remover).Length) / 1024));
        }
    }
    public static void Launch() { Process.Start(new ProcessStartInfo(Exe) { WorkingDirectory = Dir, UseShellExecute = true }); }

    // Quita solo lo que puso el instalador o creó el programa; cualquier otro archivo se queda
    public static void Uninstall(bool data, Action<string, double> say)
    {
        say("Cerrando PastelDesk...", .1); Close(); say("Restaurando Windows...", .35); string t; if (File.Exists(Exe)) Run(Exe, "--limpiar", 25000, out t);
        say("Quitando archivos...", .65); Unlink(StartLink); Unlink(DeskLink); string p = Path.Combine(Dir, "fondos"), r = Path.Combine(p, "preparados"), c = Path.Combine(Dir, "carpetas");
        Action<string, string> del = (d, m) => { if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, m)) { var g = f; Try(() => File.Delete(g)); } };
        del(r, "*.cso"); del(r, "inicio.perfil"); del(p, "pastel-*.png"); del(p, "pastel-*.tmp"); del(p, "fondo-*.png"); del(p, "fondo-*.jpg"); del(p, "anterior.jpg"); if (!File.Exists(Path.Combine(c, "lista.txt"))) del(c, "carpeta-*.ico");
        del(Dir, "PastelDesk.exe*"); del(Dir, "PastelDesk.anterior.exe"); del(Dir, "errores.txt"); del(Dir, "*.txt.tmp"); if (data) { del(Dir, "config.txt"); del(Dir, "recordatorios.txt"); } del(Dir, "Desinstalar.exe");
        foreach (var d in new[] { r, p, c, Dir }) if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Try(() => Directory.Delete(d));
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey + Id, false); say("Listo", 1);
    }
}

// El cuadro de Windows para elegir una carpeta
static class Folder
{
    [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class Dialog { }
    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDialog
    {
        [PreserveSig] int Show(IntPtr owner); void SetFileTypes(uint n, IntPtr p); void SetFileTypeIndex(uint i); void GetFileTypeIndex(out uint i); void Advise(IntPtr e, out uint c); void Unadvise(uint c); void SetOptions(uint o); void GetOptions(out uint o); void SetDefaultFolder(IItem i); void SetFolder(IItem i); void GetFolder(out IItem i); void GetCurrentSelection(out IItem i); void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string s); void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string s); void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string s); void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string s); void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string s); void GetResult(out IItem i);
    }
    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IItem { void BindToHandler(IntPtr b, ref Guid h, ref Guid r, out IntPtr p); void GetParent(out IItem i); void GetDisplayName(uint k, [MarshalAs(UnmanagedType.LPWStr)] out string s); }
    public static string Ask(IntPtr owner)
    {
        var d = (IDialog)new Dialog(); uint o; d.GetOptions(out o); d.SetOptions(o | 0x20 | 0x40 | 0x800); d.SetTitle("Elige dónde instalar PastelDesk"); if (d.Show(owner) != 0) return null; IItem i; string s; d.GetResult(out i); i.GetDisplayName(0x80058000, out s); return s;
    }
}

// ---------- La ventana ----------
class Setup : Window
{
    const string Look = @"<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Grid.Resources>
  <Style x:Key='F'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border Margin='-4' CornerRadius='18' BorderThickness='2' BorderBrush='@INK'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='Main' TargetType='Button'><Setter Property='FocusVisualStyle' Value='{StaticResource F}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='@ONACC'/><Setter Property='Background' Value='@ACC'/><Setter Property='FontSize' Value='15'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Height' Value='50'/><Setter Property='Padding' Value='22,0'/>
   <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='b' CornerRadius='16' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='.9'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='.78'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='CheckBox'><Setter Property='FocusVisualStyle' Value='{StaticResource F}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='@INK'/><Setter Property='FontSize' Value='14'/><Setter Property='Margin' Value='0,0,0,8'/>
   <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><Border CornerRadius='16' Background='@CARD' Padding='16,0' Height='54'><Grid><ContentPresenter VerticalAlignment='Center' Margin='0,0,62,0'/><Border x:Name='t' Width='48' Height='28' CornerRadius='14' Background='@OFF' HorizontalAlignment='Right'><Ellipse x:Name='k' Width='18' Height='18' Fill='@KNOB' HorizontalAlignment='Left' Margin='5,0'/></Border></Grid></Border>
    <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='t' Property='Background' Value='@ACC'/><Setter TargetName='k' Property='Fill' Value='@ONACC'/><Setter TargetName='k' Property='HorizontalAlignment' Value='Right'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
 </Grid.Resources>
 <Border CornerRadius='30' Background='@SURF' Margin='22'><Border.Effect><DropShadowEffect BlurRadius='22' ShadowDepth='4' Direction='270' Opacity='.28'/></Border.Effect></Border>
 <StackPanel Margin='50,50,50,48'>
  <Grid><Image x:Name='pic' Width='64' Height='64' HorizontalAlignment='Left'/><Button x:Name='x' Style='{StaticResource Main}' Background='@CARD' Foreground='@INK' Width='40' Height='40' Padding='0' HorizontalAlignment='Right' VerticalAlignment='Top' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='12' Content='&#xE711;' AutomationProperties.Name='Cerrar'/></Grid>
  <TextBlock x:Name='title' FontSize='26' FontWeight='SemiBold' Foreground='@INK' Margin='0,18,0,0' TextWrapping='Wrap'/>
  <TextBlock x:Name='sub' FontSize='14' Foreground='@SUB' Margin='0,6,0,20' TextWrapping='Wrap' LineHeight='20'/>
  <StackPanel x:Name='opts'/>
  <Border x:Name='bar' Height='10' CornerRadius='5' Background='@CARD' Margin='0,4,0,24' Visibility='Collapsed'><Border x:Name='fill' Height='10' CornerRadius='5' Background='@ACC' HorizontalAlignment='Left' Width='10'/></Border>
  <Button x:Name='go' Style='{StaticResource Main}' IsDefault='True' Margin='0,10,0,0'/>
 </StackPanel></Grid>";
    readonly TextBlock title, sub; readonly StackPanel opts; readonly Border bar, fill; readonly Button go; readonly bool remove; bool busy, done; CheckBox a, b, c; public int Code = 1;
    public Setup(bool remove, bool dark)
    {
        this.remove = remove; string x = Look; var col = dark ? new[] { "#EEF0F8", "#111830", "#9DB1F1", "#252A3B", "#5E3565", "#F3D3F5", "#171921", "#A9B0C6" } : new[] { "#101B33", "#F3F4FA", "#1B3377", "#D5DDF1", "#E3BAE4", "#45194B", "#F3F4FA", "#4B5573" };
        int i = 0; foreach (var n in new[] { "@INK", "@ONACC", "@ACC", "@CARD", "@OFF", "@KNOB", "@SURF", "@SUB" }) x = x.Replace(n, col[i++]);
        Title = remove ? "Desinstalar PastelDesk" : "Instalar PastelDesk"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.Height; Width = 484; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); UseLayoutRounding = true;
        var g = (Grid)XamlReader.Parse(x); Content = g; title = (TextBlock)g.FindName("title"); sub = (TextBlock)g.FindName("sub"); opts = (StackPanel)g.FindName("opts"); bar = (Border)g.FindName("bar"); fill = (Border)g.FindName("fill"); go = (Button)g.FindName("go");
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icono")) { var f = BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames; Icon = f[0]; ((Image)g.FindName("pic")).Source = f.OrderByDescending(q => q.PixelWidth).First(); } RenderOptions.SetBitmapScalingMode(g, BitmapScalingMode.HighQuality);
        ((Button)g.FindName("x")).Click += (s, e) => { if (!busy) Close(); }; KeyDown += (s, e) => { if (e.Key == Key.Escape && !busy) Close(); }; MouseLeftButtonDown += (s, e) => DragMove(); Closing += (s, e) => e.Cancel = busy; go.Click += (s, e) => { if (done) { if (!remove) Pack.Launch(); Close(); } else Work(); }; Start();
    }
    CheckBox Opt(string t, bool on) { var k = new CheckBox { Content = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap }, IsChecked = on }; System.Windows.Automation.AutomationProperties.SetName(k, t); opts.Children.Add(k); return k; }
    void Start()
    {
        if (remove) { title.Text = "Desinstalar PastelDesk"; Sub(""); a = Opt("Borrar también mis notas y ajustes", false); go.Content = "Desinstalar"; return; }
        string p = Pack.Problem(); if (p != null) { title.Text = "No se puede instalar aquí"; sub.Text = p; go.Content = "Cerrar"; done = true; go.Click += (s, e) => { }; blocked = true; return; }
        bool had = Pack.Installed, old = Pack.Old() != null; title.Text = had ? "Actualizar PastelDesk" : "Instalar PastelDesk"; Sub("Versión " + Pack.Version);
        a = Opt("Abrir al iniciar Windows", !(had || old) || Pack.AtStart); b = Opt("Acceso directo en el escritorio", Pack.OnDesk); if (!had && !old) c = Opt("Usar solo la barra de PastelDesk", true); go.Content = had ? "Actualizar" : "Instalar"; Where(!had);
    }
    // Carpeta donde queda, con su botón para cambiarla
    void Where(bool change)
    {
        var ink = go.Background; var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        path = new TextBlock { FontSize = 13, Foreground = sub.Foreground, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) }; var l = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; l.Children.Add(new TextBlock { Text = "Carpeta", FontSize = 14, Foreground = title.Foreground }); l.Children.Add(path); g.Children.Add(l); Dir();
        if (change) { var k = new Button { Content = "Cambiar", Style = go.Style, Height = 36, FontSize = 13, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(12, 0, -4, 0), VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(k, 1); g.Children.Add(k); k.Click += (s, e) => { string f = Folder.Ask(new System.Windows.Interop.WindowInteropHelper(this).Handle); if (f == null) return; string bad = Pack.Pick(f); Dir(); if (bad != null) path.Text += "\n" + bad; }; }
        opts.Children.Insert(0, new Border { CornerRadius = new CornerRadius(16), Background = bar.Background, Padding = new Thickness(16, 10, 16, 11), Margin = new Thickness(0, 0, 0, 8), Child = g });
    }
    TextBlock path; void Dir() { path.Text = Pack.Dir.Replace("\\", "\\\u200B"); }
    void Sub(string t) { sub.Text = t; title.Margin = new Thickness(0, 18, 0, t == "" ? 18 : 0); sub.Visibility = t == "" ? Visibility.Collapsed : Visibility.Visible; }
    bool blocked;
    public void Say(string t, double v) { Sub(t); double to = Math.Max(10, 384 * v); fill.BeginAnimation(WidthProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(380)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); }
    void Work()
    {
        if (blocked) { Close(); return; } busy = true; title.Text = remove ? "Quitando PastelDesk" : "Instalando PastelDesk"; bool x = a.IsChecked == true, y = b != null && b.IsChecked == true, z = c == null || c.IsChecked == true; opts.Visibility = go.Visibility = Visibility.Collapsed; bar.Visibility = Visibility.Visible;
        Action<string, double> say = (t, v) => { Dispatcher.BeginInvoke(new Action(() => Say(t, v))); Thread.Sleep(220); };
        var th = new Thread(() => { string bad = null; try { if (remove) Pack.Uninstall(x, say); else Pack.Install(x, y, z, say); Thread.Sleep(350); } catch (Exception e) { bad = e.Message; } Dispatcher.BeginInvoke(new Action(() => End(bad, x))); }); th.SetApartmentState(ApartmentState.STA); th.IsBackground = true; th.Start();
    }
    public void End(string bad, bool x)
    {
        busy = false; bar.Visibility = Visibility.Collapsed; go.Visibility = Visibility.Visible; if (bad != null) { title.Text = remove ? "No se pudo quitar" : "No se pudo instalar"; Sub(bad); go.Content = "Volver a intentar"; return; }
        opts.Visibility = Visibility.Collapsed; done = true; Code = 0; title.Text = remove ? "PastelDesk se quitó" : "PastelDesk está listo"; Sub(""); go.Content = remove ? "Cerrar" : "Abrir PastelDesk"; go.Focus();
    }
}

static class Program
{
    static bool Dark { get { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k != null && k.GetValue("AppsUseLightTheme") is int && (int)k.GetValue("AppsUseLightTheme") == 0; } }
    static string Point(string d) { if (!File.Exists(Path.Combine(d, "PastelDesk.exe")) && !File.Exists(Path.Combine(d, "Desinstalar.exe"))) return "Ahí no está PastelDesk."; Pack.Dir = d; return null; }
    [STAThread]
    static int Main(string[] a)
    {
        bool remove = a.Contains("--desinstalar"), quiet = a.Contains("--silencioso"); string log = Path.Combine(Path.GetTempPath(), "PastelDesk-instalador.txt"); Pack.Find();
#if PRUEBA
        int nm = Array.IndexOf(a, "--necesita"); if (nm >= 0) Pack.Need = long.Parse(a[nm + 1]);
#endif
        int cd = Array.IndexOf(a, "--carpeta"); string nope = cd >= 0 && cd + 1 < a.Length ? remove ? Point(a[cd + 1]) : Pack.Pick(a[cd + 1]) : null;
#if PRUEBA
        int at = Array.IndexOf(a, "--ensayo"); if (at >= 0) { Pack.Probe = true; Pack.Id = "PastelDesk Prueba"; if (a[at + 1] != "-") Pack.Dir = a[at + 1]; else Pack.Find(); } at = Array.IndexOf(a, "--foto"); if (at >= 0) { Photo(a[at + 1]); return 0; }
#endif
        // Para poder borrar su carpeta, el desinstalador trabaja desde una copia temporal
        string me = Assembly.GetExecutingAssembly().Location;
        if (remove && cd < 0 && File.Exists(Path.Combine(Path.GetDirectoryName(me), "PastelDesk.exe")) && Path.GetFileName(me) == "Desinstalar.exe") Pack.Dir = Path.GetDirectoryName(me);
        if (remove && string.Equals(Path.GetDirectoryName(me), Pack.Dir, StringComparison.OrdinalIgnoreCase)) { string t = Path.Combine(Path.GetTempPath(), "PastelDesk-desinstalar-" + Process.GetCurrentProcess().Id + ".exe"); File.Copy(me, t, true); Process.Start(new ProcessStartInfo(t, string.Join(" ", a.Concat(cd < 0 ? new[] { "--carpeta", Pack.Dir } : new string[0]).Select(x => x.Contains(" ") ? "\"" + x + "\"" : x).ToArray())) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return 0; }
        bool first; using (var m = new Mutex(true, "PastelDesk.Instalador", out first))
        {
            if (!first) return 0; if (remove) Thread.Sleep(500);
            if (quiet)
            {
                try { string bad = nope ?? (remove ? null : Pack.Problem()); if (bad != null) throw new Exception(bad); if (remove) Pack.Uninstall(a.Contains("--borrar-datos"), (t, v) => { }); else { Pack.Install(!a.Contains("--sin-inicio"), a.Contains("--escritorio") || Pack.OnDesk, !a.Contains("--dos-barras"), (t, v) => { }); if (!Pack.Probe && !a.Contains("--sin-abrir")) Pack.Launch(); } File.Delete(log); return 0; }
                catch (Exception e) { File.WriteAllText(log, e.ToString()); return 1; }
            }
            var w = new Setup(remove, Dark); new Application { ShutdownMode = ShutdownMode.OnMainWindowClose }.Run(w); return w.Code;
        }
    }
#if PRUEBA
    static void Photo(string file)
    {
        Pack.Fresh = true; Pack.Id = "PastelDesk Prueba"; var l = new List<BitmapSource>(); foreach (bool dark in new[] { false, true }) for (int k = 0; k < 5; k++)
        {
            var w = new Setup(k == 3 || k == 4, dark) { Left = -9000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false }; w.Show(); if (k == 1) { ((StackPanel)((Grid)w.Content).FindName("opts")).Visibility = Visibility.Collapsed; ((Button)((Grid)w.Content).FindName("go")).Visibility = Visibility.Collapsed; ((Border)((Grid)w.Content).FindName("bar")).Visibility = Visibility.Visible; ((Border)((Grid)w.Content).FindName("fill")).Width = 180; w.Title = "x"; w.Say("Copiando el programa...", .47); ((TextBlock)((Grid)w.Content).FindName("title")).Text = "Instalando PastelDesk"; } if (k == 2 || k == 4) w.End(null, false); w.UpdateLayout();
            var r = new RenderTargetBitmap(484, 650, 96, 96, PixelFormats.Pbgra32); r.Render((Visual)w.Content); l.Add(r); w.Close();
        }
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawRectangle(new SolidColorBrush(Color.FromRgb(120, 130, 160)), null, new Rect(0, 0, 2420, 1300)); for (int i = 0; i < l.Count; i++) d.DrawImage(l[i], new Rect(i % 5 * 484, i / 5 * 650, 484, 650)); }
        var o = new RenderTargetBitmap(2420, 1300, 96, 96, PixelFormats.Pbgra32); o.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(o)); using (var f = File.Create(file)) e.Save(f);
    }
#endif
}
