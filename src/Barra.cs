// Modo "solo esta barra": oculta la barra de Windows. La de PastelDesk flota encima de las apps, sin quitarles espacio.
// La barra de Windows regresa al salir del modo, al cerrar el programa y también si el programa se cierra de golpe.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using WF = System.Windows.Forms;

static class Solo
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    static readonly int Restarted = RegisterWindowMessage("TaskbarCreated");
    static bool before; static EventWaitHandle active;
    // Aviso inmediato cuando Windows intenta mostrar o mover su barra, sin esperar a la revisión de cada 300 ms
    delegate void EventProc(IntPtr hook, int ev, IntPtr h, int obj, int child, uint thread, uint time); static readonly EventProc Seen = OnBar; static readonly List<IntPtr> hooks = new List<IntPtr>(); static uint shell;
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(int min, int max, IntPtr mod, EventProc p, uint pid, uint thread, int f);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    static void OnBar(IntPtr hook, int ev, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (!On || obj != 0 || h == IntPtr.Zero || (ev != 0x8002 && ev != 0x800B)) return; var c = new System.Text.StringBuilder(64); GetClassName(h, c, 64); string n = c.ToString(); if (n != "Shell_TrayWnd" && n != "Shell_SecondaryTrayWnd") return;
        Veil.Hide(h); if (IsWindowVisible(h)) ShowWindow(h, 0);
    }
    static void Unwatch() { foreach (var h in hooks) UnhookWinEvent(h); hooks.Clear(); shell = 0; }
    static void Watch() { uint pid = 0; IntPtr t = Tray.Real(); if (t != IntPtr.Zero) GetWindowThreadProcessId(t, out pid); if (watch != null) { var pace = TimeSpan.FromMilliseconds(pid == 0 ? 25 : 300); if (watch.Interval != pace) watch.Interval = pace; } if (pid == 0 || pid == shell) return; Unwatch(); shell = pid; hooks.Add(SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, Seen, pid, 0, 0)); hooks.Add(SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, Seen, pid, 0, 0)); }
    static EventWaitHandle Mark(int pid) { return new EventWaitHandle(false, EventResetMode.ManualReset, "PastelDesk.Solo." + pid); }
    // Windows a veces ignora el primer cambio justo después de mostrar la barra: se confirma y se repite
    static void SetAuto(bool v) { for (int i = 0; i < 8; i++) { Native.AutoHide = v; Thread.Sleep(i == 0 ? 60 : 250); if (Native.AutoHide == v) break; } } static DispatcherTimer watch; static Action changed;
    public static bool On { get; private set; }
    public static bool FullScreen { get; private set; }
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    static readonly uint Me = (uint)Process.GetCurrentProcess().Id;
    // Juego o video a pantalla completa en la pantalla principal; una ventana maximizada no cuenta. Devuelve si cambió
    public static bool CheckFull() { bool full = MainFull(); if (full == FullScreen) return false; FullScreen = full; return true; }
    delegate bool EnumProc(IntPtr h, IntPtr l); [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h); [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    static bool IsShell(string n) { return n == "Progman" || n == "WorkerW" || n.StartsWith("Shell_") || n.StartsWith("Windows.UI.Core") || n.StartsWith("XamlExplorerHost"); }
    // Chrome y otros se encogen 1 píxel cuando su pantalla completa deja de estar activa: siguen contando
    static bool Fills(IntPtr h, RECT r, System.Drawing.Rectangle s) { int st = Native.GetWindowLong(h, -16), gap = (st & 0xC40000) == 0 ? 2 : 0; return r.l <= s.Left + gap && r.t <= s.Top + gap && r.r >= s.Right - gap && r.b >= s.Bottom - gap && !(IsZoomed(h) && ((st & 0xC00000) == 0xC00000 || (st & 0x40000) != 0)); }
    // Lo que llena la pantalla principal, esté activo o no: con dos monitores se puede estar usando el otro mientras el juego sigue ahí
    public static bool MainFull()
    {
        var s = WF.Screen.PrimaryScreen.Bounds; int cx = s.Left + s.Width / 2, cy = s.Top + s.Height / 2; var c = new System.Text.StringBuilder(64); uint pid; RECT r; IntPtr f = OpenWindow.Foreground(); bool full = false;
        if (f != IntPtr.Zero && GetWindowRect(f, out r)) { GetClassName(f, c, 64); GetWindowThreadProcessId(f, out pid); if (pid != Me && !IsShell(c.ToString()) && Fills(f, r, s)) return true; }
        EnumWindows((h, l) =>
        {
            RECT b; if (!IsWindowVisible(h) || IsIconic(h) || (Native.GetWindowLong(h, -20) & 0x800A0) != 0 || !GetWindowRect(h, out b) || cx < b.l || cx >= b.r || cy < b.t || cy >= b.b) return true;   // sin contar ventanas transparentes ni auxiliares
            uint p; GetWindowThreadProcessId(h, out p); int hidden; if (p == Me || (DwmGetWindowAttribute(h, 14, out hidden, 4) == 0 && hidden != 0)) return true;
            c.Length = 0; GetClassName(h, c, 64); string n = c.ToString(); if (n == "Progman" || n == "WorkerW") return false; if (IsShell(n)) return true;
            full = Fills(h, b, s); return false;   // la primera que está al frente en el centro de la pantalla
        }, IntPtr.Zero);
        return full;
    }

    static IEnumerable<IntPtr> Bars()
    {
        foreach (string c in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" }) { IntPtr h = IntPtr.Zero; uint pid; while ((h = FindWindowEx(IntPtr.Zero, h, c, null)) != IntPtr.Zero) { GetWindowThreadProcessId(h, out pid); if (pid != Me) yield return h; } }
    }
    static bool MainVisible { get { IntPtr h = Tray.Real(); return h != IntPtr.Zero && IsWindowVisible(h); } }
    // Aunque Windows la quiera mostrar un instante, es transparente y no se alcanza a ver
    static void ShowBars(bool on) { foreach (var h in Bars()) { if (on) Veil.Reveal(h); else Veil.Hide(h); if (IsWindowVisible(h) != on) ShowWindow(h, on ? 8 : 0); } }

    public static void StartGuard() { Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--vigila " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); }
    public static void Enable(Action onChange)
    {
        if (On) return; changed = onChange;
        if (MainVisible && Config.Get("barraWindowsAntes", "") == "") { before = Native.AutoHide; Config.Set("barraWindowsAntes", before ? "1" : "0"); } else before = Config.Get("barraWindowsAntes", "0") == "1";   // solo se anota al activar el modo
        if (active == null) active = Mark(Process.GetCurrentProcess().Id);
        On = true; active.Set(); Watch(); Native.AutoHide = true; ShowBars(false);
        if (watch == null) { watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; watch.Tick += (s, e) => { Watch(); ShowBars(false); if (CheckFull()) changed(); }; }
        watch.Start(); changed();
    }
    public static void Disable()
    {
        if (!On) return; On = false; watch.Stop(); Unwatch(); ShowBars(true); SetAuto(before); active.Reset(); changed();
    }
    // Si algo salió mal antes, la barra de Windows vuelve al abrir el programa
    public static void Repair() { if (!MainVisible) { ShowBars(true); SetAuto(Config.Get("barraWindowsAntes", "0") == "1"); } }
    public static void Message(int msg) { if (On && msg == Restarted) { Native.AutoHide = true; ShowBars(false); } }
    // Segundo proceso que solo espera: si PastelDesk termina sin restaurar, él regresa la barra y los avisos de Windows
    public static void Guard(int pid)
    {
        var mark = Mark(pid); try { Process.GetProcessById(pid).WaitForExit(); } catch (ArgumentException) { }
        Thread.Sleep(500); Mutex m; if (Mutex.TryOpenExisting("PastelDesk.Unico", out m)) { m.Dispose(); return; }
        Veil.RevealAll(); if (!mark.WaitOne(0)) return;   // PastelDesk ya había devuelto la barra
        Config.Load(); bool auto = Config.Get("barraWindowsAntes", "0") == "1"; ShowBars(true); SetAuto(auto); Thread.Sleep(1500); ShowBars(true); SetAuto(auto);
    }
}
