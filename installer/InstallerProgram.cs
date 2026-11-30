using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DualSenseHub
{
    public static class InstallerProgram
    {
        [DllImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        public static int Main(string[] args)
        {
            InstallerLogic.HardenInstallerStartup();
            SetProcessDPIAware();
            InstallerLogic.EnableDarkAppMode();

            bool uninstall = false;
            bool silentInstall = false;
            bool launchAfter = true;
            bool createDesktop = true;
            string installDir = "";
            string dataDir = "";

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase))
                    {
                        uninstall = true;
                    }
                    else if (string.Equals(a, "--silent-install", StringComparison.OrdinalIgnoreCase))
                    {
                        silentInstall = true;
                    }
                    else if (string.Equals(a, "--no-launch", StringComparison.OrdinalIgnoreCase))
                    {
                        launchAfter = false;
                    }
                    else if (string.Equals(a, "--no-desktop", StringComparison.OrdinalIgnoreCase))
                    {
                        createDesktop = false;
                    }
                    else if (string.Equals(a, "--install-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        installDir = args[++i];
                    }
                    else if (string.Equals(a, "--data-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        dataDir = args[++i];
                    }
                }
            }

            if (silentInstall)
            {
                if (string.IsNullOrEmpty(installDir))
                {
                    string prevInst = InstallerLogic.GetExistingInstallDir();
                    installDir = !string.IsNullOrEmpty(prevInst) ? prevInst : InstallerLogic.GetDefaultInstallDir();
                }
                if (string.IsNullOrEmpty(dataDir))
                {
                    string prevData = InstallerLogic.GetExistingDataDir();
                    dataDir = !string.IsNullOrEmpty(prevData) ? prevData : InstallerLogic.GetDefaultDataDir();
                }

                string summary;
                bool ok = InstallerLogic.InstallOrUpgrade(installDir, dataDir, true, createDesktop, out summary);
                string logPath = Path.Combine(Path.GetTempPath(), "dualsensehub_install.log");
                File.WriteAllText(logPath,
                    string.Format("OK={0}\r\nInstallDir={1}\r\nDataDir={2}\r\nSummary={3}\r\n",
                        ok, installDir, dataDir, summary),
                    Encoding.UTF8);

                if (ok && launchAfter)
                {
                    try
                    {
                        string exe = Path.Combine(installDir, AppVersion.ExeFileName);
                        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = installDir, UseShellExecute = true });
                    }
                    catch
                    {
                    }
                }
                return ok ? 0 : 1;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (InstallerForm form = new InstallerForm(uninstall))
            {
                Application.Run(form);
            }
            return 0;
        }
    }
}
