// Panel de notificaciones. Lee las de Windows con su función oficial; no las guarda ni las envía a ningún lado.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using M = global::Windows.UI.Notifications.Management;
using N = global::Windows.UI.Notifications;

class Notice {  public uint Id; public string App = "", Aumid = "", Title = "", Body = ""; public DateTime When; public string Key; public bool Stay; public Action Click, Closed; public List<KeyValuePair<string, Action>> Acts; }   // Key en adelante: avisos propios, como los recordatorios

static class Notices
{
    static M.UserNotificationListener L { get { return M.UserNotificationListener.Current; } }
    public static async Task<bool> Allowed(bool ask)
    {
        var s = L.GetAccessStatus(); if (s == M.UserNotificationListenerAccessStatus.Unspecified && ask) s = await Media.Wait(L.RequestAccessAsync());
        return s == M.UserNotificationListenerAccessStatus.Allowed;
    }
    // En segundo plano: leerlas puede tardar y no debe frenar las animaciones
    public static Task<List<Notice>> Read() { return Task.Run(new Func<Task<List<Notice>>>(ReadAll)); }
    static async Task<List<Notice>> ReadAll()
    {
        var list = new List<Notice>();
        foreach (var n in await Media.Wait(L.GetNotificationsAsync(N.NotificationKinds.Toast)))
        {
            var o = new Notice { Id = n.Id, When = n.CreationTime.LocalDateTime };
            try { o.App = n.AppInfo.DisplayInfo.DisplayName; o.Aumid = n.AppInfo.AppUserModelId; } catch (Exception) { }
            try { var b = n.Notification.Visual.GetBinding(N.KnownNotificationBindings.ToastGeneric); if (b != null) { var t = b.GetTextElements().Select(x => (x.Text ?? "").Trim()).Where(x => x != "").ToList(); if (t.Count > 0) o.Title = t[0]; o.Body = string.Join("\n", t.Skip(1).ToArray()); } } catch (Exception) { }
            if (o.App == "") o.App = "Windows"; if (o.Title == "") o.Title = "Notificación nueva"; list.Add(o);
        }
        return list.OrderByDescending(x => x.When).ToList();
    }
    public static void Remove(uint id) { try { L.RemoveNotification(id); } catch (Exception) { } }
    public static void Clear() { try { L.ClearNotifications(); } catch (Exception) { } }
}

class NoticePanel : Pop
{
    const double W = 400; StackPanel list; TextBlock sub, mins, left; ScrollViewer scroll; Button go; List<Notice> all = new List<Notice>(); string shownKey; readonly HashSet<string> open = new HashSet<string>(); bool allowed = true, reading; int minutes = 30; DispatcherTimer poll;
    public DateTime Seen = DateTime.Now; public int Count { get { return all.Count; } } public int Fresh { get { return all.Count(n => n.When > Seen); } }
    public NoticePanel(App a, bool t) : base(a, t) { }
    protected override string Title { get { return "Notificaciones de PastelDesk"; } }
    protected override Point Origin { get { return new Point(.85, 1); } }

    protected override FrameworkElement Body()
    {
        sub = App.L("", 13, P.Sub, FontWeights.Normal); var head = new Grid { Margin = new Thickness(6, 0, 0, 12) }; head.Children.Add(App.Col(App.L("Notificaciones", 20, P.Ink, FontWeights.SemiBold), sub));
        var acts = App.Row(App.Btn(40, 0xE713, P.Prim, P.Ink, "Opciones de notificaciones", Options), App.Btn(40, 0xE74D, P.Prim, P.Ink, "Borrar todas", () => { Notices.Clear(); Leave(list.Children.OfType<FrameworkElement>().ToList(), () => { all.Clear(); Fill(); var _ = Load(); }); })); acts.HorizontalAlignment = HorizontalAlignment.Right; head.Children.Add(acts); DockPanel.SetDock(head, Dock.Top);
        // Temporizador de enfoque
        mins = App.T("", 15, P.InkT, FontWeights.SemiBold); mins.Width = 62; left = App.L("Enfoque", 15, P.InkT, FontWeights.SemiBold); go = new Button { Style = Res("Main"), Padding = new Thickness(18, 10, 18, 10), FontSize = 14, VerticalAlignment = VerticalAlignment.Center }; go.Click += (s, e) => { app.Focus(app.FocusEnd.HasValue ? 0 : minutes); PaintFocus(); };
        var right = App.Row(App.Btn(36, 0xE738, P.TerMid, P.InkT, "5 minutos menos", () => { minutes = Math.Max(5, minutes - 5); PaintFocus(); }), mins, App.Btn(36, 0xE710, P.TerMid, P.InkT, "5 minutos más", () => { minutes = Math.Min(180, minutes + 5); PaintFocus(); }), App.M(go, 8, 0, 0, 0)); right.HorizontalAlignment = HorizontalAlignment.Right;
        var fg = new Grid { Margin = new Thickness(18, 0, 12, 0) }; fg.Children.Add(left); fg.Children.Add(right); var focus = new Border { Height = 64, CornerRadius = new CornerRadius(20), Background = P.Ter, Child = fg, Margin = new Thickness(0, 12, 0, 0) }; DockPanel.SetDock(focus, Dock.Bottom);
        list = new StackPanel(); scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = list, Focusable = false }; Motion.SmoothScroll(scroll);
        var d = new DockPanel { Margin = new Thickness(20) }; d.Children.Add(head); d.Children.Add(focus); d.Children.Add(Motion.Edges(scroll, P.Surf)); shownKey = null; Fill(); PaintFocus(); return d;
    }
    static bool AtRight { get { return Config.Get("avisosLado", "derecha") == "derecha"; } }
    void Options()
    {
        var m = new ContextMenu(); Action<string> side = s => { Config.Set("avisosLado", s); Place(); };
        m.Items.Add(App.MI("A la derecha de la pantalla", () => side("derecha"), AtRight)); m.Items.Add(App.MI("Alineadas con la barra", () => side("barra"), !AtRight)); m.Items.Add(new Separator()); m.Items.Add(App.MI("No molestar y ajustes de Windows...", () => Go("ms-settings:notifications")));
        m.PlacementTarget = w; m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; m.IsOpen = true;
    }
    public void PaintFocus()
    {
        if (mins == null) return; bool on = app.FocusEnd.HasValue; go.Content = on ? "Terminar" : "Empezar"; if (on) { var r = app.FocusEnd.Value - DateTime.Now; mins.Text = (int)Math.Max(0, r.TotalMinutes) + ":" + Math.Max(0, r.Seconds).ToString("00"); } else mins.Text = minutes + " min";
    }
    protected override void Opening() { scroll.ScrollToTop(); var _ = Load(); }
    protected override void Closed() { Seen = DateTime.Now; }
    public void StartPolling() { poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) }; poll.Tick += (s, e) => { var _ = Load(); }; poll.Start(); var __ = Load(); }
    public async Task Load()
    {
        if (reading) return; reading = true;
        try { allowed = await Notices.Allowed(IsOpen); if (allowed) all = await Notices.Read(); } catch (Exception) { allowed = false; } finally { reading = false; }
        if (IsOpen || test) Fill(); app.Badge(IsOpen ? 0 : Fresh);
    }
    static string Ago(DateTime t)
    {
        var d = DateTime.Now - t; if (d.TotalMinutes < 1) return "ahora"; if (d.TotalMinutes < 60) return "hace " + (int)d.TotalMinutes + " min";
        if (t.Date == DateTime.Today) return "hace " + (int)d.TotalHours + " h"; return t.Date == DateTime.Today.AddDays(-1) ? "ayer" : t.ToString("d MMM", App.Es).Replace(".", "");
    }
    void Fill()
    {
        if (list == null) return; string key = allowed + string.Join(",", all.Select(n => n.Id + Ago(n.When)).ToArray()) + "/" + string.Join(",", open.ToArray()); if (key == shownKey) return; shownKey = key;
        sub.Text = all.Count == 0 ? "Estás al día" : all.Count == 1 ? "1 pendiente" : all.Count + " pendientes"; list.Children.Clear();
        if (!allowed)
        {
            sub.Text = "Falta permiso"; var b = new Button { Style = Res("Main"), Content = "Abrir permisos", Padding = new Thickness(18, 10, 18, 10), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 14, 0, 0) }; b.Click += (s, e) => Go("ms-settings:privacy-notifications");
            list.Children.Add(Box(App.Col(Wrap("Windows no deja que PastelDesk vea tus notificaciones. Puedes permitirlo en Privacidad.", 14, P.Ink, 4), b))); return;
        }
        if (all.Count == 0) { var i = App.Icon(0xEA8F, 34, P.Sub); list.Children.Add(App.M(App.Col(i, App.M(App.T("No tienes notificaciones", 15, P.Ink, FontWeights.SemiBold), 0, 12, 0, 0)), 0, 50, 0, 50)); return; }
        foreach (var g in all.GroupBy(n => n.App)) list.Children.Add(Group(g.Key, g.ToList()));
    }
    Border Box(FrameworkElement c) { return new Border { CornerRadius = new CornerRadius(20), Background = P.Prim, Padding = new Thickness(16, 14, 10, 14), Margin = new Thickness(0, 0, 8, 10), Child = c }; }
    static TextBlock Wrap(string s, double size, Brush b, int lines) { return new TextBlock { Text = s, FontSize = size, Foreground = b, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = Math.Ceiling(size * 1.36 * lines) }; }
    FrameworkElement Group(string name, List<Notice> l)
    {
        var a = app.FindApp(l[0].Aumid); FrameworkElement ic = a != null && a.Icon != null ? new Image { Width = 22, Height = 22, Source = a.Icon } : (FrameworkElement)App.Icon(0xEA8F, 16, P.Ink);
        var title = App.M(App.L(name, 13, P.Ink, FontWeights.SemiBold), 10, 0, 0, 0); title.MaxWidth = 220; var time = App.T(Ago(l[0].When), 12, P.Sub, FontWeights.Normal); time.HorizontalAlignment = HorizontalAlignment.Right; time.Margin = new Thickness(0, 0, 6, 0);
        var h = new Grid(); var r = App.Row(ic, title); r.HorizontalAlignment = HorizontalAlignment.Left; h.Children.Add(r); h.Children.Add(time); var c = App.Col(h); var box = Box(c);
        foreach (var n0 in open.Contains(name) ? l : l.Take(2))
        {
            var n = n0; var text = App.Col(Wrap(n.Title, 14.5, P.Ink, 2)); ((TextBlock)text.Children[0]).FontWeight = FontWeights.SemiBold; if (n.Body != "") text.Children.Add(App.M(Wrap(n.Body, 13, P.Sub, 3), 0, 2, 0, 0));
            text.Background = Brushes.Transparent; if (a != null) App.Clickable(text, "Abrir " + name, () => { Hide(); App.OpenApp(a); }, 1); var x = App.Btn(28, 0xE711, Brushes.Transparent, P.Sub, "Quitar", () => { Notices.Remove(n.Id); all.Remove(n); var row = text.Parent as FrameworkElement; Leave(new List<FrameworkElement> { all.Any(y => y.App == name) ? row : box }, Fill); }); x.VerticalAlignment = VerticalAlignment.Top;
            var g = new Grid { Margin = new Thickness(0, 12, 0, 0) }; g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); Grid.SetColumn(x, 1); g.Children.Add(text); g.Children.Add(x); c.Children.Add(g);
        }
        if (l.Count > 2)
        {
            bool all2 = open.Contains(name); var more = new Border { CornerRadius = new CornerRadius(12), Background = P.TerMid, Padding = new Thickness(14, 7, 14, 7), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0), Child = App.T(all2 ? "Ver menos" : "Ver " + (l.Count - 2) + " más", 13, P.InkT, FontWeights.SemiBold) };
            c.Children.Add(App.Clickable(more, all2 ? "Ver menos" : "Ver todas las de " + name, () => { if (!open.Remove(name)) open.Add(name); Fill(); }, 1.04));
        }
        return box;
    }
    // Salida: se deslizan a la derecha antes de quitarse
    void Leave(List<FrameworkElement> l, Action done)
    {
        if (l.Count == 0) { done(); return; } int i = 0; foreach (var e in l) { bool last = i == l.Count - 1; double d = Math.Min(i, 8) * 28; i++; Motion.Go(e, UIElement.OpacityProperty, 0, 220, Motion.In, d); Motion.Go(Motion.Move(e), TranslateTransform.XProperty, 90, 240, Motion.In, d, null, last ? done : null); }
    }
    protected override void Place()
    {
        var wa = App.Area; w.Width = W * Z + Shadow * 2; w.Height = Math.Min(720 * Z, wa.Height - App.BarSpace - 18) + Shadow * 2;
        double right = app.Dock != null && app.Dock.ActualWidth > 0 ? app.DockRight : wa.Right - 20;
        if (AtRight) right = wa.Right; w.Left = test ? -20000 : Math.Min(right, wa.Right - 12) - W * Z - Shadow; w.Top = wa.Bottom - App.BarSpace - 6 - w.Height + Shadow;
    }
}
