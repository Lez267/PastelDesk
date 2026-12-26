// Apps en segundo plano: los iconos que Windows guarda detrás de la flechita junto al reloj.
// Cada app le manda su icono a la barra de Windows. Aquí se recibe ese aviso, se anota y se le pasa igual a la barra original, que sigue al día.
// Los clics se le devuelven a la app, así que el menú del clic derecho es el suyo, con su opción de salir.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

class TrayItem { public IntPtr Hwnd; public uint Uid, Msg, Ver, Pid; public Guid Id; public string Tip = "", Name = "", Exe = ""; public ImageSource Icon; public bool Hidden; public int Order; }

static class Tray
{
    delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WNDCLASS { public uint style; public WndProc proc; public int a, b; public IntPtr inst, icon, cursor, back; public string menu, name; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct COPY { public IntPtr data; public int size; public IntPtr ptr; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WNDCLASS c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowExW(int ex, string c, string t, int st, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr p);
    [DllImport("user32.dll")] static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll")] static extern void PostQuitMessage(int c);
    [DllImport("user32.dll")] static extern int GetMessageW(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessageW(ref MSG m);
    [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, int ms, IntPtr f);
    [DllImport("user32.dll", SetLastError = true)] static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool SendNotifyMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessageW(string s);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int a, bool i, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, int f, StringBuilder s, ref int n);

    [DllImport("shlwapi.dll")] static extern IntPtr SHAllocShared(IntPtr d, uint n, uint pid);
    [DllImport("shlwapi.dll")] static extern IntPtr SHLockShared(IntPtr h, uint pid);
    [DllImport("shlwapi.dll")] static extern bool SHUnlockShared(IntPtr p);
    [DllImport("shlwapi.dll")] static extern bool SHFreeShared(IntPtr h, uint pid);

    const string Class = "Shell_TrayWnd"; static readonly uint Me = (uint)Process.GetCurrentProcess().Id; static readonly WndProc proc = Proc; static IntPtr win; static int beat, count; static Thread thread;
    static readonly List<TrayItem> items = new List<TrayItem>(); static readonly object Gate = new object(); public static event Action Changed; static POINT at;
    public static bool On { get { return win != IntPtr.Zero; } } public static bool Wanted { get { return Config.Get("bandeja", "1") == "1"; } }
    public static List<TrayItem> Items { get { lock (Gate) return items.Where(i => !i.Hidden && i.Msg != 0).OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(i => i.Order).ToList(); } }

    // La barra real de Windows, sin contar la ventana de aquí
    public static IntPtr Real() { IntPtr h = IntPtr.Zero; uint pid; while ((h = FindWindowExW(IntPtr.Zero, h, Class, null)) != IntPtr.Zero) { GetWindowThreadProcessId(h, out pid); if (pid != Me) return h; } return IntPtr.Zero; }

    public static void Start()
    {
        if (thread != null) return; var ready = new ManualResetEvent(false);
        thread = new Thread(() =>
        {
            var c = new WNDCLASS { proc = proc, inst = GetModuleHandleW(null), name = Class }; RegisterClassW(ref c); var r = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            win = CreateWindowExW(0x08000088, Class, "", unchecked((int)0x80000000), r.Left, r.Bottom - 48, r.Width, 48, IntPtr.Zero, IntPtr.Zero, c.inst, IntPtr.Zero); ready.Set(); if (win == IntPtr.Zero) return;
            First(); SetTimer(win, (IntPtr)1, 200, IntPtr.Zero); SendNotifyMessageW((IntPtr)0xFFFF, RegisterWindowMessageW("TaskbarCreated"), IntPtr.Zero, IntPtr.Zero);   // pide a las apps que ya estaban abiertas que vuelvan a mandar su icono
            MSG m; while (GetMessageW(out m, IntPtr.Zero, 0, 0) > 0) DispatchMessageW(ref m);
        }) { IsBackground = true, Name = "Bandeja" }; thread.SetApartmentState(ApartmentState.STA); thread.Start(); ready.WaitOne(2000);
    }
    public static void Stop() { if (thread == null) return; if (win != IntPtr.Zero) PostMessageW(win, 0x10, IntPtr.Zero, IntPtr.Zero); thread.Join(1500); thread = null; win = IntPtr.Zero; lock (Gate) items.Clear(); Tell(); }
    static void Tell() { var f = Changed; if (f != null) f(); }
    // Las apps le hablan a la primera ventana con este nombre
    static void First() { if (FindWindowExW(IntPtr.Zero, IntPtr.Zero, Class, null) != win) Native.SetWindowPos(win, (IntPtr)(-1), 0, 0, 0, 0, 0x413); }

    static IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l)
    {
        try
        {
            if (m == 0x4A) return Copy(w, l);
            if (m == 0x113) { First(); if (++beat % 10 == 0) Sweep(); return IntPtr.Zero; }
            if (m == 0x10) { DestroyWindow(h); return IntPtr.Zero; } if (m == 2) { PostQuitMessage(0); return IntPtr.Zero; }
            if (m == 0x111 || (m >= 0x400 && m < 0xC000)) { IntPtr real = Real(); if (real != IntPtr.Zero) PostMessageW(real, m, w, l); return IntPtr.Zero; }   // órdenes para la barra de Windows
        }
        catch (Exception) { }
        return DefWindowProcW(h, m, w, l);
    }
    static IntPtr Copy(IntPtr w, IntPtr l)
    {
        var c = (COPY)Marshal.PtrToStructure(l, typeof(COPY)); bool mine = false; int kind = (int)c.data.ToInt64();
        if (kind == 1 && c.size >= 40) try { mine = Icon(c.ptr, c.size); } catch (Exception) { }
        if (kind == 3 && c.size >= 28) { IntPtr where = Where(c.ptr); if (where != IntPtr.Zero) return where; }
        IntPtr real = Real(), r = IntPtr.Zero; if (kind == 0 && real != IntPtr.Zero && c.size == 64 && Edge(c, w, real, out r)) return r; if (real != IntPtr.Zero) SendMessageTimeoutW(real, 0x4A, w, l, 2, 1500, out r); return mine ? (IntPtr)1 : r;
    }
    // Preguntas sobre el lugar de la barra: la respuesta viene en memoria compartida con esta ventana, así que se repite para la original y se copia de vuelta
    static bool Edge(COPY c, IntPtr w, IntPtr real, out IntPtr r)
    {
        const int Size = 40; r = IntPtr.Zero; IntPtr mem = Marshal.ReadIntPtr(c.ptr, 48); if (mem == IntPtr.Zero) return false; uint pid; GetWindowThreadProcessId(real, out pid); IntPtr src = SHLockShared(mem, Me); if (src == IntPtr.Zero) return false;
        IntPtr copy = SHAllocShared(src, Size, pid); if (copy == IntPtr.Zero) { SHUnlockShared(src); return false; } IntPtr msg = Marshal.AllocHGlobal(64), cd = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(COPY)));
        try
        {
            var b = new byte[64]; Marshal.Copy(c.ptr, b, 0, 64); Marshal.Copy(b, 0, msg, 64); Marshal.WriteIntPtr(msg, 48, copy); Marshal.StructureToPtr(new COPY { data = c.data, size = 64, ptr = msg }, cd, false); SendMessageTimeoutW(real, 0x4A, w, cd, 2, 1500, out r);
            IntPtr back = SHLockShared(copy, pid); if (back != IntPtr.Zero) { var o = new byte[Size]; Marshal.Copy(back, o, 0, Size); Marshal.Copy(o, 0, src, Size); SHUnlockShared(back); } return true;
        }
        finally { SHUnlockShared(src); SHFreeShared(copy, pid); Marshal.FreeHGlobal(msg); Marshal.FreeHGlobal(cd); }
    }
    static uint U(IntPtr p, int at, int size) { return at + 4 <= size ? unchecked((uint)Marshal.ReadInt32(p, at)) : 0; }
    static TrayItem Find(IntPtr h, uint uid, Guid id) { return id != Guid.Empty ? items.FirstOrDefault(i => i.Id == id) : items.FirstOrDefault(i => i.Hwnd == h && i.Uid == uid); }
    static Guid G(IntPtr p, int at, int size) { if (at + 16 > size) return Guid.Empty; var b = new byte[16]; Marshal.Copy(p + at, b, 0, 16); return new Guid(b); }

    // Mensaje: marca, orden y los datos del icono (siempre en su forma de 32 bits)
    static bool Icon(IntPtr p, int size)
    {
        if (U(p, 0, size) != 0x34753423) return false; uint cmd = U(p, 4, size); IntPtr n = p + 8; int s = size - 8; IntPtr h = (IntPtr)unchecked((int)U(n, 4, s)); uint uid = U(n, 8, s), fl = U(n, 12, s); Guid id = (fl & 0x20) != 0 ? G(n, 936, s) : Guid.Empty;
        lock (Gate)
        {
            var it = Find(h, uid, id); if (cmd == 2) { if (it != null) items.Remove(it); } else if (cmd == 4) { if (it != null) it.Ver = U(n, 800, s); return it != null; } else if (cmd > 1) return false;
            else
            {
                if (it == null) { if (cmd == 1) return false; if (!IsWindow(h)) return false; it = new TrayItem { Order = count++ }; Owner(it, h); if (FromWindows(it, id)) return false; items.Add(it); }
                if (h != IntPtr.Zero) it.Hwnd = h; it.Uid = uid; it.Id = id; if ((fl & 1) != 0) it.Msg = U(n, 16, s);
                if ((fl & 4) != 0 && s >= 280) { it.Tip = (Marshal.PtrToStringUni(n + 24, 128) ?? "").Split('\0')[0].Trim(); if (it.Tip != "" && (it.Name == "" || Generic.Contains(Path.GetFileNameWithoutExtension(it.Exe).ToLowerInvariant()))) it.Name = it.Tip.Split('\n')[0]; }
                if ((fl & 2) != 0) { var im = Picture((IntPtr)unchecked((int)U(n, 20, s))); if (im != null) it.Icon = im; }
                if ((fl & 8) != 0 && (U(n, 284, s) & 1) != 0) it.Hidden = (U(n, 280, s) & 1) != 0;
            }
        }
        Tell(); return true;
    }
    // Red, sonido y batería de Windows ya están en el panel rápido
    static bool FromWindows(TrayItem i, Guid id) { return i.Exe.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase) && id.ToString().StartsWith("7820ae7", StringComparison.OrdinalIgnoreCase); }
    static readonly string[] Generic = { "javaw", "java", "pythonw", "python", "electron", "node", "dotnet", "explorer", "rundll32" };   // programas que abren a otros: su nombre no dice cuál es
    static void Owner(TrayItem it, IntPtr h)
    {
        uint pid; GetWindowThreadProcessId(h, out pid); it.Pid = pid; IntPtr p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return;
        try { var s = new StringBuilder(1024); int n = s.Capacity; if (QueryFullProcessImageNameW(p, 0, s, ref n)) it.Exe = s.ToString(); } finally { CloseHandle(p); }
        try { var v = FileVersionInfo.GetVersionInfo(it.Exe); string d = (v.FileDescription ?? "").Trim(), q = (v.ProductName ?? "").Trim(); it.Name = d == "" || d.Length > 34 ? q != "" && q.Length <= 34 ? q : Path.GetFileNameWithoutExtension(it.Exe) : d; } catch (Exception) { if (it.Exe != "") it.Name = Path.GetFileNameWithoutExtension(it.Exe); }
    }
    static ImageSource Picture(IntPtr icon) { if (icon == IntPtr.Zero) return null; try { var b = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); var f = new CachedBitmap(b, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); f.Freeze(); return f; } catch (Exception) { return null; } }
    // Apps que se cerraron sin despedirse
    static void Sweep() { int n; lock (Gate) n = items.RemoveAll(i => !IsWindow(i.Hwnd)); if (n > 0) Tell(); }
    // Una app pregunta dónde está su icono, para abrir su ventana ahí: donde se hizo el último clic
    static IntPtr Where(IntPtr p)
    {
        TrayItem it; lock (Gate) it = Find((IntPtr)Marshal.ReadInt32(p, 16), unchecked((uint)Marshal.ReadInt32(p, 20)), Guid.Empty); if (it == null || at.x == 0 && at.y == 0) return IntPtr.Zero;
        int k = Marshal.ReadInt32(p, 4), x = k == 1 ? at.x - 12 : 24, y = k == 1 ? at.y - 12 : 24; return (IntPtr)unchecked((int)((ushort)x | ((uint)(ushort)y << 16)));
    }

    // Le pasa el clic a la app. Falso si Windows no lo permite (apps abiertas como administrador)
    public static bool Click(TrayItem i, bool right, bool twice = false)
    {
        GetCursorPos(out at); AllowSetForegroundWindow(i.Pid); Func<uint, bool> send = m =>
        {
            IntPtr w, l; if (i.Ver >= 4) { w = (IntPtr)unchecked((int)((ushort)at.x | ((uint)(ushort)at.y << 16))); l = (IntPtr)unchecked((int)(m | (i.Uid & 0xFFFF) << 16)); } else { w = (IntPtr)(long)i.Uid; l = (IntPtr)(long)m; }
            return PostMessageW(i.Hwnd, i.Msg, w, l);
        };
        if (right) return send(0x204) && send(0x205) && (i.Ver < 3 || send(0x7B)); if (twice) return send(0x203) && send(0x202); return send(0x201) && send(0x202) && (i.Ver < 3 || send(0x400));
    }
}

// El cuadrito que se abre sobre la flechita
class TrayPanel : Pop
{
    const double Cell = 40, Pad = 10; double W = 180; StackPanel list; TextBlock hint; string shown;
    public TrayPanel(App a, bool t) : base(a, t) { }
    protected override string Title { get { return "Apps en segundo plano de PastelDesk"; } }
    protected override Point Origin { get { return new Point(.5, 1); } }
    protected override FrameworkElement Body()
    {
        hint = new TextBlock { FontSize = 12.5, Foreground = P.Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 4, 6, 6) }; list = new StackPanel(); var v = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = list, MaxHeight = Math.Max(120, Math.Min(400, (App.Area.Height - App.BarSpace) / Z - 90)) }; Motion.SmoothScroll(v); shown = null; Fill();
        return App.M(App.Col(hint, v), Pad, Pad, Pad, Pad);
    }
    protected override void Opening() { shown = null; Fill(); app.TurnMore(true); }
    protected override void Closed() { Hold(false); app.TurnMore(false); }
    // Con el menú de una app abierto (clic derecho), este panel se queda: se cierra con la flechita o con un clic en otro lado
    [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; } [StructLayout(LayoutKind.Sequential)] struct RC { public int l, t, r, b; }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); [DllImport("user32.dll")] static extern bool GetCursorPos(out PT p); [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(PT p); [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int f); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RC r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    bool held; DispatcherTimer clicks; protected override bool Held { get { return held; } }
    static bool Pressed() { return ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8001) != 0; }
    void Hold(bool on)
    {
        held = on; if (!on) { if (clicks != null) clicks.Stop(); return; } Pressed();   // olvida el clic que lo abrió
        if (clicks == null) { clicks = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) }; clicks.Tick += (s, e) => { PT p; if (Pressed() && GetCursorPos(out p) && Elsewhere(WindowFromPoint(p))) Hide(); }; } clicks.Start();
    }
    // Ni este panel, ni la barra, ni el menú de una app
    internal bool Elsewhere(IntPtr h)
    {
        h = GetAncestor(h, 2); if (h == IntPtr.Zero) return true; uint pid; GetWindowThreadProcessId(h, out pid); if (pid == (uint)Process.GetCurrentProcess().Id) return h != new WindowInteropHelper(w).Handle && h != new WindowInteropHelper(app.Dock).Handle;
        var c = new StringBuilder(64); GetClassName(h, c, 64); string n = c.ToString(); if (n == "#32768") return false; if (n.StartsWith("Shell_") || n == "Progman" || n == "WorkerW") return true; var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds; RC r;
        bool floats = (Native.GetWindowLong(h, -20) & 8) != 0 && (Native.GetWindowLong(h, -16) & 0xC00000) != 0xC00000; return !(floats && GetWindowRect(h, out r) && (long)(r.r - r.l) * (r.b - r.t) < (long)s.Width * s.Height / 2);   // algunas apps dibujan su propio menú: una ventana chica, sin título y siempre encima
    }
    public void Fill()
    {
        if (list == null) return; var all = Tray.Items; string key = string.Join("|", all.Select(i => i.Order + i.Name + i.Tip + (i.Icon == null ? 0 : i.Icon.GetHashCode())).ToArray()); if (key == shown) return; shown = key;
        int cols = all.Count > 16 ? 6 : all.Count > 12 ? 5 : 4; W = cols * Cell + Pad * 2; hint.Text = "No hay apps en segundo plano."; hint.Visibility = all.Count == 0 ? Visibility.Visible : Visibility.Collapsed; list.Children.Clear(); StackPanel row = null; int n = 0;
        foreach (var i0 in all)
        {
            var i = i0; if (n++ % cols == 0) list.Children.Add(row = App.Row()); var src = i.Icon ?? Own(i.Exe); FrameworkElement ic = src != null ? new Image { Source = src, Width = 18, Height = 18 } : (FrameworkElement)App.Icon(0xE7FC, 17, P.Ink); if (src != null) RenderOptions.SetBitmapScalingMode(ic, BitmapScalingMode.HighQuality);
            var chip = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(9), Background = Behind(src), Child = ic }; ic.HorizontalAlignment = HorizontalAlignment.Center; ic.VerticalAlignment = VerticalAlignment.Center;
            var b = new Button { Style = Res("Tile"), Width = Cell - 2, Height = Cell - 2, Margin = new Thickness(1), Tag = i, ToolTip = i.Tip != "" ? i.Tip : i.Name, Content = chip }; ToolTipService.SetInitialShowDelay(b, 250); ToolTipService.SetPlacement(b, System.Windows.Controls.Primitives.PlacementMode.Top);
            System.Windows.Automation.AutomationProperties.SetName(b, i.Name); b.Click += (s, e) => Press(i, false); b.MouseDoubleClick += (s, e) => { if (e.ChangedButton == MouseButton.Left) Press(i, false, true); }; b.MouseRightButtonUp += (s, e) => { Press(i, true); e.Handled = true; }; b.KeyDown += (s, e) => { if (e.Key == Key.Apps || (e.SystemKey == Key.F10 || e.Key == Key.F10) && Keyboard.Modifiers == ModifierKeys.Shift) { Press(i, true); e.Handled = true; } }; row.Children.Add(b);
        }
        if (w != null) { w.UpdateLayout(); Move(); }
    }
    // Muchos iconos son de un solo color, blanco o negro: se les pone un fondo donde se distingan
    Brush Behind(ImageSource s)
    {
        var b = s as BitmapSource; if (b == null) return Brushes.Transparent; var f = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); int n = f.PixelWidth, m = f.PixelHeight; var px = new byte[n * m * 4]; f.CopyPixels(px, n * 4, 0); double sum = 0, all = 0; for (int i = 0; i < px.Length; i += 4) { double a = px[i + 3] / 255.0; all += a; sum += a * (px[i] * .11 + px[i + 1] * .59 + px[i + 2] * .3) / 255; }
        double l = all > 0 ? sum / all : .5; return !P.Dark && l > .62 ? P.Ink : P.Dark && l < .22 ? P.Sub : Brushes.Transparent;
    }
    static ImageSource Own(string exe) { try { using (var i = System.Drawing.Icon.ExtractAssociatedIcon(exe)) { var b = Imaging.CreateBitmapSourceFromHIcon(i.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b; } } catch (Exception) { return null; } }
    void Press(TrayItem i, bool right, bool twice = false) { Hold(right); if (Tray.Click(i, right, twice)) return; hint.Visibility = Visibility.Visible; hint.Text = i.Name + " está abierta como administrador y Windows no deja controlarla desde aquí. Usa Ver la barra de Windows."; }
    protected override void Place()
    {
        var wa = App.Area; w.Width = W * Z + Shadow * 2; w.SizeToContent = SizeToContent.Height; double mid = wa.Right - 200; var b = app.moreAt; if (!test && b != null && b.IsVisible) try { mid = app.Dock.Left + b.TranslatePoint(new Point(b.ActualWidth / 2, 0), app.Dock).X; } catch (InvalidOperationException) { }
        w.Left = test ? -20000 : Math.Max(wa.Left + 8, Math.Min(wa.Right - 12 - W * Z, mid - W * Z / 2)) - Shadow; w.Top = wa.Bottom - App.BarSpace - 6 - w.ActualHeight + Shadow;
    }
}
