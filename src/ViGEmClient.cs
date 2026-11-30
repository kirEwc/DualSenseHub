using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DualSenseHub
{
    public enum VirtualGamepadType : uint
    {
        Xbox360Wired = 0,
        DualShock4Wired = 2
    }

    public static class ViGEmNative
    {
        public static readonly Guid GUID_DEVINTERFACE_BUSENUM_VIGEM = new Guid("96E42B22-F5E9-42F8-B043-ED0F932F014F");
        public const uint VIGEM_COMMON_VERSION = 0x0001u;

        public const uint IOCTL_VIGEM_PLUGIN_TARGET = 0x002AA004u;
        public const uint IOCTL_VIGEM_UNPLUG_TARGET = 0x002AA008u;
        public const uint IOCTL_VIGEM_CHECK_VERSION = 0x002AA00Cu;
        public const uint IOCTL_VIGEM_WAIT_DEVICE_READY = 0x002AA010u;

        public const uint IOCTL_XUSB_REQUEST_NOTIFICATION = 0x002AE804u;
        public const uint IOCTL_XUSB_SUBMIT_REPORT = 0x002AA808u;
        public const uint IOCTL_DS4_SUBMIT_REPORT = 0x002AA80Cu;
        public const uint IOCTL_DS4_REQUEST_NOTIFICATION = 0x002AA810u;

        private const uint DIGCF_PRESENT = 0x00000002;
        private const uint DIGCF_DEVICEINTERFACE = 0x00000010;
        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint FILE_SHARE_READ = 0x00000001;
        private const uint FILE_SHARE_WRITE = 0x00000002;
        private const uint OPEN_EXISTING = 3;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;
        private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        private const uint WAIT_OBJECT_0 = 0x00000000;
        private const int ERROR_IO_PENDING = 997;

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct VIGEM_CHECK_VERSION
        {
            public uint Size;
            public uint Version;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct VIGEM_PLUGIN_TARGET
        {
            public uint Size;
            public uint SerialNo;
            public uint TargetType;
            public ushort VendorId;
            public ushort ProductId;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct VIGEM_UNPLUG_TARGET
        {
            public uint Size;
            public uint SerialNo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct VIGEM_WAIT_DEVICE_READY
        {
            public uint Size;
            public uint SerialNo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct XUSB_REPORT
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct XUSB_SUBMIT_REPORT
        {
            public uint Size;
            public uint SerialNo;
            public XUSB_REPORT Report;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct XUSB_REQUEST_NOTIFICATION
        {
            public uint Size;
            public uint SerialNo;
            public byte LargeMotor;
            public byte SmallMotor;
            public byte LedNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DS4_REPORT
        {
            public byte bThumbLX;
            public byte bThumbLY;
            public byte bThumbRX;
            public byte bThumbRY;
            public ushort wButtons;
            public byte bSpecial;
            public byte bTriggerL;
            public byte bTriggerR;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DS4_SUBMIT_REPORT
        {
            public uint Size;
            public uint SerialNo;
            public DS4_REPORT Report;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DS4_OUTPUT_REPORT
        {
            public byte SmallMotor;
            public byte LargeMotor;
            public byte Red;
            public byte Green;
            public byte Blue;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DS4_REQUEST_NOTIFICATION
        {
            public uint Size;
            public uint SerialNo;
            public DS4_OUTPUT_REPORT Report;
        }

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
        private static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            IntPtr lpInBuffer,
            int nInBufferSize,
            IntPtr lpOutBuffer,
            int nOutBufferSize,
            out int lpBytesReturned,
            IntPtr lpOverlapped);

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

        public static string FindViGEmBusPath()
        {
            Guid busGuid = GUID_DEVINTERFACE_BUSENUM_VIGEM;
            IntPtr infoSet = SetupDiGetClassDevs(ref busGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (infoSet == IntPtr.Zero || infoSet == new IntPtr(-1))
            {
                return null;
            }

            try
            {
                SP_DEVICE_INTERFACE_DATA ifData = new SP_DEVICE_INTERFACE_DATA();
                ifData.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                if (!SetupDiEnumDeviceInterfaces(infoSet, IntPtr.Zero, ref busGuid, 0, ref ifData))
                {
                    return null;
                }

                int reqSize;
                SetupDiGetDeviceInterfaceDetail(infoSet, ref ifData, IntPtr.Zero, 0, out reqSize, IntPtr.Zero);
                if (reqSize <= 0) return null;

                IntPtr detailBuf = Marshal.AllocHGlobal(reqSize);
                try
                {
                    Marshal.WriteInt32(detailBuf, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetail(infoSet, ref ifData, detailBuf, reqSize, out reqSize, IntPtr.Zero))
                    {
                        return null;
                    }
                    IntPtr strPtr = new IntPtr(detailBuf.ToInt64() + 4);
                    return Marshal.PtrToStringUni(strPtr);
                }
                finally
                {
                    Marshal.FreeHGlobal(detailBuf);
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(infoSet);
            }
        }

        public static bool IsViGEmAvailable()
        {
            return !string.IsNullOrEmpty(FindViGEmBusPath());
        }

        public static SafeFileHandle OpenBusHandle()
        {
            string path = FindViGEmBusPath();
            if (string.IsNullOrEmpty(path)) return null;
            return CreateFile(
                path,
                GENERIC_READ | GENERIC_WRITE,
                FILE_SHARE_READ | FILE_SHARE_WRITE,
                IntPtr.Zero,
                OPEN_EXISTING,
                FILE_ATTRIBUTE_NORMAL | FILE_FLAG_OVERLAPPED,
                IntPtr.Zero);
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

        public static bool IoControlStruct<TIn, TOut>(SafeFileHandle handle, uint ioctl, ref TIn input, ref TOut output, int timeoutMs, out int win32Error)
            where TIn : struct
            where TOut : struct
        {
            win32Error = 0;
            if (handle == null || handle.IsInvalid || handle.IsClosed)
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

            int inSize = Marshal.SizeOf(typeof(TIn));
            int outSize = Marshal.SizeOf(typeof(TOut));
            IntPtr inPtr = IntPtr.Zero;
            IntPtr outPtr = IntPtr.Zero;
            IntPtr ovPtr = IntPtr.Zero;
            IntPtr evt = IntPtr.Zero;

            try
            {
                evt = CreateEvent(IntPtr.Zero, true, false, null);
                if (evt == IntPtr.Zero)
                {
                    win32Error = Marshal.GetLastWin32Error();
                    return false;
                }

                inPtr = Marshal.AllocHGlobal(inSize);
                outPtr = Marshal.AllocHGlobal(outSize);
                ovPtr = AllocZeroedOverlapped(evt);

                Marshal.StructureToPtr(input, inPtr, false);
                Marshal.StructureToPtr(output, outPtr, false);

                int bytesReturned;
                bool ok = DeviceIoControl(handle, ioctl, inPtr, inSize, outPtr, outSize, out bytesReturned, ovPtr);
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
                        // Obligatorio drenar el IRP en el kernel antes de liberar inPtr/outPtr/ovPtr
                        if (GetOverlappedResult(handle, ovPtr, out bytesReturned, true))
                        {
                            output = (TOut)Marshal.PtrToStructure(outPtr, typeof(TOut));
                            return true;
                        }
                        int cancelErr = Marshal.GetLastWin32Error();
                        win32Error = (cancelErr == 995 || cancelErr == 0) ? 1460 : cancelErr;
                        return false;
                    }
                    if (!GetOverlappedResult(handle, ovPtr, out bytesReturned, true))
                    {
                        win32Error = Marshal.GetLastWin32Error();
                        return false;
                    }
                }

                output = (TOut)Marshal.PtrToStructure(outPtr, typeof(TOut));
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
                if (evt != IntPtr.Zero) CloseHandle(evt);
                if (inPtr != IntPtr.Zero) Marshal.FreeHGlobal(inPtr);
                if (outPtr != IntPtr.Zero) Marshal.FreeHGlobal(outPtr);
                if (addedRef) handle.DangerousRelease();
            }
        }

        public static bool IoControlInOnly<TIn>(SafeFileHandle handle, uint ioctl, ref TIn input, int timeoutMs, out int win32Error)
            where TIn : struct
        {
            win32Error = 0;
            if (handle == null || handle.IsInvalid || handle.IsClosed)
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

            int inSize = Marshal.SizeOf(typeof(TIn));
            IntPtr inPtr = IntPtr.Zero;
            IntPtr ovPtr = IntPtr.Zero;
            IntPtr evt = IntPtr.Zero;

            try
            {
                evt = CreateEvent(IntPtr.Zero, true, false, null);
                if (evt == IntPtr.Zero)
                {
                    win32Error = Marshal.GetLastWin32Error();
                    return false;
                }

                inPtr = Marshal.AllocHGlobal(inSize);
                ovPtr = AllocZeroedOverlapped(evt);
                Marshal.StructureToPtr(input, inPtr, false);

                int bytesReturned;
                bool ok = DeviceIoControl(handle, ioctl, inPtr, inSize, IntPtr.Zero, 0, out bytesReturned, ovPtr);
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
                        // Obligatorio drenar el IRP en el kernel antes de liberar inPtr/ovPtr
                        if (GetOverlappedResult(handle, ovPtr, out bytesReturned, true))
                        {
                            return true;
                        }
                        int cancelErr = Marshal.GetLastWin32Error();
                        win32Error = (cancelErr == 995 || cancelErr == 0) ? 1460 : cancelErr;
                        return false;
                    }
                    if (!GetOverlappedResult(handle, ovPtr, out bytesReturned, true))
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
                if (evt != IntPtr.Zero) CloseHandle(evt);
                if (inPtr != IntPtr.Zero) Marshal.FreeHGlobal(inPtr);
                if (addedRef) handle.DangerousRelease();
            }
        }
    }

    public sealed class ViGEmBusConnection : IDisposable
    {
        private readonly object _lock = new object();
        private SafeFileHandle _busHandle;
        private uint _nextSerial = 1;

        public bool IsConnected
        {
            get
            {
                lock (_lock)
                {
                    return _busHandle != null && !_busHandle.IsInvalid && !_busHandle.IsClosed;
                }
            }
        }

        public bool EnsureConnected(out string errorMessage)
        {
            errorMessage = "";
            lock (_lock)
            {
                if (_busHandle != null && !_busHandle.IsInvalid && !_busHandle.IsClosed)
                {
                    return true;
                }

                SafeFileHandle handle = ViGEmNative.OpenBusHandle();
                if (handle == null || handle.IsInvalid)
                {
                    errorMessage = "No se encontró el driver ViGEmBus activo en Windows.";
                    if (handle != null) handle.Dispose();
                    return false;
                }

                ViGEmNative.VIGEM_CHECK_VERSION ver = new ViGEmNative.VIGEM_CHECK_VERSION();
                ver.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.VIGEM_CHECK_VERSION));
                ver.Version = ViGEmNative.VIGEM_COMMON_VERSION;

                int err;
                if (!ViGEmNative.IoControlInOnly(handle, ViGEmNative.IOCTL_VIGEM_CHECK_VERSION, ref ver, 1500, out err))
                {
                    errorMessage = string.Format("ViGEmBus rechazó la verificación de versión (error {0}).", err);
                    handle.Dispose();
                    return false;
                }

                _busHandle = handle;
                return true;
            }
        }

        public SafeFileHandle GetHandle()
        {
            lock (_lock)
            {
                return _busHandle;
            }
        }

        public uint AllocateSerial()
        {
            lock (_lock)
            {
                uint s = _nextSerial;
                _nextSerial++;
                if (_nextSerial > 1000) _nextSerial = 1;
                return s;
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                if (_busHandle != null)
                {
                    _busHandle.Dispose();
                    _busHandle = null;
                }
            }
        }
    }

    public sealed class VirtualGamepadSession : IDisposable
    {
        private readonly ViGEmBusConnection _bus;
        private readonly VirtualGamepadType _targetType;
        private readonly uint _serialNo;
        private readonly object _submitLock = new object();
        private volatile bool _disposed;
        private Thread _notifyThread;

        public VirtualGamepadType TargetType
        {
            get { return _targetType; }
        }

        public uint SerialNo
        {
            get { return _serialNo; }
        }

        public event Action<byte, byte> RumbleReceived;

        public VirtualGamepadSession(ViGEmBusConnection bus, VirtualGamepadType targetType)
        {
            _bus = bus;
            _targetType = targetType;

            SafeFileHandle handle = _bus.GetHandle();
            if (handle == null || handle.IsInvalid)
            {
                throw new InvalidOperationException("ViGEmBus no conectado.");
            }

            int err = 0;
            bool plugged = false;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                _serialNo = bus.AllocateSerial();
                ViGEmNative.VIGEM_PLUGIN_TARGET plugin = new ViGEmNative.VIGEM_PLUGIN_TARGET();
                plugin.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.VIGEM_PLUGIN_TARGET));
                plugin.SerialNo = _serialNo;
                plugin.TargetType = (uint)targetType;

                if (ViGEmNative.IoControlInOnly(handle, ViGEmNative.IOCTL_VIGEM_PLUGIN_TARGET, ref plugin, 2500, out err))
                {
                    plugged = true;
                    break;
                }
                if (err != 87 && err != 183)
                {
                    break;
                }
            }
            if (!plugged)
            {
                throw new Win32Exception(err, "No se pudo conectar el mando virtual ViGEm (error " + err + ").");
            }

            ViGEmNative.VIGEM_WAIT_DEVICE_READY waitReady = new ViGEmNative.VIGEM_WAIT_DEVICE_READY();
            waitReady.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.VIGEM_WAIT_DEVICE_READY));
            waitReady.SerialNo = _serialNo;
            ViGEmNative.IoControlInOnly(handle, ViGEmNative.IOCTL_VIGEM_WAIT_DEVICE_READY, ref waitReady, 3000, out err);

            _notifyThread = new Thread(NotificationLoop);
            _notifyThread.IsBackground = true;
            _notifyThread.Name = "ViGEmNotify_" + _serialNo;
            _notifyThread.Start();
        }

        public bool SubmitTelemetry(DualSenseTelemetry t)
        {
            if (_disposed || t == null) return false;
            SafeFileHandle handle = _bus.GetHandle();
            if (handle == null || handle.IsInvalid || handle.IsClosed) return false;

            lock (_submitLock)
            {
                if (_disposed) return false;
                int err;
                if (_targetType == VirtualGamepadType.Xbox360Wired)
                {
                    ViGEmNative.XUSB_SUBMIT_REPORT rep = new ViGEmNative.XUSB_SUBMIT_REPORT();
                    rep.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.XUSB_SUBMIT_REPORT));
                    rep.SerialNo = _serialNo;
                    rep.Report = MapToXbox360(t);
                    return ViGEmNative.IoControlInOnly(handle, ViGEmNative.IOCTL_XUSB_SUBMIT_REPORT, ref rep, 500, out err);
                }
                else
                {
                    ViGEmNative.DS4_SUBMIT_REPORT rep = new ViGEmNative.DS4_SUBMIT_REPORT();
                    rep.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.DS4_SUBMIT_REPORT));
                    rep.SerialNo = _serialNo;
                    rep.Report = MapToDs4(t);
                    return ViGEmNative.IoControlInOnly(handle, ViGEmNative.IOCTL_DS4_SUBMIT_REPORT, ref rep, 500, out err);
                }
            }
        }

        private static short ByteToAxis(byte val, bool invertY)
        {
            int centered = val - 128; // -128..127
            int scaled = centered * 256;
            if (invertY)
            {
                scaled = -scaled;
            }
            if (scaled > 32767) scaled = 32767;
            if (scaled < -32768) scaled = -32768;
            return (short)scaled;
        }

        private static ViGEmNative.XUSB_REPORT MapToXbox360(DualSenseTelemetry t)
        {
            ViGEmNative.XUSB_REPORT r = new ViGEmNative.XUSB_REPORT();
            if (t.TimestampUtc == DateTime.MinValue)
            {
                return r;
            }

            uint b0 = t.ButtonsRaw & 0xFF;
            uint b1 = (t.ButtonsRaw >> 8) & 0xFF;
            uint b2 = (t.ButtonsRaw >> 16) & 0xFF;

            ushort btns = 0;
            uint dpad = b0 & 0x0F;
            if (dpad == 0 || dpad == 1 || dpad == 7) btns |= 0x0001; // Up
            if (dpad == 3 || dpad == 4 || dpad == 5) btns |= 0x0002; // Down
            if (dpad == 5 || dpad == 6 || dpad == 7) btns |= 0x0004; // Left
            if (dpad == 1 || dpad == 2 || dpad == 3) btns |= 0x0008; // Right

            if ((b0 & 0x10) != 0) btns |= 0x4000; // Square -> X
            if ((b0 & 0x20) != 0) btns |= 0x1000; // Cross -> A
            if ((b0 & 0x40) != 0) btns |= 0x2000; // Circle -> B
            if ((b0 & 0x80) != 0) btns |= 0x8000; // Triangle -> Y

            if ((b1 & 0x01) != 0) btns |= 0x0100; // L1 -> LB
            if ((b1 & 0x02) != 0) btns |= 0x0200; // R1 -> RB
            if ((b1 & 0x10) != 0) btns |= 0x0020; // Create -> Back
            if ((b1 & 0x20) != 0) btns |= 0x0010; // Options -> Start
            if ((b1 & 0x40) != 0) btns |= 0x0040; // L3
            if ((b1 & 0x80) != 0) btns |= 0x0080; // R3

            if ((b2 & 0x01) != 0) btns |= 0x0400; // PS -> Guide

            r.wButtons = btns;
            r.bLeftTrigger = t.L2;
            r.bRightTrigger = t.R2;
            r.sThumbLX = ByteToAxis(t.LeftX, false);
            r.sThumbLY = ByteToAxis(t.LeftY, true);
            r.sThumbRX = ByteToAxis(t.RightX, false);
            r.sThumbRY = ByteToAxis(t.RightY, true);
            return r;
        }

        private static ViGEmNative.DS4_REPORT MapToDs4(DualSenseTelemetry t)
        {
            ViGEmNative.DS4_REPORT r = new ViGEmNative.DS4_REPORT();
            if (t.TimestampUtc == DateTime.MinValue)
            {
                r.bThumbLX = 128;
                r.bThumbLY = 128;
                r.bThumbRX = 128;
                r.bThumbRY = 128;
                r.wButtons = 0x0008; // DPad None
                return r;
            }

            r.bThumbLX = t.LeftX;
            r.bThumbLY = t.LeftY;
            r.bThumbRX = t.RightX;
            r.bThumbRY = t.RightY;
            r.wButtons = (ushort)(t.ButtonsRaw & 0xFFFF);
            r.bSpecial = (byte)((t.ButtonsRaw >> 16) & 0x03); // PS + Touchpad click
            r.bTriggerL = t.L2;
            r.bTriggerR = t.R2;
            return r;
        }

        private void NotificationLoop()
        {
            while (!_disposed)
            {
                try
                {
                    SafeFileHandle handle = _bus.GetHandle();
                    if (handle == null || handle.IsInvalid || handle.IsClosed)
                    {
                        break;
                    }

                    int err;
                    if (_targetType == VirtualGamepadType.Xbox360Wired)
                    {
                        ViGEmNative.XUSB_REQUEST_NOTIFICATION req = new ViGEmNative.XUSB_REQUEST_NOTIFICATION();
                        req.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.XUSB_REQUEST_NOTIFICATION));
                        req.SerialNo = _serialNo;

                        ViGEmNative.XUSB_REQUEST_NOTIFICATION resp = req;
                        if (ViGEmNative.IoControlStruct(handle, ViGEmNative.IOCTL_XUSB_REQUEST_NOTIFICATION, ref req, ref resp, 500, out err))
                        {
                            Action<byte, byte> handler = RumbleReceived;
                            if (handler != null)
                            {
                                try { handler(resp.LargeMotor, resp.SmallMotor); } catch { }
                            }
                        }
                        else if (err != 1460 && err != 995)
                        {
                            Thread.Sleep(50);
                        }
                    }
                    else
                    {
                        ViGEmNative.DS4_REQUEST_NOTIFICATION req = new ViGEmNative.DS4_REQUEST_NOTIFICATION();
                        req.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.DS4_REQUEST_NOTIFICATION));
                        req.SerialNo = _serialNo;

                        ViGEmNative.DS4_REQUEST_NOTIFICATION resp = req;
                        if (ViGEmNative.IoControlStruct(handle, ViGEmNative.IOCTL_DS4_REQUEST_NOTIFICATION, ref req, ref resp, 500, out err))
                        {
                            Action<byte, byte> handler = RumbleReceived;
                            if (handler != null)
                            {
                                try { handler(resp.Report.LargeMotor, resp.Report.SmallMotor); } catch { }
                            }
                        }
                        else if (err != 1460 && err != 995)
                        {
                            Thread.Sleep(50);
                        }
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    if (_disposed) break;
                    Thread.Sleep(50);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_notifyThread != null && _notifyThread.IsAlive && Thread.CurrentThread != _notifyThread)
            {
                try { _notifyThread.Join(1200); } catch { }
            }

            try
            {
                SafeFileHandle handle = _bus.GetHandle();
                if (handle != null && !handle.IsInvalid && !handle.IsClosed)
                {
                    ViGEmNative.VIGEM_UNPLUG_TARGET unplug = new ViGEmNative.VIGEM_UNPLUG_TARGET();
                    unplug.Size = (uint)Marshal.SizeOf(typeof(ViGEmNative.VIGEM_UNPLUG_TARGET));
                    unplug.SerialNo = _serialNo;
                    int err;
                    ViGEmNative.IoControlInOnly(handle, ViGEmNative.IOCTL_VIGEM_UNPLUG_TARGET, ref unplug, 1000, out err);
                }
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
