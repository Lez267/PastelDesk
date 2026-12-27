// Versión nueva: pregunta a GitHub una vez al día cuál es la última y, si la persona acepta, la descarga, la comprueba y abre su instalador.
// No se envía ningún dato y nada se instala solo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;

class Release { public Version Number; public string Url = "", Hash = "", Page = ""; public long Size; public List<string> Changes = new List<string>(); }

static class Updater
{
    internal static string Site = "https://api.github.com/repos/Lez267/PastelDesk/releases/latest", Files = "https://github.com/Lez267/PastelDesk/releases/download/"; const string Name = "PastelDesk-Instalador.exe", Web = "https://github.com/Lez267/PastelDesk/releases/"; const long Big = 60L << 20;
    public static readonly Version Now = Short(Assembly.GetExecutingAssembly().GetName().Version); static string Temp { get { return Path.Combine(Path.GetTempPath(), "PastelDesk-nueva"); } } static string Dir { get { return AppDomain.CurrentDomain.BaseDirectory; } }
    public static Release Found; public static bool Busy; public static event Action<string> Said = s => { };
    public static bool On { get { return Config.Get("actualizar", "1") == "1"; } }
    // Solo la copia instalada se cambia sola; una compilada a mano abre la página
    public static bool Installed { get { return File.Exists(Path.Combine(Dir, "Desinstalar.exe")); } }
    static Version Short(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }
    static WebClient Client() { var c = new WebClient { Encoding = Encoding.UTF8 }; c.Headers[HttpRequestHeader.UserAgent] = "PastelDesk"; return c; }

    // La última publicada, o null si los datos no están completos
    internal static Release Parse(string json)
    {
        var j = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>; if (j == null) return null; Func<Dictionary<string, object>, string, string> s = (d, k) => { object o; return d.TryGetValue(k, out o) && o != null ? o.ToString() : ""; };
        Version v; if (s(j, "draft") == "True" || s(j, "prerelease") == "True" || !Version.TryParse(s(j, "tag_name").TrimStart('v', 'V'), out v)) return null; object l; if (!j.TryGetValue("assets", out l) || !(l is object[])) return null;
        var a = ((object[])l).OfType<Dictionary<string, object>>().FirstOrDefault(x => s(x, "name") == Name); if (a == null) return null; var r = new Release { Number = Short(v), Url = s(a, "browser_download_url"), Page = Web + "tag/" + Uri.EscapeDataString(s(j, "tag_name")) }; long.TryParse(s(a, "size"), out r.Size);
        // La huella que calcula GitHub y la que escribe nuestro proceso de publicación deben decir lo mismo
        string body = s(j, "body"), git = Regex.Match(s(a, "digest"), @"^sha256:([0-9a-fA-F]{64})$").Groups[1].Value.ToLowerInvariant(), own = Regex.Match(body, @"\b[0-9a-fA-F]{64}\b").Value.ToLowerInvariant(); if (git != "" && own != "" && git != own) return null; r.Hash = git != "" ? git : own;
        if (r.Hash == "" || r.Size < 1000 || r.Size > Big || !r.Url.StartsWith(Files, StringComparison.Ordinal)) return null;
        r.Changes = body.Replace("\r", "").Split('\n').Where(x => x.StartsWith("- ")).Select(x => x.Substring(2).Replace("**", "").Replace("`", "").Trim()).ToList(); return r;
    }
    // Falso si no se pudo preguntar
    public static async Task<bool> Check()
    {
        try { string t; using (var c = Client()) t = await c.DownloadStringTaskAsync(Site); var r = Parse(t); Found = r != null && r.Number > Now ? r : null; Config.Set("revisada", DateTime.Now.ToString("yyyy-MM-dd")); return r != null; } catch (WebException) { } catch (ArgumentException) { } catch (InvalidOperationException) { } return false;
    }
    public static bool Due { get { return Config.Get("revisada", "") != DateTime.Now.ToString("yyyy-MM-dd"); } }

    // Descarga, comprueba y abre el instalador, que cierra esta copia, pone la nueva y la vuelve a abrir
    public static async Task Install()
    {
        var r = Found; if (r == null || Busy) return; Busy = true; string f = Path.Combine(Temp, Name);
        try
        {
            Said("Descargando la " + r.Number + "..."); Clean(); Directory.CreateDirectory(Temp);
            using (var c = Client()) { int last = -1; c.DownloadProgressChanged += (s, e) => { int p = (int)Math.Min(100, e.BytesReceived * 100 / r.Size); if (p / 5 != last / 5 && e.BytesReceived <= r.Size) { last = p; Said("Descargando la " + r.Number + "... " + p + " %"); } }; await c.DownloadFileTaskAsync(r.Url, f); }
            Said("Comprobando la descarga...");
            // El archivo queda bloqueado para escritura desde que se comprueba hasta que se abre
            using (var file = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                string hash = await Task.Run(() => { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant(); }); var v = FileVersionInfo.GetVersionInfo(f);
                if (file.Length != r.Size || hash != r.Hash || new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart) != r.Number) throw new IOException("la descarga no coincide con la publicada, así que no se abrió.");
                Said("Instalando la " + r.Number + "..."); var p = Process.Start(new ProcessStartInfo(f, "--silencioso" + (Boot.On ? "" : " --sin-inicio") + " --carpeta \"" + Dir.TrimEnd('\\') + "\"") { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
                await Task.Run(() => p.WaitForExit(90000)); throw new IOException("el instalador no terminó. Descárgala desde la página.");   // si todo va bien, esta copia ya se cerró
            }
        }
        catch (Exception e) { Said("No se pudo actualizar: " + (e is WebException ? "revisa tu conexión a internet." : e.Message)); } finally { Busy = false; }
    }
    public static void Clean() { try { if (Directory.Exists(Temp)) Directory.Delete(Temp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

partial class App
{
    // Al abrir: avisa si se acaba de actualizar. Después revisa una vez al día, y nunca encima de un juego o video
    void StartUpdates()
    {
        string was = Config.Get("version", ""), now = Updater.Now.ToString(); Version v; if (was != now) Config.Set("version", now);
        Task.Run(() => { System.Threading.Thread.Sleep(15000); Updater.Clean(); });
        if (Version.TryParse(was, out v) && v < Updater.Now) After(4, () => toasts.Add(new Notice { Key = "version", App = "PastelDesk", Title = "Listo: ya tienes la " + now, Body = "", When = DateTime.Now, Click = () => { }, Acts = Act("Ver cambios", () => Open("https://github.com/Lez267/PastelDesk/releases/tag/v" + now)) }));
        After(40, () => { var _ = LookForUpdate(); }); Timer(1800, () => { var _ = LookForUpdate(); });
    }
    static void After(double sec, Action act) { var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) }; t.Tick += (s, e) => { t.Stop(); act(); }; t.Start(); }
    static List<KeyValuePair<string, Action>> Act(string a, Action x) { return new List<KeyValuePair<string, Action>> { new KeyValuePair<string, Action>(a, x) }; }
    async Task LookForUpdate()
    {
        if (!Updater.On || Updater.Busy || Full) return; if (Updater.Due) await Updater.Check(); if (Updater.Found != null && Config.Get("avisada", "") != Updater.Found.Number.ToString() && !Full) TellUpdate();
    }
    // Cada versión se avisa una sola vez; después queda en Personalizar, Ajustes
    internal void TellUpdate()
    {
        var r = Updater.Found; if (r == null || toasts.Has("version")) return; Config.Set("avisada", r.Number.ToString());
        var l = Act(Updater.Installed ? "Actualizar" : "Descargar", UpdateNow); l.Add(new KeyValuePair<string, Action>("Ver cambios", () => Open(r.Page))); toasts.Add(new Notice { Key = "version", Stay = true, App = "PastelDesk", Title = "Hay una versión nueva: " + r.Number, Body = string.Join("\n", r.Changes.Take(2).ToArray()), When = DateTime.Now, Click = ShowUpdate, Acts = l });
    }
    void ShowUpdate() { walls.OpenAt(4); ShowWalls(); }
    internal void UpdateNow() { if (Updater.Found == null) return; if (!Updater.Installed) { Open(Updater.Found.Page); return; } ShowUpdate(); var _ = Updater.Install(); }
}