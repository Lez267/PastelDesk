// Orden de las apps en la barra: se cambia arrastrándolas. Se guarda aparte de cuáles están fijadas, para incluir también las que solo están abiertas.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class App
{
    const double Slot = 52; List<string> dockOrder; List<DockItem> dockShown = new List<DockItem>(); FrameworkElement lifted; int liftFrom, liftTo;
    static string DockId(AppEntry a) { return (a.Id ?? a.Target ?? a.Name ?? "").Replace("|", " "); }
    static List<string> SavedOrder() { return Config.Get("barraOrden", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList(); }

    // Lo que ya tenía lugar lo conserva. Una app recién fijada queda después de la última fijada; una que solo se abrió, al final
    List<DockItem> InOrder(List<DockItem> items)
    {
        var saved = SavedOrder(); if (dockOrder == null) dockOrder = saved.Distinct().ToList(); var now = new HashSet<string>(items.Select(i => DockId(i.App))); dockOrder.RemoveAll(id => !now.Contains(id) && !saved.Contains(id));
        var pins = new HashSet<string>(items.Where(i => i.Pinned).Select(i => DockId(i.App)));
        foreach (var i in items) { string id = DockId(i.App); if (dockOrder.Contains(id)) continue; if (i.Pinned) dockOrder.Insert(dockOrder.FindLastIndex(x => x != id && pins.Contains(x)) + 1, id); else dockOrder.Add(id); }
        return items.OrderBy(i => dockOrder.IndexOf(DockId(i.App))).ToList();
    }
    static string DockKey(List<DockItem> l) { return string.Join("|", l.Select(i => i.App.Id + i.App.Name + (i.Pinned ? "f" : "") + (i.Wins.Count > 0 ? "+" : "") + (i.Front ? "*" : "") + (i.Wins.Count > 1 ? "2" : "")).ToArray()); }

    void Draggable(FrameworkElement g)
    {
        double from = 0; bool down = false;
        g.PreviewMouseLeftButtonDown += (s, e) => { if (lifted != null || dockShown.Count < 2) return; from = e.GetPosition(dockApps).X; down = g.CaptureMouse(); };
        g.PreviewMouseMove += (s, e) =>
        {
            if (!down) return; double x = e.GetPosition(dockApps).X - from;
            if (lifted == null && Math.Abs(x) >= 7) Lift(g); if (lifted == g) Carry(x);
        };
        g.PreviewMouseLeftButtonUp += (s, e) => { if (!down) return; bool moved = lifted == g; down = false; g.ReleaseMouseCapture(); if (moved) { Drop(); e.Handled = true; } };   // después de arrastrar no cuenta como clic
        g.LostMouseCapture += (s, e) => { down = false; if (lifted == g) Drop(); };
    }
    static void Grow(FrameworkElement g, double to, double ms) { var t = g.RenderTransform as TransformGroup; var s = t != null ? t.Children[0] : g.RenderTransform; Motion.Go(s, ScaleTransform.ScaleXProperty, to, ms, Motion.Bouncy); Motion.Go(s, ScaleTransform.ScaleYProperty, to, ms, Motion.Bouncy); }
    void Lift(FrameworkElement g)
    {
        int i = dockApps.Children.IndexOf(g); if (i < 0 || i >= dockShown.Count) return;
        lifted = g; liftFrom = liftTo = i; Panel.SetZIndex(g, 1); Grow(g, 1.2, 420); CloseOthers(null);
    }
    // El icono sigue al mouse y los demás le abren lugar
    void Carry(double x)
    {
        int n = dockShown.Count; x = Math.Max(-liftFrom * Slot - 6, Math.Min((n - 1 - liftFrom) * Slot + 6, x)); var m = Motion.Move(lifted); m.BeginAnimation(TranslateTransform.XProperty, null); m.X = x;
        int to = Math.Max(0, Math.Min(n - 1, (int)Math.Round(liftFrom + x / Slot))); if (to == liftTo) return; liftTo = to;
        for (int j = 0; j < n; j++) if (j != liftFrom) Motion.Go(Motion.Move((FrameworkElement)dockApps.Children[j]), TranslateTransform.XProperty, j > liftFrom && j <= to ? -Slot : j < liftFrom && j >= to ? Slot : 0, 360, Motion.Soft);
    }
    // Al soltar todo pasa a su lugar nuevo sin brincar: cada pieza sigue desde donde se veía
    void Drop()
    {
        if (lifted == null) return; var g = lifted; int a = liftFrom, b = liftTo; lifted = null; Panel.SetZIndex(g, 0); Grow(g, g.IsMouseOver ? 1.1 : 1, 480);
        var all = dockApps.Children.OfType<FrameworkElement>().ToList(); if (a >= all.Count || b >= all.Count || all[a] != g) return;
        var seen = all.Select((e, j) => j * Slot + Motion.Move(e).X).ToList(); if (a != b) { dockApps.Children.RemoveAt(a); dockApps.Children.Insert(b, g); var it = dockShown[a]; dockShown.RemoveAt(a); dockShown.Insert(b, it); }
        for (int j = 0; j < all.Count; j++) { int to = dockApps.Children.IndexOf(all[j]); double off = seen[j] - to * Slot; Motion.Go(Motion.Move(all[j]), TranslateTransform.XProperty, 0, Math.Abs(off) > .1 ? 420 : 1, Motion.Soft, 0, off); }
        if (a != b) { SaveOrder(); dockKey = DockKey(dockShown); } UpdateDock();
    }
    // Las apps que ahora no se ven conservan su lugar en la lista
    void SaveOrder()
    {
        var seen = dockShown.Select(i => DockId(i.App)).ToList(); var set = new HashSet<string>(seen); int k = 0; for (int j = 0; j < dockOrder.Count && k < seen.Count; j++) if (set.Contains(dockOrder[j])) dockOrder[j] = seen[k++];
        while (dockOrder.Count > 80) { int i = dockOrder.FindIndex(id => !set.Contains(id)); if (i < 0) break; dockOrder.RemoveAt(i); }
        Config.Set("barraOrden", string.Join("|", dockOrder.ToArray()));
    }
}