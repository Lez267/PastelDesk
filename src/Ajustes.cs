// Ajustes de Windows que se pueden encontrar desde el buscador de Inicio.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

class Setting { public string Name, Open; public int Glyph; internal string[] InName, InWords; }

static class Settings
{
    // Nombre | otras formas de buscarlo | lo que se abre | icono
    const string List = @"
Pantalla|monitor display screen resolucion escala tamaño orientacion hdr brillo zoom|ms-settings:display|E7F4
Varias pantallas|monitor monitores segunda extender duplicar proyectar multiple displays|ms-settings:display|E7F4
Pantalla avanzada|frecuencia hz hercios refresh rate tasa actualizacion|ms-settings:display-advanced|E7F4
Luz nocturna|night light azul calida noche|ms-settings:nightlight|F08C
Gráficos|gpu tarjeta video graphics rendimiento hags|ms-settings:display-advancedgraphics|E7F4
Sonido|audio volumen bocinas altavoces audifonos microfono salida entrada sound speakers|ms-settings:sound|E767
Mezclador de volumen|audio por aplicacion app volume mixer sonido|ms-settings:apps-volume|E9E9
Notificaciones|avisos alertas notifications|ms-settings:notifications|EA8F
No molestar|silencio silenciar avisos notificaciones do not disturb|ms-settings:notifications|E708
Concentración|focus enfoque temporizador sesion|ms-settings:quiethours|E708
Energía y suspensión|bateria power sleep apagar pantalla hibernar ahorro plan|ms-settings:powersleep|E945
Ahorro de batería|energia battery saver|ms-settings:batterysaver|E83F
Almacenamiento|disco espacio storage liberar limpiar basura temporales|ms-settings:storagesense|EDA2
Multitarea|ventanas acoplar snap escritorios multitasking|ms-settings:multitasking|E7C4
Proyectar en esta PC|miracast inalambrica projecting|ms-settings:project|E8A9
Portapapeles|copiar pegar historial clipboard|ms-settings:clipboard|E77F
Escritorio remoto|remote desktop conexion|ms-settings:remotedesktop|E8AF
Información de la PC|acerca de about especificaciones nombre version ram procesador sistema|ms-settings:about|E946
Red e internet|network conexion estado|ms-settings:network-status|E774
Wi-Fi|wifi red internet inalambrica wireless clave|ms-settings:network-wifi|E701
Ethernet|cable red lan ip dns|ms-settings:network-ethernet|E839
VPN|red privada|ms-settings:network-vpn|E705
Modo avión|airplane flight radios|ms-settings:network-airplanemode|E709
Zona con cobertura móvil|hotspot compartir internet mobile zona|ms-settings:network-mobilehotspot|E88A
Proxy|red internet|ms-settings:network-proxy|E774
Uso de datos y red avanzada|data usage consumo internet adaptadores restablecer advanced|ms-settings:network-advancedsettings|E9D9
Bluetooth y dispositivos|audifonos control mando emparejar agregar aparato devices|ms-settings:bluetooth|E702
Impresoras y escáneres|imprimir printer scanner escaner|ms-settings:printers|E749
Mouse|raton puntero velocidad boton rueda scroll|ms-settings:mousetouchpad|E962
Panel táctil|touchpad gestos trackpad|ms-settings:devices-touchpad|EFA5
Escritura|teclado autocorreccion sugerencias typing keyboard|ms-settings:typing|E765
Lápiz y Windows Ink|pen stylus|ms-settings:pen|EDC6
Reproducción automática|autoplay usb memoria|ms-settings:autoplay|E768
USB|puertos conexion|ms-settings:usb|E88E
Personalización|apariencia personalization tema|ms-settings:personalization|E771
Fondo de pantalla de Windows|wallpaper background imagen|ms-settings:personalization-background|E771
Colores|modo oscuro claro dark mode light transparencia acento colors|ms-settings:colors|E790
Pantalla de bloqueo|lock screen|ms-settings:lockscreen|E72E
Temas|themes cursor iconos escritorio|ms-settings:themes|E771
Menú Inicio de Windows|start inicio|ms-settings:personalization-start|E700
Barra de tareas|taskbar alineacion iconos|ms-settings:taskbar|E90E
Fuentes|letras tipografia fonts|ms-settings:fonts|E8D2
Aplicaciones instaladas|desinstalar quitar programas apps uninstall eliminar|ms-settings:appsfeatures|E71D
Aplicaciones predeterminadas|navegador abrir con default apps|ms-settings:defaultapps|E7AC
Aplicaciones de arranque|inicio startup iniciar automatico arranque|ms-settings:startupapps|E7B5
Características opcionales|optional features|ms-settings:optionalfeatures|E710
Tu cuenta|usuario foto perfil account microsoft|ms-settings:yourinfo|E77B
Opciones de inicio de sesión|pin contraseña huella rostro hello password sign in|ms-settings:signinoptions|E8D7
Correo y cuentas|email outlook|ms-settings:emailandaccounts|E715
Otros usuarios|familia agregar usuario cuenta users|ms-settings:otherusers|E716
Copia de seguridad|backup respaldo onedrive|ms-settings:backup|E777
Fecha y hora|reloj zona horaria date time|ms-settings:dateandtime|E787
Idioma y región|language teclado español ingles pais region|ms-settings:regionlanguage|F2B7
Voz|speech microfono dictado|ms-settings:speech|E720
Barra de juegos|xbox game bar|ms-settings:gaming-gamebar|E7FC
Modo de juego|game mode rendimiento fps|ms-settings:gaming-gamemode|E7FC
Grabar juegos|capturas video gamedvr captures|ms-settings:gaming-gamedvr|E714
Accesibilidad|accessibility ease of access ayuda|ms-settings:easeofaccess|E776
Tamaño del texto|letra grande text size|ms-settings:easeofaccess-display|E8D2
Efectos visuales|animaciones transparencia barras desplazamiento visual effects|ms-settings:easeofaccess-visualeffects|E790
Puntero del mouse|cursor tamaño color|ms-settings:easeofaccess-mousepointer|E8B0
Lupa|magnifier zoom|ms-settings:easeofaccess-magnifier|E71E
Filtros de color|daltonismo color filters|ms-settings:easeofaccess-colorfilter|E790
Contraste|alto contraste|ms-settings:easeofaccess-highcontrast|E793
Narrador|narrator lector|ms-settings:easeofaccess-narrator|E720
Subtítulos|captions en vivo|ms-settings:easeofaccess-closedcaptioning|E7F0
Teclado|teclas especiales sticky keyboard en pantalla|ms-settings:easeofaccess-keyboard|E765
Privacidad y seguridad|permisos privacy security|ms-settings:privacy|E72E
Ubicación|gps permiso location|ms-settings:privacy-location|E81D
Permisos de la cámara|webcam camera|ms-settings:privacy-webcam|E722
Permisos del micrófono|microphone|ms-settings:privacy-microphone|E720
Windows Update|actualizar actualizaciones buscar parches|ms-settings:windowsupdate|E895
Historial de actualizaciones|desinstalar actualizacion update history|ms-settings:windowsupdate-history|E81C
Seguridad de Windows|antivirus defender virus firewall proteccion|ms-settings:windowsdefender|E83D
Recuperación|restablecer formatear reset recovery reinstalar|ms-settings:recovery|E777
Activación|licencia clave producto key activation|ms-settings:activation|E8D7
Solucionar problemas|troubleshoot ayuda error|ms-settings:troubleshoot|E90F
Encontrar mi dispositivo|perdido find my device|ms-settings:findmydevice|E81D
Para programadores|developer mode desarrollador|ms-settings:developers|E943
Configuración|ajustes settings opciones|ms-settings:|E713
Panel de control|control panel clasico|control.exe|E713
Administrador de tareas|task manager procesos cpu rendimiento|taskmgr.exe|E9D9
Administrador de dispositivos|device manager drivers controladores hardware|devmgmt.msc|E772
Administración de discos|particiones formatear disk management volumen|diskmgmt.msc|EDA2
Liberador de espacio|limpiar disco cleanup temporales basura|cleanmgr.exe|EDA2
Programas y características|desinstalar clasico programs|appwiz.cpl|E71D
Opciones de energía|plan alto rendimiento power options|powercfg.cpl|E945
Conexiones de red|adaptador ip dns network connections|ncpa.cpl|E839
Firewall de Windows|puertos bloquear permitir|firewall.cpl|E83D
Dispositivos de sonido|panel clasico microfono espacial reproduccion grabacion|mmsys.cpl|E767
Información del sistema|especificaciones hardware msinfo system information|msinfo32.exe|E946
Propiedades avanzadas del sistema|variables entorno memoria virtual path environment|SystemPropertiesAdvanced.exe|E946
Servicios|services procesos|services.msc|E912
Editor del Registro|regedit registry|regedit.exe|E943
Restaurar sistema|punto restauracion restore|rstrui.exe|E777
Texto ClearType|nitidez letras borrosas|cttune.exe|E8D2
Calibrar color|pantalla monitor colores|dccw.exe|E790";

    static string Plain(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant().Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.IsLetterOrDigit(c) ? c : ' '); return b.ToString(); }
    static string[] Words(string s) { return Plain(s).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }
    static List<Setting> all;
    public static List<Setting> All
    {
        get
        {
            if (all == null) all = List.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('|')).Select(p => new Setting { Name = p[0], Open = p[2], Glyph = int.Parse(p[3], NumberStyles.HexNumber), InName = Words(p[0]), InWords = Words(p[1]) }).ToList();
            return all;
        }
    }
    // 0: el nombre empieza con lo escrito. 1: sus palabras están en el nombre. 2: es otra forma de decirlo. -1: no tiene que ver
    static int Rank(Setting s, string whole, string[] w)
    {
        if (string.Join(" ", s.InName).StartsWith(whole)) return 0; if (w.All(x => s.InName.Any(n => n.StartsWith(x)))) return 1;
        return whole.Length > 1 && w.All(x => s.InName.Any(n => n.StartsWith(x)) || s.InWords.Any(n => n.StartsWith(x))) ? 2 : -1;
    }
    public static List<Setting> Find(string text, out int best)
    {
        var w = Words(text).Where((x, i) => i == 0 || !Small.Contains(x)).ToArray(); best = -1; if (w.Length == 0) return new List<Setting>(); string whole = One(string.Join(" ", Words(text))); w = w.Select(One).ToArray();
        var hits = All.Select(s => new { s, r = Rank(s, whole, w) }).Where(x => x.r >= 0).OrderBy(x => x.r).ToList(); if (hits.Count > 0) best = hits[0].r; return hits.Select(x => x.s).ToList();
    }
    static string One(string s) { return s.Length > 4 && s.EndsWith("s") ? s.Substring(0, s.Length - 1) : s; }   // "pantallas" también encuentra "Pantalla"
    static readonly string[] Small = { "de", "del", "la", "el", "los", "las", "y", "a", "en" };
}
