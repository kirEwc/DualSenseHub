using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DualSenseHub
{
    public sealed class InstallerForm : Form
    {
        private static readonly Color BgWindow = Color.FromArgb(11, 14, 20);
        private static readonly Color BgCard = Color.FromArgb(21, 27, 40);
        private static readonly Color BgControl = Color.FromArgb(30, 39, 56);
        private static readonly Color BorderSubtle = Color.FromArgb(37, 48, 71);
        private static readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
        private static readonly Color AccentGreen = Color.FromArgb(34, 197, 94);
        private static readonly Color AccentRed = Color.FromArgb(239, 68, 68);
        private static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        private static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);

        private readonly bool _uninstallMode;

        private TextBox _txtInstallDir;
        private TextBox _txtDataDir;
        private Label _lblDataDetected;
        private CheckBox _chkStartMenu;
        private CheckBox _chkDesktop;
        private CheckBox _chkLaunchAfter;
        private CheckBox _chkKeepUserData;
        private Label _lblResult;
        private Button _btnPrimary;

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

        private void InitializeUi()
        {
            Text = _uninstallMode
                ? ("Desinstalar DualSense Hub v" + AppVersion.Version)
                : ("Instalador de DualSense Hub v" + AppVersion.Version);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = BgWindow;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            if (_uninstallMode)
            {
                BuildUninstallUi();
            }
            else
            {
                BuildInstallUi();
            }
        }

        private void BuildInstallUi()
        {
            Size = new Size(572, 472);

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

            Label lblHeader = new Label();
            lblHeader.Text = isUpgrade
                ? string.Format("Actualizar DualSense Hub (v{0} → v{1})", existingVersion, AppVersion.Version)
                : string.Format("Instalar DualSense Hub v{0}", AppVersion.Version);
            lblHeader.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblHeader.ForeColor = TextPrimary;
            lblHeader.Location = new Point(20, 16);
            lblHeader.Size = new Size(520, 28);
            Controls.Add(lblHeader);

            Label lblSub = new Label();
            lblSub.Text = isUpgrade
                ? "Se conservarán intactos todos tus mandos, colores y perfiles guardados."
                : "Configura dónde instalar la app y dónde guardar tus perfiles permanentemente.";
            lblSub.ForeColor = TextSecondary;
            lblSub.Location = new Point(20, 46);
            lblSub.Size = new Size(520, 20);
            Controls.Add(lblSub);

            // Tarjeta 1: Rutas
            Panel cardPaths = CreateCard(new Point(20, 78), new Size(516, 186));
            Controls.Add(cardPaths);

            Label lblInst = new Label();
            lblInst.Text = "Carpeta del programa:";
            lblInst.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblInst.ForeColor = TextPrimary;
            lblInst.Location = new Point(16, 14);
            lblInst.Size = new Size(300, 20);
            cardPaths.Controls.Add(lblInst);

            _txtInstallDir = CreateTextBox(new Point(16, 38), new Size(392, 26), defaultInstall);
            cardPaths.Controls.Add(_txtInstallDir);

            Button btnBrowseInst = CreateFlatButton("Examinar...", BgControl, new Point(416, 36), new Size(84, 28));
            btnBrowseInst.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _txtInstallDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtInstallDir.Text = fbd.SelectedPath;
                    }
                }
            };
            cardPaths.Controls.Add(btnBrowseInst);

            Label lblData = new Label();
            lblData.Text = "Carpeta donde guardar perfiles y ajustes (se respeta al actualizar):";
            lblData.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblData.ForeColor = TextPrimary;
            lblData.Location = new Point(16, 82);
            lblData.Size = new Size(480, 20);
            cardPaths.Controls.Add(lblData);

            _txtDataDir = CreateTextBox(new Point(16, 106), new Size(392, 26), defaultData);
            _txtDataDir.TextChanged += delegate { UpdateDataDetectedLabel(); };
            cardPaths.Controls.Add(_txtDataDir);

            Button btnBrowseData = CreateFlatButton("Examinar...", BgControl, new Point(416, 104), new Size(84, 28));
            btnBrowseData.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _txtDataDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtDataDir.Text = fbd.SelectedPath;
                    }
                }
            };
            cardPaths.Controls.Add(btnBrowseData);

            _lblDataDetected = new Label();
            _lblDataDetected.Font = new Font("Segoe UI", 8.5f);
            _lblDataDetected.Location = new Point(16, 142);
            _lblDataDetected.Size = new Size(484, 34);
            cardPaths.Controls.Add(_lblDataDetected);
            UpdateDataDetectedLabel();

            // Tarjeta 2: Opciones
            Panel cardOpts = CreateCard(new Point(20, 276), new Size(516, 86));
            Controls.Add(cardOpts);

            _chkStartMenu = new CheckBox();
            _chkStartMenu.Text = "Crear acceso directo en el Menú Inicio";
            _chkStartMenu.ForeColor = TextPrimary;
            _chkStartMenu.Checked = true;
            _chkStartMenu.Location = new Point(16, 14);
            _chkStartMenu.Size = new Size(260, 24);
            cardOpts.Controls.Add(_chkStartMenu);

            _chkDesktop = new CheckBox();
            _chkDesktop.Text = "Acceso directo en Escritorio";
            _chkDesktop.ForeColor = TextPrimary;
            _chkDesktop.Checked = true;
            _chkDesktop.Location = new Point(288, 14);
            _chkDesktop.Size = new Size(216, 24);
            cardOpts.Controls.Add(_chkDesktop);

            _chkLaunchAfter = new CheckBox();
            _chkLaunchAfter.Text = "Abrir DualSense Hub al finalizar";
            _chkLaunchAfter.ForeColor = TextPrimary;
            _chkLaunchAfter.Checked = true;
            _chkLaunchAfter.Location = new Point(16, 46);
            _chkLaunchAfter.Size = new Size(300, 24);
            cardOpts.Controls.Add(_chkLaunchAfter);

            _lblResult = new Label();
            _lblResult.Text = "";
            _lblResult.ForeColor = TextSecondary;
            _lblResult.Font = new Font("Segoe UI", 8.8f);
            _lblResult.Location = new Point(20, 370);
            _lblResult.Size = new Size(516, 22);
            Controls.Add(_lblResult);

            _btnPrimary = CreateFlatButton(isUpgrade ? "Actualizar ahora" : "Instalar", AccentBlue, new Point(316, 398), new Size(132, 34));
            _btnPrimary.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _btnPrimary.Click += OnInstallClick;
            Controls.Add(_btnPrimary);

            Button btnCancel = CreateFlatButton("Cancelar", BgControl, new Point(456, 398), new Size(80, 34));
            btnCancel.Click += delegate { Close(); };
            Controls.Add(btnCancel);
        }

        private void BuildUninstallUi()
        {
            Size = new Size(480, 255);

            Label lblHeader = new Label();
            lblHeader.Text = "Desinstalar DualSense Hub";
            lblHeader.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            lblHeader.ForeColor = TextPrimary;
            lblHeader.Location = new Point(20, 16);
            lblHeader.Size = new Size(420, 28);
            Controls.Add(lblHeader);

            string dataDir = InstallerLogic.GetExistingDataDir();
            if (string.IsNullOrEmpty(dataDir)) dataDir = InstallerLogic.GetDefaultDataDir();

            Panel card = CreateCard(new Point(20, 56), new Size(424, 94));
            Controls.Add(card);

            _chkKeepUserData = new CheckBox();
            _chkKeepUserData.Text = "Conservar mis perfiles y ajustes guardados";
            _chkKeepUserData.ForeColor = TextPrimary;
            _chkKeepUserData.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _chkKeepUserData.Checked = true;
            _chkKeepUserData.Location = new Point(16, 16);
            _chkKeepUserData.Size = new Size(390, 24);
            card.Controls.Add(_chkKeepUserData);

            Label lblNote = new Label();
            lblNote.Text = "Carpeta de datos: " + dataDir;
            lblNote.ForeColor = TextSecondary;
            lblNote.Font = new Font("Segoe UI", 8.3f);
            lblNote.Location = new Point(16, 48);
            lblNote.Size = new Size(392, 34);
            card.Controls.Add(lblNote);

            _lblResult = new Label();
            _lblResult.Text = "";
            _lblResult.ForeColor = TextSecondary;
            _lblResult.Location = new Point(20, 156);
            _lblResult.Size = new Size(424, 20);
            Controls.Add(_lblResult);

            _btnPrimary = CreateFlatButton("Desinstalar", AccentRed, new Point(236, 178), new Size(116, 34));
            _btnPrimary.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _btnPrimary.Click += OnUninstallClick;
            Controls.Add(_btnPrimary);

            Button btnCancel = CreateFlatButton("Cancelar", BgControl, new Point(360, 178), new Size(84, 34));
            btnCancel.Click += delegate { Close(); };
            Controls.Add(btnCancel);
        }

        private void UpdateDataDetectedLabel()
        {
            string dir = _txtDataDir.Text.Trim();
            if (InstallerLogic.HasSavedConfigInDir(dir))
            {
                _lblDataDetected.ForeColor = AccentGreen;
                _lblDataDetected.Text = "✓ Se detectaron ajustes previos (config.json) en esta carpeta: se cargarán automáticamente.";
            }
            else if (InstallerLogic.HasSavedConfigInDir(InstallerLogic.GetDefaultDataDir()))
            {
                _lblDataDetected.ForeColor = AccentBlue;
                _lblDataDetected.Text = "Se copiarán tus ajustes previos de AppData a esta carpeta automáticamente.";
            }
            else
            {
                _lblDataDetected.ForeColor = TextSecondary;
                _lblDataDetected.Text = "Se creará un archivo config.json nuevo en esta ubicación.";
            }
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            string installDir = _txtInstallDir.Text.Trim();
            string dataDir = _txtDataDir.Text.Trim();
            _btnPrimary.Enabled = false;
            _lblResult.ForeColor = TextSecondary;
            _lblResult.Text = "Instalando archivos...";
            Application.DoEvents();

            string summary;
            bool ok = InstallerLogic.InstallOrUpgrade(installDir, dataDir, _chkStartMenu.Checked, _chkDesktop.Checked, out summary);
            if (!ok)
            {
                _btnPrimary.Enabled = true;
                _lblResult.ForeColor = AccentRed;
                _lblResult.Text = summary;
                MessageBox.Show(summary, "DualSense Hub Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _lblResult.ForeColor = AccentGreen;
            _lblResult.Text = summary;

            if (_chkLaunchAfter.Checked)
            {
                try
                {
                    string exe = Path.Combine(installDir, "DualSenseHub.exe");
                    Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = installDir, UseShellExecute = true });
                }
                catch { }
                Close();
            }
            else
            {
                MessageBox.Show(summary, "DualSense Hub Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            _btnPrimary.Enabled = false;
            string summary;
            bool ok = InstallerLogic.Uninstall(_chkKeepUserData.Checked, out summary);
            MessageBox.Show(summary, "DualSense Hub", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            Close();
        }

        private static Panel CreateCard(Point loc, Size size)
        {
            Panel p = new Panel();
            p.BackColor = BgCard;
            p.Location = loc;
            p.Size = size;
            p.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen border = new Pen(BorderSubtle))
                {
                    e.Graphics.DrawRectangle(border, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private static TextBox CreateTextBox(Point loc, Size size, string text)
        {
            TextBox tb = new TextBox();
            tb.Location = loc;
            tb.Size = size;
            tb.BackColor = BgControl;
            tb.ForeColor = TextPrimary;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Text = text;
            return tb;
        }

        private static Button CreateFlatButton(string text, Color back, Point loc, Size size)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.BackColor = back;
            btn.ForeColor = TextPrimary;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = BorderSubtle;
            btn.FlatAppearance.BorderSize = 1;
            btn.Location = loc;
            btn.Size = size;
            btn.Cursor = Cursors.Hand;
            return btn;
        }
    }
}
