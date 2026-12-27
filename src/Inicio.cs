// Menú Inicio propio de PastelDesk: apps instaladas, buscador de apps y ajustes, fijadas y apagado.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

class AppEntry : INotifyPropertyChanged
{
    public string Name, Id, Target, Folder;
    ImageSource icon;
    public ImageSource Icon { get { return icon; } set { icon = value; var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs("Icon")); } }
    public event PropertyChangedEventHandler PropertyChanged;
}

// Lee la misma lista de apps que usa Windows (shell:AppsFolder)
static class AppCatalog
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    static extern int SHCreateItemFromParsingName(string path, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

    static object Com(object o, string name, BindingFlags f, params object[] a) { return o.GetType().InvokeMember(name, f, null, o, a); }

    public static List<AppEntry> Read()
    {
        object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        object items = Com(Com(shell, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder"), "Items", BindingFlags.InvokeMethod);
        int n = (int)Com(items, "Count", BindingFlags.GetProperty);
        var list = new List<AppEntry>();
        for (int i = 0; i < n; i++)
        {
            object it = Com(items, "Item", BindingFlags.InvokeMethod, i); if (it == null) continue;
            string name = (string)Com(it, "Name", BindingFlags.GetProperty), id = (string)Com(it, "Path", BindingFlags.GetProperty);
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(id) || id.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
            if (name.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Desinstalar", StringComparison.OrdinalIgnoreCase)) continue;
            var a = new AppEntry { Name = name, Id = id };
            try { a.Target = Com(it, "ExtendedProperty", BindingFlags.InvokeMethod, "System.Link.TargetParsingPath") as string; } catch (Exception) { }
            // La carpeta sirve para reconocer apps que abren su ventana desde otro .exe (Steam, por ejemplo)
            if (!string.IsNullOrEmpty(a.Target) && a.Target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !a.Target.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase)) { int cut = a.Target.LastIndexOf('\\'); if (cut > 12) a.Folder = a.Target.Substring(0, cut + 1); }
            list.Add(a);
        }
        return list.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static ImageSource LoadIcon(string id) { return IconOf("shell:AppsFolder\\" + id); }
    public static ImageSource IconOf(string path)
    {
        Guid iid = typeof(IShellItemImageFactory).GUID; IShellItemImageFactory f; IntPtr hbm = IntPtr.Zero;
        if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out f) != 0 || f == null) return null;
        try
        {
            if (f.GetImage(new SIZE { cx = 96, cy = 96 }, 4 | 1, out hbm) != 0 || hbm == IntPtr.Zero) return null;
            var b = Imaging.CreateBitmapSourceFromHBitmap(hbm, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            if (b.Format.BitsPerPixel == 32)   // conserva la transparencia del icono
            {
                var px = new byte[b.PixelWidth * b.PixelHeight * 4]; b.CopyPixels(px, b.PixelWidth * 4, 0);
                // Windows entrega unos iconos con el color ya multiplicado por la transparencia y otros no; confundirlos deja bordes de colores
                bool alpha = false, plain = false; for (int i = 0; i < px.Length; i += 4) { int a = px[i + 3]; if (a != 0) { alpha = true; if (Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])) > a + 1) { plain = true; break; } } }
                if (alpha) b = BitmapSource.Create(b.PixelWidth, b.PixelHeight, 96, 96, plain ? PixelFormats.Bgra32 : PixelFormats.Pbgra32, null, px, b.PixelWidth * 4);
                if (plain) b = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0);
            }
            b.Freeze(); return b;
        }
        finally { if (hbm != IntPtr.Zero) DeleteObject(hbm); Marshal.ReleaseComObject(f); }
    }
}

// Un toque a la tecla Windows (sola) abre el menú. No guarda ni envía lo que se escribe; Win+E, Win+D, etc. siguen igual.
static class WinKey
{
    delegate IntPtr Proc(int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Proc p, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
    static readonly Proc Keep = Hook; static IntPtr handle; static bool down, other; static Action tap;

    internal static int VolumeKey = -100000;   // última vez que se usó una tecla de volumen
    public static bool Active { get { return handle != IntPtr.Zero; } }
    public static void Start(Action onTap) { tap = onTap; if (!Active) handle = SetWindowsHookEx(13, Keep, GetModuleHandle(null), 0); }
    public static void Stop() { if (Active) UnhookWindowsHookEx(handle); handle = IntPtr.Zero; down = false; }
    // 3 es el modo exclusivo de algunos juegos, donde nada se puede ver encima
    internal static bool FullScreen() { return Solo.MainFull(); } static int State() { int s; return SHQueryUserNotificationState(out s) == 0 ? s : 5; }

    static IntPtr Hook(int n, IntPtr w, IntPtr l)
    {
        if (n >= 0 && (Marshal.ReadInt32(l, 8) & 0x10) == 0 && Handle(Marshal.ReadInt32(l), (int)w == 0x100 || (int)w == 0x104)) return (IntPtr)1;
        return CallNextHookEx(handle, n, w, l);
    }
    static bool Handle(int vk, bool press)
    {
        if (press && vk >= 0xAD && vk <= 0xAF) VolumeKey = Environment.TickCount;
        bool win = vk == 0x5B || vk == 0x5C;
        if (win && press) { if (!down || (GetAsyncKeyState(vk) & 0x8000) == 0) other = false; down = true; return false; }
        if (!win) { if (press) other = true; return false; }
        bool alone = down && !other; down = false;
        if (!alone || State() == 3) return false;
        // Una tecla sin uso antes de soltar Windows evita que también se abra el menú original
        Native.keybd_event(0xE8, 0, 0, UIntPtr.Zero); Native.keybd_event(0xE8, 0, 2, UIntPtr.Zero); Native.keybd_event((byte)vk, 0, 3, UIntPtr.Zero);
        tap(); return true;
    }
}

class StartMenu : Pop
{
    [DllImport("secur32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserNameEx(int f, System.Text.StringBuilder s, ref int n);
    const double W = 664;
    TextBox q; TextBlock hint; StackPanel home, found; WrapPanel pinned, all, hits; ScrollViewer scroll; List<AppEntry> apps = new List<AppEntry>(); DateTime loadedAt; bool loading;
    public int IconsReady; public List<AppEntry> Apps { get { return apps; } } public TextBox Query { get { return q; } } public WrapPanel Hits { get { return hits; } }
    public StartMenu(App a, bool testing) : base(a, testing) { Load(); }
    protected override string Title { get { return "Inicio de PastelDesk"; } }

    void Load()
    {
        if (loading) return; loading = true; var ui = Dispatcher.CurrentDispatcher; var old = apps.GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First());
        var t = new Thread(() =>
        {
            try
            {
                // Las apps que ya se conocían se conservan, para no volver a leer sus iconos
                var list = AppCatalog.Read().Select(x => { AppEntry o; return old.TryGetValue(x.Id, out o) && o.Name == x.Name ? o : x; }).ToList(); List<string> first = null;
                ui.Invoke(new Action(() => { apps = list; loadedAt = DateTime.Now; first = Pins(); if (w != null) Fill(); }));
                foreach (var x in list.OrderBy(x => first.Contains(x.Id) ? 0 : 1)) if (x.Icon == null) { try { x.Icon = AppCatalog.LoadIcon(x.Id); } catch (Exception) { } }
                IconsReady = list.Count(x => x.Icon != null);
            }
            catch (Exception) { }
            finally { ui.BeginInvoke(new Action(() => loading = false)); }
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
    }
    public void Reload() { Load(); }
    protected override void Hook()
    {
        w.PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape && q.Text != "") { q.Text = ""; e.Handled = true; }
            else if (e.Key == Key.Enter && q.IsKeyboardFocused && first != null && q.Text.Trim() != "") { first(); e.Handled = true; }
            else if (e.Key == Key.Down && q.IsKeyboardFocused) { var p = q.Text.Trim() == "" ? (pinned.Children.Count > 0 ? pinned : all) : found.Children.OfType<Panel>().FirstOrDefault(); var b = p != null ? p.Children.OfType<Button>().FirstOrDefault() : null; if (b != null) b.Focus(); e.Handled = true; }
        };
        w.PreviewTextInput += (s, e) => { if (!q.IsKeyboardFocused && e.Text.Trim() != "") { q.Focus(); q.Text += e.Text; q.CaretIndex = q.Text.Length; e.Handled = true; } };
    }
    protected override void Opening() { if ((DateTime.Now - loadedAt).TotalMinutes > 3) Load(); q.Text = ""; scroll.ScrollToTop(); }
    protected override void Opened() { q.Focus(); Keyboard.Focus(q); }
    protected override void Place()
    {
        var wa = App.Area; w.Width = W * Z + Shadow * 2; w.Height = Math.Min(700 * Z, wa.Height - App.BarSpace - 18) + Shadow * 2;
        w.Left = test ? -20000 : wa.Left + (wa.Width - w.Width) / 2; w.Top = wa.Bottom - App.BarSpace - 6 - w.Height + Shadow;
    }

    // ---------- Dibujo ----------
    TextBlock Head(string s) { return new TextBlock { Text = s, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = P.Ink, Margin = new Thickness(10, 14, 0, 8) }; }
    protected override FrameworkElement Body()
    {
        string text = q == null ? "" : q.Text;
        // Buscador
        q = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = P.Ink, CaretBrush = P.Ink, FontSize = 17, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null };
        System.Windows.Automation.AutomationProperties.SetName(q, "Buscar apps y ajustes");
        hint = new TextBlock { Text = "Busca apps y ajustes", FontSize = 17, Foreground = P.Sub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0), IsHitTestVisible = false };
        var box = new Grid(); box.Children.Add(hint); box.Children.Add(q);
        var lens = App.M(App.Icon(0xE721, 18, P.Ink), 18, 0, 14, 0); DockPanel.SetDock(lens, Dock.Left);
        var bar = new DockPanel(); bar.Children.Add(lens); bar.Children.Add(box);
        var search = new Border { Height = 52, CornerRadius = new CornerRadius(18), Background = P.Prim, Child = bar, Margin = new Thickness(0, 0, 0, 4) }; DockPanel.SetDock(search, Dock.Top);
        // Pie: usuario, carpetas, configuración y apagado
        string user = UserName(); var un = App.M(App.T(user, 15, P.Ink, FontWeights.SemiBold), 12, 0, 0, 0); un.MaxWidth = 260;
        var who = App.M(App.Row(App.Card(44, 44, 14, P.TerMid, App.T(user.Substring(0, 1).ToUpper(), 18, P.InkT, FontWeights.Bold)), un), 6, 0, 0, 0); who.HorizontalAlignment = HorizontalAlignment.Left;
        var acts = App.Row(App.Btn(44, 0xE8A5, P.Prim, P.Ink, "Documentos", () => Go(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))), App.Btn(44, 0xE896, P.Prim, P.Ink, "Descargas", () => Go("shell:Downloads")),
            App.Btn(44, 0xE771, P.Prim, P.Ink, "Fondos", app.ShowWalls), App.Btn(44, 0xE713, P.Prim, P.Ink, "Configuración", () => Go("ms-settings:")), App.Btn(44, 0xE7E8, P.Acc, P.OnAcc, "Apagar, reiniciar o suspender", app.PowerMenu)); acts.HorizontalAlignment = HorizontalAlignment.Right;
        var foot = new Grid { Height = 54, Margin = new Thickness(0, 10, 0, 0) }; foot.Children.Add(who); foot.Children.Add(acts); DockPanel.SetDock(foot, Dock.Bottom);
        // Apps
        pinned = new WrapPanel(); all = new WrapPanel(); hits = new WrapPanel(); home = App.Col(Head("Fijadas"), pinned, Head("Todas las apps"), all);
        found = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 10, 0, 0) }; var both = new Grid(); both.Children.Add(home); both.Children.Add(found);
        scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = both, Focusable = false }; Motion.SmoothScroll(scroll);
        var dock = new DockPanel { Margin = new Thickness(20) }; dock.Children.Add(search); dock.Children.Add(foot); dock.Children.Add(Motion.Edges(scroll, P.Surf));
        q.TextChanged += (s, e) => Filter(); Fill(); q.Text = text; return dock;
    }
    static string UserName()
    {
        var s = new System.Text.StringBuilder(256); int n = s.Capacity;
        try { if (GetUserNameEx(3, s, ref n) && s.Length > 0) return s.ToString(); } catch (Exception) { }
        return Environment.UserName.Length > 0 ? Environment.UserName : "Usuario";
    }

    Button Tile(AppEntry a)
    {
        var img = new Image { Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); img.SetBinding(Image.SourceProperty, new Binding("Icon") { Source = a });
        var sp = new StackPanel { Margin = new Thickness(4, 6, 4, 0) };
        sp.Children.Add(new Border { Width = 50, Height = 50, CornerRadius = new CornerRadius(16), Background = P.Prim, Child = img });
        sp.Children.Add(new TextBlock { Text = a.Name, FontSize = 12, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 33, Margin = new Thickness(0, 5, 0, 0) });
        var b = new Button { Style = Res("Tile"), Width = 102, Height = 102, Content = sp, Tag = a, ToolTip = a.Name.Length > 26 ? a.Name : null };
        System.Windows.Automation.AutomationProperties.SetName(b, a.Name);
        var sc = new ScaleTransform(1, 1); var box = (Border)sp.Children[0]; box.RenderTransform = sc; box.RenderTransformOrigin = new Point(.5, .5);
        Action<double, double, IEasingFunction> to = (v, ms, ease) => { Motion.Go(sc, ScaleTransform.ScaleXProperty, v, ms, ease); Motion.Go(sc, ScaleTransform.ScaleYProperty, v, ms, ease); };
        b.MouseEnter += (s, e) => { to(1.12, 480, Motion.Bouncy); Motion.Radius(box, 25, 480, Motion.Soft); }; b.MouseLeave += (s, e) => { to(1, 420, Motion.Soft); Motion.Radius(box, 16, 420, Motion.Soft); }; b.PreviewMouseLeftButtonDown += (s, e) => to(.9, 110, Motion.Out);
        b.Click += (s, e) => Launch(a);
        var m = new ContextMenu(); m.Items.Add(new MenuItem());
        m.Opened += (s, e) => { m.Items.Clear(); bool p = Pins().Contains(a.Id), d = app.InDock(a.Id); m.Items.Add(App.MI(d ? "Quitar de la barra" : "Fijar en la barra", () => app.PinDock(a.Id, !d))); m.Items.Add(App.MI(p ? "Quitar de fijadas" : "Fijar arriba", () => Pin(a, !p))); };
        b.ContextMenu = m; return b;
    }
    void Fill()
    {
        pinned.Children.Clear(); all.Children.Clear(); var ids = Pins();
        foreach (var id in ids) { var a = apps.FirstOrDefault(x => x.Id == id); if (a != null) pinned.Children.Add(Tile(a)); }
        foreach (var a in apps) all.Children.Add(Tile(a));
        home.Children[0].Visibility = pinned.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (q.Text.Trim() != "") Filter();
    }
    void Filter()
    {
        string t = q.Text.Trim(); hint.Visibility = q.Text == "" ? Visibility.Visible : Visibility.Collapsed;
        home.Visibility = t == "" ? Visibility.Visible : Visibility.Collapsed; found.Visibility = t == "" ? Visibility.Collapsed : Visibility.Visible;
        found.Children.Clear(); hits.Children.Clear(); first = null; if (t == "") return;
        var ap = Search(t).Take(18).ToList(); foreach (var a in ap) hits.Children.Add(Tile(a));
        int rank; tune = new StackPanel(); var se = Settings.Find(t, out rank).Take(6).ToList(); foreach (var s0 in se) { var s = s0; tune.Children.Add(Row(s.Glyph, s.Name, () => Go(s.Open))); }
        // Arriba va lo que más se parece a lo escrito; Enter abre lo primero
        bool settings = se.Count > 0 && (ap.Count == 0 || rank == 0 && Near(ap[0].Name, t) > 0 || rank == 1 && Near(ap[0].Name, t) > 1);
        Action showApps = () => { if (ap.Count == 0) return; found.Children.Add(Head("Apps")); found.Children.Add(hits); }, showSettings = () => { if (se.Count == 0) return; found.Children.Add(Head("Ajustes de Windows")); found.Children.Add(tune); };
        if (settings) { showSettings(); showApps(); first = () => Go(se[0].Open); } else { showApps(); showSettings(); if (ap.Count > 0) first = () => Launch(ap[0]); }
        if (first == null) found.Children.Add(new TextBlock { Text = "No hay apps ni ajustes con ese nombre.", FontSize = 15, Foreground = P.Ink, Margin = new Thickness(10, 8, 0, 14) });
        found.Children.Add(Row(0xE8B7, "Buscar archivos con Windows", () => { Hide(); Native.Keys(0x5B, 0x53); }));
        found.Children.Add(Row(0xE774, "Buscar «" + t + "» en Google", () => Go("https://www.google.com/search?q=" + Uri.EscapeDataString(t))));
        scroll.ScrollToTop();
    }
    Action first; StackPanel tune; public StackPanel Tune { get { return tune; } }
    // 0: empieza con lo escrito. 1: empieza alguna de sus palabras. 2: lo trae en medio
    static int Near(string name, string t) { int i = CultureInfo.CurrentCulture.CompareInfo.IndexOf(name, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace); return i == 0 ? 0 : i > 0 && name[i - 1] == ' ' ? 1 : 2; }
    // Sin importar mayúsculas ni acentos; primero las que empiezan con lo escrito
    public IEnumerable<AppEntry> Search(string t)
    {
        var ci = CultureInfo.CurrentCulture.CompareInfo; const CompareOptions o = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        return apps.Select(a => new { a, i = ci.IndexOf(a.Name, t, o) }).Where(x => x.i >= 0).OrderBy(x => x.i == 0 ? 0 : x.a.Name[x.i - 1] == ' ' ? 1 : 2).ThenBy(x => x.a.Name.Length).Select(x => x.a);
    }
    Button Row(int glyph, string s, Action act)
    {
        var i = App.Icon(glyph, 17, P.Ink); i.Margin = new Thickness(16, 0, 14, 0);
        var sp = new StackPanel { Orientation = Orientation.Horizontal }; sp.Children.Add(i); sp.Children.Add(new TextBlock { Text = s, FontSize = 15, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 520, TextTrimming = TextTrimming.CharacterEllipsis });
        var b = new Button { Style = Res("Tile"), Height = 46, Content = sp, Margin = new Thickness(0, 4, 8, 0) }; b.Click += (x, e) => act(); return b;
    }

    // ---------- Acciones ----------
    void Launch(AppEntry a) { Hide(); App.OpenApp(a); }
    internal List<string> Pins()
    {
        string s = Config.Get("fijadas", null); if (s != null) return s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        // La primera vez usa lo que ya tienes anclado en la barra de tareas y algunas apps comunes
        var names = new List<string>();
        try { names.AddRange(Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"), "*.lnk").Select(Path.GetFileNameWithoutExtension)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        names.AddRange(new[] { "Google Chrome", "File Explorer", "Explorador de archivos", "Steam", "Discord", "Spotify", "Settings", "Configuración", "Epic Games Launcher", "Xbox", "Word", "Excel", "PowerPoint", "Calculator", "Calculadora", "Photos", "Fotos", "Notepad", "Bloc de notas" });
        return names.Select(n => apps.FirstOrDefault(a => string.Equals(a.Name, n, StringComparison.CurrentCultureIgnoreCase))).Where(a => a != null).Select(a => a.Id).Distinct().Take(12).ToList();
    }
    void Pin(AppEntry a, bool on)
    {
        var l = Pins(); l.Remove(a.Id); if (on) l.Add(a.Id); Config.Set("fijadas", string.Join("|", l.ToArray())); Fill();
    }
}
