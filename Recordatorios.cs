// Notas y recordatorios del calendario. Se guardan en esta PC, en recordatorios.txt; no se mandan a ningún lado.
// Avisan mientras PastelDesk está abierto; si estaba cerrado a esa hora, avisa al volver a abrirlo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

class Reminder
{
    public int Id; public DateTime When; public DateTime? Again; public string Text = ""; public bool On, Done;   // Again: hora nueva si se pospuso
    public DateTime Due { get { return Again ?? When; } }
    public bool Waiting { get { return On && !Done; } }
}

static class Agenda
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern bool PlaySound(string s, IntPtr m, int f);
    static readonly string File1 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "recordatorios.txt"); const string Fmt = "yyyy-MM-dd HH:mm";
    public static readonly List<Reminder> All = new List<Reminder>(); static readonly List<string> odd = new List<string>(); static int last;
    public static int Version; public static string Error = "";

    // Una nota por renglón: número, fecha, fecha pospuesta, avisar, ya avisó, texto
    public static void Load()
    {
        All.Clear(); odd.Clear(); if (Config.ReadOnly || !File.Exists(File1)) return;
        try { foreach (string l in File.ReadAllLines(File1)) if (l != "") { var r = Parse(l); if (r != null) All.Add(r); else odd.Add(l); } } catch (IOException e) { Error = e.Message; } catch (UnauthorizedAccessException e) { Error = e.Message; }
        last = All.Count > 0 ? All.Max(r => r.Id) : 0; Version++;
    }
    internal static Reminder Parse(string l)
    {
        var p = l.Split(new[] { '|' }, 6); int id; DateTime w, a; if (p.Length < 6 || !int.TryParse(p[0], out id) || !Day(p[1], out w)) return null;
        return new Reminder { Id = id, When = w, Again = Day(p[2], out a) ? a : (DateTime?)null, On = p[3] == "1", Done = p[4] == "1", Text = p[5] };
    }
    static bool Day(string s, out DateTime d) { return DateTime.TryParseExact(s, Fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out d); }
    internal static string Line(Reminder r) { return r.Id + "|" + r.When.ToString(Fmt, CultureInfo.InvariantCulture) + "|" + (r.Again.HasValue ? r.Again.Value.ToString(Fmt, CultureInfo.InvariantCulture) : "") + "|" + (r.On ? 1 : 0) + "|" + (r.Done ? 1 : 0) + "|" + r.Text; }
    // Primero en un archivo aparte, para no perder las notas si la PC se apaga a la mitad
    public static bool Save()
    {
        Version++; Error = ""; if (Config.ReadOnly) return true; string t = File1 + ".tmp";
        try { File.WriteAllLines(t, All.Select(Line).Concat(odd).ToArray()); if (File.Exists(File1)) File.Replace(t, File1, null); else File.Move(t, File1); return true; }
        catch (IOException e) { Error = e.Message; } catch (UnauthorizedAccessException e) { Error = e.Message; } return false;
    }
    public static bool Put(Reminder r) { r.Text = Regex.Replace(r.Text, @"\s+", " ").Trim(); if (r.Id == 0) r.Id = ++last; if (!All.Contains(r)) All.Add(r); return Save(); }
    public static bool Remove(Reminder r) { All.Remove(r); return Save(); }
    public static List<Reminder> On(DateTime day) { return All.Where(r => r.When.Date == day.Date).OrderBy(r => r.When).ToList(); }
    // Lo que viene: avisos pendientes y notas de hoy en adelante
    public static IEnumerable<Reminder> Next(DateTime now) { return All.Where(r => r.Waiting ? r.Due >= now : !r.Done && r.When.Date >= now.Date).OrderBy(r => r.Due); }
    public static List<Reminder> Ready(DateTime now) { return All.Where(r => r.Waiting && r.Due <= now).OrderBy(r => r.Due).ToList(); }
    public static void Ring() { PlaySound("Notification.Reminder", IntPtr.Zero, 0x10001); }
}

class AgendaPanel : Pop
{
    const double W = 460; static readonly CultureInfo Es = new CultureInfo("es-MX"); static readonly bool H24 = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H");
    DateTime day = DateTime.Today; Reminder edit, undo; string text = "", hour = ""; bool pm, alert = true; string say;
    TextBox q, qh; TextBlock title, sub, hint, note, ampm; StackPanel list; FrameworkElement times; Button save, back; ScrollViewer view;
    public AgendaPanel(App a, bool t) : base(a, t) { }
    public TextBox Query { get { return q; } } public TextBox Hour { get { return qh; } } public string Note { get { return note.Text; } } public DateTime Day { get { return day; } } public int Rows { get { return list.Children.OfType<Border>().Count(); } }
    protected override string Title { get { return "Notas y recordatorios"; } }
    protected override Point Origin { get { return new Point(.8, .5); } }
    protected override void Hook() { w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter && (q.IsKeyboardFocused || qh.IsKeyboardFocused)) { Store(); e.Handled = true; } }; }
    protected override void Opened() { q.Focus(); Keyboard.Focus(q); }

    public static string Clock(DateTime t) { return t.ToString(H24 ? "HH:mm" : "h:mm tt", CultureInfo.InvariantCulture); }
    public static string Near(DateTime d) { int n = (d.Date - DateTime.Today).Days; return n == 0 ? "hoy" : n == 1 ? "mañana" : n == -1 ? "ayer" : n > 0 ? "en " + n + " días" : "hace " + -n + " días"; }
    static string Cap(string s) { return s == "" ? s : char.ToUpper(s[0], Es) + s.Substring(1); }

    // Cambia de día; si no se está escribiendo nada, propone una hora
    public void Go(DateTime d) { day = d.Date; edit = null; say = null; undo = null; Suggest(); if (q != null) { q.Text = text = ""; Paint(); } }
    void Suggest() { var t = day == DateTime.Today ? DateTime.Now.AddMinutes(60) : day.AddHours(9); if (day == DateTime.Today) t = t.Date != day ? day.AddHours(23).AddMinutes(55) : t.AddMinutes(-(t.Minute % 5)); Write(t); alert = day >= DateTime.Today; }
    void Write(DateTime t) { pm = t.Hour >= 12; hour = H24 ? t.ToString("H:mm") : (t.Hour % 12 == 0 ? 12 : t.Hour % 12) + ":" + t.ToString("mm"); if (qh != null) qh.Text = hour; PaintHalf(); }
    // Acepta 3, 330, 3:30, 3.30 y 15:30
    internal static bool Read(string s, bool pm, out TimeSpan t)
    {
        t = TimeSpan.Zero; var m = Regex.Match(s.Trim(), @"^(\d{1,2})(?:[:. ]?(\d{2}))?$"); if (!m.Success) return false; int h = int.Parse(m.Groups[1].Value), n = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0; if (h > 23 || n > 59) return false;
        if (!H24 && h <= 12 && h > 0) h = h % 12 + (pm ? 12 : 0); t = new TimeSpan(h, n, 0); return true;
    }

    TextBox Box(string name, double size, int max) { var t = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = P.Ink, CaretBrush = P.Ink, FontSize = size, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null, MaxLength = max }; System.Windows.Automation.AutomationProperties.SetName(t, name); return t; }
    protected override FrameworkElement Body()
    {
        if (hour == "") Suggest();
        title = App.L("", 20, P.Ink, FontWeights.SemiBold); sub = App.L("", 13, P.Sub, FontWeights.Normal); var top = App.Row(App.Card(48, 48, 16, P.Ter, App.Icon(0xE787, 21, P.InkT)), App.M(App.Col(title, sub), 14, 0, 0, 0)); top.HorizontalAlignment = HorizontalAlignment.Left;
        var nav = App.Row(App.Btn(34, 0xE76B, P.Prim, P.Ink, "Día anterior", () => Go(day.AddDays(-1))), App.Btn(34, 0xE76C, P.Prim, P.Ink, "Día siguiente", () => Go(day.AddDays(1))), App.Btn(34, 0xE711, P.Prim, P.Ink, "Cerrar", Hide)); nav.HorizontalAlignment = HorizontalAlignment.Right; nav.VerticalAlignment = VerticalAlignment.Top; var head = new Grid(); head.Children.Add(top); head.Children.Add(nav);
        // Texto
        q = Box("Nota", 16, 140); q.Text = text; hint = new TextBlock { Text = "Escribe una nota", FontSize = 16, Foreground = P.Sub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0), IsHitTestVisible = false }; q.TextChanged += (s, e) => { text = q.Text; hint.Visibility = text == "" ? Visibility.Visible : Visibility.Collapsed; }; hint.Visibility = text == "" ? Visibility.Visible : Visibility.Collapsed;
        var g = new Grid { Margin = new Thickness(18, 0, 18, 0) }; g.Children.Add(hint); g.Children.Add(q); var write = new Border { Height = 52, CornerRadius = new CornerRadius(18), Background = P.Prim, Child = g, Margin = new Thickness(0, 18, 0, 10) };
        // Aviso y hora
        qh = Box("Hora", 16, 5); qh.Width = 52; qh.TextAlignment = TextAlignment.Center; qh.FontWeight = FontWeights.SemiBold; qh.Text = hour; qh.TextChanged += (s, e) => hour = qh.Text; qh.GotKeyboardFocus += (s, e) => qh.SelectAll(); qh.PreviewMouseWheel += (s, e) => { TimeSpan t; if (Read(hour, pm, out t)) Write(DateTime.Today.Add(t).AddMinutes(e.Delta > 0 ? 5 : -5)); e.Handled = true; };
        ampm = App.T("", 13.5, P.InkT, FontWeights.SemiBold); var half = App.Clickable(new Border { Width = 46, Height = 32, CornerRadius = new CornerRadius(11), Background = P.TerMid, Child = ampm }, "Cambiar entre AM y PM", () => { pm = !pm; PaintHalf(); }, 1.04); half.ToolTip = null; if (H24) half.Visibility = Visibility.Collapsed; PaintHalf();
        times = App.Row(new Border { Height = 40, CornerRadius = new CornerRadius(14), Background = P.Prim, Padding = new Thickness(8, 0, 4, 0), Child = App.Row(qh, half) }); times.HorizontalAlignment = HorizontalAlignment.Left; times.Margin = new Thickness(150, 0, 0, 0); times.Visibility = alert ? Visibility.Visible : Visibility.Hidden;
        var sw = App.Row(Switch(alert, "Avisarme", on => { alert = on; times.Visibility = on ? Visibility.Visible : Visibility.Hidden; }), App.M(App.T("Avisarme", 14, P.Ink, FontWeights.SemiBold), 10, 0, 0, 0)); sw.HorizontalAlignment = HorizontalAlignment.Left;
        save = Chip("", true, Store); save.HorizontalAlignment = HorizontalAlignment.Right; var line = new Grid { Height = 42 }; line.Children.Add(sw); line.Children.Add(times); line.Children.Add(save);
        note = App.L("", 13, P.Sub, FontWeights.Normal); note.TextWrapping = TextWrapping.Wrap; note.MaxWidth = 290; back = Chip("Deshacer", false, () => { if (undo != null) Agenda.Put(undo); undo = null; say = null; Paint(); }); back.HorizontalAlignment = HorizontalAlignment.Right; var low = new Grid { MinHeight = 40, Margin = new Thickness(6, 8, 0, 8) }; low.Children.Add(note); low.Children.Add(back);
        list = new StackPanel(); view = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, MaxHeight = Math.Max(120, Math.Min(330, (App.Area.Height - App.BarSpace) / Z - 330)), Content = list }; Motion.SmoothScroll(view);
        Paint(); return App.M(App.Col(head, write, line, low, view), 22, 22, 22, 18);
    }
    void PaintHalf() { if (ampm != null) ampm.Text = pm ? "PM" : "AM"; }
    void Paint()
    {
        title.Text = day.ToString(day.Year == DateTime.Today.Year ? "d 'de' MMMM" : "d 'de' MMM yyyy", Es); string fest = app.Holiday(day); sub.Text = Cap(day.ToString("dddd", Es)) + ", " + Near(day) + (fest != null ? " · " + fest : ""); save.Content = edit != null ? "Guardar cambios" : "Guardar";
        note.Text = say ?? (edit != null ? "Cambia lo que quieras y guarda." : "Avisa mientras la PC está encendida y PastelDesk abierto."); back.Visibility = undo != null ? Visibility.Visible : Visibility.Collapsed;
        list.Children.Clear(); var mine = Agenda.On(day); foreach (var r in mine) list.Children.Add(Row(r)); var more = Agenda.Next(DateTime.Now).Where(r => r.When.Date != day).Take(30).ToList();
        if (more.Count > 0) { list.Children.Add(App.M(App.L("Lo que viene", 14, P.Ink, FontWeights.SemiBold), 6, mine.Count > 0 ? 10 : 4, 0, 6)); foreach (var r in more) list.Children.Add(Row(r)); }
        if (IsOpen) { w.UpdateLayout(); Place(); }
    }
    Border Row(Reminder r)
    {
        bool past = r.Due < DateTime.Now, wait = r.Waiting; string at = r.When.Date == day ? "" : r.When.ToString("d MMM", Es).Replace(".", "") + ", "; string s = wait ? at + Clock(r.Due) + (past ? " · por avisar" : "") : r.Done ? at + "ya avisó a las " + Clock(r.When) : at + "sin aviso";
        var t = App.L(r.Text, 14.5, P.Ink, FontWeights.SemiBold); t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 40; var tx = App.Col(t, App.M(App.L(Cap(s), 12.5, P.Sub, FontWeights.Normal), 0, 1, 0, 0)); tx.VerticalAlignment = VerticalAlignment.Center; var hit = App.Clickable(new Border { Background = Brushes.Transparent, Padding = new Thickness(16, 9, 10, 9), Child = tx }, "Cambiar: " + r.Text, () => Edit(r, null), 1); hit.ToolTip = null;
        var sw = Switch(wait, "Aviso de " + r.Text, on => Turn(r, on)); sw.ToolTip = wait ? "Desactivar el aviso" : "Activar el aviso"; var del = App.Btn(34, 0xE74D, Brushes.Transparent, P.Sub, "Borrar", () => { undo = r; if (edit == r) { edit = null; q.Text = ""; } say = Agenda.Remove(r) ? "Nota borrada." : Fail(); Paint(); });
        var a = App.Row(sw, App.M(del, 4, 0, 8, 0)); DockPanel.SetDock(a, Dock.Right); var d = new DockPanel(); d.Children.Add(a); d.Children.Add(hit); return new Border { MinHeight = 58, CornerRadius = new CornerRadius(18), Background = r == edit ? P.TerMid : P.Prim, Margin = new Thickness(0, 0, 0, 6), Child = d };
    }
    static string Fail() { return "No se pudo guardar: " + Agenda.Error; }
    void Edit(Reminder r, string why) { day = r.When.Date; edit = r; undo = null; say = why; alert = r.On || why != null; q.Text = r.Text; Write(r.When); Refresh(); q.Focus(); }
    void Turn(Reminder r, bool on)
    {
        undo = null; if (on && r.When <= DateTime.Now) { Edit(r, "Esa hora ya pasó. Elige otra y guarda."); return; }
        r.On = on; r.Done = false; r.Again = null; say = Agenda.Save() ? (on ? "Aviso activado: " + Near(r.When) + ", " + Clock(r.When) + "." : "Aviso desactivado. La nota se queda.") : Fail(); Paint();
    }
    void Store()
    {
        TimeSpan t; undo = null; bool ok = Read(hour, pm, out t); if (text.Trim() == "") { Say("Escribe qué quieres recordar."); q.Focus(); return; }
        if (alert && !ok) { Say("Escribe la hora así: 3:30"); qh.Focus(); return; } var when = day.Add(ok ? t : TimeSpan.FromHours(9)); if (alert && when <= DateTime.Now) { Say("Esa hora ya pasó. Elige otra."); qh.Focus(); return; }
        var r = edit ?? new Reminder(); r.Text = text; r.When = when; r.On = alert; r.Done = false; r.Again = null; say = Agenda.Put(r) ? (alert ? "Listo: te aviso " + Near(when) + " a las " + Clock(when) + "." : "Nota guardada.") : Fail(); edit = null; q.Text = ""; Paint(); q.Focus();
    }
    void Say(string s) { say = s; Paint(); }
    protected override void Closed() { say = null; undo = null; }
    protected override void Opening() { Paint(); }
    protected override void Place() { var wa = App.Area; w.Width = W * Z + Shadow * 2; w.SizeToContent = SizeToContent.Height; w.Left = test ? -20000 : wa.Left + (wa.Width - w.Width) / 2; w.Top = wa.Top + Math.Max(-Shadow, Math.Min(wa.Height * .16 - Shadow, wa.Height - App.BarSpace - w.ActualHeight + Shadow)); }
}
