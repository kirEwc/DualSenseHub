using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DualSenseHub
{
    public static class RainbowEngine
    {
        public static readonly Color[] PaletteColors = new Color[]
        {
            Color.FromArgb(255, 0, 0),     // 0: Rojo
            Color.FromArgb(255, 95, 0),    // 1: Naranja
            Color.FromArgb(255, 225, 0),   // 2: Amarillo
            Color.FromArgb(0, 235, 40),    // 3: Verde
            Color.FromArgb(0, 220, 255),   // 4: Cian
            Color.FromArgb(0, 75, 255),    // 5: Azul
            Color.FromArgb(210, 0, 255),   // 6: Morado
            Color.FromArgb(255, 255, 255)  // 7: Blanco
        };

        public static readonly string[] PaletteNames = new string[]
        {
            "Rojo", "Naranja", "Amarillo", "Verde", "Cian", "Azul", "Morado", "Blanco"
        };

        public static string GetFirstEnabledColorName(byte mask)
        {
            byte m = mask == 0 ? (byte)0x7F : mask;
            for (int i = 0; i < PaletteNames.Length; i++)
            {
                if ((m & (1 << i)) != 0)
                {
                    return PaletteNames[i];
                }
            }
            return PaletteNames[0];
        }

        public static void HsvToRgb(double h, double s, double v, out byte r, out byte g, out byte b)
        {
            double hn = ((h % 360.0) + 360.0) % 360.0;
            double c = v * s;
            double x = c * (1.0 - Math.Abs((hn / 60.0) % 2.0 - 1.0));
            double m = v - c;
            double rr = 0, gg = 0, bb = 0;
            if (hn < 60) { rr = c; gg = x; bb = 0; }
            else if (hn < 120) { rr = x; gg = c; bb = 0; }
            else if (hn < 180) { rr = 0; gg = c; bb = x; }
            else if (hn < 240) { rr = 0; gg = x; bb = c; }
            else if (hn < 300) { rr = x; gg = 0; bb = c; }
            else { rr = c; gg = 0; bb = x; }

            r = (byte)Math.Round((rr + m) * 255.0);
            g = (byte)Math.Round((gg + m) * 255.0);
            b = (byte)Math.Round((bb + m) * 255.0);
        }

        public static void ComputeColor(ControllerProfile prof, double elapsedSeconds, double syncOriginSec, out byte r, out byte g, out byte b)
        {
            if (prof == null || !prof.RainbowSyncEnabled)
            {
                double hue = ((elapsedSeconds * 55.0) % 360.0 + 360.0) % 360.0;
                HsvToRgb(hue, 1.0, 1.0, out r, out g, out b);
                return;
            }

            double period = prof.RainbowCycleSeconds;
            if (double.IsNaN(period) || double.IsInfinity(period) || period < 1.0) period = 6.5;
            if (period > 30.0) period = 30.0;

            double dt = elapsedSeconds - syncOriginSec;
            double phaseNorm = (((dt / period) + (prof.RainbowPhaseOffsetDeg / 360.0)) % 1.0 + 1.0) % 1.0;
            if (prof.RainbowReverse)
            {
                phaseNorm = (1.0 - phaseNorm) % 1.0;
                if (phaseNorm < 0.0) phaseNorm += 1.0;
            }

            string style = prof.RainbowStyle ?? "Smooth";
            if (string.Equals(style, "PaletteFade", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(style, "PaletteStep", StringComparison.OrdinalIgnoreCase))
            {
                byte mask = prof.RainbowColorsMask == 0 ? (byte)0x7F : prof.RainbowColorsMask;
                List<Color> active = new List<Color>(8);
                for (int i = 0; i < PaletteColors.Length; i++)
                {
                    if ((mask & (1 << i)) != 0) active.Add(PaletteColors[i]);
                }
                if (active.Count == 0) active.Add(PaletteColors[0]);
                if (active.Count == 1)
                {
                    r = active[0].R;
                    g = active[0].G;
                    b = active[0].B;
                    return;
                }

                double pos = phaseNorm * active.Count;
                int idx = ((int)Math.Floor(pos)) % active.Count;
                if (idx < 0) idx += active.Count;

                if (string.Equals(style, "PaletteStep", StringComparison.OrdinalIgnoreCase))
                {
                    Color c = active[idx];
                    r = c.R; g = c.G; b = c.B;
                    return;
                }

                int next = (idx + 1) % active.Count;
                double frac = pos - Math.Floor(pos);
                Color c1 = active[idx];
                Color c2 = active[next];
                r = (byte)Math.Round(c1.R + (c2.R - c1.R) * frac);
                g = (byte)Math.Round(c1.G + (c2.G - c1.G) * frac);
                b = (byte)Math.Round(c1.B + (c2.B - c1.B) * frac);
                return;
            }

            HsvToRgb(phaseNorm * 360.0, 1.0, 1.0, out r, out g, out b);
        }
    }

    public sealed class ActiveController : IDisposable
    {
        private readonly object _ioLock = new object();
        private readonly object _telemetryLock = new object();
        private readonly object _stateLock = new object();
        private readonly object _vpadLock = new object();
        private SafeFileHandle _handle;
        private Thread _readerThread;
        private volatile bool _stopRequested;
        private volatile bool _isDead;
        private int _sequence;
        private DualSenseTelemetry _telemetry;
        private ControllerProfile _currentProfile;
        private byte _motorLeft;
        private byte _motorRight;
        private byte _lastSentR;
        private byte _lastSentG;
        private byte _lastSentB;
        private bool _hasSentColor;
        private bool _sentLightbarSetupOff;
        private VirtualGamepadSession _virtualPad;
        private byte _lastGameRumbleL;
        private byte _lastGameRumbleR;
        private double _rainbowSyncOriginSec;
        private double _lastSolidKeepAliveSec;
        private bool _firmwareQueried;
        private volatile bool _globalDisableGameRumble;

        public delegate bool HidHideSyncDelegate(bool allowUac, out string statusMessage, out bool needsAdmin);

        public DualSenseDeviceInfo Info { get; private set; }
        public string DeviceInstanceId { get; private set; }
        public string ParentInstanceId { get; private set; }
        public string ActiveEmulationMode { get; private set; }
        public string EmulationStatusMessage { get; private set; }
        public bool HidHideNeedsAdmin { get; private set; }
        public bool IsHiddenInHidHide { get; private set; }
        public bool ShouldHidePhysicalInHidHide { get; private set; }

        public bool IsAlive
        {
            get { return !_isDead && !_stopRequested && _handle != null && !_handle.IsInvalid && !_handle.IsClosed; }
        }

        public ActiveController(DualSenseDeviceInfo info)
        {
            Info = info;
            DeviceInstanceId = HidHideManager.DevicePathToInstanceId(info.DevicePath);
            ParentInstanceId = HidHideManager.GetParentInstanceId(DeviceInstanceId);
            ActiveEmulationMode = "Native";
            EmulationStatusMessage = "Modo Nativo PS5 activo.";
            _telemetry = new DualSenseTelemetry();
            _handle = NativeHid.OpenHidDevice(info.DevicePath);
            if (_handle == null || _handle.IsInvalid)
            {
                _isDead = true;
                return;
            }

            if (info.IsBluetooth)
            {
                byte[] dummy;
                NativeHid.GetFeatureReport(_handle, 0x05, info.FeatureReportByteLength, out dummy);
            }

            _readerThread = new Thread(ReadLoop);
            _readerThread.IsBackground = true;
            _readerThread.Name = "DSReader_" + info.MacAddress;
            _readerThread.Start();
        }

        public event Action<string> DeviceDisconnected;

        public DualSenseTelemetry GetTelemetrySnapshot()
        {
            lock (_telemetryLock)
            {
                DualSenseTelemetry copy = new DualSenseTelemetry();
                copy.TimestampUtc = _telemetry.TimestampUtc;
                copy.ReportId = _telemetry.ReportId;
                copy.LeftX = _telemetry.LeftX;
                copy.LeftY = _telemetry.LeftY;
                copy.RightX = _telemetry.RightX;
                copy.RightY = _telemetry.RightY;
                copy.L2 = _telemetry.L2;
                copy.R2 = _telemetry.R2;
                copy.ButtonsRaw = _telemetry.ButtonsRaw;
                copy.GyroX = _telemetry.GyroX;
                copy.GyroY = _telemetry.GyroY;
                copy.GyroZ = _telemetry.GyroZ;
                copy.AccelX = _telemetry.AccelX;
                copy.AccelY = _telemetry.AccelY;
                copy.AccelZ = _telemetry.AccelZ;
                copy.Touch0Active = _telemetry.Touch0Active;
                copy.Touch0X = _telemetry.Touch0X;
                copy.Touch0Y = _telemetry.Touch0Y;
                copy.Touch1Active = _telemetry.Touch1Active;
                copy.Touch1X = _telemetry.Touch1X;
                copy.Touch1Y = _telemetry.Touch1Y;
                copy.BatteryPercent = _telemetry.BatteryPercent;
                copy.ChargingState = _telemetry.ChargingState;
                copy.HeadphonesConnected = _telemetry.HeadphonesConnected;
                copy.MicConnected = _telemetry.MicConnected;
                return copy;
            }
        }

        public ControllerProfile GetCurrentProfileSnapshot()
        {
            lock (_stateLock)
            {
                return _currentProfile != null ? _currentProfile.Clone() : null;
            }
        }

        public void SetRumble(byte left, byte right)
        {
            ControllerProfile prof;
            byte r, g, b;
            lock (_stateLock)
            {
                _motorLeft = left;
                _motorRight = right;
                if (_currentProfile == null) return;
                prof = _currentProfile.Clone();
                if (string.Equals(prof.LightbarMode, "Solid", StringComparison.OrdinalIgnoreCase) || !_hasSentColor)
                {
                    r = prof.ColorR;
                    g = prof.ColorG;
                    b = prof.ColorB;
                }
                else
                {
                    r = _lastSentR;
                    g = _lastSentG;
                    b = _lastSentB;
                }
            }
            SendProfileInternal(prof, r, g, b, false);
        }

        public void ResetRainbowSyncOrigin(double currentClockSeconds)
        {
            lock (_stateLock)
            {
                _rainbowSyncOriginSec = currentClockSeconds;
            }
        }

        public double GetRainbowSyncOrigin()
        {
            lock (_stateLock)
            {
                return _rainbowSyncOriginSec;
            }
        }

        public Color GetLastSentColor()
        {
            lock (_stateLock)
            {
                return _hasSentColor ? Color.FromArgb(_lastSentR, _lastSentG, _lastSentB) : Color.FromArgb(0, 100, 255);
            }
        }

        public bool ApplyProfile(ControllerProfile profile, bool forceLightbarSetup)
        {
            if (profile == null) return false;
            ControllerProfile clone = profile.Clone();
            byte r = clone.ColorR;
            byte g = clone.ColorG;
            byte b = clone.ColorB;

            if (string.Equals(clone.LightbarMode, "Battery", StringComparison.OrdinalIgnoreCase))
            {
                ComputeBatteryColor(out r, out g, out b);
            }
            else if (string.Equals(clone.LightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase))
            {
                lock (_stateLock)
                {
                    if (_hasSentColor)
                    {
                        r = _lastSentR;
                        g = _lastSentG;
                        b = _lastSentB;
                    }
                }
            }

            lock (_stateLock)
            {
                _currentProfile = clone;
                if (_globalDisableGameRumble || clone.DisableGameRumble)
                {
                    _motorLeft = 0;
                    _motorRight = 0;
                    _lastGameRumbleL = 0;
                    _lastGameRumbleR = 0;
                }
            }
            return SendProfileInternal(clone, r, g, b, forceLightbarSetup);
        }

        private void ScheduleLightbarReinforce(ControllerProfile expectedProf)
        {
            if (expectedProf == null || !IsAlive) return;
            ControllerProfile copy = expectedProf.Clone();
            int[] delays = new int[] { 350, 550, 900 };
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    for (int i = 0; i < delays.Length; i++)
                    {
                        Thread.Sleep(delays[i]);
                        if (!IsAlive) return;
                        ControllerProfile current = GetCurrentProfileSnapshot();
                        if (current == null ||
                            current.ColorR != copy.ColorR ||
                            current.ColorG != copy.ColorG ||
                            current.ColorB != copy.ColorB ||
                            !string.Equals(current.LightbarMode, copy.LightbarMode, StringComparison.OrdinalIgnoreCase))
                        {
                            return;
                        }
                        ApplyProfile(copy, false);
                    }
                }
                catch
                {
                }
            });
        }

        public void UpdateHidHideState(bool isHidden, bool needsAdmin)
        {
            IsHiddenInHidHide = isHidden;
            HidHideNeedsAdmin = needsAdmin;
        }

        public void ApplyEmulationMode(ViGEmBusConnection vigemBus, string exePath, ControllerProfile prof, bool allowUac)
        {
            ApplyEmulationMode(vigemBus, exePath, prof, allowUac, null);
        }

        public void ApplyEmulationMode(ViGEmBusConnection vigemBus, string exePath, ControllerProfile prof, bool allowUac, HidHideSyncDelegate reconcileHidHide)
        {
            if (!IsAlive || prof == null) return;

            ControllerProfile syncedProf = prof.Clone();
            lock (_stateLock)
            {
                _currentProfile = syncedProf;
                if (_globalDisableGameRumble || syncedProf.DisableGameRumble)
                {
                    _motorLeft = 0;
                    _motorRight = 0;
                    _lastGameRumbleL = 0;
                    _lastGameRumbleR = 0;
                }
            }

            string mode = prof.EmulationMode;
            if (!string.Equals(mode, "DS4", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(mode, "Xbox360", StringComparison.OrdinalIgnoreCase))
            {
                mode = "Native";
            }

            ShouldHidePhysicalInHidHide = (!string.Equals(mode, "Native", StringComparison.OrdinalIgnoreCase) && !prof.DisableAutoHidHide);

            if (string.Equals(mode, "Native", StringComparison.OrdinalIgnoreCase))
            {
                UnplugVirtualPad();
                bool syncOk = true;
                string syncMsg = "";
                bool needsAdmin = false;
                if (reconcileHidHide != null)
                {
                    if (HidHideManager.IsInstalled)
                    {
                        syncOk = reconcileHidHide(allowUac, out syncMsg, out needsAdmin);
                    }
                    else
                    {
                        IsHiddenInHidHide = false;
                        HidHideNeedsAdmin = false;
                    }
                }
                else if (IsHiddenInHidHide)
                {
                    if (HidHideManager.UnhideController(DeviceInstanceId, allowUac, out syncMsg, out needsAdmin))
                    {
                        IsHiddenInHidHide = false;
                        HidHideNeedsAdmin = false;
                    }
                    else
                    {
                        syncOk = false;
                        HidHideNeedsAdmin = needsAdmin;
                    }
                }
                else
                {
                    HidHideNeedsAdmin = false;
                }
                ActiveEmulationMode = "Native";
                if (HidHideManager.IsInstalled && !syncOk && !string.IsNullOrEmpty(syncMsg))
                {
                    EmulationStatusMessage = "Modo Nativo PS5 · Aviso HidHide: " + syncMsg;
                }
                else
                {
                    EmulationStatusMessage = "Modo Nativo PS5 activo: los juegos compatibles ven tu DualSense real.";
                }
                ApplyProfile(syncedProf, false);
                ScheduleLightbarReinforce(syncedProf);
                return;
            }

            // Modos virtuales DS4 / Xbox360
            string hidStatus = "";
            if (!prof.DisableAutoHidHide)
            {
                if (HidHideManager.IsInstalled)
                {
                    string hidMsg;
                    bool needsAdmin;
                    bool hidOk;
                    if (reconcileHidHide != null)
                    {
                        hidOk = reconcileHidHide(allowUac, out hidMsg, out needsAdmin);
                    }
                    else
                    {
                        hidOk = HidHideManager.HideController(exePath, DeviceInstanceId, allowUac, out hidMsg, out needsAdmin);
                        IsHiddenInHidHide = hidOk;
                        HidHideNeedsAdmin = needsAdmin;
                    }
                    hidStatus = hidOk
                        ? "HidHide ocultó el mando físico (sin doble mando)."
                        : hidMsg;
                }
                else
                {
                    HidHideNeedsAdmin = false;
                    hidStatus = "HidHide no detectado (podría verse doble mando).";
                }
            }
            else
            {
                if (reconcileHidHide != null)
                {
                    string unhideMsg;
                    bool needsAdmin;
                    reconcileHidHide(allowUac, out unhideMsg, out needsAdmin);
                }
                else if (IsHiddenInHidHide)
                {
                    string unhideMsg;
                    bool needsAdmin;
                    if (HidHideManager.UnhideController(DeviceInstanceId, allowUac, out unhideMsg, out needsAdmin))
                    {
                        IsHiddenInHidHide = false;
                    }
                }
                HidHideNeedsAdmin = false;
                hidStatus = "HidHide automático desactivado.";
            }

            string busErr;
            if (!vigemBus.EnsureConnected(out busErr))
            {
                ActiveEmulationMode = "Native";
                EmulationStatusMessage = busErr;
                ApplyProfile(syncedProf, false);
                ScheduleLightbarReinforce(syncedProf);
                return;
            }

            VirtualGamepadType desiredType = string.Equals(mode, "DS4", StringComparison.OrdinalIgnoreCase)
                ? VirtualGamepadType.DualShock4Wired
                : VirtualGamepadType.Xbox360Wired;

            try
            {
                lock (_vpadLock)
                {
                    if (_virtualPad == null || _virtualPad.TargetType != desiredType)
                    {
                        if (_virtualPad != null)
                        {
                            _virtualPad.RumbleReceived -= OnVirtualGamepadRumble;
                            _virtualPad.Dispose();
                            _virtualPad = null;
                        }
                        _virtualPad = new VirtualGamepadSession(vigemBus, desiredType);
                        _virtualPad.RumbleReceived += OnVirtualGamepadRumble;
                    }
                }

                ActiveEmulationMode = desiredType == VirtualGamepadType.DualShock4Wired ? "DS4" : "Xbox360";
                string label = desiredType == VirtualGamepadType.DualShock4Wired ? "PlayStation (DS4)" : "Xbox 360";
                EmulationStatusMessage = string.Format("Emulando {0} · {1}", label, hidStatus);

                DualSenseTelemetry snap = GetTelemetrySnapshot();
                if (snap.TimestampUtc != DateTime.MinValue)
                {
                    lock (_vpadLock)
                    {
                        if (_virtualPad != null) _virtualPad.SubmitTelemetry(snap);
                    }
                }

                ApplyProfile(syncedProf, false);
                ScheduleLightbarReinforce(syncedProf);
            }
            catch (Exception ex)
            {
                EmulationStatusMessage = "Error al crear mando virtual: " + ex.Message;
            }
        }

        private void UnplugVirtualPad()
        {
            lock (_vpadLock)
            {
                if (_virtualPad != null)
                {
                    _virtualPad.RumbleReceived -= OnVirtualGamepadRumble;
                    _virtualPad.Dispose();
                    _virtualPad = null;
                }
            }
            if (_lastGameRumbleL != 0 || _lastGameRumbleR != 0)
            {
                _lastGameRumbleL = 0;
                _lastGameRumbleR = 0;
                SetRumble(0, 0);
            }
        }

        public void SetGlobalGameRumbleDisabled(bool disabled)
        {
            _globalDisableGameRumble = disabled;
            if (disabled)
            {
                bool hadRumble = false;
                lock (_stateLock)
                {
                    if (_motorLeft != 0 || _motorRight != 0 || _lastGameRumbleL != 0 || _lastGameRumbleR != 0)
                    {
                        hadRumble = true;
                    }
                    _motorLeft = 0;
                    _motorRight = 0;
                    _lastGameRumbleL = 0;
                    _lastGameRumbleR = 0;
                }
                if (hadRumble)
                {
                    SetRumble(0, 0);
                }
            }
        }

        private void OnVirtualGamepadRumble(byte largeMotor, byte smallMotor)
        {
            ControllerProfile prof = GetCurrentProfileSnapshot();
            if (_globalDisableGameRumble || (prof != null && prof.DisableGameRumble))
            {
                if (_lastGameRumbleL != 0 || _lastGameRumbleR != 0)
                {
                    _lastGameRumbleL = 0;
                    _lastGameRumbleR = 0;
                    SetRumble(0, 0);
                }
                return;
            }
            if (_lastGameRumbleL == largeMotor && _lastGameRumbleR == smallMotor) return;
            _lastGameRumbleL = largeMotor;
            _lastGameRumbleR = smallMotor;
            SetRumble(largeMotor, smallMotor);
        }

        public void TickDynamicEffect(double elapsedSeconds)
        {
            if (!IsAlive) return;
            ControllerProfile prof;
            double syncOrigin;
            bool isSolid = false;
            lock (_stateLock)
            {
                if (_currentProfile == null) return;
                if (string.Equals(_currentProfile.LightbarMode, "Solid", StringComparison.OrdinalIgnoreCase))
                {
                    if ((elapsedSeconds - _lastSolidKeepAliveSec) < 1.5)
                    {
                        return;
                    }
                    _lastSolidKeepAliveSec = elapsedSeconds;
                    isSolid = true;
                }
                prof = _currentProfile.Clone();
                syncOrigin = _rainbowSyncOriginSec;
            }

            if (isSolid)
            {
                SendProfileInternal(prof, prof.ColorR, prof.ColorG, prof.ColorB, false, true, 250);
                return;
            }

            byte r = prof.ColorR;
            byte g = prof.ColorG;
            byte b = prof.ColorB;

            if (string.Equals(prof.LightbarMode, "Breathing", StringComparison.OrdinalIgnoreCase))
            {
                double wave = 0.5 * (1.0 + Math.Sin(elapsedSeconds * 2.4));
                double factor = 0.08 + 0.92 * (wave * wave);
                r = (byte)Math.Round(prof.ColorR * factor);
                g = (byte)Math.Round(prof.ColorG * factor);
                b = (byte)Math.Round(prof.ColorB * factor);
            }
            else if (string.Equals(prof.LightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase))
            {
                RainbowEngine.ComputeColor(prof, elapsedSeconds, syncOrigin, out r, out g, out b);
            }
            else if (string.Equals(prof.LightbarMode, "Battery", StringComparison.OrdinalIgnoreCase))
            {
                ComputeBatteryColor(out r, out g, out b);
            }

            if (_hasSentColor && _lastSentR == r && _lastSentG == g && _lastSentB == b)
            {
                return;
            }
            SendProfileInternal(prof, r, g, b, false, true, 300);
        }

        private void ComputeBatteryColor(out byte r, out byte g, out byte b)
        {
            DualSenseTelemetry t = GetTelemetrySnapshot();
            if (t.ChargingState == 1)
            {
                r = 255; g = 140; b = 0;
                return;
            }
            int pct = t.BatteryPercent;
            if (pct < 0) { r = 0; g = 120; b = 255; }
            else if (pct >= 65) { r = 0; g = 220; b = 80; }
            else if (pct >= 30) { r = 255; g = 175; b = 0; }
            else { r = 255; g = 25; b = 25; }
        }

        private static void HsvToRgb(double h, double s, double v, out byte r, out byte g, out byte b)
        {
            double c = v * s;
            double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            double m = v - c;
            double rr = 0, gg = 0, bb = 0;
            if (h < 60) { rr = c; gg = x; bb = 0; }
            else if (h < 120) { rr = x; gg = c; bb = 0; }
            else if (h < 180) { rr = 0; gg = c; bb = x; }
            else if (h < 240) { rr = 0; gg = x; bb = c; }
            else if (h < 300) { rr = x; gg = 0; bb = c; }
            else { rr = c; gg = 0; bb = x; }

            r = (byte)Math.Round((rr + m) * 255.0);
            g = (byte)Math.Round((gg + m) * 255.0);
            b = (byte)Math.Round((bb + m) * 255.0);
        }

        private bool SendProfileInternal(ControllerProfile prof, byte r, byte g, byte b, bool forceLightbarSetup)
        {
            return SendProfileInternal(prof, r, g, b, forceLightbarSetup, false, 500);
        }

        private bool SendProfileInternal(ControllerProfile prof, byte r, byte g, byte b, bool forceLightbarSetup, bool skipIfBusy, int writeTimeoutMs)
        {
            if (!IsAlive) return false;

            byte rawR = r;
            byte rawG = g;
            byte rawB = b;
            byte outR = r;
            byte outG = g;
            byte outB = b;
            if (!prof.DisableLedCalibration)
            {
                DualSenseProtocol.ApplyLedCalibration(r, g, b, out outR, out outG, out outB);
            }

            DualSenseOutputState st = new DualSenseOutputState();
            st.LightbarR = outR;
            st.LightbarG = outG;
            st.LightbarB = outB;
            st.PlayerLedsMask = prof.PlayerLedsMask;
            st.PlayerLedBrightness = prof.PlayerLedBrightness;
            st.MuteLedMode = prof.MuteLedMode;
            st.ForceLightbarSetup = forceLightbarSetup;

            lock (_stateLock)
            {
                st.MotorLeft = _motorLeft;
                st.MotorRight = _motorRight;
            }

            if (prof.RightTrigger != null)
            {
                st.RightTrigger.Mode = prof.RightTrigger.Mode;
                st.RightTrigger.Param1 = prof.RightTrigger.Param1;
                st.RightTrigger.Param2 = prof.RightTrigger.Param2;
                st.RightTrigger.Param3 = prof.RightTrigger.Param3;
            }

            TriggerConfig leftSrc = prof.LinkTriggers ? prof.RightTrigger : prof.LeftTrigger;
            if (leftSrc != null)
            {
                st.LeftTrigger.Mode = leftSrc.Mode;
                st.LeftTrigger.Param1 = leftSrc.Param1;
                st.LeftTrigger.Param2 = leftSrc.Param2;
                st.LeftTrigger.Param3 = leftSrc.Param3;
            }

            bool lockTaken = false;
            try
            {
                if (skipIfBusy)
                {
                    Monitor.TryEnter(_ioLock, 0, ref lockTaken);
                }
                else
                {
                    Monitor.Enter(_ioLock, ref lockTaken);
                }
                if (!lockTaken) return false;
                if (!IsAlive) return false;

                if (!_sentLightbarSetupOff)
                {
                    byte[] setupPkt = DualSenseProtocol.BuildLightbarSetupOffPacket(Info.IsBluetooth, Info.OutputReportByteLength, ref _sequence);
                    int setupWritten;
                    int setupErr;
                    int setupTimeout = Math.Min(writeTimeoutMs, 400);
                    if (NativeHid.WriteOverlapped(_handle, setupPkt, setupTimeout, out setupWritten, out setupErr))
                    {
                        _sentLightbarSetupOff = true;
                        Thread.Sleep(30);
                    }
                }

                byte[] pkt = DualSenseProtocol.BuildOutputPacket(Info.IsBluetooth, Info.OutputReportByteLength, ref _sequence, st);
                int written;
                int err;
                bool ok = NativeHid.WriteOverlapped(_handle, pkt, writeTimeoutMs, out written, out err);
                if (!ok)
                {
                    if (err == 1167 || err == 31 || err == 6 || err == 2)
                    {
                        MarkDead();
                    }
                    return false;
                }
                _lastSentR = rawR;
                _lastSentG = rawG;
                _lastSentB = rawB;
                _hasSentColor = true;
                return true;
            }
            finally
            {
                if (lockTaken)
                {
                    Monitor.Exit(_ioLock);
                }
            }
        }

        private void ReadLoop()
        {
            byte[] buf = new byte[Math.Max(78, Info.InputReportByteLength)];
            int basic01Count = 0;
            bool retried05 = false;

            while (!_stopRequested && !_isDead)
            {
                int read;
                int err;
                bool ok = NativeHid.ReadOverlapped(_handle, buf, 250, out read, out err);
                if (!ok)
                {
                    if (err == 1460)
                    {
                        Thread.Sleep(20);
                        continue;
                    }
                    if (err == 1167 || err == 31 || err == 6 || err == 2 || err == 995)
                    {
                        MarkDead();
                        break;
                    }
                    Thread.Sleep(40);
                    continue;
                }

                if (read > 0)
                {
                    if (Info.IsBluetooth && buf[0] == 0x01)
                    {
                        basic01Count++;
                        if (basic01Count >= 8 && !retried05)
                        {
                            retried05 = true;
                            byte[] dummy;
                            NativeHid.GetFeatureReport(_handle, 0x05, Info.FeatureReportByteLength, out dummy);
                        }
                    }

                    DualSenseTelemetry parsed;
                    if (DualSenseProtocol.TryParseInputReport(buf, read, Info.IsBluetooth, out parsed))
                    {
                        if (!_firmwareQueried)
                        {
                            _firmwareQueried = true;
                            if (string.IsNullOrEmpty(Info.FirmwareSummary))
                            {
                                ThreadPool.QueueUserWorkItem(delegate
                                {
                                    try
                                    {
                                        if (IsAlive && string.IsNullOrEmpty(Info.FirmwareSummary))
                                        {
                                            string fw = NativeHid.ReadFirmwareSummary(_handle, Info.FeatureReportByteLength);
                                            if (!string.IsNullOrEmpty(fw))
                                            {
                                                Info.FirmwareSummary = fw;
                                            }
                                        }
                                    }
                                    catch
                                    {
                                    }
                                });
                            }
                        }

                        lock (_telemetryLock)
                        {
                            if (parsed.BatteryPercent < 0 && _telemetry.BatteryPercent >= 0)
                            {
                                parsed.BatteryPercent = _telemetry.BatteryPercent;
                                parsed.ChargingState = _telemetry.ChargingState;
                            }
                            _telemetry = parsed;
                        }

                        VirtualGamepadSession vpad;
                        lock (_vpadLock)
                        {
                            vpad = _virtualPad;
                        }
                        if (vpad != null)
                        {
                            try
                            {
                                vpad.SubmitTelemetry(parsed);
                            }
                            catch (ObjectDisposedException)
                            {
                            }
                        }
                    }
                }
            }
        }

        private void MarkDead()
        {
            if (_isDead) return;
            _isDead = true;
            Action<string> handler = DeviceDisconnected;
            if (handler != null)
            {
                try { handler(Info.MacAddress); } catch { }
            }
        }

        public void Dispose()
        {
            _stopRequested = true;
            UnplugVirtualPad();
            try
            {
                if (_handle != null && !_handle.IsInvalid && !_handle.IsClosed)
                {
                    _handle.Dispose();
                }
            }
            catch
            {
            }
            if (_readerThread != null && _readerThread.IsAlive && Thread.CurrentThread != _readerThread)
            {
                try { _readerThread.Join(600); } catch { }
            }
        }
    }

    public sealed class ControllerManager : IDisposable
    {
        private sealed class PendingProfileApply
        {
            public ControllerProfile Profile;
            public bool ForceSetup;
            public bool Busy;
        }

        private readonly ProfileStore _store;
        private readonly string _exePath;
        private readonly object _sync = new object();
        private readonly object _hidHideSyncLock = new object();
        private readonly Dictionary<string, ActiveController> _controllers = new Dictionary<string, ActiveController>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> _failedPathCooldown = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private readonly object _pendingApplyLock = new object();
        private readonly Dictionary<string, PendingProfileApply> _pendingApplies = new Dictionary<string, PendingProfileApply>(StringComparer.OrdinalIgnoreCase);
        private readonly ViGEmBusConnection _vigemBus = new ViGEmBusConnection();
        private readonly Stopwatch _effectClock = Stopwatch.StartNew();
        private readonly ManualResetEvent _effectsStopEvent = new ManualResetEvent(false);
        private readonly Thread _effectsThread;
        private int _scanInProgress;
        private volatile bool _rescanRequested;
        private volatile bool _disposed;
        private volatile bool _globalDisableGameRumble;

        public bool GlobalDisableGameRumble
        {
            get { return _globalDisableGameRumble; }
        }

        public double EffectClockSeconds
        {
            get { return _effectClock.Elapsed.TotalSeconds; }
        }

        public event Action ControllersChanged;

        public ControllerManager(ProfileStore store)
            : this(store, Assembly.GetExecutingAssembly().Location)
        {
        }

        public ControllerManager(ProfileStore store, string exePath)
        {
            _store = store;
            _exePath = exePath;
            _globalDisableGameRumble = (_store != null && _store.Config != null) ? _store.Config.GlobalDisableGameRumble : false;
            _effectsThread = new Thread(EffectsLoop);
            _effectsThread.IsBackground = true;
            _effectsThread.Name = "DSEffectsLoop";
            _effectsThread.Start();
        }

        private void EffectsLoop()
        {
            while (!_disposed)
            {
                try
                {
                    if (_effectsStopEvent.WaitOne(40)) break;
                    if (!_disposed)
                    {
                        TickEffects();
                    }
                }
                catch
                {
                }
            }
        }

        public void InvalidateFailedPaths()
        {
            lock (_sync)
            {
                _failedPathCooldown.Clear();
            }
        }

        public void ScanDevicesAsync(bool clearFailedCooldown)
        {
            if (_disposed) return;
            if (clearFailedCooldown)
            {
                InvalidateFailedPaths();
            }
            _rescanRequested = true;
            if (Interlocked.CompareExchange(ref _scanInProgress, 1, 0) != 0)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    while (_rescanRequested && !_disposed)
                    {
                        _rescanRequested = false;
                        ScanDevices();
                    }
                }
                catch
                {
                }
                finally
                {
                    Interlocked.Exchange(ref _scanInProgress, 0);
                    if (_rescanRequested && !_disposed)
                    {
                        ScanDevicesAsync(false);
                    }
                }
            });
        }

        public void ScanDevices()
        {
            if (_disposed) return;
            List<string> candidatePaths = NativeHid.EnumerateDualSensePaths();
            HashSet<string> presentPaths = new HashSet<string>(candidatePaths, StringComparer.OrdinalIgnoreCase);
            bool changed = false;
            List<ActiveController> toDispose = new List<ActiveController>();
            List<string> pathsToProbe = new List<string>();
            DateTime nowUtc = DateTime.UtcNow;

            lock (_sync)
            {
                List<string> toRemove = new List<string>();
                foreach (KeyValuePair<string, ActiveController> kv in _controllers)
                {
                    if (!kv.Value.IsAlive || !presentPaths.Contains(kv.Value.Info.DevicePath))
                    {
                        toRemove.Add(kv.Key);
                    }
                }

                for (int i = 0; i < toRemove.Count; i++)
                {
                    string mac = toRemove[i];
                    ActiveController old;
                    if (_controllers.TryGetValue(mac, out old))
                    {
                        _controllers.Remove(mac);
                        toDispose.Add(old);
                        changed = true;
                    }
                }

                HashSet<string> openPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, ActiveController> kv in _controllers)
                {
                    if (!string.IsNullOrEmpty(kv.Value.Info.DevicePath))
                    {
                        openPaths.Add(kv.Value.Info.DevicePath);
                    }
                }

                List<string> cooldownExpired = new List<string>();
                foreach (KeyValuePair<string, DateTime> kv in _failedPathCooldown)
                {
                    if (!presentPaths.Contains(kv.Key) || (nowUtc - kv.Value).TotalSeconds > 30.0)
                    {
                        cooldownExpired.Add(kv.Key);
                    }
                }
                for (int i = 0; i < cooldownExpired.Count; i++)
                {
                    _failedPathCooldown.Remove(cooldownExpired[i]);
                }

                for (int i = 0; i < candidatePaths.Count; i++)
                {
                    string path = candidatePaths[i];
                    if (openPaths.Contains(path) || _failedPathCooldown.ContainsKey(path))
                    {
                        continue;
                    }
                    pathsToProbe.Add(path);
                }
            }

            for (int i = 0; i < toDispose.Count; i++)
            {
                try { toDispose[i].Dispose(); } catch { }
            }

            List<ActiveController> newlyConnected = new List<ActiveController>();
            for (int i = 0; i < pathsToProbe.Count; i++)
            {
                if (_disposed) break;
                string path = pathsToProbe[i];
                DualSenseDeviceInfo dev = NativeHid.ProbeDualSenseDevice(path);
                if (dev == null)
                {
                    lock (_sync)
                    {
                        _failedPathCooldown[path] = DateTime.UtcNow;
                    }
                    continue;
                }

                bool alreadyTracked;
                lock (_sync)
                {
                    _failedPathCooldown.Remove(path);
                    alreadyTracked = _controllers.ContainsKey(dev.MacAddress);
                }
                if (alreadyTracked) continue;

                ActiveController ac = new ActiveController(dev);
                ac.SetGlobalGameRumbleDisabled(_globalDisableGameRumble);
                if (!ac.IsAlive)
                {
                    ac.Dispose();
                    lock (_sync)
                    {
                        _failedPathCooldown[path] = DateTime.UtcNow;
                    }
                    continue;
                }

                bool inserted = false;
                lock (_sync)
                {
                    if (!_disposed && !_controllers.ContainsKey(dev.MacAddress))
                    {
                        ac.DeviceDisconnected += OnActiveDeviceDisconnected;
                        _controllers[dev.MacAddress] = ac;
                        inserted = true;
                        changed = true;
                    }
                }

                if (inserted)
                {
                    newlyConnected.Add(ac);
                }
                else
                {
                    ac.Dispose();
                }
            }

            for (int i = 0; i < newlyConnected.Count; i++)
            {
                ActiveController ac = newlyConnected[i];
                ControllerProfile prof = _store.GetProfile(ac.Info.MacAddress);
                if (prof == null)
                {
                    prof = ControllerProfile.CreateDefaultForMac(ac.Info.MacAddress);
                    _store.UpsertProfile(prof);
                }

                if (prof.AutoApplyOnConnect)
                {
                    ac.ApplyProfile(prof, true);
                    ac.ApplyEmulationMode(_vigemBus, _exePath, prof, false, ReconcileAllHidHide);
                    ScheduleDelayedReapply(ac, prof);
                }
            }

            if (toDispose.Count > 0 && newlyConnected.Count == 0 && HidHideManager.IsInstalled)
            {
                string ignoreMsg;
                bool ignoreAdmin;
                ReconcileAllHidHide(false, out ignoreMsg, out ignoreAdmin);
            }

            if (changed)
            {
                RaiseControllersChanged();
            }
        }

        private bool ReconcileAllHidHide(bool allowUac, out string statusMessage, out bool needsAdmin)
        {
            statusMessage = "";
            needsAdmin = false;
            if (!HidHideManager.IsInstalled)
            {
                statusMessage = "HidHide no detectado (podría verse doble mando).";
                return false;
            }

            lock (_hidHideSyncLock)
            {
                List<ActiveController> active = GetConnectedControllers();
                List<HidHideControllerTarget> targets = new List<HidHideControllerTarget>();
                for (int i = 0; i < active.Count; i++)
                {
                    ActiveController ac = active[i];
                    HidHideControllerTarget t = new HidHideControllerTarget();
                    t.MacAddress = ac.Info.MacAddress;
                    t.HidInstanceId = ac.DeviceInstanceId;
                    t.ParentInstanceId = ac.ParentInstanceId;
                    t.ShouldHide = ac.ShouldHidePhysicalInHidHide;
                    targets.Add(t);
                }

                bool ok = HidHideManager.SyncControllers(_exePath, targets, allowUac, out statusMessage, out needsAdmin);
                for (int i = 0; i < active.Count; i++)
                {
                    active[i].UpdateHidHideState(ok && active[i].ShouldHidePhysicalInHidHide, needsAdmin);
                }
                return ok;
            }
        }

        private void ScheduleDelayedReapply(ActiveController ac, ControllerProfile prof)
        {
            ControllerProfile profCopy = prof.Clone();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Thread.Sleep(350);
                    if (!_disposed && ac.IsAlive)
                    {
                        ac.ApplyProfile(profCopy, true);
                    }
                }
                catch
                {
                }
            });
        }

        private void OnActiveDeviceDisconnected(string mac)
        {
            bool removed = false;
            lock (_sync)
            {
                ActiveController ac;
                if (_controllers.TryGetValue(mac, out ac))
                {
                    _controllers.Remove(mac);
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try { ac.Dispose(); } catch { }
                        try
                        {
                            if (!_disposed && HidHideManager.IsInstalled)
                            {
                                string msg;
                                bool adm;
                                ReconcileAllHidHide(false, out msg, out adm);
                            }
                        }
                        catch { }
                    });
                    removed = true;
                }
            }
            if (removed)
            {
                RaiseControllersChanged();
            }
        }

        private void RaiseControllersChanged()
        {
            Action handler = ControllersChanged;
            if (handler != null)
            {
                try { handler(); } catch { }
            }
        }

        public List<ActiveController> GetConnectedControllers()
        {
            lock (_sync)
            {
                return new List<ActiveController>(_controllers.Values);
            }
        }

        public ActiveController GetActive(string mac)
        {
            if (string.IsNullOrEmpty(mac)) return null;
            string norm = NativeHid.FormatMac(mac);
            lock (_sync)
            {
                ActiveController ac;
                if (_controllers.TryGetValue(norm, out ac) && ac.IsAlive)
                {
                    return ac;
                }
                return null;
            }
        }

        public bool ApplyProfile(string mac, ControllerProfile profile, bool forceLightbarSetup)
        {
            ActiveController ac = GetActive(mac);
            if (ac == null) return false;
            return ac.ApplyProfile(profile, forceLightbarSetup);
        }

        public void ApplyProfileAsync(string mac, ControllerProfile profile, bool forceLightbarSetup)
        {
            if (_disposed || string.IsNullOrEmpty(mac) || profile == null) return;
            string norm = NativeHid.FormatMac(mac);
            ControllerProfile clone = profile.Clone();
            bool shouldLaunch = false;

            lock (_pendingApplyLock)
            {
                PendingProfileApply entry;
                if (!_pendingApplies.TryGetValue(norm, out entry))
                {
                    entry = new PendingProfileApply();
                    _pendingApplies[norm] = entry;
                }
                entry.Profile = clone;
                if (forceLightbarSetup) entry.ForceSetup = true;
                if (!entry.Busy)
                {
                    entry.Busy = true;
                    shouldLaunch = true;
                }
            }

            if (shouldLaunch)
            {
                ThreadPool.QueueUserWorkItem(delegate { ProcessPendingApply(norm); });
            }
        }

        private void ProcessPendingApply(string normMac)
        {
            while (!_disposed)
            {
                ControllerProfile prof;
                bool force;
                lock (_pendingApplyLock)
                {
                    PendingProfileApply entry;
                    if (!_pendingApplies.TryGetValue(normMac, out entry) || entry.Profile == null)
                    {
                        if (entry != null) entry.Busy = false;
                        return;
                    }
                    prof = entry.Profile;
                    force = entry.ForceSetup;
                    entry.Profile = null;
                    entry.ForceSetup = false;
                }

                try
                {
                    ApplyProfile(normMac, prof, force);
                }
                catch
                {
                }
            }
        }

        public void ApplyEmulationMode(string mac, ControllerProfile profile, bool allowUac)
        {
            ActiveController ac = GetActive(mac);
            if (ac == null) return;
            ac.ApplyEmulationMode(_vigemBus, _exePath, profile, allowUac, ReconcileAllHidHide);
        }

        public void ApplyEmulationModeAsync(string mac, ControllerProfile profile, bool allowUac, Action onCompleted)
        {
            if (_disposed || string.IsNullOrEmpty(mac) || profile == null)
            {
                if (onCompleted != null) { try { onCompleted(); } catch { } }
                return;
            }
            ControllerProfile clone = profile.Clone();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ApplyEmulationMode(mac, clone, allowUac);
                }
                catch
                {
                }
                if (onCompleted != null && !_disposed)
                {
                    try { onCompleted(); } catch { }
                }
            });
        }

        public void SetRumble(string mac, byte left, byte right)
        {
            ActiveController ac = GetActive(mac);
            if (ac != null)
            {
                ac.SetRumble(left, right);
            }
        }

        public void SetRumbleAsync(string mac, byte left, byte right)
        {
            if (_disposed || string.IsNullOrEmpty(mac)) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { SetRumble(mac, left, right); } catch { }
            });
        }

        public void StopRumble(string mac)
        {
            SetRumble(mac, 0, 0);
        }

        public void StopRumbleAsync(string mac)
        {
            SetRumbleAsync(mac, 0, 0);
        }

        public void SetGlobalDisableGameRumbleAsync(bool disabled)
        {
            _globalDisableGameRumble = disabled;
            if (_disposed) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<ActiveController> active = GetConnectedControllers();
                    for (int i = 0; i < active.Count; i++)
                    {
                        active[i].SetGlobalGameRumbleDisabled(disabled);
                    }
                }
                catch
                {
                }
            });
        }

        public void ReapplyAllProfiles()
        {
            List<ActiveController> active = GetConnectedControllers();
            for (int i = 0; i < active.Count; i++)
            {
                ControllerProfile prof = _store.GetProfile(active[i].Info.MacAddress);
                if (prof != null)
                {
                    active[i].ApplyProfile(prof, true);
                    active[i].ApplyEmulationMode(_vigemBus, _exePath, prof, false, ReconcileAllHidHide);
                }
            }
        }

        public void ReapplyAllProfilesAsync(Action onCompleted)
        {
            if (_disposed) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ReapplyAllProfiles();
                }
                catch
                {
                }
                if (onCompleted != null && !_disposed)
                {
                    try { onCompleted(); } catch { }
                }
            });
        }

        public bool DisconnectBluetooth(string mac)
        {
            ActiveController ac = GetActive(mac);
            bool disconnected = NativeHid.DisconnectBluetoothDevice(mac);
            if (ac != null && disconnected)
            {
                OnActiveDeviceDisconnected(ac.Info.MacAddress);
            }
            return disconnected;
        }

        public void DisconnectBluetoothAsync(string mac, Action<bool> onCompleted)
        {
            if (_disposed || string.IsNullOrEmpty(mac))
            {
                if (onCompleted != null) { try { onCompleted(false); } catch { } }
                return;
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false;
                try { ok = DisconnectBluetooth(mac); } catch { }
                if (onCompleted != null && !_disposed)
                {
                    try { onCompleted(ok); } catch { }
                }
            });
        }

        public void ResetRainbowSyncOrigin(string mac)
        {
            double nowSec = _effectClock.Elapsed.TotalSeconds;
            ActiveController ac = GetActive(mac);
            if (ac != null)
            {
                ac.ResetRainbowSyncOrigin(nowSec);
                ac.TickDynamicEffect(nowSec);
            }
        }

        public void ResetRainbowSyncOriginAsync(string mac)
        {
            if (_disposed || string.IsNullOrEmpty(mac)) return;
            double nowSec = _effectClock.Elapsed.TotalSeconds;
            ActiveController ac = GetActive(mac);
            if (ac != null)
            {
                ac.ResetRainbowSyncOrigin(nowSec);
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        if (!_disposed && ac.IsAlive)
                        {
                            ac.TickDynamicEffect(nowSec);
                        }
                    }
                    catch
                    {
                    }
                });
            }
        }

        public void TickEffects()
        {
            if (_disposed) return;
            double elapsed = _effectClock.Elapsed.TotalSeconds;
            List<ActiveController> active = GetConnectedControllers();
            for (int i = 0; i < active.Count; i++)
            {
                active[i].TickDynamicEffect(elapsed);
            }
        }

        public void Dispose()
        {
            _disposed = true;
            try { _effectsStopEvent.Set(); } catch { }
            if (_effectsThread != null && _effectsThread.IsAlive && Thread.CurrentThread != _effectsThread)
            {
                try { _effectsThread.Join(400); } catch { }
            }
            try { _effectsStopEvent.Dispose(); } catch { }

            List<ActiveController> active;
            lock (_sync)
            {
                active = new List<ActiveController>(_controllers.Values);
                _controllers.Clear();
            }
            for (int i = 0; i < active.Count; i++)
            {
                try { active[i].Dispose(); } catch { }
            }
            _vigemBus.Dispose();
            HidHideManager.UnhideAllTracked(false);
        }
    }
}
