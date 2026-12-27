// Guardar los ajustes en un archivo y usarlos en otra PC. Es texto simple, un ajuste por renglón.
// Al abrirlo se revisa cada valor: lo que no se reconoce se ignora, y nada de lo que trae se ejecuta.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;

static class Backup
{
    public const string Ext = ".pasteldesk"; const string Head = "PastelDesk, ajustes "; const int Version = 1, Big = 64 * 1024;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static readonly Dictionary<string, Func<string, bool>> Known = new Dictionary<string, Func<string, bool>>();
    public static string Last { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ajustes-anteriores" + Ext); } }   // los que había antes de usar un archivo

    static Backup()
    {
        foreach (var k in "actualizar animado avisosPropios bandeja barraEscondida barraVisible oscuro soloBarra teclaWindows vistas vivoBateria widgetsFijos".Split(' ')) Known[k] = v => v == "0" || v == "1";
        Action<string, double, double> num = (k, lo, hi) => Known[k] = v => { double d; return double.TryParse(v, NumberStyles.Float, Inv, out d) && d >= lo && d <= hi; };
        num("altoPestana", 0, 40); num("escala", .3, 2.4); num("lat", -90, 90); num("lon", -180, 180); num("vivoFps", 10, 500); num("x", -30000, 30000); num("y", -30000, 30000); num("carpetas", 0, Folders.Names.Length - 1); foreach (var k in Sizes.Keys) if (k != "escala") num(k, Sizes.Min, Sizes.Max);
        Known["avisosLado"] = v => v == "derecha" || v == "barra"; Known["ciudad"] = v => v.Length <= 80; Known["color"] = v => v == "gris" || Regex.IsMatch(v, @"^([0-9]|[1-9][0-9]|[12][0-9][0-9]|3[0-5][0-9])$");
        Known["acomodo"] = v => v == "nada" || v.Length < 600 && Regex.IsMatch(v, @"^[a-z]+:-?\d{1,5}(\.\d+)?,-?\d{1,5}(\.\d+)?(;[a-z]+:-?\d{1,5}(\.\d+)?,-?\d{1,5}(\.\d+)?)*$"); Known["lugar"] = v => Regex.IsMatch(v, @"^[01](\.\d+)?,[01](\.\d+)?$");
        Known["fondo"] = v => Regex.IsMatch(v, @"^[0-8],\d{1,9},([0-9]|[1-9][0-9]|[12][0-9][0-9]|3[0-5][0-9])$"); foreach (var k in new[] { "barra", "barraOrden", "fijadas" }) Known[k] = v => v.Length < 16000 && v.Split('|').All(x => x.Length < 400);
    }
    public static IEnumerable<string> Keys { get { return Known.Keys; } }

    public static void Write(string file, Dictionary<string, string> d)
    {
        var l = new List<string> { Head + Version }; l.AddRange(d.Where(p => p.Value != null && Known.ContainsKey(p.Key) && Known[p.Key](p.Value)).OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + p.Value));
        string t = file + ".tmp"; File.WriteAllLines(t, l.ToArray(), new UTF8Encoding(false)); if (File.Exists(file)) File.Replace(t, file, null); else File.Move(t, file);
    }
    // Devuelve null y el motivo si no es un archivo de ajustes
    public static Dictionary<string, string> Read(string file, out string why)
    {
        why = null; string[] l; try { if (new FileInfo(file).Length > Big) { why = "Ese archivo no es de ajustes de PastelDesk."; return null; } l = File.ReadAllLines(file, Encoding.UTF8); } catch (IOException e) { why = "No se pudo abrir: " + e.Message; return null; } catch (UnauthorizedAccessException e) { why = "No se pudo abrir: " + e.Message; return null; }
        int v; if (l.Length == 0 || !l[0].StartsWith(Head, StringComparison.Ordinal) || !int.TryParse(l[0].Substring(Head.Length).Trim(), out v)) { why = "Ese archivo no es de ajustes de PastelDesk."; return null; } if (v > Version) { why = "Ese archivo es de una versión más nueva. Actualiza PastelDesk para usarlo."; return null; }
        var d = new Dictionary<string, string>(); foreach (var x in l.Skip(1)) { int i = x.IndexOf('='); if (i < 1) continue; string k = x.Substring(0, i).Trim(), s = x.Substring(i + 1).Trim(); Func<string, bool> ok; if (s.Any(char.IsControl) || !Known.TryGetValue(k, out ok) || !ok(s)) continue; d[k] = s; }
        if (d.ContainsKey("lat") != d.ContainsKey("lon")) { d.Remove("lat"); d.Remove("lon"); d.Remove("ciudad"); } if (d.Count == 0) { why = "Ese archivo no tiene ajustes que se puedan usar."; return null; } return d;
    }
}

partial class App
{
    // exact: tal como están aquí, para poder regresar. Si no, listo para otra PC
    internal Dictionary<string, string> MySettings(bool exact)
    {
        var d = new Dictionary<string, string>(); foreach (var k in Backup.Keys) { string v = Config.Get(k, null); if (v != null && (v != "" || k == "barra" || k == "fijadas")) d[k] = v; }
        var look = Wall.Current(); if (look != null) d["fondo"] = look.Style + "," + look.Seed + "," + (int)look.Hue;
        if (!exact) { d.Remove("x"); d.Remove("y"); if (Config.Get("x", "") != "") { var a = Area; double fx = (widgets.Left - a.Left) / Math.Max(1, a.Width - widgets.ActualWidth), fy = (widgets.Top - a.Top) / Math.Max(1, a.Height - widgets.ActualHeight); if (a.Contains(new Point(widgets.Left + widgets.ActualWidth / 2, widgets.Top + widgets.ActualHeight / 2))) d["lugar"] = Part(fx) + "," + Part(fy); } }
        if (exact) return d;
        // El color sale de tu foto, que no va en el archivo: se guarda el que se ve. Las apps fijadas van siempre, y tu carpeta de usuario se guarda sin su nombre
        if (look == null && !d.ContainsKey("color")) d["color"] = P.K < .5 ? "gris" : ((int)Math.Round(P.H1 + 360) % 360).ToString();
        Func<IEnumerable<string>, string> clean = l => Regex.Replace(string.Join("|", l.ToArray()), Regex.Escape(Mine), Home0, RegexOptions.IgnoreCase);
        if (startMenu.Apps.Count > 0) { d["barra"] = clean(DockPins()); d["fijadas"] = clean(startMenu.Pins()); } if (d.ContainsKey("barraOrden")) d["barraOrden"] = clean(SavedOrder()); return d;
    }
    const string Home0 = "%USERPROFILE%"; static string Mine { get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } }
    static string Part(double v) { return Math.Round(Math.Max(0, Math.Min(1, v)), 4).ToString(CultureInfo.InvariantCulture); }

    // Aplica los ajustes sin cerrar el programa. Lo que no viene en el archivo queda como de fábrica
    internal async Task UseSettings(Dictionary<string, string> d, bool restore)
    {
        bool real = testFile == null, solo = Config.Get("soloBarra", "0") == "1", key = UseWinKey, own = OwnToasts, hid = BarHidden; int folders = Folders.Style; string look = d.ContainsKey("fondo") ? d["fondo"] : null; if (peek) Peek(false);
        var next = Backup.Keys.Where(k => k != "fondo" && k != "lugar").ToDictionary(k => k, k => d.ContainsKey(k) ? k == "barra" || k == "barraOrden" || k == "fijadas" ? d[k].Replace(Home0, Mine) : d[k] : null); if (real) next["soloBarra"] = solo ? "1" : "0"; next["barraEscondida"] = hid ? "1" : "0"; Config.Put(next);
        dockOrder = null; dark = Config.Get("oscuro", "0") == "1"; sky = null; temp = tMax = tMin = null; code = -1;
        if (real) { bool on = d.ContainsKey("soloBarra") && d["soloBarra"] == "1"; if (on != solo) SetSolo(on); else SyncTray(); if (UseWinKey != key) { if (key) WinKey.Stop(); else WinKey.Start(WinTap); } if (OwnToasts != own) await SetToasts(OwnToasts); }
        LoadPalette(); Rebuild(); widgets.UpdateLayout(); ApplyTop(); HideBar(d.ContainsKey("barraEscondida") && d["barraEscondida"] == "1"); if (tab != null) { tab.Content = Tab(); }
        if (d.ContainsKey("lugar")) { var f = d["lugar"].Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray(); var a = Area; Config.Set("x", a.Left + f[0] * (a.Width - widgets.ActualWidth)); Config.Set("y", a.Top + f[1] * (a.Height - widgets.ActualHeight)); } home = null; Place(); LoadSky();
        if (real)
        {
            if (look != null) { var f = look.Split(','); await Wall.Apply(new Look { Style = int.Parse(f[0]), Seed = int.Parse(f[1]), Hue = int.Parse(f[2]), Dark = dark }); } else if (restore && Wall.Current() != null) Wall.Restore();
            WallpaperChanged(); if (look == null) MatchWall(); if (folders >= 0 && Folders.Style < 0) await Task.Run(() => Folders.Remove());
        }
    }
    // Apps fijadas que esta PC no tiene
    internal int Missing() { var all = new HashSet<string>(startMenu.Apps.Select(a => a.Id)); return all.Count == 0 ? 0 : DockPins().Concat(startMenu.Pins()).Distinct().Count(id => !all.Contains(id)); }
}