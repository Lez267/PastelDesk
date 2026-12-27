// Salida de sonido, sonido espacial y volumen de cada app.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using WMA = global::Windows.Media.Audio;

// Trabajo que puede tardar, fuera del hilo de las ventanas
static class Back
{
    public static Task<T> Run<T>(Func<T> f)
    {
        var r = new TaskCompletionSource<T>(); var t = new Thread(() => { try { r.TrySetResult(f()); } catch (Exception e) { r.TrySetException(e); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); return r.Task;
    }
}

class SoundOut { public string Id, Name; public int Form; public bool Now; }
class AppSound { public string Key, Name, Exe = "", Aumid = ""; public float Volume; public bool Mute, Windows; public ImageSource Icon; }
class SoundState { public List<SoundOut> Outs = new List<SoundOut>(); public List<AppSound> Apps = new List<AppSound>(); public List<string> Spatial = new List<string>(); public string SpatialNow = ""; }

static class Sound
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)] internal struct KEY { public Guid f; public uint id; public KEY(string g, uint i) { f = new Guid(g); id = i; } }
    [StructLayout(LayoutKind.Sequential)] internal struct VAR { public ushort vt, a, b, c; public IntPtr p, q; }
    // Windows entrega siempre el mismo objeto a todo el programa: hay una sola clase para él y no se suelta, porque otro hilo puede estar usándolo
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    internal static object Devices() { return new Enumerator(); }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDevices { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IDeviceList l); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDevice d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDeviceList { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out IDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int access, out IStore s); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); [PreserveSig] int GetState(out int s); }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out KEY k); [PreserveSig] int GetValue(ref KEY k, out VAR v); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessions { [PreserveSig] int GetAudioSessionControl(IntPtr g, int f, out IntPtr s); [PreserveSig] int GetSimpleAudioVolume(IntPtr g, int f, out IntPtr v); [PreserveSig] int GetSessionEnumerator(out ISessionList l); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessionList { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISession
    {
        [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName(out IntPtr s); [PreserveSig] int SetDisplayName(IntPtr s, IntPtr g); [PreserveSig] int GetIconPath(out IntPtr s); [PreserveSig] int SetIconPath(IntPtr s, IntPtr g); [PreserveSig] int GetGroupingParam(out Guid g); [PreserveSig] int SetGroupingParam(ref Guid g, IntPtr c); [PreserveSig] int Register(IntPtr p); [PreserveSig] int Unregister(IntPtr p);
        [PreserveSig] int GetSessionIdentifier(out IntPtr s); [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr s); [PreserveSig] int GetProcessId(out uint pid); [PreserveSig] int IsSystemSoundsSession();
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleVolume { [PreserveSig] int SetMasterVolume(float v, ref Guid g); [PreserveSig] int GetMasterVolume(out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    // Lo que usa Windows para cambiar la salida; no tiene una función pública
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyConfig { }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig { [PreserveSig] int a(); [PreserveSig] int b(); [PreserveSig] int c(); [PreserveSig] int d(); [PreserveSig] int e(); [PreserveSig] int f(); [PreserveSig] int g(); [PreserveSig] int h(); [PreserveSig] int i(); [PreserveSig] int j(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role); }
    [DllImport("ole32.dll")] internal static extern int PropVariantClear(ref VAR v);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);

    internal static void Free(object o) { if (o != null) Marshal.ReleaseComObject(o); }
    // Recorre los aparatos de sonido. flow: 0 salidas, 2 todos. mask: 1 los que se pueden usar, 15 también los desconectados
    internal static void Each(int flow, int mask, Action<IDevices, IDevice> f)
    {
        var en = (IDevices)Devices(); IDeviceList l = null;
        try { if (en.EnumAudioEndpoints(flow, mask, out l) != 0) return; uint n; l.GetCount(out n); for (uint i = 0; i < n; i++) { IDevice d; if (l.Item(i, out d) != 0) continue; try { f(en, d); } finally { Free(d); } } }
        finally { Free(l); }
    }
    internal static object Value(IDevice d, KEY k)
    {
        IStore s; if (d.OpenPropertyStore(0, out s) != 0) return null; VAR v = new VAR();
        try { if (s.GetValue(ref k, out v) != 0) return null; return v.vt == 31 ? Marshal.PtrToStringUni(v.p) : v.vt == 19 ? (object)unchecked((int)v.p.ToInt64()) : v.vt == 72 ? Marshal.PtrToStructure(v.p, typeof(Guid)) : null; } finally { PropVariantClear(ref v); Free(s); }
    }
    static string Default() { var en = (IDevices)Devices(); IDevice d = null; try { string id; return en.GetDefaultAudioEndpoint(0, 1, out d) == 0 && d.GetId(out id) == 0 ? id : ""; } finally { Free(d); } }
    static readonly KEY Friendly = new KEY("a45c254e-df1c-4efd-8020-67d146a850e0", 14), Form = new KEY("1da5d803-d492-4edd-8c23-e0c0ffee7f0e", 0);

    // Lo que se muestra en la página de sonido
    public static SoundState Read()
    {
        var r = new SoundState(); string now = Default(); var apps = new Dictionary<string, AppSound>(StringComparer.OrdinalIgnoreCase);
        Each(0, 1, (en, d) =>
        {
            string id; if (d.GetId(out id) != 0) return; r.Outs.Add(new SoundOut { Id = id, Name = Value(d, Friendly) as string ?? "Salida de sonido", Form = (Value(d, Form) as int?) ?? 1, Now = id == now });
            Sessions(d, (key, pid, win, v) => { AppSound a; if (!apps.TryGetValue(key, out a)) { apps[key] = a = Describe(key, pid, win); v.GetMasterVolume(out a.Volume); v.GetMute(out a.Mute); } });
        });
        r.Outs = r.Outs.OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase).ToList(); r.Apps = apps.Values.OrderBy(a => a.Windows ? 1 : 0).ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        try { if (now != "") { var c = Spatial(now); if (c.IsSpatialAudioSupported) { r.SpatialNow = Off(c.DefaultSpatialAudioFormat) ? "" : c.DefaultSpatialAudioFormat.ToUpperInvariant(); var with = Extras(); foreach (var f in Formats) { string id = f.Key.ToUpperInvariant(); if (c.IsSpatialAudioFormatSupported(f.Key) && (id == r.SpatialNow || Ready(f.Value, with))) r.Spatial.Add(id); } } } } catch (Exception) { }
        return r;
    }
    static void Sessions(IDevice d, Action<string, uint, bool, ISimpleVolume> f)
    {
        object o = null; ISessionList l = null; Guid iid = typeof(ISessions).GUID;
        try
        {
            if (d.Activate(ref iid, 23, IntPtr.Zero, out o) != 0 || ((ISessions)o).GetSessionEnumerator(out l) != 0) return; int n; l.GetCount(out n);
            for (int i = 0; i < n; i++)
            {
                object s; if (l.GetSession(i, out s) != 0) continue;
                try { var c = (ISession)s; int st; uint pid; if (c.GetState(out st) != 0 || st == 2) continue; c.GetProcessId(out pid); bool win = c.IsSystemSoundsSession() == 0; string key = win ? "*" : Exe(pid); if (key != "") f(key, pid, win, (ISimpleVolume)s); } catch (InvalidCastException) { } finally { Free(s); }
            }
        }
        finally { Free(l); Free(o); }
    }
    static string Exe(uint pid) { IntPtr p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return ""; try { var s = new StringBuilder(1024); int n = s.Capacity; return QueryFullProcessImageName(p, 0, s, ref n) ? s.ToString() : ""; } finally { CloseHandle(p); } }
    static readonly Dictionary<string, AppSound> known = new Dictionary<string, AppSound>(StringComparer.OrdinalIgnoreCase);
    static AppSound Describe(string key, uint pid, bool win)
    {
        AppSound k; lock (known) if (!known.TryGetValue(key, out k))
            {
                k = new AppSound { Key = key, Windows = win, Name = win ? "Sonidos de Windows" : Path.GetFileNameWithoutExtension(key), Exe = win ? "" : key };
                if (!win) { try { var v = FileVersionInfo.GetVersionInfo(key); string d = (v.FileDescription ?? "").Trim(); if (d != "" && d.Length < 40) k.Name = d; } catch (Exception) { } IntPtr p = OpenProcess(0x1000, false, pid); if (p != IntPtr.Zero) { var s = new StringBuilder(512); int n = s.Capacity; if (GetApplicationUserModelId(p, ref n, s) == 0) k.Aumid = s.ToString(); CloseHandle(p); } try { k.Icon = AppCatalog.IconOf(key); } catch (Exception) { } }
                known[key] = k;
            }
        return new AppSound { Key = k.Key, Name = k.Name, Exe = k.Exe, Aumid = k.Aumid, Icon = k.Icon, Windows = win };
    }

    // Todo pasa a la nueva salida: música, juegos y llamadas
    public static bool Use(string id)
    {
        object o = null; try { o = new PolicyConfig(); var c = (IPolicyConfig)o; bool ok = true; for (int role = 0; role < 3; role++) ok &= c.SetDefaultEndpoint(id, role) == 0; return ok; } catch (Exception) { return false; } finally { Free(o); }
    }
    static Guid none = Guid.Empty; static readonly Dictionary<string, float> wanted = new Dictionary<string, float>(); static bool busy;
    // Al arrastrar llegan muchos valores: solo se aplica el último de cada app
    public static void Volume(string key, float v)
    {
        lock (wanted) { wanted[key] = v; if (busy) return; busy = true; }
        ThreadPool.QueueUserWorkItem(_ => { while (true) { KeyValuePair<string, float> k; lock (wanted) { if (wanted.Count == 0) { busy = false; return; } k = wanted.First(); wanted.Remove(k.Key); } try { Change(k.Key, x => x.SetMasterVolume(Math.Max(0, Math.Min(1, k.Value)), ref none)); } catch (Exception) { } } });
    }
    public static void Mute(string key, bool m) { try { Change(key, x => x.SetMute(m, ref none)); } catch (Exception) { } }
    static void Change(string key, Action<ISimpleVolume> f) { Each(0, 1, (en, d) => Sessions(d, (k, pid, win, v) => { if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) f(v); })); }

    // Sonido espacial de la salida actual
    static WMA.SpatialAudioDeviceConfiguration Spatial(string id) { return WMA.SpatialAudioDeviceConfiguration.GetForDeviceId(@"\\?\SWD#MMDEVAPI#" + id + "#{e6327cad-dcec-4949-ae8a-991e976a79d2}"); }
    // Windows acepta Dolby y DTS si el aparato los aguanta, pero solo se pueden poner con su app instalada
    static List<string> Extras()
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")) return k == null ? new List<string>() : k.GetSubKeyNames().Where(n => n.StartsWith("DolbyLaboratories.", StringComparison.OrdinalIgnoreCase) || n.StartsWith("DTSInc.", StringComparison.OrdinalIgnoreCase)).ToList();
    }
    internal static bool Ready(string name, List<string> with)
    {
        Func<string, bool> has = t => with.Any(n => n.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
        if (name.StartsWith("Dolby")) return has(".DolbyAccess") || name.EndsWith("bocinas") && has(".DolbyAtmos");
        if (name.StartsWith("DTS")) return has(name.EndsWith("Ultra") ? ".DTSXUltra" : ".DTSSoundUnbound"); return true;
    }
    static bool Off(string f) { Guid g; return string.IsNullOrEmpty(f) || Guid.TryParse(f, out g) && g == Guid.Empty; }
    static List<KeyValuePair<string, string>> formats;
    static List<KeyValuePair<string, string>> Formats
    {
        get
        {
            if (formats == null) formats = new List<KeyValuePair<string, string>> {
                new KeyValuePair<string, string>(WMA.SpatialAudioFormatSubtype.WindowsSonic, "Windows Sonic"), new KeyValuePair<string, string>(WMA.SpatialAudioFormatSubtype.DolbyAtmosForHeadphones, "Dolby Atmos para audífonos"),
                new KeyValuePair<string, string>(WMA.SpatialAudioFormatSubtype.DolbyAtmosForHomeTheater, "Dolby Atmos para cine en casa"), new KeyValuePair<string, string>(WMA.SpatialAudioFormatSubtype.DolbyAtmosForSpeakers, "Dolby Atmos para bocinas"),
                new KeyValuePair<string, string>(WMA.SpatialAudioFormatSubtype.DTSHeadphoneX, "DTS Headphone:X"), new KeyValuePair<string, string>(WMA.SpatialAudioFormatSubtype.DTSXUltra, "DTS:X Ultra") };
            return formats;
        }
    }
    public static string SpatialName(string f) { return Formats.Where(x => string.Equals(x.Key, f, StringComparison.OrdinalIgnoreCase)).Select(x => x.Value).FirstOrDefault() ?? "Otro"; }
    public static async Task<bool> SetSpatial(string f)
    {
        try { string id = await Back.Run(() => Default()); if (id == "") return false; var r = await Media.Wait(Spatial(id).SetDefaultSpatialAudioFormatAsync(f == "" ? Guid.Empty.ToString("B") : f)); return r.Status == WMA.SetDefaultSpatialAudioFormatStatus.Succeeded; } catch (Exception) { return false; }
    }
}
