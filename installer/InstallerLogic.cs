using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace DualSenseHub
{
    public static class InstallerLogic
    {
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "DualSenseHub";

        [DllImport("dwmapi.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        [DllImport("uxtheme.dll", EntryPoint = "#135", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int SetPreferredAppMode(int preferredAppMode);

        [DllImport("uxtheme.dll", EntryPoint = "#136", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern void FlushMenuThemes();

        public static void EnableDarkAppMode()
        {
            try
            {
                SetPreferredAppMode(2);
                FlushMenuThemes();
            }
            catch
            {
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool SetDefaultDllDirectories(uint directoryFlags);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool SetDllDirectory(string lpPathName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool SetSearchPathMode(uint flags);

        public static void HardenInstallerStartup()
        {
            try { SetDefaultDllDirectories(0x00000800u); } catch { }
            try { SetDllDirectory(""); } catch { }
            try { SetSearchPathMode(0x00000001u | 0x00008000u); } catch { }
        }

        public static void EnableDarkTitleBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, 19, ref useDark, sizeof(int));
                }
                int captionColor = 0x00140E0B;
                int textColor = 0x00F9F5F1;
                DwmSetWindowAttribute(hwnd, 35, ref captionColor, sizeof(int));
                DwmSetWindowAttribute(hwnd, 36, ref textColor, sizeof(int));
                SetWindowTheme(hwnd, "DarkMode_Explorer", null);
            }
            catch
            {
            }
        }

        public static string GetDefaultInstallDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "DualSenseHub");
        }

        public static string GetLegacyInstallDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "DualSenseHub");
        }

        public static string GetDefaultDataDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DualSenseHub");
        }

        public static string GetExistingInstallDir()
        {
            return ReadAppRegValue(AppVersion.InstallDirValueName);
        }

        public static string GetExistingVersion()
        {
            return ReadAppRegValue(AppVersion.InstalledVersionValueName);
        }

        public static string GetExistingDataDir()
        {
            return ReadAppRegValue(AppVersion.DataDirValueName);
        }

        private static string ReadAppRegValue(string name)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AppVersion.RegistryAppKey, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(name);
                        if (val != null) return val.ToString().Trim();
                    }
                }
            }
            catch
            {
            }
            return "";
        }

        private static bool HasDangerousCharacters(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch < 32 || ch == '"' || ch == '&' || ch == '|' || ch == '<' || ch == '>' || ch == '%' || ch == '^')
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasReparsePointInHierarchy(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;
            try
            {
                string current = Path.GetFullPath(path);
                while (!string.IsNullOrEmpty(current))
                {
                    if (Directory.Exists(current) || File.Exists(current))
                    {
                        if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                        {
                            return true;
                        }
                    }
                    string parent = Path.GetDirectoryName(current);
                    if (string.IsNullOrEmpty(parent) || string.Equals(parent, current, StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                    current = parent;
                }
                return false;
            }
            catch
            {
                return true;
            }
        }

        public static bool IsAllowedDataDirectory(string dir, out string reason)
        {
            reason = "";
            if (string.IsNullOrEmpty(dir) || HasDangerousCharacters(dir))
            {
                reason = "La carpeta de datos contiene caracteres inválidos.";
                return false;
            }

            string full;
            try
            {
                full = Path.GetFullPath(dir).TrimEnd('\\');
            }
            catch
            {
                reason = "Ruta de datos inválida.";
                return false;
            }

            string root = Path.GetPathRoot(full);
            if (!Path.IsPathRooted(full) || (!string.IsNullOrEmpty(root) && string.Equals(full, root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
            {
                reason = "La carpeta de datos no puede ser la raíz del disco.";
                return false;
            }

            string[] blocked = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
            };

            for (int i = 0; i < blocked.Length; i++)
            {
                if (string.IsNullOrEmpty(blocked[i])) continue;
                string b = blocked[i].TrimEnd('\\');
                if (string.Equals(full, b, StringComparison.OrdinalIgnoreCase) ||
                    full.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    reason = "No se permite guardar perfiles en carpetas del sistema (" + b + ").";
                    return false;
                }
            }

            if (HasReparsePointInHierarchy(full))
            {
                reason = "No se permiten enlaces simbólicos en la carpeta de datos.";
                return false;
            }
            return true;
        }

        public static bool HasSavedConfigInDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return false;
            try
            {
                string cfg = Path.Combine(dir, "config.json");
                return File.Exists(cfg) && !HasReparsePointInHierarchy(cfg);
            }
            catch
            {
                return false;
            }
        }

        public static string GetStartMenuShortcutPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppVersion.AppName + ".lnk");
        }

        public static string GetDesktopShortcutPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppVersion.AppName + ".lnk");
        }

        private static string GetLegacyStartMenuShortcutPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "DualSense Hub.lnk");
        }

        private static string GetLegacyDesktopShortcutPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "DualSense Hub.lnk");
        }

        public static void CloseRunningApp()
        {
            string[] procNames = new string[] { "UniqueDualsense9irdev", "DualSenseHub" };
            for (int n = 0; n < procNames.Length; n++)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(procNames[n]);
                    for (int i = 0; i < procs.Length; i++)
                    {
                        Process p = procs[i];
                        try
                        {
                            if (p.MainWindowHandle != IntPtr.Zero)
                            {
                                p.CloseMainWindow();
                                p.WaitForExit(1500);
                            }
                            if (!p.HasExited)
                            {
                                p.Kill();
                                p.WaitForExit(1500);
                            }
                        }
                        catch
                        {
                        }
                        finally
                        {
                            p.Dispose();
                        }
                    }
                }
                catch
                {
                }
            }
            Thread.Sleep(250);
        }

        public static void CreateShortcut(string lnkPath, string targetPath, string workingDir, string description)
        {
            string dir = Path.GetDirectoryName(lnkPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object shortcut = shellType.InvokeMember("CreateShortcut",
                    BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                Marshal.FinalReleaseComObject(shortcut);
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }

        private static string ComputeSha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static bool IsScheduledAutoStartPresent()
        {
            string schtasks = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "schtasks.exe");
            if (!File.Exists(schtasks) || HasReparsePointInHierarchy(schtasks)) return false;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = schtasks;
                psi.Arguments = string.Format("/Query /TN \"{0}\"", AppVersion.ScheduledTaskName);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(3000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetScheduledAutoStart(bool enabled, string installedExe)
        {
            string schtasks = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "schtasks.exe");
            if (!File.Exists(schtasks) || HasReparsePointInHierarchy(schtasks)) return;

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = schtasks;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.Arguments = enabled
                    ? string.Format("/Create /F /SC ONLOGON /RL HIGHEST /TN \"{0}\" /TR \"\\\"{1}\\\" --minimized\"", AppVersion.ScheduledTaskName, installedExe)
                    : string.Format("/Delete /F /TN \"{0}\"", AppVersion.ScheduledTaskName);
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(5000);
                }
            }
            catch
            {
            }
        }

        public static bool InstallOrUpgrade(
            string installDir,
            string dataDir,
            bool createStartMenuShortcut,
            bool createDesktopShortcut,
            out string summary)
        {
            summary = "";
            if (string.IsNullOrEmpty(installDir) || string.IsNullOrEmpty(dataDir))
            {
                summary = "Las carpetas de instalación y de datos no pueden estar vacías.";
                return false;
            }
            if (HasDangerousCharacters(installDir) || HasReparsePointInHierarchy(installDir))
            {
                summary = "La carpeta de instalación contiene caracteres inválidos o enlaces simbólicos.";
                return false;
            }

            string dataReason;
            if (!IsAllowedDataDirectory(dataDir, out dataReason))
            {
                summary = dataReason;
                return false;
            }

            try
            {
                string prevInstallDir = GetExistingInstallDir();
                string prevDataDir = GetExistingDataDir();
                string prevVersion = GetExistingVersion();

                CloseRunningApp();

                if (!Directory.Exists(installDir))
                {
                    Directory.CreateDirectory(installDir);
                }

                string installedExe = Path.Combine(installDir, AppVersion.ExeFileName);
                byte[] embeddedBytes;
                using (Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(AppVersion.ExeFileName))
                {
                    if (resStream == null)
                    {
                        summary = "Error interno: no se encontró el recurso embebido " + AppVersion.ExeFileName + ".";
                        return false;
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        resStream.CopyTo(ms);
                        embeddedBytes = ms.ToArray();
                    }
                }

                string expectedSha = ComputeSha256Hex(embeddedBytes);
                string tmpExe = installedExe + ".tmp";
                File.WriteAllBytes(tmpExe, embeddedBytes);
                string writtenSha = ComputeSha256Hex(File.ReadAllBytes(tmpExe));
                if (!string.Equals(expectedSha, writtenSha, StringComparison.Ordinal))
                {
                    try { File.Delete(tmpExe); } catch { }
                    summary = "Falló la verificación de integridad SHA-256 al extraer " + AppVersion.ExeFileName + ".";
                    return false;
                }

                if (File.Exists(installedExe))
                {
                    File.Copy(tmpExe, installedExe, true);
                    File.Delete(tmpExe);
                }
                else
                {
                    File.Move(tmpExe, installedExe);
                }

                // Limpiar ejecutable antiguo DualSenseHub.exe dentro del installDir actual si existia
                try
                {
                    string legacyExeInCurrent = Path.Combine(installDir, AppVersion.LegacyExeFileName);
                    if (File.Exists(legacyExeInCurrent)) File.Delete(legacyExeInCurrent);
                }
                catch { }

                // Limpiar copia previa antigua en %LOCALAPPDATA%\Programs\DualSenseHub si se movio a Program Files
                string legacyDir = GetLegacyInstallDir();
                string[] oldDirs = new string[] { prevInstallDir, legacyDir };
                for (int i = 0; i < oldDirs.Length; i++)
                {
                    if (string.IsNullOrEmpty(oldDirs[i])) continue;
                    if (string.Equals(oldDirs[i].TrimEnd('\\'), installDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        string oldNewExe = Path.Combine(oldDirs[i], AppVersion.ExeFileName);
                        string oldExe = Path.Combine(oldDirs[i], AppVersion.LegacyExeFileName);
                        string oldUninst = Path.Combine(oldDirs[i], "Uninstall.exe");
                        if (File.Exists(oldNewExe)) File.Delete(oldNewExe);
                        if (File.Exists(oldExe)) File.Delete(oldExe);
                        if (File.Exists(oldUninst)) File.Delete(oldUninst);
                        if (Directory.Exists(oldDirs[i]) && Directory.GetFiles(oldDirs[i]).Length == 0 && Directory.GetDirectories(oldDirs[i]).Length == 0)
                        {
                            Directory.Delete(oldDirs[i], false);
                        }
                    }
                    catch
                    {
                    }
                }

                // Copiar desinstalador propio a Uninstall.exe
                string selfExe = Assembly.GetExecutingAssembly().Location;
                string uninstallExe = Path.Combine(installDir, "Uninstall.exe");
                if (!string.Equals(selfExe, uninstallExe, StringComparison.OrdinalIgnoreCase) && !HasReparsePointInHierarchy(uninstallExe))
                {
                    File.Copy(selfExe, uninstallExe, true);
                }

                // Preparar carpeta de datos y conservar o migrar config.json previo
                if (!Directory.Exists(dataDir))
                {
                    Directory.CreateDirectory(dataDir);
                }

                string destConfig = Path.Combine(dataDir, "config.json");
                bool preservedExisting = File.Exists(destConfig);
                bool migratedFromPrevious = false;

                if (!preservedExisting)
                {
                    string candidatePrev = !string.IsNullOrEmpty(prevDataDir)
                        ? Path.Combine(prevDataDir, "config.json")
                        : "";
                    string defaultConfig = Path.Combine(GetDefaultDataDir(), "config.json");

                    if (!string.IsNullOrEmpty(candidatePrev) && File.Exists(candidatePrev) && !HasReparsePointInHierarchy(candidatePrev))
                    {
                        File.Copy(candidatePrev, destConfig, false);
                        migratedFromPrevious = true;
                    }
                    else if (File.Exists(defaultConfig) && !HasReparsePointInHierarchy(defaultConfig))
                    {
                        File.Copy(defaultConfig, destConfig, false);
                        migratedFromPrevious = true;
                    }
                }

                // Guardar configuracion en HKCU\Software\DualSenseHub
                using (RegistryKey appKey = Registry.CurrentUser.CreateSubKey(AppVersion.RegistryAppKey))
                {
                    if (appKey != null)
                    {
                        appKey.SetValue(AppVersion.InstallDirValueName, Path.GetFullPath(installDir).TrimEnd('\\'), RegistryValueKind.String);
                        appKey.SetValue(AppVersion.DataDirValueName, Path.GetFullPath(dataDir).TrimEnd('\\'), RegistryValueKind.String);
                        appKey.SetValue(AppVersion.InstalledVersionValueName, AppVersion.Version, RegistryValueKind.String);
                    }
                }

                // Migrar autoinicio antiguo de Run a Tarea Programada /RL HIGHEST
                bool hadLegacyRun = false;
                try
                {
                    using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                    {
                        if (runKey != null && runKey.GetValue(RunValueName) != null)
                        {
                            hadLegacyRun = true;
                            runKey.DeleteValue(RunValueName, false);
                        }
                    }
                }
                catch
                {
                }
                if (hadLegacyRun || IsScheduledAutoStartPresent())
                {
                    SetScheduledAutoStart(true, installedExe);
                }

                // Registrar en Aplicaciones instaladas de Windows
                using (RegistryKey uninstKey = Registry.CurrentUser.CreateSubKey(AppVersion.RegistryUninstallKey))
                {
                    if (uninstKey != null)
                    {
                        uninstKey.SetValue("DisplayName", AppVersion.AppName, RegistryValueKind.String);
                        uninstKey.SetValue("DisplayVersion", AppVersion.Version, RegistryValueKind.String);
                        uninstKey.SetValue("Publisher", "9irdev", RegistryValueKind.String);
                        uninstKey.SetValue("InstallLocation", Path.GetFullPath(installDir).TrimEnd('\\'), RegistryValueKind.String);
                        uninstKey.SetValue("DisplayIcon", installedExe + ",0", RegistryValueKind.String);
                        uninstKey.SetValue("UninstallString", "\"" + uninstallExe + "\" --uninstall", RegistryValueKind.String);
                        uninstKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        uninstKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        uninstKey.SetValue("EstimatedSize", 550, RegistryValueKind.DWord);
                    }
                }

                // Eliminar accesos directos antiguos con el nombre previo si existen
                try { if (File.Exists(GetLegacyStartMenuShortcutPath())) File.Delete(GetLegacyStartMenuShortcutPath()); } catch { }
                try { if (File.Exists(GetLegacyDesktopShortcutPath())) File.Delete(GetLegacyDesktopShortcutPath()); } catch { }

                if (createStartMenuShortcut)
                {
                    CreateShortcut(GetStartMenuShortcutPath(), installedExe, installDir, "Controlador seguro de mandos PS5 DualSense por 9irdev");
                }
                if (createDesktopShortcut)
                {
                    CreateShortcut(GetDesktopShortcutPath(), installedExe, installDir, "Controlador seguro de mandos PS5 DualSense por 9irdev");
                }

                StringBuilder sb = new StringBuilder();
                if (!string.IsNullOrEmpty(prevVersion))
                {
                    sb.AppendFormat("Actualización completada (v{0} -> v{1}).", prevVersion, AppVersion.Version);
                }
                else
                {
                    sb.AppendFormat("{0} v{1} instalado en {2}.", AppVersion.AppName, AppVersion.Version, installDir);
                }
                if (preservedExisting)
                {
                    sb.Append(" Se conservaron todos tus perfiles existentes.");
                }
                else if (migratedFromPrevious)
                {
                    sb.Append(" Se migraron automáticamente tus perfiles de la versión anterior.");
                }
                summary = sb.ToString();
                return true;
            }
            catch (Exception ex)
            {
                summary = "Error durante la instalación: " + ex.Message;
                return false;
            }
        }

        public static bool Uninstall(bool keepUserData, out string summary)
        {
            summary = "";
            try
            {
                string installDir = GetExistingInstallDir();
                string dataDir = GetExistingDataDir();
                if (string.IsNullOrEmpty(installDir)) installDir = GetDefaultInstallDir();
                if (string.IsNullOrEmpty(dataDir)) dataDir = GetDefaultDataDir();

                CloseRunningApp();

                try
                {
                    using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                    {
                        if (runKey != null) runKey.DeleteValue(RunValueName, false);
                    }
                }
                catch { }
                SetScheduledAutoStart(false, "");

                try { if (File.Exists(GetStartMenuShortcutPath())) File.Delete(GetStartMenuShortcutPath()); } catch { }
                try { if (File.Exists(GetDesktopShortcutPath())) File.Delete(GetDesktopShortcutPath()); } catch { }
                try { if (File.Exists(GetLegacyStartMenuShortcutPath())) File.Delete(GetLegacyStartMenuShortcutPath()); } catch { }
                try { if (File.Exists(GetLegacyDesktopShortcutPath())) File.Delete(GetLegacyDesktopShortcutPath()); } catch { }
                try { Registry.CurrentUser.DeleteSubKeyTree(AppVersion.RegistryUninstallKey, false); } catch { }

                if (keepUserData)
                {
                    try
                    {
                        using (RegistryKey appKey = Registry.CurrentUser.CreateSubKey(AppVersion.RegistryAppKey))
                        {
                            if (appKey != null)
                            {
                                appKey.SetValue(AppVersion.DataDirValueName, dataDir, RegistryValueKind.String);
                                appKey.DeleteValue(AppVersion.InstallDirValueName, false);
                                appKey.DeleteValue(AppVersion.InstalledVersionValueName, false);
                            }
                        }
                    }
                    catch { }
                }
                else
                {
                    string reason;
                    if (IsAllowedDataDirectory(dataDir, out reason) && Directory.Exists(dataDir))
                    {
                        try { Directory.Delete(dataDir, true); } catch { }
                    }
                    try { Registry.CurrentUser.DeleteSubKeyTree(AppVersion.RegistryAppKey, false); } catch { }
                }

                string installedExe = Path.Combine(installDir, AppVersion.ExeFileName);
                string legacyExe = Path.Combine(installDir, AppVersion.LegacyExeFileName);
                try { if (File.Exists(installedExe)) File.Delete(installedExe); } catch { }
                try { if (File.Exists(legacyExe)) File.Delete(legacyExe); } catch { }

                string selfExe = Assembly.GetExecutingAssembly().Location;
                string uninstallExe = Path.Combine(installDir, "Uninstall.exe");
                if (string.Equals(selfExe, uninstallExe, StringComparison.OrdinalIgnoreCase))
                {
                    ScheduleSelfCleanup(uninstallExe, installDir);
                }
                else
                {
                    try { if (File.Exists(uninstallExe)) File.Delete(uninstallExe); } catch { }
                    try { if (Directory.Exists(installDir) && Directory.GetFiles(installDir).Length == 0) Directory.Delete(installDir, false); } catch { }
                }

                summary = keepUserData
                    ? AppVersion.AppName + " se desinstaló. Tus perfiles se conservaron en: " + dataDir
                    : AppVersion.AppName + " y todos sus archivos de ajustes fueron eliminados.";
                return true;
            }
            catch (Exception ex)
            {
                summary = "Error durante la desinstalación: " + ex.Message;
                return false;
            }
        }

        private static void ScheduleSelfCleanup(string uninstallExe, string installDir)
        {
            try
            {
                string cmd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = cmd;
                psi.Arguments = string.Format("/c ping 127.0.0.1 -n 3 > nul & del /f /q \"{0}\" & rmdir \"{1}\"", uninstallExe, installDir);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch
            {
            }
        }
    }
}
