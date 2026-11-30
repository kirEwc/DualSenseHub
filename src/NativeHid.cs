using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DualSenseHub
{
    public sealed class DualSenseDeviceInfo
    {
        public string DevicePath { get; set; }
        public string MacAddress { get; set; }
        public string SerialRaw { get; set; }
        public ushort ProductId { get; set; }
        public bool IsBluetooth { get; set; }
        public bool IsEdge { get; set; }
        public int InputReportByteLength { get; set; }
        public int OutputReportByteLength { get; set; }
        public int FeatureReportByteLength { get; set; }
        public string FirmwareSummary { get; set; }

        public DualSenseDeviceInfo()
        {
            DevicePath = "";
            MacAddress = "";
            SerialRaw = "";
            FirmwareSummary = "";
        }
    }

    public static class NativeHid
    {
        public const ushort SONY_VID = 0x054C;
        public const ushort DUALSENSE_PID = 0x0CE6;
        public const ushort DUALSENSE_EDGE_PID = 0x0DF2;

        private const uint DIGCF_PRESENT = 0x00000002;
        private const uint DIGCF_DEVICEINTERFACE = 0x00000010;
        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint FILE_SHARE_READ = 0x00000001;
        private const uint FILE_SHARE_WRITE = 0x00000002;
        private const uint OPEN_EXISTING = 3;
        private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        private const uint WAIT_OBJECT_0 = 0x00000000;
        private const int ERROR_IO_PENDING = 997;
        private const uint IOCTL_BTH_DISCONNECT_DEVICE = 0x41000C;

        public const int WM_DEVICECHANGE = 0x0219;

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HIDD_ATTRIBUTES
        {
            public int Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLUETOOTH_FIND_RADIO_PARAMS
        {
            public int dwSize;
        }

        [DllImport("hid.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern void HidD_GetHidGuid(out Guid hidGuid);

        [DllImport("hid.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool HidD_GetAttributes(SafeFileHandle hidDeviceObject, ref HIDD_ATTRIBUTES attributes);

        [DllImport("hid.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool HidD_GetSerialNumberString(SafeFileHandle hidDeviceObject, StringBuilder buffer, int bufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool HidD_GetPreparsedData(SafeFileHandle hidDeviceObject, out IntPtr preparsedData);

        [DllImport("hid.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

        [DllImport("hid.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int HidP_GetCaps(IntPtr preparsedData, out HIDP_CAPS capabilities);

        [DllImport("hid.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool HidD_GetFeature(SafeFileHandle hidDeviceObject, byte[] reportBuffer, int reportBufferLength);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        [DllImport("setupapi.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData, IntPtr deviceInterfaceDetailData, int deviceInterfaceDetailDataSize, out int requiredSize, IntPtr deviceInfoData);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool ReadFile(SafeFileHandle hFile, IntPtr lpBuffer, int nNumberOfBytesToRead, out int lpNumberOfBytesRead, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool WriteFile(SafeFileHandle hFile, IntPtr lpBuffer, int nNumberOfBytesToWrite, out int lpNumberOfBytesWritten, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool GetOverlappedResult(SafeFileHandle hFile, IntPtr lpOverlapped, out int lpNumberOfBytesTransferred, bool bWait);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool CancelIoEx(SafeFileHandle hFile, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr CreateEvent(IntPtr lpEventAttributes, bool bManualReset, bool bInitialState, string lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool DeviceIoControl(IntPtr hDevice, uint dwIoControlCode, ref ulong lpInBuffer, int nInBufferSize, IntPtr lpOutBuffer, int nOutBufferSize, out int lpBytesReturned, IntPtr lpOverlapped);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr BluetoothFindFirstRadio(ref BLUETOOTH_FIND_RADIO_PARAMS pbtfrp, out IntPtr phRadio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool BluetoothFindNextRadio(IntPtr hFind, out IntPtr phRadio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool BluetoothFindRadioClose(IntPtr hFind);

        [DllImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern bool SetProcessDPIAware();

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
                SetPreferredAppMode(2); // ForceDark
                FlushMenuThemes();
            }
            catch
            {
            }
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
                int captionColor = 0x00140E0B; // BGR para #0B0E14
                int textColor = 0x00F9F5F1;    // BGR para #F1F5F9
                DwmSetWindowAttribute(hwnd, 35, ref captionColor, sizeof(int));
                DwmSetWindowAttribute(hwnd, 36, ref textColor, sizeof(int));
                SetWindowTheme(hwnd, "DarkMode_Explorer", null);
            }
            catch
            {
            }
        }

        public static SafeFileHandle OpenHidDevice(string devicePath)
        {
            return CreateFile(
                devicePath,
                GENERIC_READ | GENERIC_WRITE,
                FILE_SHARE_READ | FILE_SHARE_WRITE,
                IntPtr.Zero,
                OPEN_EXISTING,
                FILE_FLAG_OVERLAPPED,
                IntPtr.Zero);
        }

        public static bool GetFeatureReport(SafeFileHandle handle, byte reportId, int featureReportLen, out byte[] buffer)
        {
            buffer = new byte[Math.Max(64, featureReportLen)];
            buffer[0] = reportId;
            return HidD_GetFeature(handle, buffer, buffer.Length);
        }

        private static IntPtr AllocZeroedOverlapped(IntPtr eventHandle)
        {
            int size = Marshal.SizeOf(typeof(NativeOverlapped));
            IntPtr ptr = Marshal.AllocHGlobal(size);
            for (int i = 0; i < size; i++)
            {
                Marshal.WriteByte(ptr, i, 0);
            }
            NativeOverlapped ov = new NativeOverlapped();
            ov.EventHandle = eventHandle;
            Marshal.StructureToPtr(ov, ptr, false);
            return ptr;
        }

        public static bool ReadOverlapped(SafeFileHandle handle, byte[] buffer, int timeoutMs, out int bytesRead, out int win32Error)
        {
            bytesRead = 0;
            win32Error = 0;
            if (handle == null || handle.IsInvalid || handle.IsClosed || buffer == null || buffer.Length == 0)
            {
                win32Error = 6;
                return false;
            }

            bool addedRef = false;
            try
            {
                handle.DangerousAddRef(ref addedRef);
            }
            catch (ObjectDisposedException)
            {
                win32Error = 6;
                return false;
            }

            IntPtr evt = IntPtr.Zero;
            IntPtr ovPtr = IntPtr.Zero;
            GCHandle pin = new GCHandle();
            try
            {
                evt = CreateEvent(IntPtr.Zero, true, false, null);
                if (evt == IntPtr.Zero)
                {
                    win32Error = Marshal.GetLastWin32Error();
                    return false;
                }

                pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                ovPtr = AllocZeroedOverlapped(evt);

                bool ok = ReadFile(handle, pin.AddrOfPinnedObject(), buffer.Length, out bytesRead, ovPtr);
                if (!ok)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err != ERROR_IO_PENDING)
                    {
                        win32Error = err;
                        return false;
                    }
                    uint wait = WaitForSingleObject(evt, timeoutMs < 0 ? 0xFFFFFFFFu : (uint)timeoutMs);
                    if (wait != WAIT_OBJECT_0)
                    {
                        CancelIoEx(handle, ovPtr);
                        // Obligatorio esperar a que el kernel complete la cancelacion del IRP antes de liberar ovPtr/pin
                        if (GetOverlappedResult(handle, ovPtr, out bytesRead, true))
                        {
                            return true;
                        }
                        int cancelErr = Marshal.GetLastWin32Error();
                        win32Error = (cancelErr == 995 || cancelErr == 0) ? 1460 : cancelErr;
                        return false;
                    }
                    if (!GetOverlappedResult(handle, ovPtr, out bytesRead, true))
                    {
                        win32Error = Marshal.GetLastWin32Error();
                        return false;
                    }
                }
                return true;
            }
            catch (ObjectDisposedException)
            {
                win32Error = 6;
                return false;
            }
            finally
            {
                if (ovPtr != IntPtr.Zero) Marshal.FreeHGlobal(ovPtr);
                if (pin.IsAllocated) pin.Free();
                if (evt != IntPtr.Zero) CloseHandle(evt);
                if (addedRef) handle.DangerousRelease();
            }
        }

        public static bool WriteOverlapped(SafeFileHandle handle, byte[] buffer, int timeoutMs, out int bytesWritten, out int win32Error)
        {
            bytesWritten = 0;
            win32Error = 0;
            if (handle == null || handle.IsInvalid || handle.IsClosed || buffer == null || buffer.Length == 0)
            {
                win32Error = 6;
                return false;
            }

            bool addedRef = false;
            try
            {
                handle.DangerousAddRef(ref addedRef);
            }
            catch (ObjectDisposedException)
            {
                win32Error = 6;
                return false;
            }

            IntPtr evt = IntPtr.Zero;
            IntPtr ovPtr = IntPtr.Zero;
            GCHandle pin = new GCHandle();
            try
            {
                evt = CreateEvent(IntPtr.Zero, true, false, null);
                if (evt == IntPtr.Zero)
                {
                    win32Error = Marshal.GetLastWin32Error();
                    return false;
                }

                pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                ovPtr = AllocZeroedOverlapped(evt);

                bool ok = WriteFile(handle, pin.AddrOfPinnedObject(), buffer.Length, out bytesWritten, ovPtr);
                if (!ok)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err != ERROR_IO_PENDING)
                    {
                        win32Error = err;
                        return false;
                    }
                    uint wait = WaitForSingleObject(evt, timeoutMs < 0 ? 0xFFFFFFFFu : (uint)timeoutMs);
                    if (wait != WAIT_OBJECT_0)
                    {
                        CancelIoEx(handle, ovPtr);
                        // Obligatorio esperar a que el kernel complete la cancelacion del IRP antes de liberar ovPtr/pin
                        if (GetOverlappedResult(handle, ovPtr, out bytesWritten, true))
                        {
                            return true;
                        }
                        int cancelErr = Marshal.GetLastWin32Error();
                        win32Error = (cancelErr == 995 || cancelErr == 0) ? 1460 : cancelErr;
                        return false;
                    }
                    if (!GetOverlappedResult(handle, ovPtr, out bytesWritten, true))
                    {
                        win32Error = Marshal.GetLastWin32Error();
                        return false;
                    }
                }
                return true;
            }
            catch (ObjectDisposedException)
            {
                win32Error = 6;
                return false;
            }
            finally
            {
                if (ovPtr != IntPtr.Zero) Marshal.FreeHGlobal(ovPtr);
                if (pin.IsAllocated) pin.Free();
                if (evt != IntPtr.Zero) CloseHandle(evt);
                if (addedRef) handle.DangerousRelease();
            }
        }

        public static string FormatMac(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            StringBuilder hex = new StringBuilder(12);
            for (int i = 0; i < raw.Length; i++)
            {
                char ch = raw[i];
                if ((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F'))
                {
                    hex.Append(char.ToUpperInvariant(ch));
                }
            }
            if (hex.Length != 12) return hex.ToString();
            return string.Format("{0}:{1}:{2}:{3}:{4}:{5}",
                hex.ToString(0, 2),
                hex.ToString(2, 2),
                hex.ToString(4, 2),
                hex.ToString(6, 2),
                hex.ToString(8, 2),
                hex.ToString(10, 2));
        }

        public static string ReadHardwareMac(SafeFileHandle handle, int featureLen, string serialFallback)
        {
            byte[] feat09;
            if (GetFeatureReport(handle, 0x09, featureLen, out feat09) && feat09.Length >= 7)
            {
                bool allZero = true;
                for (int i = 1; i <= 6; i++)
                {
                    if (feat09[i] != 0)
                    {
                        allZero = false;
                        break;
                    }
                }
                if (!allZero)
                {
                    return string.Format("{0:X2}:{1:X2}:{2:X2}:{3:X2}:{4:X2}:{5:X2}",
                        feat09[6], feat09[5], feat09[4], feat09[3], feat09[2], feat09[1]);
                }
            }
            string formatted = FormatMac(serialFallback);
            return formatted;
        }

        public static string ReadFirmwareSummary(SafeFileHandle handle, int featureLen)
        {
            byte[] feat20;
            if (!GetFeatureReport(handle, 0x20, featureLen, out feat20) || feat20.Length < 46)
            {
                return "";
            }
            try
            {
                string buildDate = Encoding.ASCII.GetString(feat20, 1, 11).TrimEnd('\0', ' ');
                uint mainFw = BitConverter.ToUInt32(feat20, 28);
                ushort updateVer = BitConverter.ToUInt16(feat20, 44);
                return string.Format("FW 0x{0:X4} (Main 0x{1:X8}, {2})", updateVer, mainFw, buildDate);
            }
            catch
            {
                return "";
            }
        }

        public static List<string> EnumerateDualSensePaths()
        {
            List<string> paths = new List<string>();
            Guid hidGuid;
            HidD_GetHidGuid(out hidGuid);

            IntPtr infoSet = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (infoSet == IntPtr.Zero || infoSet == new IntPtr(-1))
            {
                return paths;
            }

            try
            {
                uint index = 0;
                while (true)
                {
                    SP_DEVICE_INTERFACE_DATA ifData = new SP_DEVICE_INTERFACE_DATA();
                    ifData.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                    if (!SetupDiEnumDeviceInterfaces(infoSet, IntPtr.Zero, ref hidGuid, index, ref ifData))
                    {
                        break;
                    }
                    index++;

                    int reqSize;
                    SetupDiGetDeviceInterfaceDetail(infoSet, ref ifData, IntPtr.Zero, 0, out reqSize, IntPtr.Zero);
                    if (reqSize <= 0) continue;

                    IntPtr detailBuf = Marshal.AllocHGlobal(reqSize);
                    try
                    {
                        Marshal.WriteInt32(detailBuf, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetail(infoSet, ref ifData, detailBuf, reqSize, out reqSize, IntPtr.Zero))
                        {
                            continue;
                        }

                        IntPtr strPtr = new IntPtr(detailBuf.ToInt64() + 4);
                        string path = Marshal.PtrToStringUni(strPtr);
                        if (string.IsNullOrEmpty(path)) continue;

                        if (path.IndexOf("054c", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (path.IndexOf("0ce6", StringComparison.OrdinalIgnoreCase) < 0 &&
                            path.IndexOf("0df2", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        paths.Add(path);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(detailBuf);
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(infoSet);
            }

            return paths;
        }

        public static DualSenseDeviceInfo ProbeDualSenseDevice(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;

            using (SafeFileHandle h = OpenHidDevice(path))
            {
                if (h == null || h.IsInvalid) return null;

                HIDD_ATTRIBUTES attrs = new HIDD_ATTRIBUTES();
                attrs.Size = Marshal.SizeOf(typeof(HIDD_ATTRIBUTES));
                if (!HidD_GetAttributes(h, ref attrs)) return null;

                if (attrs.VendorID != SONY_VID) return null;
                if (attrs.ProductID != DUALSENSE_PID && attrs.ProductID != DUALSENSE_EDGE_PID) return null;

                IntPtr ppData;
                if (!HidD_GetPreparsedData(h, out ppData)) return null;
                HIDP_CAPS caps;
                try
                {
                    HidP_GetCaps(ppData, out caps);
                }
                finally
                {
                    HidD_FreePreparsedData(ppData);
                }

                if (caps.UsagePage != 0x01 || caps.Usage != 0x05) return null;

                StringBuilder sb = new StringBuilder(128);
                HidD_GetSerialNumberString(h, sb, sb.Capacity);
                string serial = sb.ToString();

                bool isBt = (caps.InputReportByteLength == 78) ||
                            (path.IndexOf("00001124-0000-1000-8000-00805f9b34fb", StringComparison.OrdinalIgnoreCase) >= 0);

                string mac = FormatMac(serial);
                if (mac.Length != 17)
                {
                    mac = ReadHardwareMac(h, caps.FeatureReportByteLength, serial);
                }
                if (string.IsNullOrEmpty(mac)) return null;

                DualSenseDeviceInfo info = new DualSenseDeviceInfo();
                info.DevicePath = path;
                info.MacAddress = mac;
                info.SerialRaw = serial;
                info.ProductId = attrs.ProductID;
                info.IsBluetooth = isBt;
                info.IsEdge = (attrs.ProductID == DUALSENSE_EDGE_PID);
                info.InputReportByteLength = caps.InputReportByteLength;
                info.OutputReportByteLength = caps.OutputReportByteLength;
                info.FeatureReportByteLength = caps.FeatureReportByteLength;
                info.FirmwareSummary = "";
                return info;
            }
        }

        public static List<DualSenseDeviceInfo> EnumerateDualSenseDevices()
        {
            List<DualSenseDeviceInfo> list = new List<DualSenseDeviceInfo>();
            List<string> paths = EnumerateDualSensePaths();
            for (int i = 0; i < paths.Count; i++)
            {
                DualSenseDeviceInfo info = ProbeDualSenseDevice(paths[i]);
                if (info != null)
                {
                    list.Add(info);
                }
            }
            return list;
        }

        public static bool DisconnectBluetoothDevice(string macAddress)
        {
            string clean = FormatMac(macAddress).Replace(":", "");
            if (clean.Length != 12) return false;

            ulong btAddr = Convert.ToUInt64(clean, 16);

            BLUETOOTH_FIND_RADIO_PARAMS findParams = new BLUETOOTH_FIND_RADIO_PARAMS();
            findParams.dwSize = Marshal.SizeOf(typeof(BLUETOOTH_FIND_RADIO_PARAMS));

            IntPtr radioHandle;
            IntPtr hFind = BluetoothFindFirstRadio(ref findParams, out radioHandle);
            if (hFind == IntPtr.Zero) return false;

            bool disconnected = false;
            try
            {
                while (radioHandle != IntPtr.Zero)
                {
                    try
                    {
                        int bytesReturned;
                        if (DeviceIoControl(radioHandle, IOCTL_BTH_DISCONNECT_DEVICE, ref btAddr, 8, IntPtr.Zero, 0, out bytesReturned, IntPtr.Zero))
                        {
                            disconnected = true;
                        }
                    }
                    finally
                    {
                        CloseHandle(radioHandle);
                    }

                    if (disconnected) break;
                    if (!BluetoothFindNextRadio(hFind, out radioHandle))
                    {
                        radioHandle = IntPtr.Zero;
                    }
                }
            }
            finally
            {
                BluetoothFindRadioClose(hFind);
            }

            return disconnected;
        }
    }
}
