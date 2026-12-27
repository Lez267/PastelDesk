// Redes Wi-Fi y aparatos Bluetooth: verlos, conectarlos y desconectarlos. Todo se le pide a Windows; las contraseñas las guarda él, no PastelDesk.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WB = global::Windows.Devices.Bluetooth;
using WE = global::Windows.Devices.Enumeration;
using WN = global::Windows.Networking;

class Net { public string Name, Profile = ""; public byte[] Raw; public int Signal, Auth, Cipher; public bool Now, Safe; public bool Known { get { return Profile != ""; } } }
class NetState { public List<Net> List = new List<Net>(); public bool Denied, None; }

static class Wifi
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct PARAMS { public int mode; [MarshalAs(UnmanagedType.LPWStr)] public string profile; public IntPtr ssid, bssid; public int type, flags; }
    [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint v, IntPtr r, out uint n, out IntPtr h);
    [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l);
    [DllImport("wlanapi.dll")] static extern int WlanScan(IntPtr h, ref Guid g, IntPtr s, IntPtr i, IntPtr r);
    [DllImport("wlanapi.dll")] static extern int WlanGetAvailableNetworkList(IntPtr h, ref Guid g, uint f, IntPtr r, out IntPtr l);
    [DllImport("wlanapi.dll")] static extern int WlanQueryInterface(IntPtr h, ref Guid g, int op, IntPtr r, out int n, out IntPtr d, IntPtr t);
    [DllImport("wlanapi.dll")] static extern int WlanConnect(IntPtr h, ref Guid g, ref PARAMS p, IntPtr r);
    [DllImport("wlanapi.dll")] static extern int WlanDisconnect(IntPtr h, ref Guid g, IntPtr r);
    [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern int WlanSetProfile(IntPtr h, ref Guid g, uint f, string xml, string sec, bool over, IntPtr r, out int why);
    [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern int WlanDeleteProfile(IntPtr h, ref Guid g, string name, IntPtr r);
    [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);

    static IntPtr handle; static readonly object Gate = new object();
    static bool Card(out IntPtr h, out Guid g)
    {
        g = Guid.Empty; lock (Gate) { uint v; if (handle == IntPtr.Zero && WlanOpenHandle(2, IntPtr.Zero, out v, out handle) != 0) handle = IntPtr.Zero; h = handle; } IntPtr l; if (h == IntPtr.Zero || WlanEnumInterfaces(h, IntPtr.Zero, out l) != 0) return false;
        try { if (Marshal.ReadInt32(l) < 1) return false; g = (Guid)Marshal.PtrToStructure(l + 8, typeof(Guid)); return true; } finally { WlanFreeMemory(l); }
    }
    static byte[] Ssid(IntPtr p) { int n = Math.Max(0, Math.Min(32, Marshal.ReadInt32(p))); var b = new byte[n]; Marshal.Copy(p + 4, b, 0, n); return b; }
    // La red en uso, o nada
    static byte[] Using(IntPtr h, Guid g) { int n; IntPtr d; if (WlanQueryInterface(h, ref g, 7, IntPtr.Zero, out n, out d, IntPtr.Zero) != 0) return null; try { return Marshal.ReadInt32(d) == 1 ? Ssid(d + 520) : null; } finally { WlanFreeMemory(d); } }
    public static string Current()
    {
        IntPtr h; Guid g; if (!Card(out h, out g)) return ""; var b = Using(h, g); if (b != null) return Encoding.UTF8.GetString(b);
        try { var p = WN.Connectivity.NetworkInformation.GetInternetConnectionProfile(); return p != null && p.IsWlanConnectionProfile ? p.ProfileName : ""; } catch (Exception) { return ""; }   // sin permiso de ubicación, Windows solo da el nombre por aquí
    }
    public static void Scan() { IntPtr h; Guid g; if (Card(out h, out g)) WlanScan(h, ref g, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); }
    public static NetState Read()
    {
        var r = new NetState(); IntPtr h, l; Guid g; if (!Card(out h, out g)) { r.None = true; return r; } int e = WlanGetAvailableNetworkList(h, ref g, 0, IntPtr.Zero, out l); if (e == 5) r.Denied = true; if (e != 0) { lock (seen) seen.Clear(); return r; }
        try
        {
            var by = new Dictionary<string, Net>(); int c = Marshal.ReadInt32(l);
            for (int i = 0; i < c; i++)
            {
                IntPtr p = l + 8 + i * 628; var raw = Ssid(p + 512); string name = Encoding.UTF8.GetString(raw), prof = Marshal.PtrToStringUni(p) ?? ""; if (name.Trim('\0', ' ') == "") continue; Net n;
                if (!by.TryGetValue(name, out n)) by[name] = n = new Net { Name = name, Raw = raw, Safe = Marshal.ReadInt32(p + 608) != 0, Auth = Marshal.ReadInt32(p + 612), Cipher = Marshal.ReadInt32(p + 616) };
                if (prof != "") n.Profile = prof; n.Signal = Math.Max(n.Signal, Marshal.ReadInt32(p + 604)); n.Now |= (Marshal.ReadInt32(p + 620) & 1) != 0;
            }
            r.List = Keep(by.Values, DateTime.UtcNow); return r;
        }
        finally { WlanFreeMemory(l); }
    }
    // Al conectarse, Windows vacía su lista y tarda unos segundos en volver a llenarla. Una red que se acaba de ver sigue en la lista hasta que pase medio minuto sin aparecer
    static readonly Dictionary<string, KeyValuePair<Net, DateTime>> seen = new Dictionary<string, KeyValuePair<Net, DateTime>>();
    internal static List<Net> Keep(IEnumerable<Net> now, DateTime t)
    {
        lock (seen)
        {
            var all = now.ToDictionary(n => n.Name); foreach (var n in all.Values) seen[n.Name] = new KeyValuePair<Net, DateTime>(n, t);
            foreach (var k in seen.Keys.ToList()) { if (all.ContainsKey(k)) continue; var o = seen[k]; if ((t - o.Value).TotalSeconds > 30) { seen.Remove(k); continue; } var n = o.Key; all[k] = new Net { Name = n.Name, Raw = n.Raw, Profile = n.Profile, Signal = n.Signal, Auth = n.Auth, Cipher = n.Cipher, Safe = n.Safe }; }
            return all.Values.OrderBy(n => n.Now ? 0 : n.Known ? 1 : 2).ThenByDescending(n => n.Signal / 20).ThenBy(n => n.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
    }
    // Las redes de empresa o escuela piden usuario o certificado: esas se conectan desde Windows
    public static bool Simple(Net n) { return n.Known || !n.Safe || n.Auth == 4 || n.Auth == 7 || n.Auth == 9 || n.Auth == 10; }
    public static bool NeedsKey(Net n) { return !n.Known && n.Safe && n.Auth != 10; }
    static string Xml(Net n, string pass)
    {
        string name = SecurityElement.Escape(n.Name), auth = n.Auth == 9 ? "WPA3SAE" : n.Auth == 10 ? "OWE" : n.Auth == 4 ? "WPAPSK" : n.Safe ? "WPA2PSK" : "open", enc = !n.Safe && n.Auth != 10 ? "none" : n.Cipher == 2 ? "TKIP" : "AES"; bool hex = pass != null && pass.Length == 64;
        return "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + name + "</name><SSIDConfig><SSID><hex>" + string.Concat(n.Raw.Select(b => b.ToString("X2")).ToArray()) + "</hex><name>" + name + "</name></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>auto</connectionMode><MSM><security><authEncryption><authentication>" + auth + "</authentication><encryption>" + enc + "</encryption><useOneX>false</useOneX></authEncryption>"
            + (pass == null ? "" : "<sharedKey><keyType>" + (hex ? "networkKey" : "passPhrase") + "</keyType><protected>false</protected><keyMaterial>" + SecurityElement.Escape(pass) + "</keyMaterial></sharedKey>") + "</security></MSM></WLANProfile>";
    }
    internal static bool Save(Net n, string pass) { IntPtr h; Guid g; int why; return Card(out h, out g) && WlanSetProfile(h, ref g, 0, Xml(n, pass), null, true, IntPtr.Zero, out why) == 0; }
    internal static bool Forget(string profile) { IntPtr h; Guid g; return Card(out h, out g) && WlanDeleteProfile(h, ref g, profile, IntPtr.Zero) == 0; }
    // Conecta y espera a que Windows lo confirme. Regresa el problema, o nada si salió bien
    public static string Connect(Net n, string pass)
    {
        IntPtr h; Guid g; if (!Card(out h, out g)) return "No encontré el Wi-Fi."; bool fresh = !n.Known; if (fresh && !Save(n, pass)) return "Windows no aceptó esa contraseña.";
        var p = new PARAMS { mode = 0, profile = fresh ? n.Name : n.Profile, type = 1 }; bool ok = WlanConnect(h, ref g, ref p, IntPtr.Zero) == 0;
        for (int i = 0; ok && i < 60; i++) { Thread.Sleep(250); var b = Using(h, g); if (b != null && b.SequenceEqual(n.Raw)) return null; }
        if (fresh) Forget(n.Name); return fresh && pass != null ? "No se pudo conectar. Revisa la contraseña." : "No se pudo conectar.";
    }
    public static bool Disconnect() { IntPtr h; Guid g; return Card(out h, out g) && WlanDisconnect(h, ref g, IntPtr.Zero) == 0; }
}

class Gadget { public string Name, Kind = ""; public Guid Box; public bool Now, Audio; public int Battery = -1; }

static class Blue
{
    const string PNow = "System.Devices.Aep.IsConnected", PBox = "System.Devices.Aep.ContainerId", PKind = "System.Devices.Aep.Category", PDevBox = "System.Devices.ContainerId", PBat = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    static object Prop(WE.DeviceInformation d, string k) { object o; return d.Properties.TryGetValue(k, out o) ? o : null; }
    // Los aparatos ya emparejados. Uno mismo puede aparecer dos veces (clásico y de bajo consumo): aquí se juntan
    public static async Task<List<Gadget>> Read()
    {
        var by = new Dictionary<Guid, Gadget>();
        foreach (var sel in new[] { WB.BluetoothDevice.GetDeviceSelectorFromPairingState(true), WB.BluetoothLEDevice.GetDeviceSelectorFromPairingState(true) })
            foreach (var d in await Media.Wait(WE.DeviceInformation.FindAllAsync(sel, new[] { PNow, PBox, PKind }, WE.DeviceInformationKind.AssociationEndpoint)))
            {
                if (string.IsNullOrWhiteSpace(d.Name)) continue; var box = (Prop(d, PBox) as Guid?) ?? Guid.NewGuid(); Gadget x; if (!by.TryGetValue(box, out x)) by[box] = x = new Gadget { Name = d.Name, Box = box };
                x.Now |= (Prop(d, PNow) as bool?) ?? false; var k = Prop(d, PKind) as string[]; if (k != null && !k.Contains("Unknown")) x.Kind += string.Join(" ", k) + " ";
            }
        try
        {
            foreach (var bus in new[] { "BTHLE", "BTHENUM" })   // la del segundo es la que muestra Windows
                foreach (var d in await Media.Wait(WE.DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"" + bus + "\\\"", new[] { PDevBox, PBat }, WE.DeviceInformationKind.Device))) { var b = Prop(d, PBat); var box = Prop(d, PDevBox) as Guid?; Gadget x; if (b != null && box.HasValue && by.TryGetValue(box.Value, out x)) x.Battery = Convert.ToInt32(b); }
        }
        catch (Exception) { }
        var audio = await Back.Run(() => { var s = new HashSet<Guid>(); Links((box, id) => s.Add(box), null); return s; }); foreach (var x in by.Values) x.Audio = audio.Contains(x.Box);
        return by.Values.OrderBy(x => x.Now ? 0 : 1).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // Conectar y desconectar audífonos y bocinas: la misma orden que manda Windows a su controlador de sonido
    [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ITopology { [PreserveSig] int GetConnectorCount(out uint n); [PreserveSig] int GetConnector(uint i, out IConnector c); }
    [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IConnector { [PreserveSig] int GetKind(out int t); [PreserveSig] int GetDataFlow(out int f); [PreserveSig] int ConnectTo(IntPtr c); [PreserveSig] int Disconnect(); [PreserveSig] int IsConnected(out int b); [PreserveSig] int GetConnectedTo(out IntPtr c); [PreserveSig] int GetConnectorIdConnectedTo(out IntPtr s); [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [StructLayout(LayoutKind.Sequential)] struct KSPROP { public Guid set; public int id, flags; }
    [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IKsControl { [PreserveSig] int KsProperty(ref KSPROP p, int n, IntPtr d, int dn, out int got); }
    static void Links(Action<Guid, string> seen, Func<Guid, int> order)
    {
        var box = new Sound.KEY("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2);
        Sound.Each(2, 15, (en, d) =>
        {
            var v = Sound.Value(d, box) as Guid?; if (!v.HasValue) return; object o = null; IConnector c = null; Sound.IDevice end = null; object ks = null; Guid iid = typeof(ITopology).GUID;
            try
            {
                string id; if (d.Activate(ref iid, 23, IntPtr.Zero, out o) != 0 || ((ITopology)o).GetConnector(0, out c) != 0 || c.GetDeviceIdConnectedTo(out id) != 0 || id == null || !id.StartsWith(@"{2}.\\?\bth", StringComparison.OrdinalIgnoreCase)) return;
                if (seen != null) seen(v.Value, id); int what = order != null ? order(v.Value) : -1; if (what < 0) return; Guid kid = typeof(IKsControl).GUID; if (en.GetDevice(id, out end) != 0 || end.Activate(ref kid, 23, IntPtr.Zero, out ks) != 0) return;
                var p = new KSPROP { set = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"), id = what, flags = 1 }; int got; ((IKsControl)ks).KsProperty(ref p, 24, IntPtr.Zero, 0, out got);
            }
            finally { Sound.Free(ks); Sound.Free(end); Sound.Free(c); Sound.Free(o); }
        });
    }
    public static async Task<bool> Link(Gadget g, bool on)
    {
        await Back.Run(() => { Links(null, b => b == g.Box ? (on ? 0 : 1) : -1); return true; });
        for (int i = 0; i < 24; i++) { await Task.Delay(400); var now = (await Read()).FirstOrDefault(x => x.Box == g.Box); if (now == null) return false; if (now.Now == on) return true; } return false;
    }
}

// Compartir el internet de la PC
static class Hotspot
{
    static WN.NetworkOperators.NetworkOperatorTetheringManager Get() { var p = WN.Connectivity.NetworkInformation.GetInternetConnectionProfile(); return p == null ? null : WN.NetworkOperators.NetworkOperatorTetheringManager.CreateFromConnectionProfile(p); }
    public static bool? State() { try { var m = Get(); return m == null ? (bool?)null : m.TetheringOperationalState == WN.NetworkOperators.TetheringOperationalState.On; } catch (Exception) { return null; } }
    public static async Task<bool> Set(bool on) { try { var m = Get(); if (m == null) return false; var r = await Media.Wait(on ? m.StartTetheringAsync() : m.StopTetheringAsync()); return r.Status == WN.NetworkOperators.TetheringOperationStatus.Success; } catch (Exception) { return false; } }
}
