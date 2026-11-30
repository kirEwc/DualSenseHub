using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace DualSenseHub
{
    public sealed class InstallerForm : Form
    {
        private readonly bool _uninstallMode;
        private Icon _appIcon;
        private Image _logoImg;

        private RoundedTextBox _txtInstallDir;
        private RoundedTextBox _txtDataDir;
        private Label _lblDataDetected;
        private ModernToggle _chkStartMenu;
        private ModernToggle _chkDesktop;
        private ModernToggle _chkLaunchAfter;
        private ModernToggle _chkKeepUserData;
        private Label _lblResult;
        private ModernButton _btnPrimary;

        public InstallerForm(bool uninstallMode)
        {
            _uninstallMode = uninstallMode;
            InitializeUi();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            InstallerLogic.EnableDarkTitleBar(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_txtInstallDir != null)
            {
                _txtInstallDir.InnerTextBox.SelectionStart = 0;
                _txtInstallDir.InnerTextBox.SelectionLength = 0;
            }
            if (_btnPrimary != null)
            {
                _btnPrimary.Focus();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_appIcon != null) { _appIcon.Dispose(); _appIcon = null; }
                if (_logoImg != null) { _logoImg.Dispose(); _logoImg = null; }
            }
            base.Dispose(disposing);
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = _uninstallMode
                ? ("Desinstalar " + AppVersion.AppName + " v" + AppVersion.Version)
                : ("Instalador de " + AppVersion.AppName + " v" + AppVersion.Version);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = UiTheme.BgCanvas;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            _appIcon = AppAssets.LoadAppIcon();
            _logoImg = AppAssets.LoadAppLogoImage();
            Icon = _appIcon;

            if (_uninstallMode)
            {
                BuildUninstallUi();
            }
            else
            {
                BuildInstallUi();
            }
        }

        private void BuildHeaderWithLogo(string title, string subtitle)
        {
            Panel logoBox = new Panel();
            logoBox.Location = new Point(20, 16);
            logoBox.Size = new Size(42, 42);
            logoBox.BackColor = UiTheme.BgCanvas;
            logoBox.Paint += delegate(object sender, PaintEventArgs e)
            {
                if (_logoImg == null) return;
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                RectangleF r = new RectangleF(0.5f, 0.5f, 40f, 40f);
                GraphicsState saved = g.Save();
                using (GraphicsPath clip = UiGfx.CreateRoundedRect(r, 9f))
                {
                    g.SetClip(clip);
                    g.DrawImage(_logoImg, r);
                }
                g.Restore(saved);
                using (Pen border = new Pen(UiTheme.BorderStrong, 1f))
                {
                    UiGfx.DrawRoundedRect(g, border, r, 9f);
                }
            };
            Controls.Add(logoBox);

            Label lblHeader = new Label();
            lblHeader.Text = title;
            lblHeader.Font = new Font("Segoe UI", 12.2f, FontStyle.Bold);
            lblHeader.ForeColor = UiTheme.TextPrimary;
            lblHeader.Location = new Point(72, 15);
            lblHeader.Size = new Size(470, 26);
            Controls.Add(lblHeader);

            Label lblSub = new Label();
            lblSub.Text = subtitle;
            lblSub.ForeColor = UiTheme.TextSecondary;
            lblSub.Font = new Font("Segoe UI", 8.8f);
            lblSub.Location = new Point(72, 42);
            lblSub.Size = new Size(470, 20);
            Controls.Add(lblSub);
        }

        private void BuildInstallUi()
        {
            Size = new Size(578, 514);

            string existingInstall = InstallerLogic.GetExistingInstallDir();
            string existingVersion = InstallerLogic.GetExistingVersion();
            string existingData = InstallerLogic.GetExistingDataDir();

            string defaultInstall = InstallerLogic.GetDefaultInstallDir();
            if (!string.IsNullOrEmpty(existingInstall) &&
                !string.Equals(existingInstall.TrimEnd('\\'), InstallerLogic.GetLegacyInstallDir().TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                defaultInstall = existingInstall;
            }
            string defaultData = !string.IsNullOrEmpty(existingData) ? existingData : InstallerLogic.GetDefaultDataDir();
            bool isUpgrade = !string.IsNullOrEmpty(existingVersion);

            string headTitle = isUpgrade
                ? string.Format("Actualizar {0} (v{1} → v{2})", AppVersion.AppName, existingVersion, AppVersion.Version)
                : string.Format("Instalar {0} v{1}", AppVersion.AppName, AppVersion.Version);
            string headSub = isUpgrade
                ? "Se conservarán intactos todos tus mandos, colores y perfiles guardados."
                : "Configura dónde instalar la app y dónde guardar tus perfiles permanentemente.";

            BuildHeaderWithLogo(headTitle, headSub);

            // Tarjeta 1: Rutas
            RoundedCard cardPaths = new RoundedCard();
            cardPaths.Location = new Point(20, 74);
            cardPaths.Size = new Size(522, 198);
            Controls.Add(cardPaths);

            Label lblInst = new Label();
            lblInst.Text = "Carpeta del programa:";
            lblInst.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblInst.ForeColor = UiTheme.TextPrimary;
            lblInst.Location = new Point(16, 14);
            lblInst.Size = new Size(320, 20);
            cardPaths.Controls.Add(lblInst);

            _txtInstallDir = new RoundedTextBox();
            _txtInstallDir.Location = new Point(16, 38);
            _txtInstallDir.Size = new Size(392, 34);
            _txtInstallDir.InnerTextBox.Font = new Font("Segoe UI", 9.2f);
            _txtInstallDir.Padding = new Padding(10, 8, 10, 4);
            _txtInstallDir.TextValue = defaultInstall;
            cardPaths.Controls.Add(_txtInstallDir);

            ModernButton btnBrowseInst = new ModernButton();
            btnBrowseInst.Text = "Examinar...";
            btnBrowseInst.Variant = ModernButtonVariant.Secondary;
            btnBrowseInst.Location = new Point(416, 38);
            btnBrowseInst.Size = new Size(90, 34);
            btnBrowseInst.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _txtInstallDir.TextValue;
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtInstallDir.TextValue = fbd.SelectedPath;
                    }
                }
            };
            cardPaths.Controls.Add(btnBrowseInst);

            Label lblData = new Label();
            lblData.Text = "Carpeta donde guardar perfiles y ajustes (se respeta al actualizar):";
            lblData.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblData.ForeColor = UiTheme.TextPrimary;
            lblData.Location = new Point(16, 84);
            lblData.Size = new Size(490, 20);
            cardPaths.Controls.Add(lblData);

            _txtDataDir = new RoundedTextBox();
            _txtDataDir.Location = new Point(16, 108);
            _txtDataDir.Size = new Size(392, 34);
            _txtDataDir.InnerTextBox.Font = new Font("Segoe UI", 9.2f);
            _txtDataDir.Padding = new Padding(10, 8, 10, 4);
            _txtDataDir.TextValue = defaultData;
            _txtDataDir.ValueTextChanged += delegate { UpdateDataDetectedLabel(); };
            cardPaths.Controls.Add(_txtDataDir);

            ModernButton btnBrowseData = new ModernButton();
            btnBrowseData.Text = "Examinar...";
            btnBrowseData.Variant = ModernButtonVariant.Secondary;
            btnBrowseData.Location = new Point(416, 108);
            btnBrowseData.Size = new Size(90, 34);
            btnBrowseData.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _txtDataDir.TextValue;
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtDataDir.TextValue = fbd.SelectedPath;
                    }
                }
            };
            cardPaths.Controls.Add(btnBrowseData);

            _lblDataDetected = new Label();
            _lblDataDetected.Font = new Font("Segoe UI", 8.5f);
            _lblDataDetected.Location = new Point(16, 148);
            _lblDataDetected.Size = new Size(490, 36);
            cardPaths.Controls.Add(_lblDataDetected);
            UpdateDataDetectedLabel();

            // Tarjeta 2: Opciones
            RoundedCard cardOpts = new RoundedCard();
            cardOpts.Location = new Point(20, 284);
            cardOpts.Size = new Size(522, 92);
            Controls.Add(cardOpts);

            _chkStartMenu = new ModernToggle();
            _chkStartMenu.Text = "Acceso directo en Menú Inicio";
            _chkStartMenu.Checked = true;
            _chkStartMenu.Location = new Point(16, 14);
            _chkStartMenu.Size = new Size(248, 28);
            cardOpts.Controls.Add(_chkStartMenu);

            _chkDesktop = new ModernToggle();
            _chkDesktop.Text = "Acceso directo en Escritorio";
            _chkDesktop.Checked = true;
            _chkDesktop.Location = new Point(272, 14);
            _chkDesktop.Size = new Size(236, 28);
            cardOpts.Controls.Add(_chkDesktop);

            _chkLaunchAfter = new ModernToggle();
            _chkLaunchAfter.Text = "Abrir " + AppVersion.AppName + " al finalizar";
            _chkLaunchAfter.Checked = true;
            _chkLaunchAfter.Location = new Point(16, 50);
            _chkLaunchAfter.Size = new Size(460, 28);
            cardOpts.Controls.Add(_chkLaunchAfter);

            _lblResult = new Label();
            _lblResult.Text = "";
            _lblResult.ForeColor = UiTheme.TextSecondary;
            _lblResult.Font = new Font("Segoe UI", 8.8f);
            _lblResult.Location = new Point(20, 386);
            _lblResult.Size = new Size(522, 22);
            Controls.Add(_lblResult);

            _btnPrimary = new ModernButton();
            _btnPrimary.Text = isUpgrade ? "Actualizar ahora" : "Instalar";
            _btnPrimary.Variant = ModernButtonVariant.Primary;
            _btnPrimary.Location = new Point(308, 416);
            _btnPrimary.Size = new Size(140, 36);
            _btnPrimary.Click += OnInstallClick;
            Controls.Add(_btnPrimary);

            ModernButton btnCancel = new ModernButton();
            btnCancel.Text = "Cancelar";
            btnCancel.Variant = ModernButtonVariant.Secondary;
            btnCancel.Location = new Point(456, 416);
            btnCancel.Size = new Size(86, 36);
            btnCancel.Click += delegate { Close(); };
            Controls.Add(btnCancel);
        }

        private void BuildUninstallUi()
        {
            Size = new Size(506, 286);
            BuildHeaderWithLogo("Desinstalar " + AppVersion.AppName, "Elimina el programa instalado manteniendo o borrando tus perfiles.");

            string dataDir = InstallerLogic.GetExistingDataDir();
            if (string.IsNullOrEmpty(dataDir)) dataDir = InstallerLogic.GetDefaultDataDir();

            RoundedCard card = new RoundedCard();
            card.Location = new Point(20, 74);
            card.Size = new Size(450, 98);
            Controls.Add(card);

            _chkKeepUserData = new ModernToggle();
            _chkKeepUserData.Text = "Conservar mis perfiles y ajustes guardados";
            _chkKeepUserData.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            _chkKeepUserData.Checked = true;
            _chkKeepUserData.Location = new Point(16, 16);
            _chkKeepUserData.Size = new Size(416, 28);
            card.Controls.Add(_chkKeepUserData);

            Label lblNote = new Label();
            lblNote.Text = "Carpeta de datos: " + dataDir;
            lblNote.ForeColor = UiTheme.TextSecondary;
            lblNote.Font = new Font("Segoe UI", 8.3f);
            lblNote.Location = new Point(16, 52);
            lblNote.Size = new Size(418, 34);
            card.Controls.Add(lblNote);

            _lblResult = new Label();
            _lblResult.Text = "";
            _lblResult.ForeColor = UiTheme.TextSecondary;
            _lblResult.Location = new Point(20, 180);
            _lblResult.Size = new Size(450, 20);
            Controls.Add(_lblResult);

            _btnPrimary = new ModernButton();
            _btnPrimary.Text = "Desinstalar";
            _btnPrimary.Variant = ModernButtonVariant.Danger;
            _btnPrimary.Location = new Point(252, 204);
            _btnPrimary.Size = new Size(122, 36);
            _btnPrimary.Click += OnUninstallClick;
            Controls.Add(_btnPrimary);

            ModernButton btnCancel = new ModernButton();
            btnCancel.Text = "Cancelar";
            btnCancel.Variant = ModernButtonVariant.Secondary;
            btnCancel.Location = new Point(382, 204);
            btnCancel.Size = new Size(88, 36);
            btnCancel.Click += delegate { Close(); };
            Controls.Add(btnCancel);
        }

        private void UpdateDataDetectedLabel()
        {
            string dir = _txtDataDir.TextValue.Trim();
            if (InstallerLogic.HasSavedConfigInDir(dir))
            {
                _lblDataDetected.ForeColor = UiTheme.AccentGreen;
                _lblDataDetected.Text = "✓ Se detectaron ajustes previos (config.json) en esta carpeta: se cargarán automáticamente.";
            }
            else if (InstallerLogic.HasSavedConfigInDir(InstallerLogic.GetDefaultDataDir()))
            {
                _lblDataDetected.ForeColor = UiTheme.AccentBlue;
                _lblDataDetected.Text = "Se copiarán tus ajustes previos de AppData a esta carpeta automáticamente.";
            }
            else
            {
                _lblDataDetected.ForeColor = UiTheme.TextSecondary;
                _lblDataDetected.Text = "Se creará un archivo config.json nuevo en esta ubicación.";
            }
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            string installDir = _txtInstallDir.TextValue.Trim();
            string dataDir = _txtDataDir.TextValue.Trim();
            _btnPrimary.Enabled = false;
            _lblResult.ForeColor = UiTheme.TextSecondary;
            _lblResult.Text = "Instalando archivos...";
            Application.DoEvents();

            string summary;
            bool ok = InstallerLogic.InstallOrUpgrade(installDir, dataDir, _chkStartMenu.Checked, _chkDesktop.Checked, out summary);
            if (!ok)
            {
                _btnPrimary.Enabled = true;
                _lblResult.ForeColor = UiTheme.AccentRed;
                _lblResult.Text = summary;
                MessageBox.Show(summary, AppVersion.AppName + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _lblResult.ForeColor = UiTheme.AccentGreen;
            _lblResult.Text = summary;

            if (_chkLaunchAfter.Checked)
            {
                try
                {
                    string exe = Path.Combine(installDir, AppVersion.ExeFileName);
                    Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = installDir, UseShellExecute = true });
                }
                catch { }
                Close();
            }
            else
            {
                MessageBox.Show(summary, AppVersion.AppName + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            _btnPrimary.Enabled = false;
            string summary;
            bool ok = InstallerLogic.Uninstall(_chkKeepUserData.Checked, out summary);
            MessageBox.Show(summary, AppVersion.AppName, MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            Close();
        }
    }
}
