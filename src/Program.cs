using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace DualSenseHub
{
    public static class Program
    {
        private const string MutexName = "Local\\DualSenseHub_SingleInstance";
        private const string ShowEventName = "Local\\DualSenseHub_ShowWindow";

        [STAThread]
        public static int Main(string[] args)
        {
            SecurityGuard.HardenProcessStartup();
            NativeHid.SetProcessDPIAware();
            NativeHid.EnableDarkAppMode();

            bool selfTest = false;
            bool startMinimized = false;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--self-test", StringComparison.OrdinalIgnoreCase))
                    {
                        selfTest = true;
                    }
                    else if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                    }
                }
            }

            if (selfTest)
            {
                return RunSelfTest();
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle evt = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            evt.Set();
                        }
                    }
                    catch
                    {
                    }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    string msg = e != null && e.Exception != null ? e.Exception.Message : "Error inesperado";
                    SecurityGuard.LogSecurityEvent(ProfileStore.GetConfiguredDataDirectory(), "ThreadException: " + msg);
                    MessageBox.Show("Ocurrió un error en la operación:\n" + msg, AppVersion.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                };

                ProfileStore store = new ProfileStore();
                store.Load();

                string exePath = Assembly.GetExecutingAssembly().Location;
                using (ControllerManager manager = new ControllerManager(store, exePath))
                {
                    using (MainForm form = new MainForm(store, manager, exePath, startMinimized))
                    {
                        using (EventWaitHandle showEvt = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                        {
                            Thread waitThread = new Thread(delegate()
                            {
                                while (!form.IsDisposed)
                                {
                                    if (showEvt.WaitOne(500))
                                    {
                                        if (!form.IsDisposed && form.IsHandleCreated)
                                        {
                                            try
                                            {
                                                form.BeginInvoke(new Action(delegate { form.RestoreFromTray(); }));
                                            }
                                            catch
                                            {
                                            }
                                        }
                                    }
                                }
                            });
                            waitThread.IsBackground = true;
                            waitThread.Start();

                            Application.Run(form);
                        }
                    }
                }
            }

            return 0;
        }

        private static int RunSelfTest()
        {
            string tempDir = Path.GetTempPath();
            string testProfile = Path.Combine(tempDir, "dualsensehub_selftest.ds9profile");
            string testLog = Path.Combine(tempDir, "dualsensehub_selftest.log");
            StringBuilder log = new StringBuilder();

            try
            {
                if (!SecurityGuard.IsSafeFileNotReparsePoint(testProfile) || !SecurityGuard.IsSafeFileNotReparsePoint(testLog))
                {
                    return 98;
                }
                if (File.Exists(testProfile))
                {
                    File.SetAttributes(testProfile, FileAttributes.Normal);
                    File.Delete(testProfile);
                }
                if (File.Exists(testProfile + ".hmac")) File.Delete(testProfile + ".hmac");
                log.AppendLine("=== " + AppVersion.AppName + " Self-Test ===");
                log.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                // 1. Verificar HidHide y permisos
                log.AppendLine(string.Format("HidHide -> Installed={0}, IsAdmin={1}",
                    HidHideManager.IsInstalled, HidHideManager.IsRunningAsAdmin()));

                // 2. Verificar ViGEmBus (CheckVersion + Xbox360 + DS4)
                using (ViGEmBusConnection vigem = new ViGEmBusConnection())
                {
                    string busErr;
                    if (!vigem.EnsureConnected(out busErr))
                    {
                        log.AppendLine("ERROR ViGEmBus: " + busErr);
                        File.WriteAllText(testLog, log.ToString(), Encoding.UTF8);
                        return 5;
                    }
                    log.AppendLine("ViGEmBus CheckVersion OK");

                    DualSenseTelemetry neutral = new DualSenseTelemetry();
                    neutral.TimestampUtc = DateTime.UtcNow;

                    using (VirtualGamepadSession x360 = new VirtualGamepadSession(vigem, VirtualGamepadType.Xbox360Wired))
                    {
                        bool xOk = x360.SubmitTelemetry(neutral);
                        log.AppendLine(string.Format("ViGEm Xbox360 Plugin+Submit OK={0} (Serial={1})", xOk, x360.SerialNo));
                        if (!xOk)
                        {
                            File.WriteAllText(testLog, log.ToString(), Encoding.UTF8);
                            return 6;
                        }
                    }

                    using (VirtualGamepadSession ds4 = new VirtualGamepadSession(vigem, VirtualGamepadType.DualShock4Wired))
                    {
                        bool dOk = ds4.SubmitTelemetry(neutral);
                        log.AppendLine(string.Format("ViGEm DS4 Plugin+Submit OK={0} (Serial={1})", dOk, ds4.SerialNo));
                        if (!dOk)
                        {
                            File.WriteAllText(testLog, log.ToString(), Encoding.UTF8);
                            return 7;
                        }
                    }
                }

                // 3. Verificar Bluetooth Win32 Scan
                List<BtDiscoveredDevice> btDevs = BluetoothPairing.ScanDevices(false, 1);
                int btCtrlCount = 0;
                for (int i = 0; i < btDevs.Count; i++)
                {
                    if (btDevs[i].IsLikelyController) btCtrlCount++;
                }
                log.AppendLine(string.Format("Bluetooth Win32 Scan -> Total={0}, Mandos={1}", btDevs.Count, btCtrlCount));

                // 4. Verificar calibracion LED + Persistencia cifrada .ds9profile
                byte calR, calG, calB;
                DualSenseProtocol.ApplyLedCalibration(255, 0, 120, out calR, out calG, out calB);
                log.AppendLine(string.Format("Calibracion LED (255,0,120) -> ({0},{1},{2})", calR, calG, calB));

                ProfileStore store = new ProfileStore(testProfile);
                store.Load();

                ControllerProfile sampleProf = new ControllerProfile();
                sampleProf.MacAddress = "4C:B9:50:A4:27:FF";
                sampleProf.Name = "Mando SelfTest";
                sampleProf.EmulationMode = "DS4";
                sampleProf.ColorR = 255;
                sampleProf.ColorG = 0;
                sampleProf.ColorB = 120;
                sampleProf.PlayerLedsMask = 0x00;
                store.UpsertProfile(sampleProf);

                ProfileStore reloadedStore = new ProfileStore(testProfile);
                reloadedStore.Load();
                ControllerProfile reloadedSample = reloadedStore.GetProfile("4C:B9:50:A4:27:FF");
                if (reloadedSample == null || !string.Equals(reloadedSample.EmulationMode, "DS4", StringComparison.Ordinal))
                {
                    log.AppendLine("ERROR: Fallo la recarga del perfil cifrado.");
                    File.WriteAllText(testLog, log.ToString(), Encoding.UTF8);
                    return 3;
                }
                log.AppendLine("Persistencia cifrada OK -> Mode=" + reloadedSample.EmulationMode);

                // 5. Verificar mando HID conectado si esta encendido ahora mismo
                using (ControllerManager manager = new ControllerManager(store))
                {
                    manager.ScanDevices();
                    List<ActiveController> active = manager.GetConnectedControllers();
                    log.AppendLine("Mandos HID activos ahora: " + active.Count);
                    if (active.Count > 0)
                    {
                        ActiveController ctrl = active[0];
                        log.AppendLine("MAC: " + ctrl.Info.MacAddress + " | Conexion: " + (ctrl.Info.IsBluetooth ? "Bluetooth" : "USB"));
                        bool applied = manager.ApplyProfile(ctrl.Info.MacAddress, reloadedSample, true);
                        log.AppendLine("ApplyProfile OK=" + applied);

                        DualSenseTelemetry tel = null;
                        for (int i = 0; i < 20; i++)
                        {
                            Thread.Sleep(100);
                            DualSenseTelemetry snap = ctrl.GetTelemetrySnapshot();
                            tel = snap;
                            if (snap.BatteryPercent >= 0) break;
                        }
                        if (tel != null && tel.TimestampUtc != DateTime.MinValue)
                        {
                            log.AppendLine(string.Format("Telemetria -> ReportId=0x{0:X2}, Battery={1}%", tel.ReportId, tel.BatteryPercent));
                        }
                    }
                    log.AppendLine("SELF-TEST COMPLETADO OK");
                }

                File.WriteAllText(testLog, log.ToString(), Encoding.UTF8);
                return 0;
            }
            catch (Exception ex)
            {
                log.AppendLine("EXCEPCION: " + ex.ToString());
                try { File.WriteAllText(testLog, log.ToString(), Encoding.UTF8); } catch { }
                return 99;
            }
        }
    }
}
