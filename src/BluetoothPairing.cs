using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace DualSenseHub
{
    public sealed class BtDiscoveredDevice
    {
        public string MacAddress { get; set; }
        public ulong RawAddress { get; set; }
        public string Name { get; set; }
        public uint ClassOfDevice { get; set; }
        public bool IsConnected { get; set; }
        public bool IsRemembered { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool IsLikelyController { get; set; }

        public BtDiscoveredDevice()
        {
            MacAddress = "";
            Name = "";
        }
    }

    public static class BluetoothPairing
    {
        private static readonly Guid HidServiceClassUuid = new Guid("00001124-0000-1000-8000-00805F9B34FB");
        private const uint BLUETOOTH_SERVICE_ENABLE = 0x01;
        private const int ERROR_SUCCESS = 0;
        private const int ERROR_ACCESS_DENIED = 5;
        private const int ERROR_NO_MORE_ITEMS = 259;

        [StructLayout(LayoutKind.Sequential)]
        private struct BLUETOOTH_FIND_RADIO_PARAMS
        {
            public int dwSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEMTIME
        {
            public ushort wYear;
            public ushort wMonth;
            public ushort wDayOfWeek;
            public ushort wDay;
            public ushort wHour;
            public ushort wMinute;
            public ushort wSecond;
            public ushort wMilliseconds;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BLUETOOTH_DEVICE_INFO
        {
            public int dwSize;
            public ulong Address;
            public uint ulClassofDevice;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fConnected;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fRemembered;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fAuthenticated;
            public SYSTEMTIME stLastSeen;
            public SYSTEMTIME stLastUsed;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
            public string szName;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLUETOOTH_DEVICE_SEARCH_PARAMS
        {
            public int dwSize;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fReturnAuthenticated;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fReturnRemembered;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fReturnUnknown;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fReturnConnected;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fIssueInquiry;
            public byte cTimeoutMultiplier;
            public IntPtr hRadio;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS
        {
            public BLUETOOTH_DEVICE_INFO deviceInfo;
            public int authenticationMethod;
            public int ioCapability;
            public int authenticationRequirements;
            public uint NumericValueOrPasskey;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLUETOOTH_AUTHENTICATE_RESPONSE
        {
            public ulong bthAddressRemote;
            public int authMethod;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] unionData;
            public byte negativeResponse;
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate bool PFN_AUTHENTICATION_CALLBACK_EX(IntPtr pvParam, ref BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS pAuthCallbackParams);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr BluetoothFindFirstRadio(ref BLUETOOTH_FIND_RADIO_PARAMS pbtfrp, out IntPtr phRadio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool BluetoothFindNextRadio(IntPtr hFind, out IntPtr phRadio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool BluetoothFindRadioClose(IntPtr hFind);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS pbtsp, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool BluetoothFindNextDevice(IntPtr hFind, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool BluetoothFindDeviceClose(IntPtr hFind);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int BluetoothGetDeviceInfo(IntPtr hRadio, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int BluetoothRegisterForAuthenticationEx(
            ref BLUETOOTH_DEVICE_INFO pbtdiIn,
            out IntPtr phRegHandle,
            PFN_AUTHENTICATION_CALLBACK_EX pfnCallbackIn,
            IntPtr pvParam);

        [DllImport("bthprops.cpl", SetLastError = true, EntryPoint = "BluetoothRegisterForAuthenticationEx")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int BluetoothRegisterForAuthenticationExGlobal(
            IntPtr pbtdiIn,
            out IntPtr phRegHandle,
            PFN_AUTHENTICATION_CALLBACK_EX pfnCallbackIn,
            IntPtr pvParam);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool BluetoothUnregisterAuthentication(IntPtr hRegHandle);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int BluetoothAuthenticateDeviceEx(
            IntPtr hwndParentIn,
            IntPtr hRadioIn,
            ref BLUETOOTH_DEVICE_INFO pbtdiInout,
            IntPtr pbtOobData,
            int authenticationRequirement);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int BluetoothSendAuthenticationResponseEx(
            IntPtr hRadioIn,
            ref BLUETOOTH_AUTHENTICATE_RESPONSE pauthResponse);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int BluetoothSetServiceState(
            IntPtr hRadio,
            ref BLUETOOTH_DEVICE_INFO pbtdi,
            ref Guid pGuidService,
            uint dwServiceFlags);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int BluetoothRemoveDevice(ref ulong pAddress);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool CloseHandle(IntPtr hObject);

        public static string FormatRawMac(ulong address)
        {
            return string.Format("{0:X2}:{1:X2}:{2:X2}:{3:X2}:{4:X2}:{5:X2}",
                (address >> 40) & 0xFF,
                (address >> 32) & 0xFF,
                (address >> 24) & 0xFF,
                (address >> 16) & 0xFF,
                (address >> 8) & 0xFF,
                address & 0xFF);
        }

        public static bool TryParseMacToUlong(string mac, out ulong rawAddress)
        {
            rawAddress = 0;
            string clean = NativeHid.FormatMac(mac).Replace(":", "");
            if (clean.Length != 12) return false;
            try
            {
                rawAddress = Convert.ToUInt64(clean, 16);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsControllerDevice(string name, uint cod)
        {
            if (!string.IsNullOrEmpty(name))
            {
                if (name.IndexOf("DualSense", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("Wireless Controller", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("DualShock", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            // Major Class 0x05 (Peripheral) y Minor Class Gamepad (0x08) o Joystick (0x04)
            uint major = cod & 0x1F00;
            uint minor = cod & 0x00FC;
            if (major == 0x0500 && ((minor & 0x0C) == 0x08 || (minor & 0x0C) == 0x04))
            {
                return true;
            }
            return false;
        }

        public static List<BtDiscoveredDevice> ScanDevices(bool issueInquiry, byte timeoutMultiplier)
        {
            Dictionary<string, BtDiscoveredDevice> byMac = new Dictionary<string, BtDiscoveredDevice>(StringComparer.OrdinalIgnoreCase);

            BLUETOOTH_FIND_RADIO_PARAMS radioParams = new BLUETOOTH_FIND_RADIO_PARAMS();
            radioParams.dwSize = Marshal.SizeOf(typeof(BLUETOOTH_FIND_RADIO_PARAMS));

            IntPtr hRadio;
            IntPtr hRadioFind = BluetoothFindFirstRadio(ref radioParams, out hRadio);
            if (hRadioFind == IntPtr.Zero)
            {
                return new List<BtDiscoveredDevice>();
            }

            try
            {
                while (hRadio != IntPtr.Zero)
                {
                    try
                    {
                        BLUETOOTH_DEVICE_SEARCH_PARAMS sp = new BLUETOOTH_DEVICE_SEARCH_PARAMS();
                        sp.dwSize = Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_SEARCH_PARAMS));
                        sp.fReturnAuthenticated = true;
                        sp.fReturnRemembered = true;
                        sp.fReturnUnknown = true;
                        sp.fReturnConnected = true;
                        sp.fIssueInquiry = issueInquiry;
                        sp.cTimeoutMultiplier = timeoutMultiplier;
                        sp.hRadio = hRadio;

                        BLUETOOTH_DEVICE_INFO info = new BLUETOOTH_DEVICE_INFO();
                        info.dwSize = Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO));

                        IntPtr hDevFind = BluetoothFindFirstDevice(ref sp, ref info);
                        if (hDevFind != IntPtr.Zero)
                        {
                            try
                            {
                                bool hasMore = true;
                                while (hasMore)
                                {
                                    string mac = FormatRawMac(info.Address);
                                    string devName = string.IsNullOrEmpty(info.szName) ? ("Dispositivo " + mac) : info.szName.Trim();

                                    BtDiscoveredDevice item = new BtDiscoveredDevice();
                                    item.RawAddress = info.Address;
                                    item.MacAddress = mac;
                                    item.Name = devName;
                                    item.ClassOfDevice = info.ulClassofDevice;
                                    item.IsConnected = info.fConnected;
                                    item.IsRemembered = info.fRemembered;
                                    item.IsAuthenticated = info.fAuthenticated;
                                    item.IsLikelyController = IsControllerDevice(devName, info.ulClassofDevice);

                                    byMac[mac] = item;

                                    info = new BLUETOOTH_DEVICE_INFO();
                                    info.dwSize = Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO));
                                    hasMore = BluetoothFindNextDevice(hDevFind, ref info);
                                }
                            }
                            finally
                            {
                                BluetoothFindDeviceClose(hDevFind);
                            }
                        }
                    }
                    finally
                    {
                        CloseHandle(hRadio);
                    }

                    if (!BluetoothFindNextRadio(hRadioFind, out hRadio))
                    {
                        hRadio = IntPtr.Zero;
                    }
                }
            }
            finally
            {
                BluetoothFindRadioClose(hRadioFind);
            }

            List<BtDiscoveredDevice> result = new List<BtDiscoveredDevice>(byMac.Values);
            result.Sort(delegate(BtDiscoveredDevice a, BtDiscoveredDevice b)
            {
                int c = b.IsLikelyController.CompareTo(a.IsLikelyController);
                if (c != 0) return c;
                c = b.IsConnected.CompareTo(a.IsConnected);
                if (c != 0) return c;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        public static bool PairAndConnectHid(ulong rawAddress, IntPtr hwndParent, out string message, out bool needsAdmin)
        {
            message = "";
            needsAdmin = false;

            BLUETOOTH_FIND_RADIO_PARAMS radioParams = new BLUETOOTH_FIND_RADIO_PARAMS();
            radioParams.dwSize = Marshal.SizeOf(typeof(BLUETOOTH_FIND_RADIO_PARAMS));

            IntPtr hRadio;
            IntPtr hRadioFind = BluetoothFindFirstRadio(ref radioParams, out hRadio);
            if (hRadioFind == IntPtr.Zero || hRadio == IntPtr.Zero)
            {
                message = "No se encontró ningún adaptador Bluetooth activo en el equipo.";
                return false;
            }

            try
            {
                try
                {
                    BLUETOOTH_DEVICE_INFO devInfo = new BLUETOOTH_DEVICE_INFO();
                    devInfo.dwSize = Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO));
                    devInfo.Address = rawAddress;

                    int infoRes = BluetoothGetDeviceInfo(hRadio, ref devInfo);
                    if (infoRes != ERROR_SUCCESS && infoRes != ERROR_NO_MORE_ITEMS)
                    {
                        devInfo.Address = rawAddress;
                    }

                    if (!devInfo.fAuthenticated)
                    {
                        IntPtr authReg = IntPtr.Zero;
                        PFN_AUTHENTICATION_CALLBACK_EX authCb = delegate(IntPtr pvParam, ref BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS cbParams)
                        {
                            BLUETOOTH_AUTHENTICATE_RESPONSE resp = new BLUETOOTH_AUTHENTICATE_RESPONSE();
                            resp.bthAddressRemote = cbParams.deviceInfo.Address;
                            resp.authMethod = cbParams.authenticationMethod;
                            resp.unionData = new byte[32];
                            resp.negativeResponse = 0;

                            if (cbParams.authenticationMethod == 3) // NumericComparison
                            {
                                byte[] numBytes = BitConverter.GetBytes(cbParams.NumericValueOrPasskey);
                                Array.Copy(numBytes, 0, resp.unionData, 0, 4);
                            }
                            else if (cbParams.authenticationMethod == 4) // Passkey
                            {
                                byte[] pkBytes = BitConverter.GetBytes(cbParams.NumericValueOrPasskey);
                                Array.Copy(pkBytes, 0, resp.unionData, 0, 4);
                            }

                            BluetoothSendAuthenticationResponseEx(hRadio, ref resp);
                            return true;
                        };

                        int regRes = BluetoothRegisterForAuthenticationEx(ref devInfo, out authReg, authCb, IntPtr.Zero);
                        try
                        {
                            // MITMProtectionNotRequired (0) = Just Works
                            int authRes = BluetoothAuthenticateDeviceEx(hwndParent, hRadio, ref devInfo, IntPtr.Zero, 0);
                            GC.KeepAlive(authCb);
                            if (authRes == ERROR_ACCESS_DENIED)
                            {
                                needsAdmin = true;
                                message = "Windows requiere permisos de Administrador para completar el emparejamiento.";
                                return false;
                            }
                            if (authRes != ERROR_SUCCESS)
                            {
                                if (authRes == 1167 || authRes == 1244 || authRes == 1460 || authRes == 259)
                                {
                                    message = "El mando no respondió al emparejamiento. Si lo desemparejaste antes y solo pulsaste PS, mantén Create + PS 3s hasta que parpadee rápido en azul e inténtalo de nuevo.";
                                }
                                else
                                {
                                    message = string.Format("No se pudo emparejar (código Win32 {0}). Pon el mando en modo emparejamiento (Create + PS 3s) e inténtalo de nuevo.", authRes);
                                }
                                return false;
                            }
                        }
                        finally
                        {
                            if (authReg != IntPtr.Zero)
                            {
                                BluetoothUnregisterAuthentication(authReg);
                            }
                        }

                        Thread.Sleep(350);
                        BluetoothGetDeviceInfo(hRadio, ref devInfo);
                    }

                    Guid hidGuid = HidServiceClassUuid;
                    int svcRes = BluetoothSetServiceState(hRadio, ref devInfo, ref hidGuid, BLUETOOTH_SERVICE_ENABLE);
                    if (svcRes == ERROR_ACCESS_DENIED)
                    {
                        needsAdmin = true;
                        message = "Windows requiere permisos de Administrador para activar el servicio HID del mando.";
                        return false;
                    }
                    if (svcRes != ERROR_SUCCESS)
                    {
                        message = string.Format("Emparejado, pero falló al activar el servicio HID (código {0}).", svcRes);
                        return false;
                    }

                    message = "Mando emparejado y servicio HID activado correctamente.";
                    return true;
                }
                finally
                {
                    CloseHandle(hRadio);
                }
            }
            finally
            {
                BluetoothFindRadioClose(hRadioFind);
            }
        }

        public static bool RemoveDevice(ulong rawAddress, out string message, out bool needsAdmin)
        {
            message = "";
            needsAdmin = false;
            ulong addr = rawAddress;
            int res = BluetoothRemoveDevice(ref addr);
            if (res == ERROR_ACCESS_DENIED)
            {
                needsAdmin = true;
                message = "Se requieren permisos de Administrador para olvidar el dispositivo Bluetooth.";
                return false;
            }
            if (res != ERROR_SUCCESS)
            {
                message = string.Format("No se pudo desemparejar (código {0}).", res);
                return false;
            }
            message = "Dispositivo desemparejado correctamente.";
            return true;
        }

        public sealed class BluetoothAuthListener : IDisposable
        {
            private IntPtr _regHandle = IntPtr.Zero;
            private PFN_AUTHENTICATION_CALLBACK_EX _callback;

            public event Action<string> DeviceAuthenticated;

            public bool IsActive
            {
                get { return _regHandle != IntPtr.Zero; }
            }

            public bool Start()
            {
                if (_regHandle != IntPtr.Zero) return true;
                _callback = OnAuthCallback;
                int res = BluetoothRegisterForAuthenticationExGlobal(IntPtr.Zero, out _regHandle, _callback, IntPtr.Zero);
                if (res != ERROR_SUCCESS)
                {
                    _regHandle = IntPtr.Zero;
                    return false;
                }
                return true;
            }

            private bool OnAuthCallback(IntPtr pvParam, ref BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS cbParams)
            {
                if (!IsControllerDevice(cbParams.deviceInfo.szName, cbParams.deviceInfo.ulClassofDevice))
                {
                    return false;
                }

                BLUETOOTH_AUTHENTICATE_RESPONSE resp = new BLUETOOTH_AUTHENTICATE_RESPONSE();
                resp.bthAddressRemote = cbParams.deviceInfo.Address;
                resp.authMethod = cbParams.authenticationMethod;
                resp.unionData = new byte[32];
                resp.negativeResponse = 0;

                if (cbParams.authenticationMethod == 3 || cbParams.authenticationMethod == 4)
                {
                    byte[] numBytes = BitConverter.GetBytes(cbParams.NumericValueOrPasskey);
                    Array.Copy(numBytes, 0, resp.unionData, 0, 4);
                }

                int sendRes = BluetoothSendAuthenticationResponseEx(IntPtr.Zero, ref resp);
                if (sendRes == ERROR_SUCCESS)
                {
                    string mac = FormatRawMac(cbParams.deviceInfo.Address);
                    Action<string> handler = DeviceAuthenticated;
                    if (handler != null)
                    {
                        try { handler(mac); } catch { }
                    }
                }
                return true;
            }

            public void Dispose()
            {
                if (_regHandle != IntPtr.Zero)
                {
                    try { BluetoothUnregisterAuthentication(_regHandle); } catch { }
                    _regHandle = IntPtr.Zero;
                }
                _callback = null;
            }
        }
    }
}
