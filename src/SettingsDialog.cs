using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DualSenseHub
{
    public sealed class SettingsDialog : Form
    {
        private readonly ProfileStore _store;
        private readonly string _exePath;
        private Label _lblDataPath;
        private Icon _dialogIcon;

        public bool RestartedElevated { get; private set; }
        public bool DataDirectoryChanged { get; private set; }

        public SettingsDialog(ProfileStore store, string exePath)
        {
            _store = store;
            _exePath = exePath;
            InitializeUi();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeHid.EnableDarkTitleBar(Handle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _dialogIcon != null)
            {
                _dialogIcon.Dispose();
                _dialogIcon = null;
            }
            base.Dispose(disposing);
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Ajustes · " + AppVersion.AppName + " v" + AppVersion.Version;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Size = new Size(540, 562);
            BackColor = UiTheme.BgCanvas;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            _dialogIcon = AppAssets.LoadAppIcon();
            Icon = _dialogIcon;

            // Tarjeta 1: Comportamiento general
            RoundedCard cardGeneral = new RoundedCard();
            cardGeneral.CardTitle = "Comportamiento de la aplicación";
            cardGeneral.Location = new Point(16, 16);
            cardGeneral.Size = new Size(492, 118);
            Controls.Add(cardGeneral);

            ModernToggle chkTray = new ModernToggle();
            chkTray.Text = "Minimizar a la bandeja del sistema al cerrar (X)";
            chkTray.Location = new Point(18, 46);
            chkTray.Size = new Size(456, 28);
            chkTray.Checked = _store.Config.MinimizeToTrayOnClose;
            chkTray.CheckedChanged += delegate
            {
                _store.Config.MinimizeToTrayOnClose = chkTray.Checked;
                _store.Save();
            };
            cardGeneral.Controls.Add(chkTray);

            ModernToggle chkAutoStart = new ModernToggle();
            chkAutoStart.Text = "Iniciar automáticamente con Windows (en segundo plano)";
            chkAutoStart.Location = new Point(18, 78);
            chkAutoStart.Size = new Size(456, 28);
            chkAutoStart.Checked = ProfileStore.IsAutoStartEnabled();
            chkAutoStart.CheckedChanged += delegate
            {
                try
                {
                    ProfileStore.SetAutoStartEnabled(chkAutoStart.Checked, _exePath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo cambiar el inicio automático: " + ex.Message, AppVersion.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            cardGeneral.Controls.Add(chkAutoStart);

            // Tarjeta 2: Carpeta de perfiles y ajustes
            RoundedCard cardData = new RoundedCard();
            cardData.CardTitle = "Carpeta de perfiles y ajustes";
            cardData.CardSubtitle = "Perfiles en archivo cifrado .ds9profile (solo escritura al guardar).";
            cardData.Location = new Point(16, 146);
            cardData.Size = new Size(492, 132);
            Controls.Add(cardData);

            _lblDataPath = new Label();
            _lblDataPath.Text = _store.DataDirectory;
            _lblDataPath.AutoEllipsis = true;
            _lblDataPath.ForeColor = UiTheme.TextSecondary;
            _lblDataPath.Font = new Font("Segoe UI", 8.5f);
            _lblDataPath.Location = new Point(18, 62);
            _lblDataPath.Size = new Size(456, 20);
            cardData.Controls.Add(_lblDataPath);

            ModernButton btnOpenFolder = new ModernButton();
            btnOpenFolder.Text = "Abrir carpeta";
            btnOpenFolder.Variant = ModernButtonVariant.Secondary;
            btnOpenFolder.Location = new Point(18, 88);
            btnOpenFolder.Size = new Size(146, 32);
            btnOpenFolder.Click += delegate
            {
                try
                {
                    string dir = _store.DataDirectory;
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    Process.Start("explorer.exe", dir);
                }
                catch { }
            };
            cardData.Controls.Add(btnOpenFolder);

            ModernButton btnChangeFolder = new ModernButton();
            btnChangeFolder.Text = "Cambiar carpeta...";
            btnChangeFolder.Variant = ModernButtonVariant.Secondary;
            btnChangeFolder.Location = new Point(174, 88);
            btnChangeFolder.Size = new Size(164, 32);
            btnChangeFolder.Click += OnChangeFolderClick;
            cardData.Controls.Add(btnChangeFolder);

            // Tarjeta 3: Seguridad y Drivers
            RoundedCard cardSys = new RoundedCard();
            cardSys.CardTitle = "Seguridad y drivers del sistema";
            cardSys.Location = new Point(16, 290);
            cardSys.Size = new Size(492, 166);
            Controls.Add(cardSys);

            bool isAdmin = HidHideManager.IsRunningAsAdmin();
            bool hasVigem = ViGEmNative.IsViGEmAvailable();
            bool hasHidHide = HidHideManager.IsInstalled;
            bool hidSigned = hasHidHide && SecurityGuard.VerifyAuthenticodeSignature(HidHideManager.HidHideCliPath);

            Label lblSec1 = new Label();
            lblSec1.Text = isAdmin
                ? "✓ Administrador activo (UAC al inicio)"
                : "! Modo estándar (se recomienda iniciar como Administrador)";
            lblSec1.ForeColor = isAdmin ? UiTheme.AccentGreen : UiTheme.AccentAmber;
            lblSec1.Font = new Font("Segoe UI", 8.7f);
            lblSec1.Location = new Point(18, 46);
            lblSec1.Size = new Size(456, 20);
            cardSys.Controls.Add(lblSec1);

            Label lblSec2 = new Label();
            lblSec2.Text = "✓ Anti-DLL Hijacking (System32) · Perfil cifrado DPAPI + HMAC";
            lblSec2.ForeColor = UiTheme.AccentGreen;
            lblSec2.Font = new Font("Segoe UI", 8.7f);
            lblSec2.Location = new Point(18, 68);
            lblSec2.Size = new Size(456, 20);
            cardSys.Controls.Add(lblSec2);

            Label lblSec3 = new Label();
            lblSec3.Text = string.Format("{0} HidHideCLI firma Authenticode: {1} · ViGEmBus: {2}",
                (hidSigned && hasVigem) ? "✓" : "•",
                hasHidHide ? (hidSigned ? "Válida" : "Inválida") : "No instalado",
                hasVigem ? "Activo" : "No detectado");
            lblSec3.ForeColor = (hidSigned && hasVigem) ? UiTheme.AccentGreen : UiTheme.AccentAmber;
            lblSec3.Font = new Font("Segoe UI", 8.7f);
            lblSec3.Location = new Point(18, 90);
            lblSec3.Size = new Size(456, 20);
            cardSys.Controls.Add(lblSec3);

            if (!isAdmin)
            {
                ModernButton btnElevate = new ModernButton();
                btnElevate.Text = "Reiniciar como Administrador";
                btnElevate.Variant = ModernButtonVariant.Primary;
                btnElevate.Location = new Point(18, 120);
                btnElevate.Size = new Size(232, 32);
                btnElevate.Click += delegate
                {
                    if (HidHideManager.RestartElevated(_exePath))
                    {
                        RestartedElevated = true;
                        Close();
                    }
                };
                cardSys.Controls.Add(btnElevate);
            }
            else
            {
                Label lblSafeNote = new Label();
                lblSafeNote.Text = string.IsNullOrEmpty(_store.LastIntegrityWarning)
                    ? "Integridad de perfiles verificada correctamente."
                    : ("Aviso: " + _store.LastIntegrityWarning);
                lblSafeNote.ForeColor = string.IsNullOrEmpty(_store.LastIntegrityWarning) ? UiTheme.TextSecondary : UiTheme.AccentAmber;
                lblSafeNote.Font = new Font("Segoe UI", 8.3f);
                lblSafeNote.Location = new Point(18, 120);
                lblSafeNote.Size = new Size(456, 36);
                cardSys.Controls.Add(lblSafeNote);
            }

            ModernButton btnClose = new ModernButton();
            btnClose.Text = "Listo";
            btnClose.Variant = ModernButtonVariant.Secondary;
            btnClose.Location = new Point(412, 468);
            btnClose.Size = new Size(96, 34);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);
        }

        private void OnChangeFolderClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Elige la carpeta donde " + AppVersion.AppName + " guardará tus perfiles y ajustes:";
                fbd.SelectedPath = _store.DataDirectory;
                if (fbd.ShowDialog(this) != DialogResult.OK) return;

                string chosen = fbd.SelectedPath;
                if (string.IsNullOrEmpty(chosen)) return;
                if (string.Equals(chosen.TrimEnd('\\'), _store.DataDirectory.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                bool keepDest = true;
                string destProfile = Path.Combine(chosen, AppVersion.ProfileFileName);
                string destLegacy = Path.Combine(chosen, AppVersion.LegacyConfigFileName);
                if (File.Exists(destProfile) || File.Exists(destLegacy))
                {
                    DialogResult ans = MessageBox.Show(
                        "Ya existe un archivo de perfiles (.ds9profile) en la carpeta elegida.\n\n" +
                        "¿Deseas cargar los perfiles existentes de esa carpeta?\n" +
                        "(Elige 'No' para copiar tus perfiles actuales encima).",
                        AppVersion.AppName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                    if (ans == DialogResult.Cancel) return;
                    keepDest = (ans == DialogResult.Yes);
                }

                try
                {
                    _store.ReloadFromNewDirectory(chosen, keepDest);
                    _lblDataPath.Text = _store.DataDirectory;
                    DataDirectoryChanged = true;
                    MessageBox.Show("Carpeta de perfiles actualizada a:\n" + _store.DataDirectory,
                        AppVersion.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo cambiar la carpeta: " + ex.Message,
                        AppVersion.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
