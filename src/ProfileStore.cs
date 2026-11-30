using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Win32;

namespace DualSenseHub
{
    [DataContract]
    public sealed class TriggerConfig
    {
        [DataMember(Order = 1)]
        public byte Mode { get; set; }

        [DataMember(Order = 2)]
        public byte Param1 { get; set; }

        [DataMember(Order = 3)]
        public byte Param2 { get; set; }

        [DataMember(Order = 4)]
        public byte Param3 { get; set; }

        public TriggerConfig()
        {
            Mode = 0;
            Param1 = 32;
            Param2 = 160;
            Param3 = 140;
        }

        public TriggerConfig Clone()
        {
            TriggerConfig copy = new TriggerConfig();
            copy.Mode = Mode;
            copy.Param1 = Param1;
            copy.Param2 = Param2;
            copy.Param3 = Param3;
            return copy;
        }
    }

    [DataContract]
    public sealed class ControllerProfile
    {
        [DataMember(Order = 1)]
        public string MacAddress { get; set; }

        [DataMember(Order = 2)]
        public string Name { get; set; }

        [DataMember(Order = 3)]
        public bool AutoApplyOnConnect { get; set; }

        [DataMember(Order = 4)]
        public string LightbarMode { get; set; } // "Solid", "Breathing", "Rainbow", "Battery"

        [DataMember(Order = 5)]
        public byte ColorR { get; set; }

        [DataMember(Order = 6)]
        public byte ColorG { get; set; }

        [DataMember(Order = 7)]
        public byte ColorB { get; set; }

        [DataMember(Order = 8)]
        public byte PlayerLedsMask { get; set; }

        [DataMember(Order = 9)]
        public byte PlayerLedBrightness { get; set; }

        [DataMember(Order = 10)]
        public byte MuteLedMode { get; set; }

        [DataMember(Order = 11)]
        public bool LinkTriggers { get; set; }

        [DataMember(Order = 12)]
        public TriggerConfig RightTrigger { get; set; }

        [DataMember(Order = 13)]
        public TriggerConfig LeftTrigger { get; set; }

        [DataMember(Order = 14)]
        public string LastSeenUtc { get; set; }

        [DataMember(Order = 15)]
        public bool DisableLedCalibration { get; set; }

        [DataMember(Order = 16)]
        public string EmulationMode { get; set; } // "Native", "DS4", "Xbox360"

        [DataMember(Order = 17)]
        public bool DisableAutoHidHide { get; set; }

        [DataMember(Order = 18)]
        public bool DisableGameRumble { get; set; }

        [DataMember(Order = 19)]
        public bool RainbowSyncEnabled { get; set; }

        [DataMember(Order = 20)]
        public double RainbowCycleSeconds { get; set; }

        [DataMember(Order = 21)]
        public int RainbowPhaseOffsetDeg { get; set; }

        [DataMember(Order = 22)]
        public bool RainbowReverse { get; set; }

        [DataMember(Order = 23)]
        public string RainbowStyle { get; set; }

        [DataMember(Order = 24)]
        public byte RainbowColorsMask { get; set; }

        public ControllerProfile()
        {
            MacAddress = "";
            Name = "DualSense";
            AutoApplyOnConnect = true;
            LightbarMode = "Solid";
            ColorR = 0;
            ColorG = 100;
            ColorB = 255;
            PlayerLedsMask = 0x04;
            PlayerLedBrightness = 0;
            MuteLedMode = 0;
            LinkTriggers = true;
            RightTrigger = new TriggerConfig();
            LeftTrigger = new TriggerConfig();
            LastSeenUtc = "";
            DisableLedCalibration = false;
            EmulationMode = "Native";
            DisableAutoHidHide = false;
            DisableGameRumble = false;
            RainbowSyncEnabled = false;
            RainbowCycleSeconds = 6.5;
            RainbowPhaseOffsetDeg = 0;
            RainbowReverse = false;
            RainbowStyle = "Smooth";
            RainbowColorsMask = 0x7F;
        }

        public void EnsureDefaults()
        {
            if (string.IsNullOrEmpty(LightbarMode)) LightbarMode = "Solid";
            if (string.IsNullOrEmpty(EmulationMode)) EmulationMode = "Native";
            if (RightTrigger == null) RightTrigger = new TriggerConfig();
            if (LeftTrigger == null) LeftTrigger = new TriggerConfig();
            if (Name == null) Name = "";
            if (LastSeenUtc == null) LastSeenUtc = "";
            if (double.IsNaN(RainbowCycleSeconds) || double.IsInfinity(RainbowCycleSeconds) || RainbowCycleSeconds < 1.0)
            {
                RainbowCycleSeconds = 6.5;
            }
            else if (RainbowCycleSeconds > 30.0)
            {
                RainbowCycleSeconds = 30.0;
            }
            RainbowPhaseOffsetDeg = ((RainbowPhaseOffsetDeg % 360) + 360) % 360;
            if (string.IsNullOrEmpty(RainbowStyle)) RainbowStyle = "Smooth";
            if (RainbowColorsMask == 0) RainbowColorsMask = 0x7F;
            MacAddress = NativeHid.FormatMac(MacAddress);
        }

        public ControllerProfile Clone()
        {
            EnsureDefaults();
            ControllerProfile p = new ControllerProfile();
            p.MacAddress = MacAddress;
            p.Name = Name;
            p.AutoApplyOnConnect = AutoApplyOnConnect;
            p.LightbarMode = LightbarMode;
            p.ColorR = ColorR;
            p.ColorG = ColorG;
            p.ColorB = ColorB;
            p.PlayerLedsMask = PlayerLedsMask;
            p.PlayerLedBrightness = PlayerLedBrightness;
            p.MuteLedMode = MuteLedMode;
            p.LinkTriggers = LinkTriggers;
            p.RightTrigger = RightTrigger.Clone();
            p.LeftTrigger = LeftTrigger.Clone();
            p.LastSeenUtc = LastSeenUtc;
            p.DisableLedCalibration = DisableLedCalibration;
            p.EmulationMode = EmulationMode;
            p.DisableAutoHidHide = DisableAutoHidHide;
            p.DisableGameRumble = DisableGameRumble;
            p.RainbowSyncEnabled = RainbowSyncEnabled;
            p.RainbowCycleSeconds = RainbowCycleSeconds;
            p.RainbowPhaseOffsetDeg = RainbowPhaseOffsetDeg;
            p.RainbowReverse = RainbowReverse;
            p.RainbowStyle = RainbowStyle;
            p.RainbowColorsMask = RainbowColorsMask;
            return p;
        }

        public static ControllerProfile CreateDefaultForMac(string mac)
        {
            string formatted = NativeHid.FormatMac(mac);
            string suffix = formatted.Replace(":", "");
            if (suffix.Length >= 4)
            {
                suffix = suffix.Substring(suffix.Length - 4);
            }
            ControllerProfile p = new ControllerProfile();
            p.MacAddress = formatted;
            p.Name = string.IsNullOrEmpty(suffix) ? "DualSense" : ("DualSense " + suffix);
            p.LastSeenUtc = DateTime.UtcNow.ToString("o");
            return p;
        }
    }

    [DataContract]
    public sealed class AppConfig
    {
        [DataMember(Order = 0)]
        public int SchemaVersion { get; set; }

        [DataMember(Order = 1)]
        public bool MinimizeToTrayOnClose { get; set; }

        [DataMember(Order = 2)]
        public string LastSelectedMac { get; set; }

        [DataMember(Order = 3)]
        public List<ControllerProfile> Profiles { get; set; }

        [DataMember(Order = 4)]
        public string LastAppVersion { get; set; }

        [DataMember(Order = 5)]
        public bool GlobalDisableGameRumble { get; set; }

        public AppConfig()
        {
            SchemaVersion = AppVersion.ConfigSchemaVersion;
            MinimizeToTrayOnClose = true;
            LastSelectedMac = "";
            Profiles = new List<ControllerProfile>();
            LastAppVersion = AppVersion.Version;
            GlobalDisableGameRumble = false;
        }

        public void EnsureDefaults()
        {
            if (LastSelectedMac == null) LastSelectedMac = "";
            if (Profiles == null) Profiles = new List<ControllerProfile>();
            if (LastAppVersion == null) LastAppVersion = "";
            for (int i = 0; i < Profiles.Count; i++)
            {
                if (Profiles[i] != null) Profiles[i].EnsureDefaults();
            }
        }
    }

    public sealed class ProfileStore
    {
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "DualSenseHub";
        private const int MaxConfigBytes = 524288;
        private const int MaxProfilesCount = 32;

        private string _configPath;
        private readonly object _lockObj = new object();
        private AppConfig _config;

        public string LastIntegrityWarning { get; private set; }

        public string ConfigPath
        {
            get
            {
                lock (_lockObj)
                {
                    return _configPath;
                }
            }
        }

        public string DataDirectory
        {
            get
            {
                lock (_lockObj)
                {
                    return Path.GetDirectoryName(_configPath);
                }
            }
        }

        public static string GetDefaultDataDirectory()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DualSenseHub");
        }

        public static string GetConfiguredDataDirectory()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AppVersion.RegistryAppKey, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(AppVersion.DataDirValueName);
                        if (val != null)
                        {
                            string dir = val.ToString().Trim();
                            string reason;
                            if (SecurityGuard.IsAllowedDataDirectory(dir, out reason))
                            {
                                return dir;
                            }
                            if (!string.IsNullOrEmpty(dir))
                            {
                                SecurityGuard.LogSecurityEvent(GetDefaultDataDirectory(), "DataDirectory en registro rechazado: " + reason);
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            return GetDefaultDataDirectory();
        }

        public static void SetConfiguredDataDirectory(string newDir, bool copyFromPreviousIfMissing)
        {
            string reason;
            if (!SecurityGuard.IsAllowedDataDirectory(newDir, out reason))
            {
                throw new InvalidOperationException(reason);
            }

            string oldDir = GetConfiguredDataDirectory();
            if (!Directory.Exists(newDir))
            {
                Directory.CreateDirectory(newDir);
            }

            if (copyFromPreviousIfMissing)
            {
                string newConfig = Path.Combine(newDir, "config.json");
                string oldConfig = Path.Combine(oldDir, "config.json");
                if (!File.Exists(newConfig) && File.Exists(oldConfig) &&
                    SecurityGuard.IsSafeFileNotReparsePoint(oldConfig) &&
                    SecurityGuard.IsSafeFileNotReparsePoint(newConfig))
                {
                    File.Copy(oldConfig, newConfig, false);
                }
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppVersion.RegistryAppKey))
            {
                if (key != null)
                {
                    key.SetValue(AppVersion.DataDirValueName, Path.GetFullPath(newDir).TrimEnd('\\'), RegistryValueKind.String);
                }
            }
        }

        public ProfileStore()
            : this(Path.Combine(GetConfiguredDataDirectory(), "config.json"))
        {
            try
            {
                if (!File.Exists(_configPath) && SecurityGuard.IsSafeFileNotReparsePoint(_configPath))
                {
                    string defaultCfg = Path.Combine(GetDefaultDataDirectory(), "config.json");
                    if (!string.Equals(_configPath, defaultCfg, StringComparison.OrdinalIgnoreCase) &&
                        File.Exists(defaultCfg) &&
                        SecurityGuard.IsSafeFileNotReparsePoint(defaultCfg))
                    {
                        string dir = Path.GetDirectoryName(_configPath);
                        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        {
                            Directory.CreateDirectory(dir);
                        }
                        File.Copy(defaultCfg, _configPath, false);
                    }
                }
            }
            catch
            {
            }
        }

        public ProfileStore(string customConfigPath)
        {
            _configPath = customConfigPath;
            _config = new AppConfig();
            LastIntegrityWarning = "";
        }

        public AppConfig Config
        {
            get
            {
                lock (_lockObj)
                {
                    return _config;
                }
            }
        }

        public void Load()
        {
            lock (_lockObj)
            {
                LastIntegrityWarning = "";
                if (!File.Exists(_configPath))
                {
                    _config = new AppConfig();
                    return;
                }
                if (!SecurityGuard.IsSafeFileNotReparsePoint(_configPath))
                {
                    LastIntegrityWarning = "Se bloqueó la carga de config.json porque apunta a un enlace simbólico.";
                    SecurityGuard.LogSecurityEvent(Path.GetDirectoryName(_configPath), LastIntegrityWarning);
                    _config = new AppConfig();
                    return;
                }
                try
                {
                    FileInfo fi = new FileInfo(_configPath);
                    if (fi.Length > MaxConfigBytes)
                    {
                        LastIntegrityWarning = "Se bloqueó config.json porque excede el límite de tamaño seguro (512 KB).";
                        SecurityGuard.LogSecurityEvent(Path.GetDirectoryName(_configPath), LastIntegrityWarning);
                        _config = new AppConfig();
                        return;
                    }

                    byte[] bytes = File.ReadAllBytes(_configPath);
                    string integrityWarning;
                    bool hmacValid = SecurityGuard.VerifyConfigIntegrity(_configPath, bytes, out integrityWarning);
                    if (!hmacValid)
                    {
                        LastIntegrityWarning = integrityWarning;
                        SecurityGuard.LogSecurityEvent(Path.GetDirectoryName(_configPath), integrityWarning);
                    }

                    using (MemoryStream ms = new MemoryStream(bytes))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
                        AppConfig loaded = serializer.ReadObject(ms) as AppConfig;
                        if (loaded != null)
                        {
                            bool needsMigration = (loaded.SchemaVersion < AppVersion.ConfigSchemaVersion) ||
                                (!string.Equals(loaded.LastAppVersion ?? "", AppVersion.Version, StringComparison.Ordinal)) ||
                                !File.Exists(_configPath + ".hmac");

                            if (needsMigration)
                            {
                                TryCreateBackup(bytes, loaded.SchemaVersion);
                                loaded.SchemaVersion = AppVersion.ConfigSchemaVersion;
                                loaded.LastAppVersion = AppVersion.Version;
                            }

                            loaded.EnsureDefaults();
                            List<ControllerProfile> sanitized = new List<ControllerProfile>();
                            for (int i = 0; i < loaded.Profiles.Count && sanitized.Count < MaxProfilesCount; i++)
                            {
                                ControllerProfile clean = SecurityGuard.SanitizeProfile(loaded.Profiles[i]);
                                if (clean != null) sanitized.Add(clean);
                            }
                            loaded.Profiles = sanitized;
                            if (!SecurityGuard.IsValidMac(loaded.LastSelectedMac))
                            {
                                loaded.LastSelectedMac = "";
                            }

                            _config = loaded;

                            if (needsMigration && hmacValid)
                            {
                                SaveInternal();
                            }
                            return;
                        }
                    }
                }
                catch
                {
                }
                _config = new AppConfig();
            }
        }

        private void TryCreateBackup(byte[] rawBytes, int previousSchema)
        {
            try
            {
                string dir = Path.GetDirectoryName(_configPath);
                if (string.IsNullOrEmpty(dir)) return;
                string backupDir = Path.Combine(dir, "backups");
                if (!Directory.Exists(backupDir))
                {
                    Directory.CreateDirectory(backupDir);
                }
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string backupFile = Path.Combine(backupDir, string.Format("config.pre-v{0}-{1}.json", previousSchema, stamp));
                if (SecurityGuard.IsSafeFileNotReparsePoint(backupFile))
                {
                    File.WriteAllBytes(backupFile, rawBytes);
                }
            }
            catch
            {
            }
        }

        public void ReloadFromNewDirectory(string newDir, bool keepDestinationIfExists)
        {
            string reason;
            if (!SecurityGuard.IsAllowedDataDirectory(newDir, out reason))
            {
                throw new InvalidOperationException(reason);
            }
            string fullDir = Path.GetFullPath(newDir).TrimEnd('\\');

            lock (_lockObj)
            {
                if (!Directory.Exists(fullDir))
                {
                    Directory.CreateDirectory(fullDir);
                }

                string newConfigPath = Path.Combine(fullDir, "config.json");
                if (!SecurityGuard.IsSafeFileNotReparsePoint(newConfigPath))
                {
                    throw new InvalidOperationException("El archivo destino es un enlace simbólico no permitido.");
                }

                if (!keepDestinationIfExists || !File.Exists(newConfigPath))
                {
                    if (File.Exists(_configPath) && SecurityGuard.IsSafeFileNotReparsePoint(_configPath))
                    {
                        byte[] srcBytes = File.ReadAllBytes(_configPath);
                        File.WriteAllBytes(newConfigPath, srcBytes);
                        SecurityGuard.WriteConfigIntegrity(newConfigPath, srcBytes);
                    }
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppVersion.RegistryAppKey))
                {
                    if (key != null)
                    {
                        key.SetValue(AppVersion.DataDirValueName, fullDir, RegistryValueKind.String);
                    }
                }

                _configPath = newConfigPath;
            }
            Load();
        }

        public void Save()
        {
            lock (_lockObj)
            {
                SaveInternal();
            }
        }

        private void SaveInternal()
        {
            if (!SecurityGuard.IsSafeFileNotReparsePoint(_configPath))
            {
                throw new InvalidOperationException("Archivo de configuración rechazado (enlace simbólico).");
            }

            _config.SchemaVersion = AppVersion.ConfigSchemaVersion;
            _config.LastAppVersion = AppVersion.Version;
            _config.EnsureDefaults();

            string dir = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string tmpPath = _configPath + ".tmp";
            if (!SecurityGuard.IsSafeFileNotReparsePoint(tmpPath))
            {
                throw new InvalidOperationException("Archivo temporal rechazado.");
            }

            byte[] serializedBytes;
            using (MemoryStream ms = new MemoryStream())
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
                serializer.WriteObject(ms, _config);
                serializedBytes = ms.ToArray();
            }

            File.WriteAllBytes(tmpPath, serializedBytes);

            if (File.Exists(_configPath))
            {
                File.Copy(tmpPath, _configPath, true);
                File.Delete(tmpPath);
            }
            else
            {
                File.Move(tmpPath, _configPath);
            }

            SecurityGuard.WriteConfigIntegrity(_configPath, serializedBytes);
            LastIntegrityWarning = "";
        }

        public ControllerProfile GetProfile(string mac)
        {
            string norm = NativeHid.FormatMac(mac);
            lock (_lockObj)
            {
                for (int i = 0; i < _config.Profiles.Count; i++)
                {
                    ControllerProfile p = _config.Profiles[i];
                    if (string.Equals(p.MacAddress, norm, StringComparison.OrdinalIgnoreCase))
                    {
                        return p.Clone();
                    }
                }
                return null;
            }
        }

        public List<ControllerProfile> GetAllProfiles()
        {
            lock (_lockObj)
            {
                List<ControllerProfile> copy = new List<ControllerProfile>(_config.Profiles.Count);
                for (int i = 0; i < _config.Profiles.Count; i++)
                {
                    copy.Add(_config.Profiles[i].Clone());
                }
                return copy;
            }
        }

        public void UpsertProfile(ControllerProfile profile)
        {
            if (profile == null) return;
            ControllerProfile clone = profile.Clone();
            if (string.IsNullOrEmpty(clone.MacAddress)) return;

            lock (_lockObj)
            {
                bool found = false;
                for (int i = 0; i < _config.Profiles.Count; i++)
                {
                    if (string.Equals(_config.Profiles[i].MacAddress, clone.MacAddress, StringComparison.OrdinalIgnoreCase))
                    {
                        _config.Profiles[i] = clone;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    _config.Profiles.Add(clone);
                }
            }
            Save();
        }

        public bool DeleteProfile(string mac)
        {
            string norm = NativeHid.FormatMac(mac);
            bool removed = false;
            lock (_lockObj)
            {
                for (int i = _config.Profiles.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(_config.Profiles[i].MacAddress, norm, StringComparison.OrdinalIgnoreCase))
                    {
                        _config.Profiles.RemoveAt(i);
                        removed = true;
                    }
                }
                if (string.Equals(_config.LastSelectedMac, norm, StringComparison.OrdinalIgnoreCase))
                {
                    _config.LastSelectedMac = "";
                }
            }
            if (removed) Save();
            return removed;
        }

        public void SetGlobalDisableGameRumble(bool disabled)
        {
            lock (_lockObj)
            {
                _config.GlobalDisableGameRumble = disabled;
                SaveInternal();
            }
        }

        public static bool IsAutoStartEnabled()
        {
            string schtasks = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "schtasks.exe");
            if (SecurityGuard.IsSafeFileNotReparsePoint(schtasks) && File.Exists(schtasks))
            {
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
                        if (p.ExitCode == 0) return true;
                    }
                }
                catch
                {
                }
            }
            return false;
        }

        public static void SetAutoStartEnabled(bool enabled, string exePath)
        {
            // Limpiar vieja clave Run (Windows bloquea apps requireAdministrator en HKCU\...\Run)
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key != null) key.DeleteValue(RunValueName, false);
                }
            }
            catch
            {
            }

            string schtasks = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "schtasks.exe");
            if (!File.Exists(schtasks) || !SecurityGuard.IsSafeFileNotReparsePoint(schtasks))
            {
                throw new InvalidOperationException("No se encontró schtasks.exe seguro en System32.");
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = schtasks;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardError = true;

            if (enabled)
            {
                if (!SecurityGuard.IsSafeInstalledExePath(exePath))
                {
                    throw new InvalidOperationException("Ruta del ejecutable rechazada por validación de seguridad.");
                }
                string fullExe = Path.GetFullPath(exePath);
                psi.Arguments = string.Format("/Create /F /SC ONLOGON /RL HIGHEST /TN \"{0}\" /TR \"\\\"{1}\\\" --minimized\"",
                    AppVersion.ScheduledTaskName, fullExe);
            }
            else
            {
                psi.Arguments = string.Format("/Delete /F /TN \"{0}\"", AppVersion.ScheduledTaskName);
            }

            using (Process p = Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit(5000);
                if (enabled && p.ExitCode != 0)
                {
                    throw new InvalidOperationException("No se pudo crear la tarea de inicio automático: " + err.Trim());
                }
            }
        }
    }
}
