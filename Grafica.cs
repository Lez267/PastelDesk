// Dibuja las escenas con la tarjeta gráfica (Direct3D 11, que ya viene con Windows).
// Sirve igual para guardar una imagen de cualquier tamaño que para mostrar un fondo animado.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class Gpu : IDisposable
{
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr ad, int type, IntPtr sw, uint flags, IntPtr fl, uint n, uint sdk, out IntPtr dev, out int level, out IntPtr ctx);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDeviceAndSwapChain(IntPtr ad, int type, IntPtr sw, uint flags, IntPtr fl, uint n, uint sdk, ref CHAIN d, out IntPtr chain, out IntPtr dev, out int level, out IntPtr ctx);
    [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)] static extern int D3DCompile(byte[] src, IntPtr len, string name, IntPtr def, IntPtr inc, string entry, string target, uint f1, uint f2, out IntPtr code, out IntPtr err);
    [StructLayout(LayoutKind.Sequential)] struct CHAIN { public int w, h, num, den, fmt, scan, scale, samples, quality, usage, count; public IntPtr hwnd; public int windowed, effect, flags; }
    [StructLayout(LayoutKind.Sequential)] struct TEX { public int w, h, mips, layers, fmt, samples, quality, usage, bind, cpu, misc; }
    [StructLayout(LayoutKind.Sequential)] struct BUF { public int size, usage, bind, cpu, misc, stride; }
    [StructLayout(LayoutKind.Sequential)] struct VIEW { public float x, y, w, h, near, far; }
    [StructLayout(LayoutKind.Sequential)] struct MAP { public IntPtr data; public int row, depth; }
    delegate int FCreate(IntPtr t, IntPtr a, IntPtr b, out IntPtr o);
    delegate int FShader(IntPtr t, IntPtr code, IntPtr len, IntPtr link, out IntPtr o);
    delegate void FSetShader(IntPtr t, IntPtr s, IntPtr inst, uint n);
    delegate void FDraw(IntPtr t, uint n, uint start);
    delegate int FMap(IntPtr t, IntPtr res, uint sub, int type, uint flags, out MAP m);
    delegate void FUnmap(IntPtr t, IntPtr res, uint sub);
    delegate void FConst(IntPtr t, uint slot, uint n, ref IntPtr b);
    delegate void FTopo(IntPtr t, int topo);
    delegate void FTarget(IntPtr t, uint n, ref IntPtr rtv, IntPtr depth);
    delegate void FView(IntPtr t, uint n, ref VIEW v);
    delegate void FCopy(IntPtr t, IntPtr dst, IntPtr src);
    delegate void FUpdate(IntPtr t, IntPtr res, uint sub, IntPtr box, float[] data, uint row, uint depth);
    delegate int FPresent(IntPtr t, uint sync, uint flags);
    delegate int FBuffer(IntPtr t, uint i, ref Guid iid, out IntPtr o);
    delegate IntPtr FPtr(IntPtr t); delegate void FFlush(IntPtr t);

    delegate void FRes(IntPtr t, uint slot, uint n, ref IntPtr v);
    public volatile int Edge = 3;   // muestras por lado en los bordes del fondo animado; 1 = sin suavizar
    IntPtr dev, ctx, chain, target, view, cb, vs, ps, first, firstView, firstRead; int style = -1, tw, th; readonly float[] data = new float[8 + 32 * 4 + 4];
    // Preparar una escena tarda unos segundos; el resultado se guarda para las siguientes veces
    static readonly Lazy<byte[]>[] compiled = Enumerable.Range(0, Scenes.Names.Length).Select(i => new Lazy<byte[]>(() => Load(i))).ToArray(); static readonly Lazy<byte[]> vertex = new Lazy<byte[]>(() => Compile("float4 VS(uint i:SV_VertexID):SV_Position{return float4(i==1?3:-1,i==2?-3:1,0,1);}", "VS", "vs_4_0"));
    public static void Warm() { Parallel.For(0, compiled.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 3) }, i => { var c = compiled[i].Value; }); }
    static byte[] Load(int s)
    {
        string src = Scenes.Source(s), dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fondos", "preparados"); uint h = 2166136261; foreach (char c in src) h = unchecked((h ^ c) * 16777619); string f = Path.Combine(dir, s + "-" + h.ToString("x8") + ".cso");
        try { if (File.Exists(f)) return File.ReadAllBytes(f); } catch (IOException) { }
        var b = Compile(src, "PS", "ps_5_0"); try { Directory.CreateDirectory(dir); foreach (var o in Directory.GetFiles(dir, s + "-*.cso")) File.Delete(o); File.WriteAllBytes(f, b); } catch (IOException) { } catch (UnauthorizedAccessException) { } return b;
    }

    static T Fn<T>(IntPtr o, int i) { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)); }
    static void Must(int hr, string what) { if (hr < 0) throw new InvalidOperationException(what + " (0x" + hr.ToString("X8") + ")"); }
    static void Free(ref IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); p = IntPtr.Zero; }
    static IntPtr Create(IntPtr dev, int slot, object desc)
    {
        IntPtr m = Marshal.AllocHGlobal(Marshal.SizeOf(desc)), o; try { Marshal.StructureToPtr(desc, m, false); Must(Fn<FCreate>(dev, slot)(dev, m, IntPtr.Zero, out o), "Crear recurso"); return o; } finally { Marshal.FreeHGlobal(m); }
    }
    static byte[] Compile(string src, string entry, string kind)
    {
        IntPtr code, err; var s = Encoding.ASCII.GetBytes(src); int hr = D3DCompile(s, new IntPtr(s.Length), "escena", IntPtr.Zero, IntPtr.Zero, entry, kind, 0x8000, 0, out code, out err);
        if (hr < 0) { string t = err != IntPtr.Zero ? Marshal.PtrToStringAnsi(Fn<FPtr>(err, 3)(err)) : hr.ToString("X8"); throw new InvalidOperationException(t); }
        var b = new byte[Fn<FPtr>(code, 4)(code).ToInt32()]; Marshal.Copy(Fn<FPtr>(code, 3)(code), b, 0, b.Length); Marshal.Release(code); if (err != IntPtr.Zero) Marshal.Release(err); return b;
    }
    IntPtr Shader(int slot, byte[] code) { IntPtr o; var h = GCHandle.Alloc(code, GCHandleType.Pinned); try { Must(Fn<FShader>(dev, slot)(dev, h.AddrOfPinnedObject(), new IntPtr(code.Length), IntPtr.Zero, out o), "Cargar escena"); return o; } finally { h.Free(); } }

    // La tarjeta con más memoria propia (la dedicada, si hay dos)
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr f);
    delegate int FEnum(IntPtr t, uint i, out IntPtr a); delegate int FDesc(IntPtr t, IntPtr d);
    public static string LastName = "";
    static IntPtr Best()
    {
        IntPtr f, best = IntPtr.Zero; long mem = -1; Guid iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); if (CreateDXGIFactory1(ref iid, out f) < 0) return best; IntPtr d = Marshal.AllocHGlobal(400);
        try { for (uint i = 0; ; i++) { IntPtr a; if (Fn<FEnum>(f, 12)(f, i, out a) < 0) break; Fn<FDesc>(a, 8)(a, d); string n = Marshal.PtrToStringUni(d); long m = Marshal.ReadInt64(d, 272); if (m > mem && !n.Contains("Basic Render")) { if (best != IntPtr.Zero) Marshal.Release(best); best = a; mem = m; LastName = n; } else Marshal.Release(a); } }
        finally { Marshal.FreeHGlobal(d); Marshal.Release(f); } return best;
    }
    public Gpu(bool fast = true) { int l; IntPtr ad = fast ? Best() : IntPtr.Zero; int hr = D3D11CreateDevice(ad, ad == IntPtr.Zero ? 1 : 0, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out l, out ctx); Free(ref ad); if (hr < 0) Must(D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out l, out ctx), "Tarjeta gráfica"); Init(); }
    // Para mostrar en una ventana; Windows la estira si w y h son menores
    public Gpu(IntPtr hwnd, int w, int h)
    {
        var d = new CHAIN { w = w, h = h, den = 1, fmt = 87, samples = 1, usage = 0x20, count = 2, hwnd = hwnd, windowed = 1, effect = 4 }; int l; IntPtr ad = Best();
        Must(D3D11CreateDeviceAndSwapChain(ad, ad == IntPtr.Zero ? 1 : 0, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, ref d, out chain, out dev, out l, out ctx), "Tarjeta gráfica"); Free(ref ad); tw = w; th = h;
        Guid iid = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); Must(Fn<FBuffer>(chain, 9)(chain, 0, ref iid, out target), "Pantalla"); Must(Fn<FCreate>(dev, 9)(dev, target, IntPtr.Zero, out view), "Pantalla"); Init();
    }
    void Init()
    {
        vs = Shader(12, vertex.Value); cb = Create(dev, 3, new BUF { size = data.Length * 4, bind = 4 });
    }
    void Use(int s)
    {
        if (s == style) return; var c = compiled[s].Value; Free(ref ps); ps = Shader(15, c); style = s;
    }
    void Draw(Look k, int w, int h, int top, int ss, double time, double reveal, double fade, bool toFirst = false)
    {
        IntPtr to = toFirst ? firstView : view, res = ss < 0 ? firstRead : IntPtr.Zero; Fn<FTarget>(ctx, 33)(ctx, 1, ref to, IntPtr.Zero); Fn<FRes>(ctx, 8)(ctx, 0, 1, ref res);   // en este orden: no se puede leer una imagen mientras sigue siendo el destino
        Use(k.Style); Array.Clear(data, 0, data.Length); data[0] = w; data[1] = h; data[2] = k.Dark ? 1 : 0; data[3] = top; data[4] = (float)time; data[5] = (float)k.Hue; data[6] = k.Seed; data[7] = ss; Scenes.Fill(k, (double)w / h, time, data); int e = data.Length - 4; data[e] = w * .5f / h; data[e + 1] = 1; data[e + 2] = (float)reveal; data[e + 3] = (float)fade;
        var v = new VIEW { w = tw, h = th, far = 1 }; Fn<FUpdate>(ctx, 48)(ctx, cb, 0, IntPtr.Zero, data, 0, 0); Fn<FView>(ctx, 44)(ctx, 1, ref v); Fn<FTopo>(ctx, 24)(ctx, 4);
        Fn<FSetShader>(ctx, 11)(ctx, vs, IntPtr.Zero, 0); Fn<FSetShader>(ctx, 9)(ctx, ps, IntPtr.Zero, 0); Fn<FConst>(ctx, 16)(ctx, 0, 1, ref cb); Fn<FDraw>(ctx, 13)(ctx, 3, 0);
    }
    // Un cuadro del fondo animado
    public bool Frame(Look k, double time, double reveal, double fade, uint sync) { Paint(k, time, reveal, fade); return Fn<FPresent>(chain, 8)(chain, sync, 0) >= 0; }
    // Primero una pasada rápida; después repite con más muestras solo los puntos que están en un borde
    void Paint(Look k, double time, double reveal, double fade)
    {
        int e = Edge; if (e < 2) { Draw(k, tw, th, 0, 1, time, reveal, fade); return; }
        if (first == IntPtr.Zero) { first = Create(dev, 5, new TEX { w = tw, h = th, mips = 1, layers = 1, fmt = 87, samples = 1, bind = 0x28 }); Must(Fn<FCreate>(dev, 9)(dev, first, IntPtr.Zero, out firstView), "Suavizado"); Must(Fn<FCreate>(dev, 7)(dev, first, IntPtr.Zero, out firstRead), "Suavizado"); }
        Draw(k, tw, th, 0, 1, time, reveal, 0, true); Draw(k, tw, th, 0, -e, time, reveal, fade);
    }
    // Un cuadro animado como imagen, para comparar
    public BitmapSource Still(Look k, int w, int h, int edge, double time, double reveal = 0)
    {
        Free(ref view); Free(ref target); tw = w; th = h; Edge = edge; target = Create(dev, 5, new TEX { w = w, h = h, mips = 1, layers = 1, fmt = 87, samples = 1, bind = 0x20 }); Must(Fn<FCreate>(dev, 9)(dev, target, IntPtr.Zero, out view), "Imagen"); IntPtr read = Create(dev, 5, new TEX { w = w, h = h, mips = 1, layers = 1, fmt = 87, samples = 1, usage = 3, cpu = 0x20000 });
        Paint(k, time, reveal, 0); Fn<FCopy>(ctx, 47)(ctx, read, target); MAP m; Must(Fn<FMap>(ctx, 14)(ctx, read, 0, 1, 0, out m), "Leer imagen"); var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, m.data, m.row * h, m.row); Fn<FUnmap>(ctx, 15)(ctx, read, 0); Free(ref read); b.Freeze(); return b;
    }
    // Deja lista una escena antes de mostrarla: la primera vez la tarjeta tarda en prepararla
    public void Prepare(Look k) { Draw(k, tw, th, 0, 1, 0, 0, 0); Fn<FFlush>(ctx, 111)(ctx); }
    // Una imagen completa, por franjas para no trabar la pantalla mientras se crea
    public BitmapSource Image(Look k, int w, int h, int ss, double time = 0, Action<double> progress = null)
    {
        int strip = Math.Max(8, Math.Min(h, (int)(1300000.0 / w / (ss * ss)))); Free(ref view); Free(ref target); tw = w; th = strip;
        target = Create(dev, 5, new TEX { w = w, h = strip, mips = 1, layers = 1, fmt = 87, samples = 1, bind = 0x20 }); Must(Fn<FCreate>(dev, 9)(dev, target, IntPtr.Zero, out view), "Imagen");
        IntPtr read = Create(dev, 5, new TEX { w = w, h = strip, mips = 1, layers = 1, fmt = 87, samples = 1, usage = 3, cpu = 0x20000 });
        try
        {
            var img = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
            for (int y = 0; y < h; y += strip)
            {
                Draw(k, w, h, y, ss, time, 0, 0); Fn<FCopy>(ctx, 47)(ctx, read, target); MAP m; Must(Fn<FMap>(ctx, 14)(ctx, read, 0, 1, 0, out m), "Leer imagen");
                img.WritePixels(new System.Windows.Int32Rect(0, y, w, Math.Min(strip, h - y)), m.data, m.row * strip, m.row); Fn<FUnmap>(ctx, 15)(ctx, read, 0); if (progress != null) progress(Math.Min(1, (y + strip) / (double)h));
            }
            img.Freeze(); return img;
        }
        finally { Free(ref read); }
    }
    public void Dispose() { Free(ref firstRead); Free(ref firstView); Free(ref first); Free(ref ps); Free(ref vs); Free(ref cb); Free(ref view); Free(ref target); Free(ref chain); Free(ref ctx); Free(ref dev); }
}

// Qué dibujar: estilo, variante, color y versión clara u oscura
class Look { public int Style, Seed; public double Hue; public bool Dark; public bool SameScene(Look o) { return Style == o.Style && Seed == o.Seed && Hue == o.Hue; } public bool Same(Look o) { return SameScene(o) && Dark == o.Dark; } }
