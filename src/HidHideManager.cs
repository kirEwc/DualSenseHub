using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;

namespace DualSenseHub
{
    public sealed class HidHideGamingEntry
    {
        public string FriendlyName;
        public string DeviceInstancePath;
        public string BaseContainerDeviceInstancePath;
        public bool Present;
    }

    public sealed class HidHideControllerTarget
    {
        public string MacAddress;
        public string HidInstanceId;
        public string ParentInstanceId;
        public bool ShouldHide;
    }

    public sealed class HidHideReconcilePlan
    {
        public List<string> ToHide = new List<string>();
        public List<string> ToUnhide = new List<string>();
        public HashSet<string> DesiredHidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public bool CloakShouldBeOn;
    }

    public static class HidHideManager
    {
        public const string HidHideCliPath = @"C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe";

        private const uint CR_SUCCESS = 0;
        private const uint CM_LOCATE_DEVNODE_NORMAL = 0;

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern uint CM_Locate_DevNodeW(out uint pdnDevInst, string pDeviceID, uint ulFlags);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_Parent(out uint pdnParent, uint dnDevInst, uint ulFlags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern uint CM_Get_Device_IDW(uint dnDevInst, StringBuilder Buffer, int BufferLen, uint ulFlags);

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

        public static string GetParentInstanceId(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return "";
            try
            {
                uint devInst;
                if (CM_Locate_DevNodeW(out devInst, instanceId, CM_LOCATE_DEVNODE_NORMAL) != CR_SUCCESS)
                {
                    return "";
                }
                uint parentInst;
                if (CM_Get_Parent(out parentInst, devInst, 0) != CR_SUCCESS)
                {
                    return "";
                }
                StringBuilder sb = new StringBuilder(512);
                if (CM_Get_Device_IDW(parentInst, sb, sb.Capacity, 0) != CR_SUCCESS)
                {
                    return "";
                }
                string parentId = sb.ToString().Trim().ToUpperInvariant();
                return SecurityGuard.IsValidHidInstanceId(parentId) ? parentId : "";
            }
            catch
            {
                return "";
            }
        }

        public static bool IsVirtualViGEmId(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return false;
            string up = instanceId.ToUpperInvariant();
            if (up.IndexOf("PID_05C4", StringComparison.Ordinal) >= 0 ||
                up.IndexOf("PID&05C4", StringComparison.Ordinal) >= 0 ||
                up.IndexOf("PID_028E", StringComparison.Ordinal) >= 0 ||
                up.IndexOf("PID&028E", StringComparison.Ordinal) >= 0 ||
                up.IndexOf("VIGEM", StringComparison.Ordinal) >= 0 ||
                up.IndexOf("XUSB", StringComparison.Ordinal) >= 0 ||
                up.IndexOf("ROOT\\SYSTEM", StringComparison.Ordinal) >= 0)
            {
                return true;
            }
            return false;
        }

        public static bool IsPhysicalDualSenseId(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return false;
            if (IsVirtualViGEmId(instanceId)) return false;
            string up = instanceId.ToUpperInvariant();
            bool isSony = up.IndexOf("054C", StringComparison.Ordinal) >= 0;
            bool isDualSense = up.IndexOf("0CE6", StringComparison.Ordinal) >= 0 ||
                               up.IndexOf("0DF2", StringComparison.Ordinal) >= 0;
            return isSony && isDualSense;
        }

        public static bool IdContainsMac(string instanceId, string macAddress)
        {
            if (string.IsNullOrEmpty(instanceId) || string.IsNullOrEmpty(macAddress)) return false;
            string cleanMac = NativeHid.FormatMac(macAddress).Replace(":", "");
            if (cleanMac.Length != 12) return false;
            return instanceId.IndexOf(cleanMac, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string UnescapeJsonString(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            return raw.Replace("\\\\", "\\").Replace("\\\"", "\"").Trim();
        }

        public static List<string> ParseDeviceListOutput(string output)
        {
            List<string> results = new List<string>();
            if (string.IsNullOrEmpty(output)) return results;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Soporta salida JSON o argumentos entre comillas: "HID\\..." / "BTHENUM\\..." / "USB\\..."
            MatchCollection quoted = Regex.Matches(output, "\"([^\"]+)\"");
            for (int i = 0; i < quoted.Count; i++)
            {
                string val = UnescapeJsonString(quoted[i].Groups[1].Value).ToUpperInvariant();
                if (SecurityGuard.IsValidHidInstanceId(val) && seen.Add(val))
                {
                    results.Add(val);
                }
            }

            // Tambien soporta lineas planas sin comillas
            string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("--dev-hide", StringComparison.OrdinalIgnoreCase))
                {
                    line = line.Substring(10).Trim().Trim('"');
                }
                else
                {
                    line = line.Trim('"', ',', '[', ']', ' ');
                }
                string val = UnescapeJsonString(line).ToUpperInvariant();
                if (SecurityGuard.IsValidHidInstanceId(val) && seen.Add(val))
                {
                    results.Add(val);
                }
            }

            return results;
        }

        private static string ExtractJsonStringField(string objText, string fieldName)
        {
            Match m = Regex.Match(objText, "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"", RegexOptions.IgnoreCase);
            if (!m.Success) return "";
            return UnescapeJsonString(m.Groups[1].Value);
        }

        private static bool ExtractJsonBoolField(string objText, string fieldName, bool defaultVal)
        {
            Match m = Regex.Match(objText, "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
            if (!m.Success) return defaultVal;
            return string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static List<string> ExtractLeafJsonObjects(string json)
        {
            List<string> objects = new List<string>();
            if (string.IsNullOrEmpty(json)) return objects;

            bool inString = false;
            bool escaped = false;
            Stack<int> startStack = new Stack<int>();

            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                }
                else if (c == '{')
                {
                    startStack.Push(i);
                }
                else if (c == '}' && startStack.Count > 0)
                {
                    int start = startStack.Pop();
                    string slice = json.Substring(start, i - start + 1);
                    if (slice.IndexOf("\"deviceInstancePath\"", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        slice.IndexOf("\"devices\"", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        objects.Add(slice);
                    }
                }
            }
            return objects;
        }

        public static List<HidHideGamingEntry> ParseGamingDevicesOutput(string output)
        {
            List<HidHideGamingEntry> entries = new List<HidHideGamingEntry>();
            if (string.IsNullOrEmpty(output)) return entries;

            // Formato JSON de HidHideCLI --dev-gaming (soporta llaves {GUID} dentro de deviceInstancePath)
            List<string> objs = ExtractLeafJsonObjects(output);
            for (int i = 0; i < objs.Count; i++)
            {
                string obj = objs[i];
                HidHideGamingEntry entry = new HidHideGamingEntry();
                entry.FriendlyName = ExtractJsonStringField(obj, "friendlyName");
                entry.DeviceInstancePath = ExtractJsonStringField(obj, "deviceInstancePath").ToUpperInvariant();
                entry.BaseContainerDeviceInstancePath = ExtractJsonStringField(obj, "baseContainerDeviceInstancePath").ToUpperInvariant();
                entry.Present = ExtractJsonBoolField(obj, "present", true);

                if (SecurityGuard.IsValidHidInstanceId(entry.DeviceInstancePath) ||
                    SecurityGuard.IsValidHidInstanceId(entry.BaseContainerDeviceInstancePath))
                {
                    entries.Add(entry);
                }
            }

            if (entries.Count > 0)
            {
                return entries;
            }

            // Fallback texto plano (una ruta por linea)
            List<string> plain = ParseDeviceListOutput(output);
            for (int i = 0; i < plain.Count; i++)
            {
                HidHideGamingEntry entry = new HidHideGamingEntry();
                entry.FriendlyName = "";
                entry.DeviceInstancePath = plain[i];
                entry.BaseContainerDeviceInstancePath = GetParentInstanceId(plain[i]);
                entry.Present = true;
                entries.Add(entry);
            }

            return entries;
        }

        private static void TryAddDualSenseId(HashSet<string> set, string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            string up = id.Trim().ToUpperInvariant();
            if (SecurityGuard.IsValidHidInstanceId(up) && IsPhysicalDualSenseId(up))
            {
                set.Add(up);
            }
        }

        private static bool EntryMatchesTarget(HidHideGamingEntry entry, HidHideControllerTarget target)
        {
            if (entry == null || target == null) return false;
            if (!string.IsNullOrEmpty(target.HidInstanceId))
            {
                if (string.Equals(entry.DeviceInstancePath, target.HidInstanceId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entry.BaseContainerDeviceInstancePath, target.HidInstanceId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            if (!string.IsNullOrEmpty(target.ParentInstanceId))
            {
                if (string.Equals(entry.DeviceInstancePath, target.ParentInstanceId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entry.BaseContainerDeviceInstancePath, target.ParentInstanceId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            if (!string.IsNullOrEmpty(target.MacAddress))
            {
                if (IdContainsMac(entry.DeviceInstancePath, target.MacAddress) ||
                    IdContainsMac(entry.BaseContainerDeviceInstancePath, target.MacAddress))
                {
                    return true;
                }
            }
            return false;
        }

        public static HidHideReconcilePlan ComputeReconcilePlan(
            List<HidHideControllerTarget> targets,
            List<HidHideGamingEntry> gamingEntries,
            List<string> currentHidden)
        {
            HidHideReconcilePlan plan = new HidHideReconcilePlan();
            List<HidHideControllerTarget> safeTargets = targets ?? new List<HidHideControllerTarget>();
            List<HidHideGamingEntry> safeGaming = gamingEntries ?? new List<HidHideGamingEntry>();
            List<string> safeCurrent = currentHidden ?? new List<string>();

            bool anyWantHide = false;
            bool anyWantVisible = false;
            for (int i = 0; i < safeTargets.Count; i++)
            {
                if (safeTargets[i] == null) continue;
                if (safeTargets[i].ShouldHide) anyWantHide = true;
                else anyWantVisible = true;
            }
            bool allTargetsWantHide = anyWantHide && !anyWantVisible;

            // Recolectar IDs que deben permanecer visibles (mandos en modo Native o auto-HidHide desactivado)
            HashSet<string> explicitlyVisible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < safeTargets.Count; i++)
            {
                HidHideControllerTarget t = safeTargets[i];
                if (t == null || t.ShouldHide) continue;
                if (!string.IsNullOrEmpty(t.HidInstanceId)) explicitlyVisible.Add(t.HidInstanceId.ToUpperInvariant());
                if (!string.IsNullOrEmpty(t.ParentInstanceId)) explicitlyVisible.Add(t.ParentInstanceId.ToUpperInvariant());

                for (int j = 0; j < safeGaming.Count; j++)
                {
                    HidHideGamingEntry ge = safeGaming[j];
                    if (EntryMatchesTarget(ge, t))
                    {
                        if (!string.IsNullOrEmpty(ge.DeviceInstancePath)) explicitlyVisible.Add(ge.DeviceInstancePath.ToUpperInvariant());
                        if (!string.IsNullOrEmpty(ge.BaseContainerDeviceInstancePath)) explicitlyVisible.Add(ge.BaseContainerDeviceInstancePath.ToUpperInvariant());
                    }
                }
            }

            // Recolectar todos los IDs fisicos DualSense que SI deben estar ocultos
            for (int i = 0; i < safeTargets.Count; i++)
            {
                HidHideControllerTarget t = safeTargets[i];
                if (t == null || !t.ShouldHide) continue;

                TryAddDualSenseId(plan.DesiredHidden, t.HidInstanceId);
                TryAddDualSenseId(plan.DesiredHidden, t.ParentInstanceId);

                for (int j = 0; j < safeGaming.Count; j++)
                {
                    HidHideGamingEntry ge = safeGaming[j];
                    if (ge == null) continue;
                    bool isDsEntry = IsPhysicalDualSenseId(ge.DeviceInstancePath) || IsPhysicalDualSenseId(ge.BaseContainerDeviceInstancePath);
                    if (!isDsEntry) continue;

                    bool matched = EntryMatchesTarget(ge, t) || (allTargetsWantHide && ge.Present);
                    if (matched)
                    {
                        TryAddDualSenseId(plan.DesiredHidden, ge.DeviceInstancePath);
                        TryAddDualSenseId(plan.DesiredHidden, ge.BaseContainerDeviceInstancePath);
                    }
                }
            }

            // Nunca ocultar nada que deba ser visible ni ningun mando virtual ViGEm
            List<string> removeFromDesired = new List<string>();
            foreach (string id in plan.DesiredHidden)
            {
                if (explicitlyVisible.Contains(id) || IsVirtualViGEmId(id))
                {
                    removeFromDesired.Add(id);
                }
            }
            for (int i = 0; i < removeFromDesired.Count; i++)
            {
                plan.DesiredHidden.Remove(removeFromDesired[i]);
            }

            // Comparar contra los actualmente ocultos en HidHide (--dev-list)
            HashSet<string> currentSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool hasUnrelatedHidden = false;
            for (int i = 0; i < safeCurrent.Count; i++)
            {
                string cur = safeCurrent[i];
                if (!SecurityGuard.IsValidHidInstanceId(cur)) continue;
                string up = cur.ToUpperInvariant();
                currentSet.Add(up);

                bool managed = IsPhysicalDualSenseId(up) || IsVirtualViGEmId(up);
                if (managed)
                {
                    if (!plan.DesiredHidden.Contains(up))
                    {
                        plan.ToUnhide.Add(up);
                    }
                }
                else
                {
                    hasUnrelatedHidden = true;
                }
            }

            foreach (string want in plan.DesiredHidden)
            {
                if (!currentSet.Contains(want))
                {
                    plan.ToHide.Add(want);
                }
            }

            plan.CloakShouldBeOn = (plan.DesiredHidden.Count > 0) || hasUnrelatedHidden;
            return plan;
        }

        public static bool HasTrackedHiddenDevices()
        {
            lock (_lock)
            {
                return _hiddenByUs.Count > 0;
            }
        }

        private static bool IsHidHideClientOpen()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("HidHideClient");
                return procs != null && procs.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        public static List<string> BuildCliCommandSequence(string exePath, HidHideReconcilePlan plan)
        {
            List<string> cmds = new List<string>();
            if (plan == null) return cmds;

            if (plan.CloakShouldBeOn)
            {
                if (!string.IsNullOrEmpty(exePath))
                {
                    cmds.Add(string.Format("--app-reg \"{0}\"", exePath));
                }
                cmds.Add("--inv-off");
                for (int i = 0; i < plan.ToUnhide.Count; i++)
                {
                    cmds.Add(string.Format("--dev-unhide \"{0}\"", plan.ToUnhide[i]));
                }
                for (int i = 0; i < plan.ToHide.Count; i++)
                {
                    cmds.Add(string.Format("--dev-hide \"{0}\"", plan.ToHide[i]));
                }
                cmds.Add("--cloak-on");
            }
            else
            {
                cmds.Add("--cloak-off");
                for (int i = 0; i < plan.ToUnhide.Count; i++)
                {
                    cmds.Add(string.Format("--dev-unhide \"{0}\"", plan.ToUnhide[i]));
                }
            }

            return cmds;
        }

        private static bool RunCliWithOutput(string arguments, bool allowUac, out string stdout, out string message, out bool needsAdmin)
        {
            stdout = "";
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
                    string detail = !string.IsNullOrEmpty(stderr) ? stderr.Trim() : stdout.Trim();
                    bool isAccessDenied = (p.ExitCode == 5) ||
                        (detail.IndexOf("0x0005", StringComparison.OrdinalIgnoreCase) >= 0);

                    if (isAccessDenied)
                    {
                        if (!isAdmin)
                        {
                            needsAdmin = true;
                            message = "HidHide requiere permisos de Administrador para ocultar/mostrar el mando físico.";
                        }
                        else if (IsHidHideClientOpen())
                        {
                            needsAdmin = false;
                            message = "Cierra la ventana de HidHide Configuration Client para aplicar cambios (solo permite 1 cliente a la vez).";
                        }
                        else
                        {
                            needsAdmin = false;
                            message = "HidHide rechazó el acceso exclusivo al driver (0x0005). Cierra HidHide Client si está abierto.";
                        }
                        return false;
                    }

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

        private static bool RunCli(string arguments, bool allowUac, out string message, out bool needsAdmin)
        {
            string stdout;
            return RunCliWithOutput(arguments, allowUac, out stdout, out message, out needsAdmin);
        }

        public static bool SyncControllers(
            string exePath,
            List<HidHideControllerTarget> targets,
            bool allowUac,
            out string message,
            out bool needsAdmin)
        {
            message = "";
            needsAdmin = false;

            if (!IsInstalled)
            {
                message = "HidHide no detectado (podría verse doble mando).";
                return false;
            }

            if (!SecurityGuard.IsSafeInstalledExePath(exePath))
            {
                message = "Ruta del ejecutable no válida o enlace simbólico detectado.";
                SecurityGuard.LogSecurityEvent(ProfileStore.GetConfiguredDataDirectory(), "Ruta exe rechazada en HidHide: " + (exePath ?? "null"));
                return false;
            }

            bool isAdmin = IsRunningAsAdmin();
            if (!isAdmin && !allowUac)
            {
                needsAdmin = true;
                message = "HidHide requiere permisos de Administrador para ocultar/mostrar el mando físico.";
                return false;
            }

            List<string> currentHidden = new List<string>();
            List<HidHideGamingEntry> gamingEntries = new List<HidHideGamingEntry>();
            bool devListOk = false;

            if (isAdmin)
            {
                string outList, msgList;
                bool admList;
                if (RunCliWithOutput("--dev-list", false, out outList, out msgList, out admList))
                {
                    devListOk = true;
                    currentHidden = ParseDeviceListOutput(outList);
                }
                else if (msgList.IndexOf("HidHide Client", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         msgList.IndexOf("0x0005", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    message = msgList;
                    needsAdmin = admList;
                    return false;
                }

                string outGaming, msgGaming;
                bool admGaming;
                if (RunCliWithOutput("--dev-gaming", false, out outGaming, out msgGaming, out admGaming))
                {
                    gamingEntries = ParseGamingDevicesOutput(outGaming);
                }
            }

            HidHideReconcilePlan plan = ComputeReconcilePlan(targets, gamingEntries, currentHidden);

            // Defensa extra: si --dev-list fallo, asegurar --dev-unhide explicito para targets en modo Nativo
            if (!devListOk && targets != null)
            {
                HashSet<string> unhideSet = new HashSet<string>(plan.ToUnhide, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < targets.Count; i++)
                {
                    HidHideControllerTarget t = targets[i];
                    if (t == null || t.ShouldHide) continue;
                    if (!string.IsNullOrEmpty(t.HidInstanceId) && SecurityGuard.IsValidHidInstanceId(t.HidInstanceId) &&
                        IsPhysicalDualSenseId(t.HidInstanceId) && unhideSet.Add(t.HidInstanceId))
                    {
                        plan.ToUnhide.Add(t.HidInstanceId.ToUpperInvariant());
                    }
                    if (!string.IsNullOrEmpty(t.ParentInstanceId) && SecurityGuard.IsValidHidInstanceId(t.ParentInstanceId) &&
                        IsPhysicalDualSenseId(t.ParentInstanceId) && unhideSet.Add(t.ParentInstanceId))
                    {
                        plan.ToUnhide.Add(t.ParentInstanceId.ToUpperInvariant());
                    }
                }
            }

            List<string> cmds = BuildCliCommandSequence(exePath, plan);
            bool allOk = true;
            string lastError = "";
            bool anyNeedsAdmin = false;

            for (int i = 0; i < cmds.Count; i++)
            {
                string cmd = cmds[i];
                string stepMsg;
                bool stepNeedsAdmin;
                bool stepOk = RunCli(cmd, allowUac, out stepMsg, out stepNeedsAdmin);
                if (!stepOk)
                {
                    bool isExclusiveOrAdmin = stepNeedsAdmin ||
                        stepMsg.IndexOf("0x0005", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        stepMsg.IndexOf("HidHide Client", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        stepMsg.IndexOf("HidHide Configuration Client", StringComparison.OrdinalIgnoreCase) >= 0;

                    bool isBenignUnhide = cmd.StartsWith("--dev-unhide", StringComparison.OrdinalIgnoreCase) && !isExclusiveOrAdmin;
                    if (!isBenignUnhide)
                    {
                        allOk = false;
                        lastError = stepMsg;
                        if (stepNeedsAdmin) anyNeedsAdmin = true;
                        if (isExclusiveOrAdmin) break;
                    }
                }
            }

            needsAdmin = anyNeedsAdmin;
            message = allOk ? "HidHide actualizado correctamente." : lastError;

            if (allOk)
            {
                lock (_lock)
                {
                    _hiddenByUs.Clear();
                    foreach (string id in plan.DesiredHidden)
                    {
                        _hiddenByUs.Add(id);
                    }
                }
            }
            return allOk;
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

            HidHideControllerTarget t = new HidHideControllerTarget();
            t.HidInstanceId = instanceId;
            t.ParentInstanceId = GetParentInstanceId(instanceId);
            t.ShouldHide = true;
            List<HidHideControllerTarget> list = new List<HidHideControllerTarget>();
            list.Add(t);
            return SyncControllers(exePath, list, allowUac, out message, out needsAdmin);
        }

        public static bool UnhideController(string instanceId, bool allowUac, out string message, out bool needsAdmin)
        {
            message = "";
            needsAdmin = false;
            if (!SecurityGuard.IsValidHidInstanceId(instanceId))
            {
                message = "Identificador HID inválido rechazado por validación de seguridad.";
                return false;
            }

            string parentId = GetParentInstanceId(instanceId);
            bool ok1 = RunCli(string.Format("--dev-unhide \"{0}\"", instanceId), allowUac, out message, out needsAdmin);
            bool ok2 = true;
            if (!string.IsNullOrEmpty(parentId) && IsPhysicalDualSenseId(parentId))
            {
                string msg2;
                bool adm2;
                ok2 = RunCli(string.Format("--dev-unhide \"{0}\"", parentId), allowUac, out msg2, out adm2);
                if (!ok2 && ok1)
                {
                    message = msg2;
                    needsAdmin = adm2;
                }
            }

            if (ok1 || ok2)
            {
                lock (_lock)
                {
                    _hiddenByUs.Remove(instanceId);
                    if (!string.IsNullOrEmpty(parentId)) _hiddenByUs.Remove(parentId);
                }
            }
            return ok1 && ok2;
        }

        public static void UnhideAllTracked(bool allowUac)
        {
            if (!IsInstalled) return;
            bool isAdmin = IsRunningAsAdmin();
            if (!isAdmin && !allowUac) return;

            HashSet<string> toUnhide = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool hasUnrelated = false;

            lock (_lock)
            {
                foreach (string id in _hiddenByUs)
                {
                    toUnhide.Add(id);
                }
            }

            if (isAdmin)
            {
                string outList, msgList;
                bool admList;
                if (RunCliWithOutput("--dev-list", false, out outList, out msgList, out admList))
                {
                    List<string> current = ParseDeviceListOutput(outList);
                    for (int i = 0; i < current.Count; i++)
                    {
                        if (IsPhysicalDualSenseId(current[i]) || IsVirtualViGEmId(current[i]))
                        {
                            toUnhide.Add(current[i]);
                        }
                        else
                        {
                            hasUnrelated = true;
                        }
                    }
                }
            }

            string msg;
            bool needsAdmin;
            if (!hasUnrelated)
            {
                RunCli("--cloak-off", allowUac, out msg, out needsAdmin);
            }

            foreach (string id in toUnhide)
            {
                if (SecurityGuard.IsValidHidInstanceId(id))
                {
                    RunCli(string.Format("--dev-unhide \"{0}\"", id), allowUac, out msg, out needsAdmin);
                }
            }

            lock (_lock)
            {
                _hiddenByUs.Clear();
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
