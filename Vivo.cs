// Fondo en movimiento: una ventana detrás de los iconos del escritorio, dibujada por la tarjeta gráfica.
// Se detiene con juegos, con ventanas que tapan el escritorio, con la sesión bloqueada y con batería.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;

static class Live
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int f, int ms, out IntPtr r);
    [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int key, byte a, int f);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT p, int f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int size; public RECT all, work; public int flags; }
    class Host : WF.NativeWindow { protected override void WndProc(ref WF.Message m) { if (m.Msg == 0x84) { m.Result = (IntPtr)(-1); return; } if (m.Msg == 0x14) { m.Result = (IntPtr)1; return; } base.WndProc(ref m); } }

    static readonly object gate = new object(); static readonly AutoResetEvent wake = new AutoResetEvent(false);
    static Thread th; static Look goal, from; static bool animate; static int round; static volatile bool locked;
    public static volatile int Fps = 30; public static volatile bool OnBattery;
    public static readonly ManualResetEvent Covered = new ManualResetEvent(false);   // ya hay algo dibujado encima del fondo normal
    public static volatile string State = "apagado"; public static volatile int Measured; public static volatile string Error = "";
    public static IntPtr Window { get; private set; }

    public static void Start() { SystemEvents.SessionSwitch += (s, e) => { if (e.Reason == SessionSwitchReason.SessionLock) locked = true; else if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false; }; }
    // Deja el fondo en movimiento, o lo quita si k es null
    public static void Set(Look k) { lock (gate) { animate = k != null; if (k != null && (goal == null || !k.Same(goal))) { from = null; goal = k; round++; } Run(); } }
    // Pasa de un fondo a otro. Entre claro y oscuro, el nuevo crece en un círculo desde la barra
    public static void Change(Look a, Look b) { lock (gate) { Covered.Reset(); from = a; goal = b; round++; Run(); } }
    public static void Stop() { Thread t; lock (gate) { animate = false; from = goal = null; round++; t = th; } wake.Set(); if (t != null) t.Join(1500); }
    static void Run() { wake.Set(); if (th != null || goal == null) return; th = new Thread(Loop) { IsBackground = true, Name = "Fondo" }; th.SetApartmentState(ApartmentState.STA); th.Start(); }

    static RECT Screen() { var i = new MONITORINFO { size = Marshal.SizeOf(typeof(MONITORINFO)) }; GetMonitorInfo(MonitorFromPoint(new POINT(), 1), ref i); return i.all; }
    // Busca el lugar entre los iconos y el fondo normal; cambia según la versión de Windows
    static IntPtr Parent(out IntPtr icons)
    {
        IntPtr pm = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null), r; icons = IntPtr.Zero; if (pm == IntPtr.Zero) return pm;
        SendMessageTimeout(pm, 0x052C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out r);
        icons = FindWindowEx(pm, IntPtr.Zero, "SHELLDLL_DefView", null); if (icons != IntPtr.Zero) return pm;   // Windows 11 reciente
        for (IntPtr h = IntPtr.Zero; (h = FindWindowEx(IntPtr.Zero, h, "WorkerW", null)) != IntPtr.Zero;) if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return FindWindowEx(IntPtr.Zero, h, "WorkerW", null);
        return IntPtr.Zero;
    }
    static Host Open(RECT s)
    {
        IntPtr icons, p = Parent(out icons); if (p == IntPtr.Zero) throw new InvalidOperationException("No encontré el escritorio de Windows.");
        var w = new Host(); w.CreateHandle(new WF.CreateParams { Caption = "Fondo de PastelDesk", Style = unchecked((int)0x84000000), ExStyle = 0x80000 | 0x20 | 0x80 | 0x08000000, X = s.l, Y = s.t, Width = s.r - s.l, Height = s.b - s.t });
        SetLayeredWindowAttributes(w.Handle, 0, 255, 2); Native.SetWindowLong(w.Handle, -16, 0x44000000); if (SetParent(w.Handle, p) == IntPtr.Zero && Marshal.GetLastWin32Error() != 0) { w.DestroyHandle(); throw new InvalidOperationException("Windows no dejó poner el fondo detrás de los iconos."); }
        var o = new POINT { x = s.l, y = s.t }; ScreenToClient(p, ref o); Native.SetWindowPos(w.Handle, icons, o.x, o.y, s.r - s.l, s.b - s.t, 0x10); return w;
    }
    static bool Covers(RECT s)
    {
        var c = new StringBuilder(64);
        for (int j = 0; j < 5; j++) for (int i = 0; i < 7; i++)
        {
            IntPtr h = GetAncestor(WindowFromPoint(new POINT { x = s.l + (s.r - s.l) * (2 * i + 1) / 14, y = s.t + (s.b - s.t) * (2 * j + 1) / 10 }), 2); if (h == IntPtr.Zero) continue;
            c.Length = 0; GetClassName(h, c, 64); string n = c.ToString(); if (n == "Progman" || n == "WorkerW") return false;
        }
        return true;
    }
    static string Pause(RECT s)
    {
        if (locked) return "en pausa: sesión bloqueada"; if (!OnBattery && WF.SystemInformation.PowerStatus.PowerLineStatus == WF.PowerLineStatus.Offline) return "en pausa para cuidar la batería";
        if (WinKey.FullScreen()) return "en pausa: pantalla completa"; return Covers(s) ? "en pausa: el escritorio está tapado" : null;
    }

    static void Loop()
    {
        Host win = null; Gpu g = null; SetThreadDpiAwarenessContext(new IntPtr(-4)); var sw = Stopwatch.StartNew(); double clock = 0, last = 0, begin = -1, checkAt = -9, hold = 0, scale = 1, fpsAt = 0; int edge = 3, seen = -1, fails = 0, frames = 0, slow = 0; string why = null; bool drawn = false; var size = new RECT();
        Action close = () => { if (g != null) g.Dispose(); g = null; Window = IntPtr.Zero; if (win != null && win.Handle != IntPtr.Zero) { if (IsWindow(win.Handle)) win.DestroyHandle(); else win.ReleaseHandle(); } win = null; };
        try
        {
            while (true)
            {
                Look a, b; bool an, fresh; double now = sw.Elapsed.TotalSeconds;
                lock (gate)
                {
                    a = from; b = goal; an = animate; fresh = seen != round; seen = round;
                    if (b == null || (!an && a == null && now > hold)) { th = null; break; }
                }
                try
                {
                    WF.Application.DoEvents();
                    if (now - checkAt > .4) { checkAt = now; why = Pause(size.r > 0 ? size : Screen()); var s = Screen(); if (win != null && (!IsWindow(win.Handle) || s.r - s.l != size.r - size.l || s.b - s.t != size.b - size.t)) close(); size = s; }
                    if (fresh) { drawn = false; begin = -1; }
                    if (win == null)
                    {
                        int w = size.r - size.l, h = size.b - size.t; double k = an ? scale * Math.Min(1, Math.Sqrt(3700000.0 / w / h)) : 1; win = Open(size); g = new Gpu(win.Handle, Math.Max(320, (int)(w * k)), Math.Max(180, (int)(h * k)));
                        g.Edge = edge; g.Frame(a ?? b, clock, 0, 0, 0); g.Frame(a ?? b, clock, 0, 0, 0); ShowWindow(win.Handle, 8); Window = win.Handle; last = now = sw.Elapsed.TotalSeconds; drawn = false;
                    }
                    Covered.Set(); double reveal = 0, fade = 0; Look k1 = b; bool moving = false;
                    if (a != null)
                    {
                        if (begin < 0) { if (a.Style != b.Style) g.Prepare(b); begin = now = sw.Elapsed.TotalSeconds; } double p = (now - begin) / (a.SameScene(b) ? .85 : .7);
                        if (p >= 1) { lock (gate) if (seen == round) from = null; hold = now + 2.2; drawn = false; }
                        else { moving = true; if (a.SameScene(b)) { k1 = a; reveal = 1.42 * (p < .5 ? 4 * p * p * p : 1 - Math.Pow(2 - 2 * p, 3) / 2); } else { k1 = p < .45 ? a : b; fade = p < .45 ? p / .45 : 1 - (p - .45) / .55; } }
                    }
                    bool run = moving || (an && why == null); State = !an ? "apagado" : why ?? "en movimiento";
                    if (!run) { if (!drawn) { g.Frame(k1, clock, 0, 0, 0); drawn = true; } Measured = 0; frames = 0; fpsAt = now; last = now; wake.WaitOne(an ? 200 : 60); last = sw.Elapsed.TotalSeconds; continue; }
                    if (an) clock += Math.Min(.1, now - last); last = now; if (!g.Frame(k1, clock, reveal, fade, 1)) { close(); continue; } drawn = false; frames++;
                    if (now - fpsAt > 1) { Measured = (int)Math.Round(frames / (now - fpsAt)); int want = moving ? 60 : Fps; slow = Measured < want * .6 && !moving ? slow + 1 : 0; frames = 0; fpsAt = now; if (slow >= 3 && edge > 1) { edge--; slow = 0; g.Edge = edge; } else if (slow >= 3 && scale > .4) { scale *= .72; slow = 0; close(); continue; } }   // si la tarjeta no alcanza, dibuja con menos detalle
                    double rest = 1.0 / (moving ? 144 : Math.Max(10, Fps)) - (sw.Elapsed.TotalSeconds - now); if (rest > .001) Thread.Sleep((int)(rest * 1000)); fails = 0;
                }
                catch (Exception ex)
                {
                    Error = ex.Message; State = "no disponible: " + ex.Message; Covered.Set(); try { close(); } catch (Exception) { }
                    if (++fails >= 3) { lock (gate) { animate = false; from = null; goal = null; th = null; } break; } wake.WaitOne(1500);
                }
            }
        }
        finally { try { close(); } catch (Exception) { } Measured = 0; if (!State.StartsWith("no disp")) State = "apagado"; }
    }
}
