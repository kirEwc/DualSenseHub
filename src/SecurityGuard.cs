using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace DualSenseHub
{
    public static class SecurityGuard
    {
        private const uint LOAD_LIBRARY_SEARCH_SYSTEM32 = 0x00000800u;
        private const uint BASE_SEARCH_PATH_ENABLE_SAFE_SEARCHMODE = 0x00000001u;
        private const uint BASE_SEARCH_PATH_PERMANENT = 0x00008000u;

        private const uint WTD_UI_NONE = 2;
        private const uint WTD_REVOKE_NONE = 0;
        private const uint WTD_CHOICE_FILE = 1;
        private const uint WTD_STATEACTION_VERIFY = 1;
        private const uint WTD_STATEACTION_CLOSE = 2;

        private static readonly Guid WINTRUST_ACTION_GENERIC_VERIFY_V2 = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
        private static readonly object _logLock = new object();
        private static readonly byte[] ProfileMagic = new byte[] { 0x44, 0x53, 0x39, 0x50 }; // "DS9P"
        private const byte ProfileContainerVersion = 1;
        private static readonly byte[] ProfileEntropy = Encoding.UTF8.GetBytes("UniqueDualsense9irdev-DS9P-v1-ProtectedProfile");

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_FILE_INFO
        {
            public uint cbStruct;
            public IntPtr pcwszFilePath;
            public IntPtr hFile;
            public IntPtr pgKnownSubject;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_DATA
        {
            public uint cbStruct;
            public IntPtr pPolicyCallbackData;
            public IntPtr pSIPClientData;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public IntPtr pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
            public IntPtr pSignatureSettings;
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

        [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int WinVerifyTrust(
            IntPtr hwnd,
            [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID,
            IntPtr pWVTData);

        public static void HardenProcessStartup()
        {
            try { SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_SYSTEM32); } catch { }
            try { SetDllDirectory(""); } catch { }
            try { SetSearchPathMode(BASE_SEARCH_PATH_ENABLE_SAFE_SEARCHMODE | BASE_SEARCH_PATH_PERMANENT); } catch { }
        }

        public static bool IsValidMac(string mac)
        {
            if (string.IsNullOrEmpty(mac)) return false;
            int hexCount = 0;
            for (int i = 0; i < mac.Length; i++)
            {
                char ch = mac[i];
                if ((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F'))
                {
                    hexCount++;
                }
                else if (ch != ':' && ch != '-')
                {
                    return false;
                }
            }
            return hexCount == 12;
        }

        public static bool IsValidHidInstanceId(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return false;
            if (instanceId.Length < 10 || instanceId.Length > 260) return false;
            bool validPrefix =
                instanceId.StartsWith("HID\\", StringComparison.OrdinalIgnoreCase) ||
                instanceId.StartsWith("BTHENUM\\", StringComparison.OrdinalIgnoreCase) ||
                instanceId.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase);
            if (!validPrefix) return false;
            if (instanceId.IndexOf("..", StringComparison.Ordinal) >= 0) return false;

            for (int i = 0; i < instanceId.Length; i++)
            {
                char ch = instanceId[i];
                bool ok = (ch >= 'A' && ch <= 'Z') ||
                          (ch >= 'a' && ch <= 'z') ||
                          (ch >= '0' && ch <= '9') ||
                          ch == '\\' || ch == '_' || ch == '&' || ch == '{' || ch == '}' || ch == '-';
                if (!ok) return false;
            }
            return true;
        }

        public static bool HasDangerousCharacters(string text)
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

        public static bool HasReparsePointInHierarchy(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;
            try
            {
                string current = Path.GetFullPath(path);
                while (!string.IsNullOrEmpty(current))
                {
                    if (Directory.Exists(current) || File.Exists(current))
                    {
                        FileAttributes attrs = File.GetAttributes(current);
                        if ((attrs & FileAttributes.ReparsePoint) != 0)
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

        public static bool IsSafeFileNotReparsePoint(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || HasDangerousCharacters(filePath)) return false;
            try
            {
                string full = Path.GetFullPath(filePath);
                if (File.Exists(full))
                {
                    FileAttributes attrs = File.GetAttributes(full);
                    if ((attrs & FileAttributes.ReparsePoint) != 0) return false;
                }
                string dir = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(dir) && HasReparsePointInHierarchy(dir)) return false;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsAllowedDataDirectory(string dir, out string reason)
        {
            reason = "";
            if (string.IsNullOrEmpty(dir))
            {
                reason = "La ruta de datos está vacía.";
                return false;
            }
            if (HasDangerousCharacters(dir))
            {
                reason = "La ruta contiene caracteres no permitidos.";
                return false;
            }

            string full;
            try
            {
                full = Path.GetFullPath(dir).TrimEnd('\\');
            }
            catch
            {
                reason = "Ruta inválida.";
                return false;
            }

            if (!Path.IsPathRooted(full))
            {
                reason = "La ruta debe ser absoluta.";
                return false;
            }

            string root = Path.GetPathRoot(full);
            if (!string.IsNullOrEmpty(root) && string.Equals(full, root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                reason = "No se puede usar la raíz de un disco como carpeta de datos.";
                return false;
            }

            string[] blockedRoots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
            };

            for (int i = 0; i < blockedRoots.Length; i++)
            {
                if (string.IsNullOrEmpty(blockedRoots[i])) continue;
                string blocked = blockedRoots[i].TrimEnd('\\');
                if (string.Equals(full, blocked, StringComparison.OrdinalIgnoreCase) ||
                    full.StartsWith(blocked + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    reason = "No se permite usar carpetas del sistema (" + blocked + ") para guardar perfiles.";
                    return false;
                }
            }

            if (HasReparsePointInHierarchy(full))
            {
                reason = "No se permiten enlaces simbólicos ni puntos de montaje en la ruta de datos.";
                return false;
            }

            return true;
        }

        public static bool IsSafeInstalledExePath(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || HasDangerousCharacters(exePath)) return false;
            try
            {
                string full = Path.GetFullPath(exePath);
                if (!Path.IsPathRooted(full)) return false;
                if (!full.EndsWith("\\" + AppVersion.ExeFileName, StringComparison.OrdinalIgnoreCase) &&
                    !full.EndsWith("\\" + AppVersion.LegacyExeFileName, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                if (!File.Exists(full)) return false;
                return IsSafeFileNotReparsePoint(full);
            }
            catch
            {
                return false;
            }
        }

        public static bool VerifyAuthenticodeSignature(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return false;
            if (!IsSafeFileNotReparsePoint(filePath) || !File.Exists(filePath)) return false;

            IntPtr filePathPtr = IntPtr.Zero;
            IntPtr fileInfoPtr = IntPtr.Zero;
            IntPtr trustDataPtr = IntPtr.Zero;

            try
            {
                filePathPtr = Marshal.StringToHGlobalUni(Path.GetFullPath(filePath));

                WINTRUST_FILE_INFO fileInfo = new WINTRUST_FILE_INFO();
                fileInfo.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_FILE_INFO));
                fileInfo.pcwszFilePath = filePathPtr;

                fileInfoPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WINTRUST_FILE_INFO)));
                Marshal.StructureToPtr(fileInfo, fileInfoPtr, false);

                WINTRUST_DATA trustData = new WINTRUST_DATA();
                trustData.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_DATA));
                trustData.dwUIChoice = WTD_UI_NONE;
                trustData.fdwRevocationChecks = WTD_REVOKE_NONE;
                trustData.dwUnionChoice = WTD_CHOICE_FILE;
                trustData.pFile = fileInfoPtr;
                trustData.dwStateAction = WTD_STATEACTION_VERIFY;

                trustDataPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WINTRUST_DATA)));
                Marshal.StructureToPtr(trustData, trustDataPtr, false);

                Guid actionId = WINTRUST_ACTION_GENERIC_VERIFY_V2;
                int verifyRes = WinVerifyTrust(IntPtr.Zero, actionId, trustDataPtr);

                WINTRUST_DATA after = (WINTRUST_DATA)Marshal.PtrToStructure(trustDataPtr, typeof(WINTRUST_DATA));
                after.dwStateAction = WTD_STATEACTION_CLOSE;
                Marshal.StructureToPtr(after, trustDataPtr, false);
                WinVerifyTrust(IntPtr.Zero, actionId, trustDataPtr);

                return verifyRes == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (trustDataPtr != IntPtr.Zero) Marshal.FreeHGlobal(trustDataPtr);
                if (fileInfoPtr != IntPtr.Zero) Marshal.FreeHGlobal(fileInfoPtr);
                if (filePathPtr != IntPtr.Zero) Marshal.FreeHGlobal(filePathPtr);
            }
        }

        private static byte[] GetOrCreateIntegrityKey()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppVersion.RegistryAppKey))
                {
                    if (key != null)
                    {
                        object existing = key.GetValue(AppVersion.IntegrityKeyValueName);
                        if (existing is byte[])
                        {
                            byte[] enc = (byte[])existing;
                            if (enc.Length > 0)
                            {
                                return ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                            }
                        }

                        byte[] fresh = new byte[32];
                        using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
                        {
                            rng.GetBytes(fresh);
                        }
                        byte[] protectedBytes = ProtectedData.Protect(fresh, null, DataProtectionScope.CurrentUser);
                        key.SetValue(AppVersion.IntegrityKeyValueName, protectedBytes, RegistryValueKind.Binary);
                        return fresh;
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        public static string ComputeHmacHex(byte[] data)
        {
            byte[] key = GetOrCreateIntegrityKey();
            if (key == null || data == null) return "";
            using (HMACSHA256 hmac = new HMACSHA256(key))
            {
                byte[] mac = hmac.ComputeHash(data);
                StringBuilder sb = new StringBuilder(mac.Length * 2);
                for (int i = 0; i < mac.Length; i++)
                {
                    sb.Append(mac[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null) return false;
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= (a[i] ^ b[i]);
            }
            return diff == 0;
        }

        public static bool VerifyHmacHex(byte[] data, string expectedHex)
        {
            string actual = ComputeHmacHex(data);
            if (string.IsNullOrEmpty(actual) || string.IsNullOrEmpty(expectedHex)) return false;
            return FixedTimeEquals(actual, expectedHex.Trim().ToLowerInvariant());
        }

        public static void WriteConfigIntegrity(string configPath, byte[] data)
        {
            if (string.IsNullOrEmpty(configPath) || data == null) return;
            string hmacPath = configPath + ".hmac";
            if (!IsSafeFileNotReparsePoint(hmacPath)) return;

            string hex = ComputeHmacHex(data);
            if (!string.IsNullOrEmpty(hex))
            {
                File.WriteAllText(hmacPath, hex, Encoding.ASCII);
            }
        }

        public static bool VerifyConfigIntegrity(string configPath, byte[] data, out string warning)
        {
            warning = "";
            if (string.IsNullOrEmpty(configPath) || data == null) return true;
            string hmacPath = configPath + ".hmac";
            if (!File.Exists(hmacPath))
            {
                // Primera carga desde una version anterior sin .hmac: permitir y firmar al guardar
                return true;
            }
            if (!IsSafeFileNotReparsePoint(hmacPath))
            {
                warning = "Archivo de firma de integridad inválido (enlace simbólico detectado).";
                return false;
            }
            try
            {
                string expected = File.ReadAllText(hmacPath, Encoding.ASCII).Trim();
                if (VerifyHmacHex(data, expected))
                {
                    return true;
                }
                warning = "La firma HMAC de config.json no coincide (posible alteración externa).";
                return false;
            }
            catch
            {
                warning = "No se pudo verificar la firma de integridad de config.json.";
                return false;
            }
        }

        public static bool FixedTimeEqualsBytes(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= (a[i] ^ b[i]);
            }
            return diff == 0;
        }

        public static bool IsSealedProfileContainer(byte[] data)
        {
            return data != null &&
                data.Length >= 41 &&
                data[0] == ProfileMagic[0] &&
                data[1] == ProfileMagic[1] &&
                data[2] == ProfileMagic[2] &&
                data[3] == ProfileMagic[3];
        }

        public static byte[] SealProfileContainer(byte[] plainPayload)
        {
            if (plainPayload == null) throw new ArgumentNullException("plainPayload");
            byte[] key = GetOrCreateIntegrityKey();
            if (key == null || key.Length == 0)
            {
                throw new InvalidOperationException("No se pudo obtener la clave DPAPI para sellar el perfil.");
            }

            byte[] cipher = ProtectedData.Protect(plainPayload, ProfileEntropy, DataProtectionScope.CurrentUser);
            byte[] lenBytes = BitConverter.GetBytes(cipher.Length);

            // Datos autenticados: [4B Magic "DS9P"][1B Version][4B CipherLen][Cipher]
            byte[] authData = new byte[5 + 4 + cipher.Length];
            Buffer.BlockCopy(ProfileMagic, 0, authData, 0, 4);
            authData[4] = ProfileContainerVersion;
            Buffer.BlockCopy(lenBytes, 0, authData, 5, 4);
            Buffer.BlockCopy(cipher, 0, authData, 9, cipher.Length);

            byte[] hmacBytes;
            using (HMACSHA256 hmac = new HMACSHA256(key))
            {
                hmacBytes = hmac.ComputeHash(authData);
            }

            // Contenedor final: [4B Magic][1B Version][32B HMAC][4B CipherLen][Cipher]
            byte[] container = new byte[5 + 32 + 4 + cipher.Length];
            Buffer.BlockCopy(ProfileMagic, 0, container, 0, 4);
            container[4] = ProfileContainerVersion;
            Buffer.BlockCopy(hmacBytes, 0, container, 5, 32);
            Buffer.BlockCopy(lenBytes, 0, container, 37, 4);
            Buffer.BlockCopy(cipher, 0, container, 41, cipher.Length);
            return container;
        }

        public static bool TryUnsealProfileContainer(byte[] containerBytes, out byte[] plainPayload, out string error)
        {
            plainPayload = null;
            error = "";
            if (containerBytes == null || containerBytes.Length < 41)
            {
                error = "El archivo de perfil está incompleto o dañado.";
                return false;
            }
            if (!IsSealedProfileContainer(containerBytes))
            {
                error = "Formato de perfil no reconocido.";
                return false;
            }
            if (containerBytes[4] != ProfileContainerVersion)
            {
                error = "Versión de contenedor de perfil no compatible.";
                return false;
            }

            int cipherLen = BitConverter.ToInt32(containerBytes, 37);
            if (cipherLen <= 0 || 41 + cipherLen != containerBytes.Length)
            {
                error = "Longitud de datos cifrados inválida en el perfil.";
                return false;
            }

            byte[] key = GetOrCreateIntegrityKey();
            if (key == null || key.Length == 0)
            {
                error = "No se encontró la clave criptográfica del usuario en Windows.";
                return false;
            }

            byte[] storedHmac = new byte[32];
            Buffer.BlockCopy(containerBytes, 5, storedHmac, 0, 32);

            byte[] authData = new byte[5 + 4 + cipherLen];
            Buffer.BlockCopy(containerBytes, 0, authData, 0, 5);
            Buffer.BlockCopy(containerBytes, 37, authData, 5, 4);
            Buffer.BlockCopy(containerBytes, 41, authData, 9, cipherLen);

            byte[] computedHmac;
            using (HMACSHA256 hmac = new HMACSHA256(key))
            {
                computedHmac = hmac.ComputeHash(authData);
            }

            if (!FixedTimeEqualsBytes(storedHmac, computedHmac))
            {
                error = "La firma criptográfica del archivo de perfil no coincide (posible alteración externa).";
                return false;
            }

            try
            {
                byte[] cipher = new byte[cipherLen];
                Buffer.BlockCopy(containerBytes, 41, cipher, 0, cipherLen);
                plainPayload = ProtectedData.Unprotect(cipher, ProfileEntropy, DataProtectionScope.CurrentUser);
                return true;
            }
            catch
            {
                error = "No se pudo descifrar el archivo de perfil con la cuenta actual de Windows.";
                return false;
            }
        }

        public static ControllerProfile SanitizeProfile(ControllerProfile p)
        {
            if (p == null) return null;
            p.EnsureDefaults();
            if (!IsValidMac(p.MacAddress)) return null;

            string cleanName = p.Name ?? "";
            StringBuilder nb = new StringBuilder();
            for (int i = 0; i < cleanName.Length && nb.Length < 48; i++)
            {
                if (!char.IsControl(cleanName[i]))
                {
                    nb.Append(cleanName[i]);
                }
            }
            p.Name = nb.ToString().Trim();
            if (string.IsNullOrEmpty(p.Name))
            {
                string raw = p.MacAddress.Replace(":", "");
                p.Name = "DualSense " + (raw.Length >= 4 ? raw.Substring(raw.Length - 4) : raw);
            }

            if (!string.Equals(p.LightbarMode, "Solid", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(p.LightbarMode, "Breathing", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(p.LightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(p.LightbarMode, "Battery", StringComparison.OrdinalIgnoreCase))
            {
                p.LightbarMode = "Solid";
            }

            if (!string.Equals(p.EmulationMode, "Native", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(p.EmulationMode, "DS4", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(p.EmulationMode, "Xbox360", StringComparison.OrdinalIgnoreCase))
            {
                p.EmulationMode = "Native";
            }

            p.PlayerLedsMask = (byte)(p.PlayerLedsMask & 0x1F);
            if (p.PlayerLedBrightness > 2) p.PlayerLedBrightness = 0;
            if (p.MuteLedMode > 2) p.MuteLedMode = 0;

            if (double.IsNaN(p.RainbowCycleSeconds) || double.IsInfinity(p.RainbowCycleSeconds) || p.RainbowCycleSeconds < 1.0)
            {
                p.RainbowCycleSeconds = 6.5;
            }
            else if (p.RainbowCycleSeconds > 30.0)
            {
                p.RainbowCycleSeconds = 30.0;
            }
            p.RainbowPhaseOffsetDeg = ((p.RainbowPhaseOffsetDeg % 360) + 360) % 360;
            if (!string.Equals(p.RainbowStyle, "Smooth", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(p.RainbowStyle, "PaletteFade", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(p.RainbowStyle, "PaletteStep", StringComparison.OrdinalIgnoreCase))
            {
                p.RainbowStyle = "Smooth";
            }
            if (p.RainbowColorsMask == 0) p.RainbowColorsMask = 0x7F;
            return p;
        }

        public static void LogSecurityEvent(string dataDir, string message)
        {
            if (string.IsNullOrEmpty(dataDir) || string.IsNullOrEmpty(message)) return;
            lock (_logLock)
            {
                try
                {
                    string reason;
                    if (!IsAllowedDataDirectory(dataDir, out reason)) return;
                    if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
                    string logPath = Path.Combine(dataDir, "security.log");
                    if (!IsSafeFileNotReparsePoint(logPath)) return;

                    if (File.Exists(logPath))
                    {
                        FileInfo fi = new FileInfo(logPath);
                        if (fi.Length > 262144)
                        {
                            string oldLog = logPath + ".old";
                            if (IsSafeFileNotReparsePoint(oldLog))
                            {
                                File.Copy(logPath, oldLog, true);
                                File.Delete(logPath);
                            }
                        }
                    }

                    string line = string.Format("[{0}] {1}{2}",
                        DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                        message,
                        Environment.NewLine);
                    File.AppendAllText(logPath, line, Encoding.UTF8);
                }
                catch
                {
                }
            }
        }
    }
}
