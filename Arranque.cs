// Abrir con Windows. Una tarea al iniciar sesión sale antes que los programas de inicio normales, que Windows retrasa a propósito;
// si Windows no deja crearla, se usa el inicio normal.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

static class Boot
{
    const string Name = "PastelDesk", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run"; static readonly string Exe = Assembly.GetExecutingAssembly().Location;
    public static volatile bool On; public static volatile string How = "";
    static int Tasks(string args, out string said) { using (var p = Process.Start(new ProcessStartInfo("schtasks.exe", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })) { var err = p.StandardError.ReadToEndAsync(); said = p.StandardOutput.ReadToEnd() + err.Result; p.WaitForExit(); return p.ExitCode; } }
    static string Key { get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k == null ? null : k.GetValue(Name) as string; } set { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) if (value == null) k.DeleteValue(Name, false); else k.SetValue(Name, value); } }
    // Revisa cómo está; si la carpeta del programa cambió de lugar, corrige la dirección
    public static Task Check()
    {
        return Task.Run(() => { try { string t; bool task = Tasks("/query /tn " + Name + " /xml", out t) == 0; On = task || Key != null; How = task ? "tarea" : On ? "normal" : ""; if (On && !(task ? t.Contains(SecurityElement.Escape(Exe)) : Key.Contains(Exe))) Apply(true); } catch (Exception) { } });
    }
    // Al desinstalar: solo quita el inicio si apunta a esta copia
    public static void Forget() { try { string t, k = Key; if ((Tasks("/query /tn " + Name + " /xml", out t) == 0 && t.Contains(SecurityElement.Escape(Exe))) || (k != null && k.Contains(Exe))) Apply(false); } catch (Exception) { } }
    public static Task<bool> Set(bool on) { return Task.Run(() => { try { Apply(on); return true; } catch (Exception) { return false; } }); }
    static void Apply(bool on)
    {
        string t; if (!on) { Tasks("/delete /f /tn " + Name, out t); Key = null; On = false; How = ""; return; }
        string f = Path.Combine(Path.GetTempPath(), "pasteldesk-inicio.xml"), user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
        File.WriteAllText(f, "<?xml version=\"1.0\" encoding=\"UTF-16\"?><Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Description>Abre PastelDesk al iniciar sesión.</Description></RegistrationInfo><Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + user + "</UserId></LogonTrigger></Triggers><Principals><Principal id=\"Author\"><UserId>" + user + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals><Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings><Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(Exe) + "</Command><WorkingDirectory>" + SecurityElement.Escape(Path.GetDirectoryName(Exe)) + "</WorkingDirectory></Exec></Actions></Task>", Encoding.Unicode);
        try { if (Tasks("/create /f /tn " + Name + " /xml \"" + f + "\"", out t) == 0) { Key = null; On = true; How = "tarea"; return; } } finally { File.Delete(f); }
        Key = "\"" + Exe + "\""; On = true; How = "normal";
    }
}