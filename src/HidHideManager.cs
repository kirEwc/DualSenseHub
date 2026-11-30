using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;

namespace DualSenseHub
{
    public static class HidHideManager
    {
        public const string HidHideCliPath = @"C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe";

        private static readonly object _lock = new object();
        private static readonly HashSet<string> _hiddenByUs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static bool IsInstalled
        {
            get { return File.Exists(HidHideCliPath); }
        }

        public static bool IsRunningAsAdmin()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    if (identity == null) return false;
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static string DevicePathToInstanceId(string devicePath)
        {
            if (string.IsNullOrEmpty(devicePath)) return "";
            string clean = devicePath;
            if (clean.StartsWith(@"\\?\", StringComparison.Ordinal))
            {
                clean = clean.Substring(4);
            }
            string[] parts = clean.Split('#');
            string result;
            if (parts.Length >= 3)
            {
                result = (parts[0] + "\\" + parts[1] + "\\" + parts[2]).ToUpperInvariant();
            }
            else
            {
                result = clean.Replace('#', '\\').ToUpperInvariant();
            }
            return SecurityGuard.IsValidHidInstanceId(result) ? result : "";
        }

        public static bool HasTrackedHiddenDevices()
        {
            lock (_lock)
            {
                return _hiddenByUs.Count > 0;
            }
        }

        private static bool RunCli(string arguments, bool allowUac, out string message, out bool needsAdmin)
        {
            message = "";
            needsAdmin = false;

            if (!IsInstalled)
            {
                message = "HidHide no está instalado.";
                return false;
            }

            if (!SecurityGuard.VerifyAuthenticodeSignature(HidHideCliPath))
            {
                message = "Firma digital de HidHideCLI.exe no válida o archivo alterado. Ejecución bloqueada.";
                SecurityGuard.LogSecurityEvent(ProfileStore.GetConfiguredDataDirectory(), "Bloqueado HidHideCLI.exe: falla de verificación Authenticode.");
                return false;
            }

            bool isAdmin = IsRunningAsAdmin();
            if (!isAdmin && !allowUac)
            {
                needsAdmin = true;
                message = "HidHide requiere permisos de Administrador para ocultar/mostrar el mando físico.";
                return false;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = HidHideCliPath;
                psi.Arguments = arguments;

                if (isAdmin)
                {
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                }
                else
                {
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                }

                using (Process p = Process.Start(psi))
                {
                    string stdout = "";
                    string stderr = "";
                    if (isAdmin)
                    {
                        stdout = p.StandardOutput.ReadToEnd();
                        stderr = p.StandardError.ReadToEnd();
                    }
                    p.WaitForExit(8000);
                    if (p.ExitCode == 0)
                    {
                        message = "HidHide actualizado correctamente.";
                        return true;
                    }
                    if (p.ExitCode == 5)
                    {
                        needsAdmin = true;
                    }
                    string detail = !string.IsNullOrEmpty(stderr) ? stderr.Trim() : stdout.Trim();
                    message = string.IsNullOrEmpty(detail)
                        ? string.Format("HidHideCLI devolvió código {0}.", p.ExitCode)
                        : detail;
                    return false;
                }
            }
            catch (Exception ex)
            {
                message = "No se pudo ejecutar HidHideCLI: " + ex.Message;
                return false;
            }
        }

        public static bool HideController(string exePath, string instanceId, bool allowUac, out string message, out bool needsAdmin)
        {
            if (!SecurityGuard.IsValidHidInstanceId(instanceId))
            {
                needsAdmin = false;
                message = "Identificador HID inválido rechazado por validación de seguridad.";
                SecurityGuard.LogSecurityEvent(ProfileStore.GetConfiguredDataDirectory(), "InstanceId HID rechazado: " + (instanceId ?? "null"));
                return false;
            }

            if (!SecurityGuard.IsSafeInstalledExePath(exePath))
            {
                needsAdmin = false;
                message = "Ruta del ejecutable no válida o enlace simbólico detectado.";
                SecurityGuard.LogSecurityEvent(ProfileStore.GetConfiguredDataDirectory(), "Ruta exe rechazada en HidHide: " + (exePath ?? "null"));
                return false;
            }

            string args = string.Format("--app-reg \"{0}\" --inv-off --dev-hide \"{1}\" --cloak-on", exePath, instanceId);
            bool ok = RunCli(args, allowUac, out message, out needsAdmin);
            if (ok)
            {
                lock (_lock)
                {
                    _hiddenByUs.Add(instanceId);
                }
            }
            return ok;
        }

        public static bool UnhideController(string instanceId, bool allowUac, out string message, out bool needsAdmin)
        {
            if (!SecurityGuard.IsValidHidInstanceId(instanceId))
            {
                needsAdmin = false;
                message = "Identificador HID inválido rechazado por validación de seguridad.";
                return false;
            }

            string args = string.Format("--dev-unhide \"{0}\"", instanceId);
            bool ok = RunCli(args, allowUac, out message, out needsAdmin);
            if (ok)
            {
                lock (_lock)
                {
                    _hiddenByUs.Remove(instanceId);
                }
            }
            return ok;
        }

        public static void UnhideAllTracked(bool allowUac)
        {
            List<string> list;
            lock (_lock)
            {
                if (_hiddenByUs.Count == 0) return;
                list = new List<string>(_hiddenByUs);
            }

            if (!IsInstalled) return;
            if (!IsRunningAsAdmin() && !allowUac) return;

            for (int i = 0; i < list.Count; i++)
            {
                string msg;
                bool needsAdmin;
                UnhideController(list[i], allowUac, out msg, out needsAdmin);
            }
        }

        public static bool RestartElevated(string exePath)
        {
            if (!SecurityGuard.IsSafeInstalledExePath(exePath)) return false;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
