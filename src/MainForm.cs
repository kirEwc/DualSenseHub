using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Threading;
using System.Windows.Forms;

namespace DualSenseHub
{
    public sealed class DiscoverListItem
    {
        public string MacAddress { get; set; }
        public ulong RawAddress { get; set; }
        public string Name { get; set; }
        public bool IsConnected { get; set; }
        public bool IsRemembered { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool IsSavedUnpaired { get; set; }
        public bool IsLikelyController { get; set; }

        public DiscoverListItem()
        {
            MacAddress = "";
            Name = "";
        }
    }

    public sealed class ControllerListItem
    {
        public string MacAddress { get; set; }
        public string Name { get; set; }
        public bool IsConnected { get; set; }
        public bool IsBluetooth { get; set; }
        public int BatteryPercent { get; set; }
        public int ChargingState { get; set; }
        public string EmulationMode { get; set; }

        public ControllerListItem()
        {
            MacAddress = "";
            Name = "";
            BatteryPercent = -1;
            ChargingState = -1;
            EmulationMode = "Native";
        }
    }

    public sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public sealed class MainForm : Form
    {
        private readonly ProfileStore _store;
        private readonly ControllerManager _manager;
        private readonly string _exePath;
        private readonly bool _startMinimized;

        private string _selectedMac = "";
        private ControllerProfile _editingProfile;
        private bool _suppressUiEvents;
        private bool _allowRealClose;
        private bool _isFineRgbExpanded;
        private bool _isDiscoverViewActive;
        private bool _discoverNavHover;
        private int _selectedTabIndex;

        // Tray
        private NotifyIcon _trayIcon;
        private Icon _appIcon;
        private ContextMenuStrip _trayMenu;

        // Timers
        private System.Windows.Forms.Timer _scanBackupTimer;
        private System.Windows.Forms.Timer _deviceDebounceTimer;
        private System.Windows.Forms.Timer _uiTelemetryTimer;
        private System.Windows.Forms.Timer _effectsTimer;
        private System.Windows.Forms.Timer _throttleSendTimer;
        private System.Windows.Forms.Timer _rumblePulseTimer;
        private bool _pendingSendForceSetup;

        // Sidebar izquierdo
        private DoubleBufferedPanel _btnNavDiscover;
        private ListBox _lstControllers;

        // Contenedores principales mutuamente excluyentes
        private Panel _viewController;
        private Panel _viewDiscover;
        private RoundedCard _cardNoController;
        private Panel _controllerActiveHost;

        // Cabecera de mando
        private RoundedTextBox _txtControllerName;
        private ModernButton _btnSaveProfile;
        private ModernButton _btnMoreActions;
        private ContextMenuStrip _moreActionsMenu;
        private ToolStripMenuItem _menuAutoApply;
        private Label _lblStatusBanner;

        // Navegacion 4 pestanas propias del mando (Buscar esta fuera)
        private ModernSegmented _tabsController;
        private Panel _panelPlay;
        private Panel _panelLights;
        private Panel _panelTriggers;
        private Panel _panelMonitor;

        // Pestana 1: Jugar
        private DoubleBufferedPanel[] _modeCards = new DoubleBufferedPanel[3];
        private int _hoverModeCard = -1;
        private ModernToggle _chkAutoHidHide;
        private ModernToggle _chkGameRumble;
        private Label _lblPlayStatus;
        private ModernButton _btnActivateHidHide;

        // Pestana 2: Luces
        private RoundedCard _cardLightMain;
        private RoundedCard _cardLightSecondary;
        private DualSenseHeroPreview _heroLightPreview;
        private ModernSegmented _segLightbarMode;
        private ModernHueBar _hueBar;
        private ModernButton _btnToggleFineRgb;
        private Panel _pnlFineRgbArea;
        private ModernSlider _trkR;
        private ModernSlider _trkG;
        private ModernSlider _trkB;
        private Label _lblRVal;
        private Label _lblGVal;
        private Label _lblBVal;
        private ModernButton _btnColorPicker;
        private ModernToggle _chkCalibrateLed;
        private ModernButton[] _playerLedBtns = new ModernButton[5];
        private ModernSegmented _segLedBrightness;
        private ModernSegmented _segMuteLed;

        // Pestana 3: Gatillos
        private RoundedCard _cardTriggersMain;
        private RoundedCard _cardRumble;
        private ModernToggle _chkLinkTriggers;
        private ModernSegmented _segR2Mode;
        private ModernSlider _trkR2P1;
        private ModernSlider _trkR2P2;
        private ModernSlider _trkR2P3;
        private Label _lblR2P1Name;
        private Label _lblR2P2Name;
        private Label _lblR2P3Name;
        private Label _lblR2P1Val;
        private Label _lblR2P2Val;
        private Label _lblR2P3Val;

        private RoundedCard _pnlL2Block;
        private ModernSegmented _segL2Mode;
        private ModernSlider _trkL2P1;
        private ModernSlider _trkL2P2;
        private ModernSlider _trkL2P3;
        private Label _lblL2P1Name;
        private Label _lblL2P2Name;
        private Label _lblL2P3Name;
        private Label _lblL2P1Val;
        private Label _lblL2P2Val;
        private Label _lblL2P3Val;

        private ModernSlider _trkMotorLeft;
        private ModernSlider _trkMotorRight;
        private Label _lblMotorLeftVal;
        private Label _lblMotorRightVal;

        // Pestana 4: Monitor
        private DoubleBufferedPanel _pnlBatteryBar;
        private Label _lblBatteryText;
        private Label _lblFirmwareText;
        private Label _lblAudioStatus;
        private DoubleBufferedPanel _pnlLiveCanvas;
        private Label _lblButtonsLive;
        private Label _lblImuLive;

        // Seccion global: Buscar y emparejar mandos
        private ModernToggle _chkDiscoverOnlyControllers;
        private ModernToggle _chkAutoAuthListen;
        private ListBox _lstDiscover;
        private Label _lblDiscoverStatus;
        private ModernButton _btnDiscoverScan;
        private ModernButton _btnDiscoverPair;
        private ModernButton _btnDiscoverRemove;
        private BluetoothPairing.BluetoothAuthListener _authListener;
        private List<BtDiscoveredDevice> _lastBtDevices = new List<BtDiscoveredDevice>();
        private volatile bool _discoverBusy;

        public MainForm(ProfileStore store, ControllerManager manager, string exePath, bool startMinimized)
        {
            _store = store;
            _manager = manager;
            _exePath = exePath;
            _startMinimized = startMinimized;

            InitializeFormStyle();
            BuildTrayIcon();
            BuildLayout();
            SetupTimers();

            _manager.ControllersChanged += OnManagerControllersChanged;
            _manager.ScanDevices();
            RefreshControllerList();
            SelectInitialController();
        }

        private void InitializeFormStyle()
        {
            Text = "DualSense Hub · v" + AppVersion.Version;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1024, 700);
            MinimumSize = new Size(940, 620);
            BackColor = UiTheme.BgCanvas;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            _appIcon = CreateAppIcon();
            Icon = _appIcon;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeHid.EnableDarkTitleBar(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_startMinimized) HideToTray();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeHid.WM_DEVICECHANGE && _deviceDebounceTimer != null)
            {
                _deviceDebounceTimer.Stop();
                _deviceDebounceTimer.Start();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowRealClose && _store.Config.MinimizeToTrayOnClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            List<ActiveController> active = _manager.GetConnectedControllers();
            for (int i = 0; i < active.Count; i++)
            {
                active[i].SetRumble(0, 0);
            }

            if (_trayIcon != null) _trayIcon.Visible = false;
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_scanBackupTimer != null) _scanBackupTimer.Dispose();
                if (_deviceDebounceTimer != null) _deviceDebounceTimer.Dispose();
                if (_uiTelemetryTimer != null) _uiTelemetryTimer.Dispose();
                if (_effectsTimer != null) _effectsTimer.Dispose();
                if (_throttleSendTimer != null) _throttleSendTimer.Dispose();
                if (_rumblePulseTimer != null) _rumblePulseTimer.Dispose();
                if (_trayIcon != null) _trayIcon.Dispose();
                if (_trayMenu != null) _trayMenu.Dispose();
                if (_moreActionsMenu != null) _moreActionsMenu.Dispose();
                if (_authListener != null) _authListener.Dispose();
                if (_appIcon != null) _appIcon.Dispose();
            }
            base.Dispose(disposing);
        }

        private static Icon CreateAppIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(18, 24, 38)))
                    {
                        g.FillEllipse(bg, 1, 1, 30, 30);
                    }
                    using (Pen ring = new Pen(UiTheme.AccentBlue, 2.5f))
                    {
                        g.DrawEllipse(ring, 2, 2, 28, 28);
                    }
                    using (SolidBrush body = new SolidBrush(UiTheme.TextPrimary))
                    {
                        g.FillRectangle(body, 8, 12, 16, 7);
                        g.FillEllipse(body, 6, 12, 7, 11);
                        g.FillEllipse(body, 19, 12, 7, 11);
                    }
                    using (SolidBrush led = new SolidBrush(UiTheme.AccentCyan))
                    {
                        g.FillRectangle(led, 12, 13, 8, 2);
                    }
                }
                IntPtr hIcon = bmp.GetHicon();
                return Icon.FromHandle(hIcon);
            }
        }

        private void BuildTrayIcon()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.Opening += delegate { RebuildTrayMenu(); };

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon;
            _trayIcon.Text = "DualSense Hub";
            _trayIcon.Visible = true;
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RebuildTrayMenu()
        {
            _trayMenu.Items.Clear();

            ToolStripMenuItem openItem = new ToolStripMenuItem("Abrir DualSense Hub");
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            openItem.Click += delegate { RestoreFromTray(); };
            _trayMenu.Items.Add(openItem);
            _trayMenu.Items.Add(new ToolStripSeparator());

            List<ActiveController> active = _manager.GetConnectedControllers();
            if (active.Count == 0)
            {
                ToolStripMenuItem none = new ToolStripMenuItem("Sin mandos conectados");
                none.Enabled = false;
                _trayMenu.Items.Add(none);
            }
            else
            {
                for (int i = 0; i < active.Count; i++)
                {
                    ActiveController ac = active[i];
                    ControllerProfile prof = _store.GetProfile(ac.Info.MacAddress);
                    string name = (prof != null && !string.IsNullOrEmpty(prof.Name)) ? prof.Name : ac.Info.MacAddress;
                    DualSenseTelemetry t = ac.GetTelemetrySnapshot();
                    string bat = t.BatteryPercent >= 0 ? (t.BatteryPercent + "%") : "--%";
                    ToolStripMenuItem infoItem = new ToolStripMenuItem(string.Format("{0} · {1} · {2}", name, FormatModeShort(ac.ActiveEmulationMode), bat));
                    infoItem.Enabled = false;
                    _trayMenu.Items.Add(infoItem);
                }
            }

            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem reapply = new ToolStripMenuItem("Reaplicar perfiles");
            reapply.Click += delegate { _manager.ReapplyAllProfiles(); };
            _trayMenu.Items.Add(reapply);

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Salir");
            exitItem.Click += delegate
            {
                _allowRealClose = true;
                Close();
            };
            _trayMenu.Items.Add(exitItem);
        }

        public void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void HideToTray()
        {
            Hide();
        }

        private void SetupTimers()
        {
            _deviceDebounceTimer = new System.Windows.Forms.Timer();
            _deviceDebounceTimer.Interval = 400;
            _deviceDebounceTimer.Tick += delegate
            {
                _deviceDebounceTimer.Stop();
                _manager.ScanDevices();
            };

            _scanBackupTimer = new System.Windows.Forms.Timer();
            _scanBackupTimer.Interval = 2000;
            _scanBackupTimer.Tick += delegate { _manager.ScanDevices(); };
            _scanBackupTimer.Start();

            _uiTelemetryTimer = new System.Windows.Forms.Timer();
            _uiTelemetryTimer.Interval = 100;
            _uiTelemetryTimer.Tick += delegate
            {
                if (Visible && WindowState != FormWindowState.Minimized)
                {
                    RefreshTelemetryViews();
                }
            };
            _uiTelemetryTimer.Start();

            _effectsTimer = new System.Windows.Forms.Timer();
            _effectsTimer.Interval = 60;
            _effectsTimer.Tick += delegate { _manager.TickEffects(); };
            _effectsTimer.Start();

            _throttleSendTimer = new System.Windows.Forms.Timer();
            _throttleSendTimer.Interval = 40;
            _throttleSendTimer.Tick += delegate
            {
                _throttleSendTimer.Stop();
                SendEditingProfileNow(_pendingSendForceSetup);
                _pendingSendForceSetup = false;
            };

            _rumblePulseTimer = new System.Windows.Forms.Timer();
            _rumblePulseTimer.Tick += delegate
            {
                _rumblePulseTimer.Stop();
                if (!string.IsNullOrEmpty(_selectedMac)) _manager.StopRumble(_selectedMac);
                _suppressUiEvents = true;
                _trkMotorLeft.Value = 0;
                _trkMotorRight.Value = 0;
                _lblMotorLeftVal.Text = "0";
                _lblMotorRightVal.Text = "0";
                _suppressUiEvents = false;
            };
        }

        // ==================== LAYOUT PRINCIPAL ====================
        private void BuildLayout()
        {
            Panel sidebar = new Panel();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 266;
            sidebar.BackColor = UiTheme.BgSidebar;
            sidebar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen p = new Pen(UiTheme.BorderHairline))
                {
                    e.Graphics.DrawLine(p, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
                }
            };
            Controls.Add(sidebar);

            Panel mainHost = new Panel();
            mainHost.Dock = DockStyle.Fill;
            mainHost.BackColor = UiTheme.BgCanvas;
            mainHost.Padding = new Padding(24, 18, 24, 18);
            Controls.Add(mainHost);
            mainHost.BringToFront();

            BuildSidebar(sidebar);
            BuildMainHost(mainHost);
        }

        private void BuildSidebar(Panel parent)
        {
            // Marca + badge version
            DoubleBufferedPanel brandRow = new DoubleBufferedPanel();
            brandRow.Location = new Point(14, 14);
            brandRow.Size = new Size(236, 36);
            brandRow.BackColor = UiTheme.BgSidebar;
            brandRow.Paint += delegate(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                using (SolidBrush orb = new SolidBrush(UiTheme.AccentBlue))
                {
                    g.FillEllipse(orb, 2, 11, 10, 10);
                }
                using (Font fBrand = new Font("Segoe UI", 12f, FontStyle.Bold))
                using (SolidBrush bBrand = new SolidBrush(UiTheme.TextPrimary))
                {
                    g.DrawString("DualSense Hub", fBrand, bBrand, 18, 5);
                }

                RectangleF verBadge = new RectangleF(180f, 8f, 52f, 20f);
                using (SolidBrush vbBg = new SolidBrush(UiTheme.BgSurfaceElevated))
                using (Pen vbBorder = new Pen(UiTheme.BorderHairline, 1f))
                using (Font fVer = new Font("Segoe UI", 7.6f, FontStyle.Bold))
                using (SolidBrush bVer = new SolidBrush(UiTheme.TextSecondary))
                using (StringFormat sf = new StringFormat())
                {
                    UiGfx.FillRoundedRect(g, vbBg, verBadge, 6f);
                    UiGfx.DrawRoundedRect(g, vbBorder, verBadge, 6f);
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("v" + AppVersion.Version, fVer, bVer, verBadge, sf);
                }
            };
            parent.Controls.Add(brandRow);

            // Seccion global: Buscar mandos (fuera de los mandos)
            _btnNavDiscover = new DoubleBufferedPanel();
            _btnNavDiscover.Location = new Point(12, 60);
            _btnNavDiscover.Size = new Size(240, 44);
            _btnNavDiscover.Cursor = Cursors.Hand;
            _btnNavDiscover.BackColor = UiTheme.BgSidebar;
            _btnNavDiscover.MouseEnter += delegate { _discoverNavHover = true; _btnNavDiscover.Invalidate(); };
            _btnNavDiscover.MouseLeave += delegate { _discoverNavHover = false; _btnNavDiscover.Invalidate(); };
            _btnNavDiscover.Click += delegate { ShowDiscoverView(); };
            _btnNavDiscover.Paint += delegate(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(UiTheme.BgSidebar);

                RectangleF rect = new RectangleF(1f, 1f, _btnNavDiscover.Width - 2.5f, _btnNavDiscover.Height - 2.5f);
                Color bg = _isDiscoverViewActive
                    ? Color.FromArgb(26, 40, 68)
                    : (_discoverNavHover ? UiTheme.BgSurfaceElevated : UiTheme.BgSurface);
                Color border = _isDiscoverViewActive
                    ? UiTheme.AccentBlue
                    : (_discoverNavHover ? UiTheme.BorderStrong : UiTheme.BorderHairline);

                using (SolidBrush br = new SolidBrush(bg))
                using (Pen pen = new Pen(border, _isDiscoverViewActive ? 1.4f : 1f))
                {
                    UiGfx.FillRoundedRect(g, br, rect, 10f);
                    UiGfx.DrawRoundedRect(g, pen, rect, 10f);
                }

                if (_isDiscoverViewActive)
                {
                    using (SolidBrush acc = new SolidBrush(UiTheme.AccentBlue))
                    {
                        UiGfx.FillRoundedRect(g, acc, new RectangleF(5f, 10f, 3.5f, _btnNavDiscover.Height - 20f), 2f);
                    }
                }

                // Icono lupa vectorial
                Color icoColor = _isDiscoverViewActive ? UiTheme.AccentCyan : UiTheme.AccentBlue;
                using (Pen lupa = new Pen(icoColor, 1.8f))
                {
                    g.DrawEllipse(lupa, 16, 14, 11, 11);
                    g.DrawLine(lupa, 25, 23, 30, 28);
                }

                using (Font fLbl = new Font("Segoe UI", 9.6f, FontStyle.Bold))
                using (SolidBrush bLbl = new SolidBrush(_isDiscoverViewActive ? Color.White : UiTheme.TextPrimary))
                {
                    g.DrawString("Buscar mandos", fLbl, bLbl, 38, 12);
                }

                using (Font fArr = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (SolidBrush bArr = new SolidBrush(_isDiscoverViewActive ? UiTheme.AccentCyan : UiTheme.TextMuted))
                {
                    g.DrawString("›", fArr, bArr, _btnNavDiscover.Width - 24, 9);
                }
            };
            parent.Controls.Add(_btnNavDiscover);

            // Divisor sutil + cabecera MIS MANDOS + boton reescanear
            Panel divider = new Panel();
            divider.Location = new Point(14, 116);
            divider.Size = new Size(236, 1);
            divider.BackColor = UiTheme.BorderHairline;
            parent.Controls.Add(divider);

            Label lblMyControllers = new Label();
            lblMyControllers.Text = "MIS MANDOS";
            lblMyControllers.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            lblMyControllers.ForeColor = UiTheme.TextMuted;
            lblMyControllers.Location = new Point(14, 129);
            lblMyControllers.Size = new Size(160, 18);
            parent.Controls.Add(lblMyControllers);

            ModernButton btnRefresh = new ModernButton();
            btnRefresh.Text = "↻";
            btnRefresh.Variant = ModernButtonVariant.Ghost;
            btnRefresh.CornerRadius = 7;
            btnRefresh.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnRefresh.Location = new Point(222, 123);
            btnRefresh.Size = new Size(30, 26);
            btnRefresh.Click += delegate { _manager.ScanDevices(); RefreshControllerList(); };
            parent.Controls.Add(btnRefresh);

            _lstControllers = new ListBox();
            _lstControllers.Location = new Point(4, 154);
            _lstControllers.Size = new Size(256, 444);
            _lstControllers.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _lstControllers.BackColor = UiTheme.BgSidebar;
            _lstControllers.ForeColor = UiTheme.TextPrimary;
            _lstControllers.BorderStyle = BorderStyle.None;
            _lstControllers.DrawMode = DrawMode.OwnerDrawFixed;
            _lstControllers.ItemHeight = 68;
            _lstControllers.DrawItem += OnDrawControllerItem;
            _lstControllers.SelectedIndexChanged += OnControllerSelectionChanged;
            _lstControllers.MouseDown += OnControllerListMouseDown;
            parent.Controls.Add(_lstControllers);

            ModernButton btnSettings = new ModernButton();
            btnSettings.Text = "Ajustes y carpeta de perfiles";
            btnSettings.Variant = ModernButtonVariant.Secondary;
            btnSettings.CornerRadius = 9;
            btnSettings.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnSettings.Location = new Point(14, 608);
            btnSettings.Size = new Size(236, 36);
            btnSettings.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnSettings.Click += delegate
            {
                using (SettingsDialog dlg = new SettingsDialog(_store, _exePath))
                {
                    dlg.ShowDialog(this);
                    if (dlg.DataDirectoryChanged)
                    {
                        _manager.ReapplyAllProfiles();
                        RefreshControllerList();
                        if (!string.IsNullOrEmpty(_selectedMac))
                        {
                            LoadControllerIntoEditor(_selectedMac);
                        }
                    }
                    if (dlg.RestartedElevated)
                    {
                        _allowRealClose = true;
                        Close();
                    }
                }
            };
            parent.Controls.Add(btnSettings);
        }

        private void BuildMainHost(Panel parent)
        {
            // Vista 1: Detalle de un mando (con sus 4 pestanas)
            _viewController = new Panel();
            _viewController.Dock = DockStyle.Fill;
            _viewController.BackColor = UiTheme.BgCanvas;
            parent.Controls.Add(_viewController);

            // Vista 2: Buscar mandos global (fuera de las pestanas del mando)
            _viewDiscover = new Panel();
            _viewDiscover.Dock = DockStyle.Fill;
            _viewDiscover.BackColor = UiTheme.BgCanvas;
            _viewDiscover.Visible = false;
            parent.Controls.Add(_viewDiscover);

            BuildControllerWorkspace(_viewController);
            BuildDiscoverWorkspace(_viewDiscover);
        }

        private void BuildControllerWorkspace(Panel parent)
        {
            // Tarjeta estado vacio (si no hay ningun mando guardado ni conectado)
            _cardNoController = new RoundedCard();
            _cardNoController.CardTitle = "Ningún mando DualSense seleccionado";
            _cardNoController.CardSubtitle = "Conecta un mando por USB o Bluetooth, o abre 'Buscar mandos' para emparejarlo.";
            _cardNoController.Location = new Point(0, 12);
            _cardNoController.Size = new Size(690, 152);
            _cardNoController.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cardNoController.Visible = false;
            parent.Controls.Add(_cardNoController);

            ModernButton btnEmptyDiscover = new ModernButton();
            btnEmptyDiscover.Text = "Ir a Buscar mandos";
            btnEmptyDiscover.Variant = ModernButtonVariant.Primary;
            btnEmptyDiscover.Location = new Point(18, 76);
            btnEmptyDiscover.Size = new Size(180, 38);
            btnEmptyDiscover.Click += delegate { ShowDiscoverView(); };
            _cardNoController.Controls.Add(btnEmptyDiscover);

            // Host activo cuando hay un mando seleccionado
            _controllerActiveHost = new Panel();
            _controllerActiveHost.Dock = DockStyle.Fill;
            _controllerActiveHost.BackColor = UiTheme.BgCanvas;
            parent.Controls.Add(_controllerActiveHost);

            // Cabecera limpia del mando en RoundedCard
            RoundedCard headerCard = new RoundedCard();
            headerCard.Dock = DockStyle.Top;
            headerCard.Height = 92;
            headerCard.CornerRadius = 12;
            _controllerActiveHost.Controls.Add(headerCard);

            _txtControllerName = new RoundedTextBox();
            _txtControllerName.Location = new Point(16, 14);
            _txtControllerName.Size = new Size(344, 36);
            _txtControllerName.ValueTextChanged += OnAnyProfileInputChanged;
            headerCard.Controls.Add(_txtControllerName);

            _btnSaveProfile = new ModernButton();
            _btnSaveProfile.Text = "Guardado ✓";
            _btnSaveProfile.Variant = ModernButtonVariant.Secondary;
            _btnSaveProfile.Location = new Point(372, 14);
            _btnSaveProfile.Size = new Size(146, 36);
            _btnSaveProfile.Click += OnSaveProfileClick;
            headerCard.Controls.Add(_btnSaveProfile);

            BuildMoreActionsMenu();
            _btnMoreActions = new ModernButton();
            _btnMoreActions.Text = "⋯";
            _btnMoreActions.Variant = ModernButtonVariant.Secondary;
            _btnMoreActions.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _btnMoreActions.Location = new Point(526, 14);
            _btnMoreActions.Size = new Size(42, 36);
            _btnMoreActions.Click += delegate
            {
                if (_editingProfile != null)
                {
                    _menuAutoApply.Checked = _editingProfile.AutoApplyOnConnect;
                }
                _moreActionsMenu.Show(_btnMoreActions, new Point(0, _btnMoreActions.Height + 4));
            };
            headerCard.Controls.Add(_btnMoreActions);

            _lblStatusBanner = new Label();
            _lblStatusBanner.Text = "Selecciona o conecta un mando";
            _lblStatusBanner.ForeColor = UiTheme.TextSecondary;
            _lblStatusBanner.Font = new Font("Segoe UI", 8.9f);
            _lblStatusBanner.Location = new Point(16, 58);
            _lblStatusBanner.Size = new Size(650, 20);
            _lblStatusBanner.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            headerCard.Controls.Add(_lblStatusBanner);

            // Barra de 4 pestanas del mando (Jugar, Luces, Gatillos, Monitor)
            Panel navHost = new Panel();
            navHost.Dock = DockStyle.Top;
            navHost.Height = 56;
            navHost.BackColor = UiTheme.BgCanvas;
            _controllerActiveHost.Controls.Add(navHost);
            navHost.BringToFront();

            _tabsController = new ModernSegmented();
            _tabsController.Items = new string[] { "Jugar", "Luces", "Gatillos", "Monitor" };
            _tabsController.AccentActive = true;
            _tabsController.Location = new Point(0, 12);
            _tabsController.Size = new Size(472, 36);
            _tabsController.SelectedIndex = 0;
            _tabsController.SelectedIndexChanged += delegate
            {
                SwitchControllerTab(_tabsController.SelectedIndex);
            };
            navHost.Controls.Add(_tabsController);

            // Contenedor de contenido de las 4 pestanas
            Panel contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = UiTheme.BgCanvas;
            _controllerActiveHost.Controls.Add(contentHost);
            contentHost.BringToFront();

            _panelPlay = CreateTabPanel(contentHost);
            _panelLights = CreateTabPanel(contentHost);
            _panelTriggers = CreateTabPanel(contentHost);
            _panelMonitor = CreateTabPanel(contentHost);

            BuildPlaySection(_panelPlay);
            BuildLightsSection(_panelLights);
            BuildTriggersSection(_panelTriggers);
            BuildMonitorSection(_panelMonitor);
            SwitchControllerTab(0);
        }

        private static Panel CreateTabPanel(Panel host)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.AutoScroll = true;
            p.BackColor = UiTheme.BgCanvas;
            p.Padding = new Padding(0, 6, 4, 8);
            host.Controls.Add(p);
            return p;
        }

        private void ShowDiscoverView()
        {
            _isDiscoverViewActive = true;
            _viewController.Visible = false;
            _viewDiscover.Visible = true;
            _btnNavDiscover.Invalidate();
            _lstControllers.Invalidate();
            UpdateAuthListenerState();
            if (_lastBtDevices.Count == 0 && !_discoverBusy)
            {
                RunDiscoverScanAsync(false, 1, "Cargando mandos Bluetooth y guardados...");
            }
        }

        private void ShowControllerView()
        {
            _isDiscoverViewActive = false;
            _viewDiscover.Visible = false;
            _viewController.Visible = true;
            _btnNavDiscover.Invalidate();
            _lstControllers.Invalidate();
            UpdateAuthListenerState();
        }

        private void SwitchControllerTab(int index)
        {
            if (index < 0 || index > 3) index = 0;
            _selectedTabIndex = index;
            _panelPlay.Visible = (index == 0);
            _panelLights.Visible = (index == 1);
            _panelTriggers.Visible = (index == 2);
            _panelMonitor.Visible = (index == 3);
        }

        private void BuildMoreActionsMenu()
        {
            _moreActionsMenu = new ContextMenuStrip();

            _menuAutoApply = new ToolStripMenuItem("Auto-aplicar perfil al conectar");
            _menuAutoApply.CheckOnClick = true;
            _menuAutoApply.Click += delegate
            {
                if (_editingProfile == null) return;
                _editingProfile.AutoApplyOnConnect = _menuAutoApply.Checked;
                SetSaveDirty(true);
            };
            _moreActionsMenu.Items.Add(_menuAutoApply);

            ToolStripMenuItem menuBtOff = new ToolStripMenuItem("Apagar mando (desconectar Bluetooth)");
            menuBtOff.Click += OnDisconnectBtClick;
            _moreActionsMenu.Items.Add(menuBtOff);

            _moreActionsMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem menuDelete = new ToolStripMenuItem("Restablecer / Eliminar perfil");
            menuDelete.Click += OnDeleteProfileClick;
            _moreActionsMenu.Items.Add(menuDelete);
        }

        // ==================== PESTANA 1: JUGAR ====================
        private void BuildPlaySection(Panel parent)
        {
            RoundedCard cardModes = new RoundedCard();
            cardModes.CardTitle = "Modo de juego en Windows";
            cardModes.CardSubtitle = "Elige cómo detectan los juegos este mando. Se guarda por dirección MAC.";
            cardModes.Location = new Point(0, 4);
            cardModes.Size = new Size(684, 214);
            parent.Controls.Add(cardModes);

            string[] titles = new string[] { "Nativo PS5", "PlayStation (DS4)", "Xbox 360" };
            string[] descs = new string[]
            {
                "Sin emulación.\nJuegos modernos ven tu DualSense real como mando de PS5.",
                "Mando PS4 virtual (ViGEm).\nIconos PlayStation en juegos sin soporte BT directo.",
                "Mando XInput universal.\nCompatible con el 100% de juegos PC y Game Pass."
            };
            string[] modes = new string[] { "Native", "DS4", "Xbox360" };

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                string modeKey = modes[i];
                string title = titles[i];
                string desc = descs[i];

                DoubleBufferedPanel card = new DoubleBufferedPanel();
                card.Location = new Point(18 + i * 220, 66);
                card.Size = new Size(208, 130);
                card.Cursor = Cursors.Hand;
                card.MouseEnter += delegate { _hoverModeCard = idx; card.Invalidate(); };
                card.MouseLeave += delegate { if (_hoverModeCard == idx) { _hoverModeCard = -1; card.Invalidate(); } };
                card.Paint += delegate(object sender, PaintEventArgs e)
                {
                    bool selected = _editingProfile != null && string.Equals(_editingProfile.EmulationMode, modeKey, StringComparison.OrdinalIgnoreCase);
                    bool hovered = (_hoverModeCard == idx);
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    g.Clear(UiTheme.BgSurface);

                    RectangleF rect = new RectangleF(1f, 1f, card.Width - 2.5f, card.Height - 2.5f);
                    Color fill = selected
                        ? Color.FromArgb(26, 40, 68)
                        : (hovered ? UiTheme.BgSurfaceElevated : UiTheme.BgControl);
                    Color border = selected
                        ? UiTheme.AccentBlue
                        : (hovered ? UiTheme.BorderStrong : UiTheme.BorderHairline);

                    using (SolidBrush br = new SolidBrush(fill))
                    using (Pen pen = new Pen(border, selected ? 1.6f : 1f))
                    {
                        UiGfx.FillRoundedRect(g, br, rect, 10f);
                        UiGfx.DrawRoundedRect(g, pen, rect, 10f);
                    }

                    using (SolidBrush dot = new SolidBrush(selected ? UiTheme.AccentCyan : UiTheme.TextMuted))
                    {
                        g.FillEllipse(dot, 14, 17, 9, 9);
                    }
                    using (Font fTitle = new Font("Segoe UI", 9.8f, FontStyle.Bold))
                    using (SolidBrush bTitle = new SolidBrush(UiTheme.TextPrimary))
                    {
                        g.DrawString(title, fTitle, bTitle, 29, 12);
                    }

                    if (selected)
                    {
                        RectangleF badge = new RectangleF(card.Width - 62f, 12f, 50f, 18f);
                        using (SolidBrush brBadge = new SolidBrush(UiTheme.AccentBlue))
                        using (Font fBadge = new Font("Segoe UI", 6.8f, FontStyle.Bold))
                        using (SolidBrush bBadge = new SolidBrush(Color.White))
                        using (StringFormat sfBadge = new StringFormat())
                        {
                            UiGfx.FillRoundedRect(g, brBadge, badge, 5f);
                            sfBadge.Alignment = StringAlignment.Center;
                            sfBadge.LineAlignment = StringAlignment.Center;
                            g.DrawString("ACTIVO", fBadge, bBadge, badge, sfBadge);
                        }
                    }

                    using (Font fDesc = new Font("Segoe UI", 8.4f))
                    using (SolidBrush bDesc = new SolidBrush(UiTheme.TextSecondary))
                    {
                        g.DrawString(desc, fDesc, bDesc, new RectangleF(14, 44, card.Width - 28, 76));
                    }
                };
                card.Click += delegate
                {
                    if (_editingProfile == null) return;
                    _editingProfile.EmulationMode = modeKey;
                    InvalidateModeCards();
                    SetSaveDirty(true);
                    if (!string.IsNullOrEmpty(_selectedMac))
                    {
                        _manager.ApplyEmulationMode(_selectedMac, _editingProfile, false);
                        RefreshPlayStatusUI();
                        RefreshControllerList();
                    }
                };
                _modeCards[idx] = card;
                cardModes.Controls.Add(card);
            }

            RoundedCard cardGuard = new RoundedCard();
            cardGuard.CardTitle = "Protección anti-doble mando y vibración";
            cardGuard.CardSubtitle = "HidHide oculta el DualSense físico al emular para que los juegos solo detecten 1 mando.";
            cardGuard.Location = new Point(0, 232);
            cardGuard.Size = new Size(684, 190);
            parent.Controls.Add(cardGuard);

            _chkAutoHidHide = new ModernToggle();
            _chkAutoHidHide.Text = "Ocultar mando físico automáticamente con HidHide al emular";
            _chkAutoHidHide.Location = new Point(18, 66);
            _chkAutoHidHide.Size = new Size(640, 28);
            _chkAutoHidHide.CheckedChanged += delegate
            {
                if (_suppressUiEvents || _editingProfile == null) return;
                _editingProfile.DisableAutoHidHide = !_chkAutoHidHide.Checked;
                SetSaveDirty(true);
                if (!string.IsNullOrEmpty(_selectedMac))
                {
                    _manager.ApplyEmulationMode(_selectedMac, _editingProfile, false);
                    RefreshPlayStatusUI();
                }
            };
            cardGuard.Controls.Add(_chkAutoHidHide);

            _chkGameRumble = new ModernToggle();
            _chkGameRumble.Text = "Reenviar vibración de juegos hacia los motores del DualSense";
            _chkGameRumble.Location = new Point(18, 98);
            _chkGameRumble.Size = new Size(640, 28);
            _chkGameRumble.CheckedChanged += delegate
            {
                if (_suppressUiEvents || _editingProfile == null) return;
                _editingProfile.DisableGameRumble = !_chkGameRumble.Checked;
                SetSaveDirty(true);
            };
            cardGuard.Controls.Add(_chkGameRumble);

            _lblPlayStatus = new Label();
            _lblPlayStatus.Text = "Estado: Listo";
            _lblPlayStatus.ForeColor = UiTheme.TextSecondary;
            _lblPlayStatus.Font = new Font("Segoe UI", 8.8f);
            _lblPlayStatus.Location = new Point(18, 136);
            _lblPlayStatus.Size = new Size(460, 40);
            cardGuard.Controls.Add(_lblPlayStatus);

            _btnActivateHidHide = new ModernButton();
            _btnActivateHidHide.Text = "Activar HidHide (Admin)";
            _btnActivateHidHide.CustomFillColor = UiTheme.AccentAmber;
            _btnActivateHidHide.CustomTextColor = Color.FromArgb(16, 18, 22);
            _btnActivateHidHide.Location = new Point(490, 134);
            _btnActivateHidHide.Size = new Size(176, 34);
            _btnActivateHidHide.Visible = false;
            _btnActivateHidHide.Click += delegate
            {
                if (_editingProfile == null || string.IsNullOrEmpty(_selectedMac)) return;
                _manager.ApplyEmulationMode(_selectedMac, _editingProfile, true);
                RefreshPlayStatusUI();
            };
            cardGuard.Controls.Add(_btnActivateHidHide);
        }

        private void InvalidateModeCards()
        {
            for (int i = 0; i < _modeCards.Length; i++)
            {
                if (_modeCards[i] != null) _modeCards[i].Invalidate();
            }
        }

        private void RefreshPlayStatusUI()
        {
            if (string.IsNullOrEmpty(_selectedMac))
            {
                _lblPlayStatus.Text = "Selecciona un mando para configurar su modo de juego.";
                _lblPlayStatus.ForeColor = UiTheme.TextSecondary;
                _btnActivateHidHide.Visible = false;
                return;
            }

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null)
            {
                _lblPlayStatus.Text = "Mando desconectado. El modo seleccionado se activará al conectarlo.";
                _lblPlayStatus.ForeColor = UiTheme.TextSecondary;
                _btnActivateHidHide.Visible = false;
                return;
            }

            _lblPlayStatus.Text = ac.EmulationStatusMessage;
            _lblPlayStatus.ForeColor = ac.HidHideNeedsAdmin ? UiTheme.AccentAmber : UiTheme.AccentGreen;
            _btnActivateHidHide.Visible = ac.HidHideNeedsAdmin;
        }

        // ==================== PESTANA 2: LUCES ====================
        private void BuildLightsSection(Panel parent)
        {
            _cardLightMain = new RoundedCard();
            _cardLightMain.CardTitle = "Barra de luz RGB";
            _cardLightMain.CardSubtitle = "Vista previa en tiempo real, selector continuo de tono y efectos.";
            _cardLightMain.Location = new Point(0, 4);
            _cardLightMain.Size = new Size(684, 326);
            parent.Controls.Add(_cardLightMain);

            _heroLightPreview = new DualSenseHeroPreview();
            _heroLightPreview.Location = new Point(18, 64);
            _heroLightPreview.Size = new Size(648, 118);
            _cardLightMain.Controls.Add(_heroLightPreview);

            _segLightbarMode = new ModernSegmented();
            _segLightbarMode.Items = new string[] { "Color fijo", "Respiración", "Arcoíris", "Según batería" };
            _segLightbarMode.AccentActive = false;
            _segLightbarMode.Location = new Point(18, 192);
            _segLightbarMode.Size = new Size(424, 34);
            _segLightbarMode.SelectedIndexChanged += OnAnyProfileInputChanged;
            _cardLightMain.Controls.Add(_segLightbarMode);

            // 8 swatches circulares/redondeados
            Color[] swatches = new Color[]
            {
                Color.FromArgb(0, 100, 255),
                Color.FromArgb(255, 0, 0),
                Color.FromArgb(255, 0, 140),
                Color.FromArgb(195, 0, 255),
                Color.FromArgb(0, 225, 70),
                Color.FromArgb(0, 220, 255),
                Color.FromArgb(255, 115, 0),
                Color.FromArgb(0, 0, 0)
            };
            for (int i = 0; i < swatches.Length; i++)
            {
                Color c = swatches[i];
                DoubleBufferedPanel sw = new DoubleBufferedPanel();
                sw.Location = new Point(454 + i * 27, 196);
                sw.Size = new Size(22, 26);
                sw.Cursor = Cursors.Hand;
                sw.BackColor = UiTheme.BgSurface;
                sw.Paint += delegate(object sender, PaintEventArgs e)
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(UiTheme.BgSurface);
                    RectangleF r = new RectangleF(1f, 2f, 20f, 20f);
                    using (SolidBrush br = new SolidBrush(c))
                    using (Pen p = new Pen(UiTheme.BorderStrong, 1f))
                    {
                        UiGfx.FillRoundedRect(g, br, r, 6f);
                        UiGfx.DrawRoundedRect(g, p, r, 6f);
                    }
                };
                sw.Click += delegate
                {
                    _suppressUiEvents = true;
                    _trkR.Value = c.R;
                    _trkG.Value = c.G;
                    _trkB.Value = c.B;
                    if (_segLightbarMode.SelectedIndex != 0) _segLightbarMode.SelectedIndex = 0;
                    UpdateRgbLabels(true);
                    _suppressUiEvents = false;
                    OnAnyProfileInputChanged(null, EventArgs.Empty);
                };
                _cardLightMain.Controls.Add(sw);
            }

            Label lblTone = new Label();
            lblTone.Text = "Barra de tono (mueve hacia la derecha para morado → magenta → rojo):";
            lblTone.ForeColor = UiTheme.TextSecondary;
            lblTone.Font = new Font("Segoe UI", 8.4f);
            lblTone.Location = new Point(18, 236);
            lblTone.Size = new Size(648, 18);
            _cardLightMain.Controls.Add(lblTone);

            _hueBar = new ModernHueBar();
            _hueBar.Location = new Point(18, 256);
            _hueBar.Size = new Size(648, 28);
            _hueBar.HueChanged += delegate
            {
                if (_suppressUiEvents) return;
                byte hr, hg, hb;
                ModernHueBar.HsvToRgb(_hueBar.Hue, 1.0, 1.0, out hr, out hg, out hb);
                _suppressUiEvents = true;
                _trkR.Value = hr;
                _trkG.Value = hg;
                _trkB.Value = hb;
                if (_segLightbarMode.SelectedIndex != 0) _segLightbarMode.SelectedIndex = 0;
                UpdateRgbLabels(false);
                _suppressUiEvents = false;
                OnAnyProfileInputChanged(null, EventArgs.Empty);
            };
            _cardLightMain.Controls.Add(_hueBar);

            _btnToggleFineRgb = new ModernButton();
            _btnToggleFineRgb.Text = "▸ Ajuste fino RGB y calibración";
            _btnToggleFineRgb.Variant = ModernButtonVariant.Ghost;
            _btnToggleFineRgb.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            _btnToggleFineRgb.Location = new Point(18, 294);
            _btnToggleFineRgb.Size = new Size(254, 30);
            _btnToggleFineRgb.Click += delegate
            {
                _isFineRgbExpanded = !_isFineRgbExpanded;
                UpdateLightsDisclosureLayout();
            };
            _cardLightMain.Controls.Add(_btnToggleFineRgb);

            _btnColorPicker = new ModernButton();
            _btnColorPicker.Text = "Selector completo...";
            _btnColorPicker.Variant = ModernButtonVariant.Secondary;
            _btnColorPicker.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            _btnColorPicker.Location = new Point(512, 294);
            _btnColorPicker.Size = new Size(154, 30);
            _btnColorPicker.Click += OnColorPickerClick;
            _cardLightMain.Controls.Add(_btnColorPicker);

            // Area colapsable de ajuste fino
            _pnlFineRgbArea = new Panel();
            _pnlFineRgbArea.Location = new Point(18, 334);
            _pnlFineRgbArea.Size = new Size(648, 152);
            _pnlFineRgbArea.BackColor = UiTheme.BgSurface;
            _pnlFineRgbArea.Visible = false;
            _cardLightMain.Controls.Add(_pnlFineRgbArea);

            CreateRgbSliderRow(_pnlFineRgbArea, "Rojo (R)", UiTheme.AccentRed, 4, out _trkR, out _lblRVal);
            CreateRgbSliderRow(_pnlFineRgbArea, "Verde (G)", UiTheme.AccentGreen, 38, out _trkG, out _lblGVal);
            CreateRgbSliderRow(_pnlFineRgbArea, "Azul (B)", UiTheme.AccentBlue, 72, out _trkB, out _lblBVal);

            _chkCalibrateLed = new ModernToggle();
            _chkCalibrateLed.Text = "Calibración real para LED DualSense (evita tinte azulado en morados)";
            _chkCalibrateLed.Location = new Point(0, 114);
            _chkCalibrateLed.Size = new Size(640, 28);
            _chkCalibrateLed.Checked = true;
            _chkCalibrateLed.CheckedChanged += OnAnyProfileInputChanged;
            _pnlFineRgbArea.Controls.Add(_chkCalibrateLed);

            // Tarjeta 2: LEDs secundarios
            _cardLightSecondary = new RoundedCard();
            _cardLightSecondary.CardTitle = "LEDs secundarios";
            _cardLightSecondary.CardSubtitle = "5 LEDs de jugador bajo el touchpad y LED naranja del botón Mute.";
            _cardLightSecondary.Location = new Point(0, 352);
            _cardLightSecondary.Size = new Size(684, 150);
            parent.Controls.Add(_cardLightSecondary);

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                ModernButton b = new ModernButton();
                b.Text = (i + 1).ToString();
                b.Variant = ModernButtonVariant.Secondary;
                b.CornerRadius = 8;
                b.Location = new Point(18 + i * 42, 66);
                b.Size = new Size(36, 34);
                b.Click += delegate
                {
                    if (_editingProfile == null) return;
                    byte bit = (byte)(1 << idx);
                    _editingProfile.PlayerLedsMask = (byte)(_editingProfile.PlayerLedsMask ^ bit);
                    UpdatePlayerLedButtonsVisual();
                    MarkUnsavedAndSend(true);
                };
                _playerLedBtns[i] = b;
                _cardLightSecondary.Controls.Add(b);
            }

            ModernButton btnPlayerOff = new ModernButton();
            btnPlayerOff.Text = "Off";
            btnPlayerOff.Variant = ModernButtonVariant.Ghost;
            btnPlayerOff.CornerRadius = 8;
            btnPlayerOff.Location = new Point(232, 66);
            btnPlayerOff.Size = new Size(46, 34);
            btnPlayerOff.Click += delegate
            {
                if (_editingProfile == null) return;
                _editingProfile.PlayerLedsMask = 0x00;
                UpdatePlayerLedButtonsVisual();
                MarkUnsavedAndSend(true);
            };
            _cardLightSecondary.Controls.Add(btnPlayerOff);

            _segLedBrightness = new ModernSegmented();
            _segLedBrightness.Items = new string[] { "Alto", "Medio", "Bajo" };
            _segLedBrightness.AccentActive = false;
            _segLedBrightness.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _segLedBrightness.Location = new Point(292, 66);
            _segLedBrightness.Size = new Size(172, 34);
            _segLedBrightness.SelectedIndexChanged += OnAnyProfileInputChanged;
            _cardLightSecondary.Controls.Add(_segLedBrightness);

            _segMuteLed = new ModernSegmented();
            _segMuteLed.Items = new string[] { "Mute Off", "Fijo", "Pulso" };
            _segMuteLed.AccentActive = false;
            _segMuteLed.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _segMuteLed.Location = new Point(476, 66);
            _segMuteLed.Size = new Size(190, 34);
            _segMuteLed.SelectedIndexChanged += OnAnyProfileInputChanged;
            _cardLightSecondary.Controls.Add(_segMuteLed);

            Label lblNote = new Label();
            lblNote.Text = "Los 5 LEDs inferiores son blanco-azulados por hardware; apágalos ('Off') para apreciar morados puros.";
            lblNote.ForeColor = UiTheme.TextMuted;
            lblNote.Font = new Font("Segoe UI", 8.2f);
            lblNote.Location = new Point(18, 114);
            lblNote.Size = new Size(648, 20);
            _cardLightSecondary.Controls.Add(lblNote);

            UpdateLightsDisclosureLayout();
        }

        private void CreateRgbSliderRow(Panel host, string label, Color accent, int y, out ModernSlider trk, out Label valLbl)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.ForeColor = accent;
            lbl.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lbl.Location = new Point(0, y + 3);
            lbl.Size = new Size(80, 22);
            host.Controls.Add(lbl);

            trk = new ModernSlider();
            trk.Minimum = 0;
            trk.Maximum = 255;
            trk.AccentColor = accent;
            trk.Location = new Point(86, y);
            trk.Size = new Size(506, 26);
            trk.ValueChanged += OnAnyProfileInputChanged;
            host.Controls.Add(trk);

            valLbl = new Label();
            valLbl.Text = "0";
            valLbl.ForeColor = UiTheme.TextPrimary;
            valLbl.Font = new Font("Consolas", 9.2f, FontStyle.Bold);
            valLbl.TextAlign = ContentAlignment.MiddleRight;
            valLbl.Location = new Point(600, y + 2);
            valLbl.Size = new Size(44, 22);
            host.Controls.Add(valLbl);
        }

        private void UpdateLightsDisclosureLayout()
        {
            _pnlFineRgbArea.Visible = _isFineRgbExpanded;
            _btnToggleFineRgb.Text = _isFineRgbExpanded ? "▾ Ocultar ajuste fino RGB" : "▸ Ajuste fino RGB y calibración";
            _cardLightMain.Height = _isFineRgbExpanded ? 498 : 338;
            _cardLightSecondary.Location = new Point(0, _cardLightMain.Bottom + 16);
        }

        // ==================== PESTANA 3: GATILLOS ====================
        private void BuildTriggersSection(Panel parent)
        {
            _cardTriggersMain = new RoundedCard();
            _cardTriggersMain.CardTitle = "Gatillos adaptativos";
            _cardTriggersMain.CardSubtitle = "Resistencia física, topes y retroceso en R2 y L2.";
            _cardTriggersMain.Location = new Point(0, 4);
            _cardTriggersMain.Size = new Size(684, 270);
            parent.Controls.Add(_cardTriggersMain);

            _chkLinkTriggers = new ModernToggle();
            _chkLinkTriggers.Text = "Sincronizar L2 y R2 con los mismos ajustes";
            _chkLinkTriggers.Location = new Point(18, 64);
            _chkLinkTriggers.Size = new Size(340, 28);
            _chkLinkTriggers.CheckedChanged += OnLinkTriggersChanged;
            _cardTriggersMain.Controls.Add(_chkLinkTriggers);

            ModernButton btnResetTrigs = new ModernButton();
            btnResetTrigs.Text = "Soltar ambos (Off)";
            btnResetTrigs.Variant = ModernButtonVariant.Secondary;
            btnResetTrigs.Location = new Point(502, 62);
            btnResetTrigs.Size = new Size(164, 30);
            btnResetTrigs.Click += delegate
            {
                _suppressUiEvents = true;
                _segR2Mode.SelectedIndex = 0;
                _segL2Mode.SelectedIndex = 0;
                _suppressUiEvents = false;
                UpdateTriggerParamLabels(true);
                UpdateTriggerParamLabels(false);
                OnAnyProfileInputChanged(null, EventArgs.Empty);
            };
            _cardTriggersMain.Controls.Add(btnResetTrigs);

            RoundedCard pnlR2 = new RoundedCard();
            pnlR2.SurfaceColor = UiTheme.BgControl;
            pnlR2.CornerRadius = 10;
            pnlR2.Location = new Point(18, 102);
            pnlR2.Size = new Size(648, 152);
            _cardTriggersMain.Controls.Add(pnlR2);

            BuildSingleTriggerControls(pnlR2, "Gatillo R2", true, out _segR2Mode, out _trkR2P1, out _trkR2P2, out _trkR2P3,
                out _lblR2P1Name, out _lblR2P2Name, out _lblR2P3Name, out _lblR2P1Val, out _lblR2P2Val, out _lblR2P3Val);

            _pnlL2Block = new RoundedCard();
            _pnlL2Block.SurfaceColor = UiTheme.BgControl;
            _pnlL2Block.CornerRadius = 10;
            _pnlL2Block.Location = new Point(18, 266);
            _pnlL2Block.Size = new Size(648, 152);
            _cardTriggersMain.Controls.Add(_pnlL2Block);

            BuildSingleTriggerControls(_pnlL2Block, "Gatillo L2", false, out _segL2Mode, out _trkL2P1, out _trkL2P2, out _trkL2P3,
                out _lblL2P1Name, out _lblL2P2Name, out _lblL2P3Name, out _lblL2P1Val, out _lblL2P2Val, out _lblL2P3Val);

            _cardRumble = new RoundedCard();
            _cardRumble.CardTitle = "Prueba de vibración";
            _cardRumble.CardSubtitle = "Comprueba los motores izquierdo y derecho en directo.";
            _cardRumble.Location = new Point(0, 290);
            _cardRumble.Size = new Size(684, 186);
            parent.Controls.Add(_cardRumble);

            Label lblML = new Label();
            lblML.Text = "Motor izquierdo:";
            lblML.ForeColor = UiTheme.TextSecondary;
            lblML.Location = new Point(18, 66);
            lblML.Size = new Size(124, 22);
            _cardRumble.Controls.Add(lblML);

            _trkMotorLeft = new ModernSlider();
            _trkMotorLeft.Minimum = 0;
            _trkMotorLeft.Maximum = 255;
            _trkMotorLeft.AccentColor = UiTheme.AccentBlue;
            _trkMotorLeft.Location = new Point(148, 64);
            _trkMotorLeft.Size = new Size(462, 26);
            _trkMotorLeft.ValueChanged += OnRumbleSliderChanged;
            _cardRumble.Controls.Add(_trkMotorLeft);

            _lblMotorLeftVal = new Label();
            _lblMotorLeftVal.Text = "0";
            _lblMotorLeftVal.ForeColor = UiTheme.TextPrimary;
            _lblMotorLeftVal.Font = new Font("Consolas", 9.2f, FontStyle.Bold);
            _lblMotorLeftVal.TextAlign = ContentAlignment.MiddleRight;
            _lblMotorLeftVal.Location = new Point(620, 66);
            _lblMotorLeftVal.Size = new Size(44, 22);
            _cardRumble.Controls.Add(_lblMotorLeftVal);

            Label lblMR = new Label();
            lblMR.Text = "Motor derecho:";
            lblMR.ForeColor = UiTheme.TextSecondary;
            lblMR.Location = new Point(18, 100);
            lblMR.Size = new Size(124, 22);
            _cardRumble.Controls.Add(lblMR);

            _trkMotorRight = new ModernSlider();
            _trkMotorRight.Minimum = 0;
            _trkMotorRight.Maximum = 255;
            _trkMotorRight.AccentColor = UiTheme.AccentCyan;
            _trkMotorRight.Location = new Point(148, 98);
            _trkMotorRight.Size = new Size(462, 26);
            _trkMotorRight.ValueChanged += OnRumbleSliderChanged;
            _cardRumble.Controls.Add(_trkMotorRight);

            _lblMotorRightVal = new Label();
            _lblMotorRightVal.Text = "0";
            _lblMotorRightVal.ForeColor = UiTheme.TextPrimary;
            _lblMotorRightVal.Font = new Font("Consolas", 9.2f, FontStyle.Bold);
            _lblMotorRightVal.TextAlign = ContentAlignment.MiddleRight;
            _lblMotorRightVal.Location = new Point(620, 100);
            _lblMotorRightVal.Size = new Size(44, 22);
            _cardRumble.Controls.Add(_lblMotorRightVal);

            ModernButton btnSoft = new ModernButton();
            btnSoft.Text = "Pulso suave";
            btnSoft.Variant = ModernButtonVariant.Secondary;
            btnSoft.Location = new Point(18, 138);
            btnSoft.Size = new Size(134, 32);
            btnSoft.Click += delegate { TriggerTestRumblePulse(90, 110, 500); };
            _cardRumble.Controls.Add(btnSoft);

            ModernButton btnHard = new ModernButton();
            btnHard.Text = "Pulso fuerte";
            btnHard.Variant = ModernButtonVariant.Primary;
            btnHard.Location = new Point(162, 138);
            btnHard.Size = new Size(134, 32);
            btnHard.Click += delegate { TriggerTestRumblePulse(210, 210, 500); };
            _cardRumble.Controls.Add(btnHard);

            ModernButton btnStop = new ModernButton();
            btnStop.Text = "Detener";
            btnStop.Variant = ModernButtonVariant.Danger;
            btnStop.Location = new Point(306, 138);
            btnStop.Size = new Size(112, 32);
            btnStop.Click += delegate
            {
                _rumblePulseTimer.Stop();
                _suppressUiEvents = true;
                _trkMotorLeft.Value = 0;
                _trkMotorRight.Value = 0;
                _lblMotorLeftVal.Text = "0";
                _lblMotorRightVal.Text = "0";
                _suppressUiEvents = false;
                if (!string.IsNullOrEmpty(_selectedMac)) _manager.StopRumble(_selectedMac);
            };
            _cardRumble.Controls.Add(btnStop);

            UpdateTriggersLayout();
        }

        private void UpdateTriggersLayout()
        {
            bool showL2 = !_chkLinkTriggers.Checked;
            _pnlL2Block.Visible = showL2;
            _cardTriggersMain.Height = showL2 ? 436 : 272;
            _cardRumble.Location = new Point(0, _cardTriggersMain.Bottom + 16);
        }

        private void BuildSingleTriggerControls(
            Panel grp, string title, bool isRight,
            out ModernSegmented segMode, out ModernSlider t1, out ModernSlider t2, out ModernSlider t3,
            out Label n1, out Label n2, out Label n3,
            out Label v1, out Label v2, out Label v3)
        {
            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblTitle.ForeColor = UiTheme.TextPrimary;
            lblTitle.Location = new Point(14, 14);
            lblTitle.Size = new Size(106, 24);
            grp.Controls.Add(lblTitle);

            segMode = new ModernSegmented();
            segMode.Items = new string[] { "Apagado", "Continuo", "Disparo", "Vibración" };
            segMode.AccentActive = false;
            segMode.Font = new Font("Segoe UI", 8.4f, FontStyle.Bold);
            segMode.Location = new Point(128, 10);
            segMode.Size = new Size(504, 32);
            segMode.SelectedIndexChanged += delegate
            {
                UpdateTriggerParamLabels(isRight);
                OnAnyProfileInputChanged(null, EventArgs.Empty);
            };
            grp.Controls.Add(segMode);

            CreateTriggerParamRow(grp, 52, out n1, out t1, out v1);
            CreateTriggerParamRow(grp, 84, out n2, out t2, out v2);
            CreateTriggerParamRow(grp, 116, out n3, out t3, out v3);
        }

        private void CreateTriggerParamRow(Panel grp, int y, out Label nameLbl, out ModernSlider trk, out Label valLbl)
        {
            nameLbl = new Label();
            nameLbl.Text = "Inicio:";
            nameLbl.ForeColor = UiTheme.TextSecondary;
            nameLbl.Location = new Point(14, y + 2);
            nameLbl.Size = new Size(108, 22);
            grp.Controls.Add(nameLbl);

            trk = new ModernSlider();
            trk.Minimum = 0;
            trk.Maximum = 255;
            trk.AccentColor = UiTheme.AccentBlue;
            trk.Location = new Point(128, y);
            trk.Size = new Size(454, 24);
            trk.ValueChanged += OnAnyProfileInputChanged;
            grp.Controls.Add(trk);

            valLbl = new Label();
            valLbl.Text = "0";
            valLbl.ForeColor = UiTheme.TextPrimary;
            valLbl.Font = new Font("Consolas", 9f, FontStyle.Bold);
            valLbl.TextAlign = ContentAlignment.MiddleRight;
            valLbl.Location = new Point(588, y + 2);
            valLbl.Size = new Size(44, 22);
            grp.Controls.Add(valLbl);
        }

        // ==================== PESTANA 4: MONITOR ====================
        private void BuildMonitorSection(Panel parent)
        {
            RoundedCard cardBat = new RoundedCard();
            cardBat.CardTitle = "Estado del hardware";
            cardBat.CardSubtitle = "Nivel de batería, versión de firmware y accesorios.";
            cardBat.Location = new Point(0, 4);
            cardBat.Size = new Size(684, 128);
            parent.Controls.Add(cardBat);

            _pnlBatteryBar = new DoubleBufferedPanel();
            _pnlBatteryBar.Location = new Point(18, 64);
            _pnlBatteryBar.Size = new Size(206, 22);
            _pnlBatteryBar.Paint += OnPaintBatteryBar;
            cardBat.Controls.Add(_pnlBatteryBar);

            _lblBatteryText = new Label();
            _lblBatteryText.Text = "Batería: --%";
            _lblBatteryText.ForeColor = UiTheme.TextPrimary;
            _lblBatteryText.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            _lblBatteryText.Location = new Point(236, 63);
            _lblBatteryText.Size = new Size(430, 22);
            cardBat.Controls.Add(_lblBatteryText);

            _lblFirmwareText = new Label();
            _lblFirmwareText.Text = "Firmware: --";
            _lblFirmwareText.ForeColor = UiTheme.TextSecondary;
            _lblFirmwareText.Font = new Font("Segoe UI", 8.5f);
            _lblFirmwareText.Location = new Point(18, 96);
            _lblFirmwareText.Size = new Size(370, 20);
            cardBat.Controls.Add(_lblFirmwareText);

            _lblAudioStatus = new Label();
            _lblAudioStatus.Text = "Jack 3.5mm / Mic: --";
            _lblAudioStatus.ForeColor = UiTheme.TextSecondary;
            _lblAudioStatus.Font = new Font("Segoe UI", 8.5f);
            _lblAudioStatus.Location = new Point(398, 96);
            _lblAudioStatus.Size = new Size(268, 20);
            cardBat.Controls.Add(_lblAudioStatus);

            RoundedCard cardLive = new RoundedCard();
            cardLive.CardTitle = "Telemetría en vivo";
            cardLive.CardSubtitle = "Joysticks, gatillos, panel táctil y sensores de movimiento.";
            cardLive.Location = new Point(0, 148);
            cardLive.Size = new Size(684, 336);
            parent.Controls.Add(cardLive);

            _pnlLiveCanvas = new DoubleBufferedPanel();
            _pnlLiveCanvas.Location = new Point(18, 60);
            _pnlLiveCanvas.Size = new Size(648, 202);
            _pnlLiveCanvas.BackColor = UiTheme.BgSurface;
            _pnlLiveCanvas.Paint += OnPaintLiveCanvas;
            cardLive.Controls.Add(_pnlLiveCanvas);

            _lblButtonsLive = new Label();
            _lblButtonsLive.Text = "Botones: --";
            _lblButtonsLive.ForeColor = UiTheme.TextPrimary;
            _lblButtonsLive.Location = new Point(18, 272);
            _lblButtonsLive.Size = new Size(648, 22);
            cardLive.Controls.Add(_lblButtonsLive);

            _lblImuLive = new Label();
            _lblImuLive.Text = "IMU: Gyro (0, 0, 0) | Accel (0, 0, 0)";
            _lblImuLive.ForeColor = UiTheme.TextSecondary;
            _lblImuLive.Font = new Font("Segoe UI", 8.5f);
            _lblImuLive.Location = new Point(18, 298);
            _lblImuLive.Size = new Size(648, 22);
            cardLive.Controls.Add(_lblImuLive);
        }

        // ==================== SECCION GLOBAL: BUSCAR MANDOS ====================
        private void BuildDiscoverWorkspace(Panel parent)
        {
            Label lblTitle = new Label();
            lblTitle.Text = "Buscar y emparejar mandos";
            lblTitle.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            lblTitle.ForeColor = UiTheme.TextPrimary;
            lblTitle.Location = new Point(0, 2);
            lblTitle.Size = new Size(560, 32);
            parent.Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = "Detecta mandos DualSense cercanos (Create + PS 3s), reconecta mandos guardados desemparejados o acepta solicitudes Bluetooth automáticamente.";
            lblSub.Font = new Font("Segoe UI", 9f);
            lblSub.ForeColor = UiTheme.TextSecondary;
            lblSub.Location = new Point(0, 36);
            lblSub.Size = new Size(700, 36);
            parent.Controls.Add(lblSub);

            RoundedCard cardSearch = new RoundedCard();
            cardSearch.Location = new Point(0, 80);
            cardSearch.Size = new Size(700, 526);
            cardSearch.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            parent.Controls.Add(cardSearch);

            _btnDiscoverScan = new ModernButton();
            _btnDiscoverScan.Text = "Buscar cercanos (~5s)";
            _btnDiscoverScan.Variant = ModernButtonVariant.Primary;
            _btnDiscoverScan.Location = new Point(18, 18);
            _btnDiscoverScan.Size = new Size(188, 36);
            _btnDiscoverScan.Click += delegate
            {
                RunDiscoverScanAsync(true, 4, "Buscando mandos Bluetooth cercanos (~5 segundos)...");
            };
            cardSearch.Controls.Add(_btnDiscoverScan);

            _chkDiscoverOnlyControllers = new ModernToggle();
            _chkDiscoverOnlyControllers.Text = "Solo mandos";
            _chkDiscoverOnlyControllers.Checked = true;
            _chkDiscoverOnlyControllers.Location = new Point(220, 22);
            _chkDiscoverOnlyControllers.Size = new Size(146, 28);
            _chkDiscoverOnlyControllers.CheckedChanged += delegate { PopulateDiscoverList(); };
            cardSearch.Controls.Add(_chkDiscoverOnlyControllers);

            _chkAutoAuthListen = new ModernToggle();
            _chkAutoAuthListen.Text = "Escucha automática";
            _chkAutoAuthListen.Checked = true;
            _chkAutoAuthListen.Location = new Point(378, 22);
            _chkAutoAuthListen.Size = new Size(230, 28);
            _chkAutoAuthListen.CheckedChanged += delegate { UpdateAuthListenerState(); };
            cardSearch.Controls.Add(_chkAutoAuthListen);

            _lstDiscover = new ListBox();
            _lstDiscover.Location = new Point(18, 68);
            _lstDiscover.Size = new Size(664, 344);
            _lstDiscover.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _lstDiscover.BackColor = UiTheme.BgSurface;
            _lstDiscover.ForeColor = UiTheme.TextPrimary;
            _lstDiscover.BorderStyle = BorderStyle.None;
            _lstDiscover.DrawMode = DrawMode.OwnerDrawFixed;
            _lstDiscover.ItemHeight = 64;
            _lstDiscover.DrawItem += OnDrawDiscoverItem;
            _lstDiscover.SelectedIndexChanged += delegate { UpdateDiscoverActionButtons(); };
            cardSearch.Controls.Add(_lstDiscover);

            _lblDiscoverStatus = new Label();
            _lblDiscoverStatus.Text = "Pulsa 'Buscar cercanos (~5s)' para detectar mandos disponibles.";
            _lblDiscoverStatus.ForeColor = UiTheme.TextSecondary;
            _lblDiscoverStatus.Font = new Font("Segoe UI", 8.8f);
            _lblDiscoverStatus.Location = new Point(18, 424);
            _lblDiscoverStatus.Size = new Size(664, 36);
            _lblDiscoverStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            cardSearch.Controls.Add(_lblDiscoverStatus);

            _btnDiscoverPair = new ModernButton();
            _btnDiscoverPair.Text = "Emparejar y conectar";
            _btnDiscoverPair.Variant = ModernButtonVariant.Success;
            _btnDiscoverPair.Location = new Point(18, 470);
            _btnDiscoverPair.Size = new Size(196, 36);
            _btnDiscoverPair.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnDiscoverPair.Click += OnDiscoverPairClick;
            cardSearch.Controls.Add(_btnDiscoverPair);

            _btnDiscoverRemove = new ModernButton();
            _btnDiscoverRemove.Text = "Olvidar / Desemparejar";
            _btnDiscoverRemove.Variant = ModernButtonVariant.Danger;
            _btnDiscoverRemove.Location = new Point(226, 470);
            _btnDiscoverRemove.Size = new Size(188, 36);
            _btnDiscoverRemove.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnDiscoverRemove.Click += OnDiscoverRemoveClick;
            cardSearch.Controls.Add(_btnDiscoverRemove);

            ModernButton btnWinBt = new ModernButton();
            btnWinBt.Text = "Bluetooth de Windows";
            btnWinBt.Variant = ModernButtonVariant.Secondary;
            btnWinBt.Location = new Point(502, 470);
            btnWinBt.Size = new Size(180, 36);
            btnWinBt.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnWinBt.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true }); }
                catch { }
            };
            cardSearch.Controls.Add(btnWinBt);

            UpdateDiscoverActionButtons();
        }

        private void UpdateAuthListenerState()
        {
            if (_viewDiscover == null || _chkAutoAuthListen == null) return;
            bool shouldListen = _isDiscoverViewActive && _chkAutoAuthListen.Checked;

            if (shouldListen)
            {
                if (_authListener == null)
                {
                    _authListener = new BluetoothPairing.BluetoothAuthListener();
                    _authListener.DeviceAuthenticated += delegate(string mac)
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke(new Action(delegate()
                            {
                                _lblDiscoverStatus.ForeColor = UiTheme.AccentGreen;
                                _lblDiscoverStatus.Text = string.Format("✓ Emparejamiento automático aceptado para {0}. Conectando...", mac);
                                _manager.ScanDevices();
                                RefreshControllerList();
                                RunDiscoverScanAsync(false, 1, "Mando emparejado: actualizando lista...");
                            }));
                        }
                    };
                }
                _authListener.Start();
            }
            else
            {
                if (_authListener != null)
                {
                    _authListener.Dispose();
                    _authListener = null;
                }
            }
        }

        private void UpdateDiscoverActionButtons()
        {
            if (_lstDiscover == null) return;
            DiscoverListItem item = _lstDiscover.SelectedItem as DiscoverListItem;
            _btnDiscoverPair.Enabled = !_discoverBusy && item != null;
            _btnDiscoverRemove.Enabled = !_discoverBusy && item != null && (item.IsAuthenticated || item.IsRemembered);
            _btnDiscoverScan.Enabled = !_discoverBusy;
        }

        private void RunDiscoverScanAsync(bool issueInquiry, byte timeoutMult, string statusMsg)
        {
            if (_discoverBusy) return;
            _discoverBusy = true;
            _lblDiscoverStatus.ForeColor = UiTheme.AccentAmber;
            _lblDiscoverStatus.Text = statusMsg;
            UpdateDiscoverActionButtons();

            Thread t = new Thread(delegate()
            {
                List<BtDiscoveredDevice> found = new List<BtDiscoveredDevice>();
                string err = null;
                try
                {
                    found = BluetoothPairing.ScanDevices(issueInquiry, timeoutMult);
                }
                catch (Exception ex)
                {
                    err = ex.Message;
                }

                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(delegate()
                    {
                        _lastBtDevices = found;
                        _discoverBusy = false;
                        PopulateDiscoverList();
                        if (err != null)
                        {
                            _lblDiscoverStatus.ForeColor = UiTheme.AccentRed;
                            _lblDiscoverStatus.Text = "Error escaneando Bluetooth: " + err;
                        }
                        else
                        {
                            _lblDiscoverStatus.ForeColor = UiTheme.AccentGreen;
                            _lblDiscoverStatus.Text = string.Format("Listo: {0} dispositivo(s) encontrados.", _lstDiscover.Items.Count);
                        }
                        UpdateDiscoverActionButtons();
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void PopulateDiscoverList()
        {
            DiscoverListItem prev = _lstDiscover.SelectedItem as DiscoverListItem;
            string prevMac = prev != null ? prev.MacAddress : "";

            List<DiscoverListItem> rows = new List<DiscoverListItem>();
            HashSet<string> seenMacs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < _lastBtDevices.Count; i++)
            {
                BtDiscoveredDevice d = _lastBtDevices[i];
                if (_chkDiscoverOnlyControllers.Checked && !d.IsLikelyController) continue;

                ControllerProfile prof = _store.GetProfile(d.MacAddress);
                DiscoverListItem item = new DiscoverListItem();
                item.MacAddress = d.MacAddress;
                item.RawAddress = d.RawAddress;
                item.Name = (prof != null && !string.IsNullOrEmpty(prof.Name)) ? (prof.Name + " (" + d.Name + ")") : d.Name;
                item.IsConnected = d.IsConnected;
                item.IsRemembered = d.IsRemembered;
                item.IsAuthenticated = d.IsAuthenticated;
                item.IsLikelyController = d.IsLikelyController;
                rows.Add(item);
                seenMacs.Add(d.MacAddress);
            }

            List<ControllerProfile> saved = _store.GetAllProfiles();
            for (int i = 0; i < saved.Count; i++)
            {
                ControllerProfile p = saved[i];
                if (seenMacs.Contains(p.MacAddress)) continue;
                ulong raw;
                if (!BluetoothPairing.TryParseMacToUlong(p.MacAddress, out raw)) continue;

                DiscoverListItem savedItem = new DiscoverListItem();
                savedItem.MacAddress = p.MacAddress;
                savedItem.RawAddress = raw;
                savedItem.Name = string.IsNullOrEmpty(p.Name) ? ("DualSense " + p.MacAddress) : p.Name;
                savedItem.IsSavedUnpaired = true;
                savedItem.IsLikelyController = true;
                rows.Add(savedItem);
            }

            _lstDiscover.BeginUpdate();
            _lstDiscover.Items.Clear();
            int selIdx = -1;
            for (int i = 0; i < rows.Count; i++)
            {
                _lstDiscover.Items.Add(rows[i]);
                if (!string.IsNullOrEmpty(prevMac) && string.Equals(rows[i].MacAddress, prevMac, StringComparison.OrdinalIgnoreCase))
                {
                    selIdx = i;
                }
            }
            if (selIdx >= 0) _lstDiscover.SelectedIndex = selIdx;
            else if (_lstDiscover.Items.Count > 0) _lstDiscover.SelectedIndex = 0;
            _lstDiscover.EndUpdate();
            UpdateDiscoverActionButtons();
        }

        private void OnDiscoverPairClick(object sender, EventArgs e)
        {
            DiscoverListItem item = _lstDiscover.SelectedItem as DiscoverListItem;
            if (item == null || _discoverBusy) return;

            _discoverBusy = true;
            _lblDiscoverStatus.ForeColor = UiTheme.AccentAmber;
            _lblDiscoverStatus.Text = "Emparejando y activando servicio HID para " + item.Name + "...";
            UpdateDiscoverActionButtons();

            IntPtr hwnd = Handle;
            Thread t = new Thread(delegate()
            {
                string msg;
                bool needsAdmin;
                bool ok = BluetoothPairing.PairAndConnectHid(item.RawAddress, hwnd, out msg, out needsAdmin);

                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(delegate()
                    {
                        _discoverBusy = false;
                        if (ok)
                        {
                            _lblDiscoverStatus.ForeColor = UiTheme.AccentGreen;
                            _lblDiscoverStatus.Text = msg;
                            _manager.ScanDevices();
                            RefreshControllerList();
                            RunDiscoverScanAsync(false, 1, msg);
                        }
                        else
                        {
                            _lblDiscoverStatus.ForeColor = UiTheme.AccentRed;
                            _lblDiscoverStatus.Text = msg;
                        }
                        UpdateDiscoverActionButtons();
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void OnDiscoverRemoveClick(object sender, EventArgs e)
        {
            DiscoverListItem item = _lstDiscover.SelectedItem as DiscoverListItem;
            if (item == null || _discoverBusy) return;

            _discoverBusy = true;
            _lblDiscoverStatus.ForeColor = UiTheme.AccentAmber;
            _lblDiscoverStatus.Text = "Desemparejando " + item.Name + "...";
            UpdateDiscoverActionButtons();

            Thread t = new Thread(delegate()
            {
                string msg;
                bool needsAdmin;
                bool ok = BluetoothPairing.RemoveDevice(item.RawAddress, out msg, out needsAdmin);

                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(delegate()
                    {
                        _discoverBusy = false;
                        _lblDiscoverStatus.ForeColor = ok ? UiTheme.AccentGreen : UiTheme.AccentRed;
                        _lblDiscoverStatus.Text = msg;
                        _manager.ScanDevices();
                        RefreshControllerList();
                        if (ok)
                        {
                            RunDiscoverScanAsync(false, 1, msg);
                        }
                        UpdateDiscoverActionButtons();
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void OnDrawDiscoverItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstDiscover.Items.Count) return;
            DiscoverListItem item = _lstDiscover.Items[e.Index] as DiscoverListItem;
            if (item == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            bool selected = (e.State & DrawItemState.Selected) != 0;

            using (SolidBrush outer = new SolidBrush(UiTheme.BgSurface))
            {
                g.FillRectangle(outer, e.Bounds);
            }

            RectangleF cardRect = new RectangleF(e.Bounds.X + 2f, e.Bounds.Y + 3f, e.Bounds.Width - 6f, e.Bounds.Height - 6f);
            Color bg = selected ? Color.FromArgb(26, 40, 68) : UiTheme.BgInput;
            Color border = selected ? UiTheme.AccentBlue : UiTheme.BorderHairline;
            using (SolidBrush br = new SolidBrush(bg))
            using (Pen pen = new Pen(border, selected ? 1.4f : 1f))
            {
                UiGfx.FillRoundedRect(g, br, cardRect, 9f);
                UiGfx.DrawRoundedRect(g, pen, cardRect, 9f);
            }

            string stateText;
            string pillText;
            Color dotColor;
            if (item.IsConnected)
            {
                stateText = "Conectado ahora";
                pillText = "Conectado";
                dotColor = UiTheme.AccentGreen;
            }
            else if (item.IsAuthenticated || item.IsRemembered)
            {
                stateText = "Emparejado en Windows";
                pillText = "Emparejado";
                dotColor = UiTheme.AccentAmber;
            }
            else if (item.IsSavedUnpaired)
            {
                stateText = "Guardado en tu perfil (desemparejado)";
                pillText = "Guardado";
                dotColor = UiTheme.AccentAmber;
            }
            else
            {
                stateText = "Listo para emparejar";
                pillText = "Disponible";
                dotColor = UiTheme.AccentBlue;
            }

            using (SolidBrush dot = new SolidBrush(dotColor))
            {
                g.FillEllipse(dot, cardRect.X + 14f, cardRect.Y + 14f, 9f, 9f);
            }
            using (Font fName = new Font("Segoe UI", 9.6f, FontStyle.Bold))
            using (SolidBrush bName = new SolidBrush(UiTheme.TextPrimary))
            using (StringFormat sfName = new StringFormat())
            {
                sfName.Trimming = StringTrimming.EllipsisCharacter;
                sfName.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(item.Name, fName, bName, new RectangleF(cardRect.X + 30f, cardRect.Y + 9f, cardRect.Width - 140f, 20f), sfName);
            }
            using (Font fSub = new Font("Segoe UI", 8.3f))
            using (SolidBrush bSub = new SolidBrush(UiTheme.TextSecondary))
            {
                g.DrawString(string.Format("MAC {0}  ·  {1}", item.MacAddress, stateText), fSub, bSub, cardRect.X + 30f, cardRect.Y + 32f);
            }

            RectangleF pillRect = new RectangleF(cardRect.Right - 98f, cardRect.Y + 17f, 84f, 22f);
            using (SolidBrush pBr = new SolidBrush(Color.FromArgb(40, dotColor)))
            using (Pen pPen = new Pen(dotColor, 1f))
            using (Font fPill = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            using (SolidBrush pTxt = new SolidBrush(dotColor))
            using (StringFormat sfPill = new StringFormat())
            {
                UiGfx.FillRoundedRect(g, pBr, pillRect, 6f);
                UiGfx.DrawRoundedRect(g, pPen, pillRect, 6f);
                sfPill.Alignment = StringAlignment.Center;
                sfPill.LineAlignment = StringAlignment.Center;
                g.DrawString(pillText, fPill, pTxt, pillRect, sfPill);
            }
        }

        // ==================== SINCRONIZACION DE PERFIL Y EVENTOS ====================
        private void OnManagerControllersChanged()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(OnManagerControllersChanged)); } catch { }
                return;
            }
            RefreshControllerList();
        }

        private void RefreshControllerList()
        {
            List<ActiveController> active = _manager.GetConnectedControllers();
            List<ControllerProfile> saved = _store.GetAllProfiles();
            List<ControllerListItem> items = new List<ControllerListItem>();
            HashSet<string> added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < active.Count; i++)
            {
                ActiveController ac = active[i];
                ControllerProfile prof = _store.GetProfile(ac.Info.MacAddress);
                DualSenseTelemetry t = ac.GetTelemetrySnapshot();
                ControllerListItem item = new ControllerListItem();
                item.MacAddress = ac.Info.MacAddress;
                item.Name = (prof != null && !string.IsNullOrEmpty(prof.Name)) ? prof.Name : ("DualSense " + ac.Info.MacAddress);
                item.IsConnected = true;
                item.IsBluetooth = ac.Info.IsBluetooth;
                item.BatteryPercent = t.BatteryPercent;
                item.ChargingState = t.ChargingState;
                item.EmulationMode = ac.ActiveEmulationMode;
                items.Add(item);
                added.Add(ac.Info.MacAddress);
            }

            for (int i = 0; i < saved.Count; i++)
            {
                ControllerProfile p = saved[i];
                if (added.Contains(p.MacAddress)) continue;
                ControllerListItem item = new ControllerListItem();
                item.MacAddress = p.MacAddress;
                item.Name = !string.IsNullOrEmpty(p.Name) ? p.Name : p.MacAddress;
                item.IsConnected = false;
                item.EmulationMode = p.EmulationMode;
                items.Add(item);
            }

            _suppressUiEvents = true;
            _lstControllers.BeginUpdate();
            _lstControllers.Items.Clear();
            int selIndex = -1;
            for (int i = 0; i < items.Count; i++)
            {
                _lstControllers.Items.Add(items[i]);
                if (string.Equals(items[i].MacAddress, _selectedMac, StringComparison.OrdinalIgnoreCase))
                {
                    selIndex = i;
                }
            }
            if (selIndex >= 0) _lstControllers.SelectedIndex = selIndex;
            else if (items.Count > 0) _lstControllers.SelectedIndex = 0;
            _lstControllers.EndUpdate();
            _suppressUiEvents = false;

            if (_lstControllers.SelectedItem is ControllerListItem)
            {
                ControllerListItem sel = (ControllerListItem)_lstControllers.SelectedItem;
                _cardNoController.Visible = false;
                _controllerActiveHost.Visible = true;
                if (!string.Equals(sel.MacAddress, _selectedMac, StringComparison.OrdinalIgnoreCase))
                {
                    LoadControllerIntoEditor(sel.MacAddress);
                }
                else
                {
                    UpdateHeaderBanner();
                    RefreshPlayStatusUI();
                }
            }
            else
            {
                _selectedMac = "";
                _editingProfile = null;
                _controllerActiveHost.Visible = false;
                _cardNoController.Visible = true;
                UpdateHeaderBanner();
                RefreshPlayStatusUI();
            }
        }

        private void SelectInitialController()
        {
            string lastMac = _store.Config.LastSelectedMac;
            if (!string.IsNullOrEmpty(lastMac))
            {
                for (int i = 0; i < _lstControllers.Items.Count; i++)
                {
                    ControllerListItem item = _lstControllers.Items[i] as ControllerListItem;
                    if (item != null && string.Equals(item.MacAddress, lastMac, StringComparison.OrdinalIgnoreCase))
                    {
                        _lstControllers.SelectedIndex = i;
                        return;
                    }
                }
            }
            if (_lstControllers.Items.Count > 0 && _lstControllers.SelectedIndex < 0)
            {
                _lstControllers.SelectedIndex = 0;
            }
            else if (_lstControllers.SelectedItem is ControllerListItem)
            {
                LoadControllerIntoEditor(((ControllerListItem)_lstControllers.SelectedItem).MacAddress);
            }
            else
            {
                // Si no hay ningun mando guardado aun, abrir directamente Buscar mandos
                ShowDiscoverView();
            }
        }

        private void OnControllerListMouseDown(object sender, MouseEventArgs e)
        {
            int idx = _lstControllers.IndexFromPoint(e.Location);
            if (idx >= 0 && idx < _lstControllers.Items.Count)
            {
                if (_isDiscoverViewActive)
                {
                    ShowControllerView();
                }
                if (_lstControllers.SelectedIndex == idx)
                {
                    ControllerListItem item = _lstControllers.Items[idx] as ControllerListItem;
                    if (item != null && !string.Equals(item.MacAddress, _selectedMac, StringComparison.OrdinalIgnoreCase))
                    {
                        LoadControllerIntoEditor(item.MacAddress);
                    }
                }
            }
        }

        private void OnControllerSelectionChanged(object sender, EventArgs e)
        {
            if (_suppressUiEvents) return;
            ControllerListItem item = _lstControllers.SelectedItem as ControllerListItem;
            if (item == null) return;
            ShowControllerView();
            LoadControllerIntoEditor(item.MacAddress);
        }

        private void LoadControllerIntoEditor(string mac)
        {
            _selectedMac = NativeHid.FormatMac(mac);
            _store.Config.LastSelectedMac = _selectedMac;
            _store.Save();

            ControllerProfile stored = _store.GetProfile(_selectedMac);
            if (stored == null) stored = ControllerProfile.CreateDefaultForMac(_selectedMac);
            _editingProfile = stored.Clone();

            _cardNoController.Visible = false;
            _controllerActiveHost.Visible = true;

            _suppressUiEvents = true;
            _txtControllerName.TextValue = _editingProfile.Name;

            _chkAutoHidHide.Checked = !_editingProfile.DisableAutoHidHide;
            _chkGameRumble.Checked = !_editingProfile.DisableGameRumble;
            InvalidateModeCards();

            if (string.Equals(_editingProfile.LightbarMode, "Breathing", StringComparison.OrdinalIgnoreCase)) _segLightbarMode.SelectedIndex = 1;
            else if (string.Equals(_editingProfile.LightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase)) _segLightbarMode.SelectedIndex = 2;
            else if (string.Equals(_editingProfile.LightbarMode, "Battery", StringComparison.OrdinalIgnoreCase)) _segLightbarMode.SelectedIndex = 3;
            else _segLightbarMode.SelectedIndex = 0;

            _trkR.Value = _editingProfile.ColorR;
            _trkG.Value = _editingProfile.ColorG;
            _trkB.Value = _editingProfile.ColorB;
            _chkCalibrateLed.Checked = !_editingProfile.DisableLedCalibration;
            UpdateRgbLabels(true);
            UpdatePlayerLedButtonsVisual();

            _segLedBrightness.SelectedIndex = Math.Min(2, Math.Max(0, (int)_editingProfile.PlayerLedBrightness));
            _segMuteLed.SelectedIndex = Math.Min(2, Math.Max(0, (int)_editingProfile.MuteLedMode));
            UpdateHeroLightPreview();

            _chkLinkTriggers.Checked = _editingProfile.LinkTriggers;
            LoadTriggerIntoControls(true, _editingProfile.RightTrigger);
            LoadTriggerIntoControls(false, _editingProfile.LeftTrigger);
            _suppressUiEvents = false;

            UpdateTriggersLayout();
            UpdateTriggerParamLabels(true);
            UpdateTriggerParamLabels(false);
            UpdateHeaderBanner();
            RefreshPlayStatusUI();
            SetSaveDirty(false);
        }

        private void LoadTriggerIntoControls(bool isRight, TriggerConfig cfg)
        {
            ModernSegmented seg = isRight ? _segR2Mode : _segL2Mode;
            ModernSlider t1 = isRight ? _trkR2P1 : _trkL2P1;
            ModernSlider t2 = isRight ? _trkR2P2 : _trkL2P2;
            ModernSlider t3 = isRight ? _trkR2P3 : _trkL2P3;

            if (cfg.Mode == 1) seg.SelectedIndex = 1;
            else if (cfg.Mode == 2) seg.SelectedIndex = 2;
            else if (cfg.Mode == 6) seg.SelectedIndex = 3;
            else seg.SelectedIndex = 0;

            t1.Value = cfg.Param1;
            t2.Value = cfg.Param2;
            t3.Value = cfg.Param3;
        }

        private void UpdateTriggerParamLabels(bool isRight)
        {
            ModernSegmented seg = isRight ? _segR2Mode : _segL2Mode;
            ModernSlider t1 = isRight ? _trkR2P1 : _trkL2P1;
            ModernSlider t2 = isRight ? _trkR2P2 : _trkL2P2;
            ModernSlider t3 = isRight ? _trkR2P3 : _trkL2P3;
            Label n1 = isRight ? _lblR2P1Name : _lblL2P1Name;
            Label n2 = isRight ? _lblR2P2Name : _lblL2P2Name;
            Label n3 = isRight ? _lblR2P3Name : _lblL2P3Name;
            Label v1 = isRight ? _lblR2P1Val : _lblL2P1Val;
            Label v2 = isRight ? _lblR2P2Val : _lblL2P2Val;
            Label v3 = isRight ? _lblR2P3Val : _lblL2P3Val;

            int idx = seg.SelectedIndex;
            if (idx <= 0)
            {
                n1.Text = "Inicio:"; n2.Text = "Fuerza:"; n3.Text = "Extra:";
                t1.Enabled = false; t2.Enabled = false; t3.Enabled = false;
            }
            else if (idx == 1)
            {
                n1.Text = "Inicio:"; n2.Text = "Fuerza:"; n3.Text = "(No usado):";
                t1.Enabled = true; t2.Enabled = true; t3.Enabled = false;
            }
            else if (idx == 2)
            {
                n1.Text = "Inicio:"; n2.Text = "Fin tope:"; n3.Text = "Fuerza:";
                t1.Enabled = true; t2.Enabled = true; t3.Enabled = true;
            }
            else
            {
                n1.Text = "Inicio:"; n2.Text = "Amplitud:"; n3.Text = "Frecuencia:";
                t1.Enabled = true; t2.Enabled = true; t3.Enabled = true;
            }

            v1.Text = t1.Value.ToString();
            v2.Text = t2.Value.ToString();
            v3.Text = t3.Value.ToString();
        }

        private void UpdateRgbLabels(bool syncHueBar)
        {
            _lblRVal.Text = _trkR.Value.ToString();
            _lblGVal.Text = _trkG.Value.ToString();
            _lblBVal.Text = _trkB.Value.ToString();
            if (syncHueBar && _hueBar != null)
            {
                _hueBar.Hue = ModernHueBar.RgbToHue((byte)_trkR.Value, (byte)_trkG.Value, (byte)_trkB.Value);
            }
            UpdateHeroLightPreview();
        }

        private void UpdateHeroLightPreview()
        {
            if (_heroLightPreview == null) return;
            _heroLightPreview.PreviewColor = Color.FromArgb(_trkR.Value, _trkG.Value, _trkB.Value);
            if (_editingProfile != null)
            {
                _heroLightPreview.PlayerLedsMask = _editingProfile.PlayerLedsMask;
                _heroLightPreview.PlayerLedBrightness = _editingProfile.PlayerLedBrightness;
                _heroLightPreview.MuteLedMode = _editingProfile.MuteLedMode;
                _heroLightPreview.LightbarMode = _editingProfile.LightbarMode;
            }
            else
            {
                _heroLightPreview.LightbarMode = "Solid";
            }
        }

        private void UpdatePlayerLedButtonsVisual()
        {
            byte mask = _editingProfile != null ? _editingProfile.PlayerLedsMask : (byte)0;
            for (int i = 0; i < 5; i++)
            {
                bool on = (mask & (1 << i)) != 0;
                _playerLedBtns[i].Variant = on ? ModernButtonVariant.Primary : ModernButtonVariant.Secondary;
            }
            UpdateHeroLightPreview();
        }

        private void OnColorPickerClick(object sender, EventArgs e)
        {
            using (ColorDialog dlg = new ColorDialog())
            {
                dlg.FullOpen = true;
                dlg.Color = Color.FromArgb(_trkR.Value, _trkG.Value, _trkB.Value);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _suppressUiEvents = true;
                    _trkR.Value = dlg.Color.R;
                    _trkG.Value = dlg.Color.G;
                    _trkB.Value = dlg.Color.B;
                    if (_segLightbarMode.SelectedIndex != 0) _segLightbarMode.SelectedIndex = 0;
                    UpdateRgbLabels(true);
                    _suppressUiEvents = false;
                    OnAnyProfileInputChanged(null, EventArgs.Empty);
                }
            }
        }

        private void OnLinkTriggersChanged(object sender, EventArgs e)
        {
            if (_suppressUiEvents) return;
            UpdateTriggersLayout();
            OnAnyProfileInputChanged(null, EventArgs.Empty);
        }

        private void OnAnyProfileInputChanged(object sender, EventArgs e)
        {
            if (_suppressUiEvents || _editingProfile == null) return;

            bool isRgbSlider = (sender == _trkR || sender == _trkG || sender == _trkB);
            ReadUiIntoEditingProfile();
            UpdateRgbLabels(isRgbSlider);
            UpdateTriggerParamLabels(true);
            UpdateTriggerParamLabels(false);

            bool forceSetup = (sender == _segLightbarMode || sender == _segLedBrightness || sender == _chkCalibrateLed);
            MarkUnsavedAndSend(forceSetup);
        }

        private void ReadUiIntoEditingProfile()
        {
            _editingProfile.Name = _txtControllerName.TextValue.Trim();

            int mIdx = _segLightbarMode.SelectedIndex;
            if (mIdx == 1) _editingProfile.LightbarMode = "Breathing";
            else if (mIdx == 2) _editingProfile.LightbarMode = "Rainbow";
            else if (mIdx == 3) _editingProfile.LightbarMode = "Battery";
            else _editingProfile.LightbarMode = "Solid";

            _editingProfile.ColorR = (byte)_trkR.Value;
            _editingProfile.ColorG = (byte)_trkG.Value;
            _editingProfile.ColorB = (byte)_trkB.Value;
            _editingProfile.DisableLedCalibration = !_chkCalibrateLed.Checked;
            _editingProfile.PlayerLedBrightness = (byte)Math.Max(0, _segLedBrightness.SelectedIndex);
            _editingProfile.MuteLedMode = (byte)Math.Max(0, _segMuteLed.SelectedIndex);

            _editingProfile.LinkTriggers = _chkLinkTriggers.Checked;
            _editingProfile.RightTrigger = ReadTriggerFromControls(true);
            _editingProfile.LeftTrigger = _editingProfile.LinkTriggers
                ? _editingProfile.RightTrigger.Clone()
                : ReadTriggerFromControls(false);
        }

        private TriggerConfig ReadTriggerFromControls(bool isRight)
        {
            ModernSegmented seg = isRight ? _segR2Mode : _segL2Mode;
            ModernSlider t1 = isRight ? _trkR2P1 : _trkL2P1;
            ModernSlider t2 = isRight ? _trkR2P2 : _trkL2P2;
            ModernSlider t3 = isRight ? _trkR2P3 : _trkL2P3;

            TriggerConfig cfg = new TriggerConfig();
            if (seg.SelectedIndex == 1) cfg.Mode = 1;
            else if (seg.SelectedIndex == 2) cfg.Mode = 2;
            else if (seg.SelectedIndex == 3) cfg.Mode = 6;
            else cfg.Mode = 0;

            cfg.Param1 = (byte)t1.Value;
            cfg.Param2 = (byte)t2.Value;
            cfg.Param3 = (byte)t3.Value;
            return cfg;
        }

        private void SetSaveDirty(bool dirty)
        {
            if (dirty)
            {
                _btnSaveProfile.Variant = ModernButtonVariant.Primary;
                _btnSaveProfile.CustomFillColor = Color.Empty;
                _btnSaveProfile.CustomTextColor = Color.Empty;
                _btnSaveProfile.Text = "Guardar cambios";
            }
            else
            {
                _btnSaveProfile.Variant = ModernButtonVariant.Secondary;
                _btnSaveProfile.CustomFillColor = Color.Empty;
                _btnSaveProfile.CustomTextColor = UiTheme.AccentGreen;
                _btnSaveProfile.Text = "Guardado ✓";
            }
        }

        private void MarkUnsavedAndSend(bool forceSetup)
        {
            SetSaveDirty(true);
            if (forceSetup) _pendingSendForceSetup = true;
            _throttleSendTimer.Stop();
            _throttleSendTimer.Start();
        }

        private void SendEditingProfileNow(bool forceSetup)
        {
            if (_editingProfile == null || string.IsNullOrEmpty(_selectedMac)) return;
            _manager.ApplyProfile(_selectedMac, _editingProfile, forceSetup);
        }

        private void OnSaveProfileClick(object sender, EventArgs e)
        {
            if (_editingProfile == null || string.IsNullOrEmpty(_selectedMac)) return;
            ReadUiIntoEditingProfile();
            if (string.IsNullOrEmpty(_editingProfile.Name))
            {
                string raw = _selectedMac.Replace(":", "");
                _editingProfile.Name = "DualSense " + (raw.Length >= 4 ? raw.Substring(raw.Length - 4) : raw);
                _suppressUiEvents = true;
                _txtControllerName.TextValue = _editingProfile.Name;
                _suppressUiEvents = false;
            }
            _editingProfile.LastSeenUtc = DateTime.UtcNow.ToString("o");
            _store.UpsertProfile(_editingProfile);
            _manager.ApplyProfile(_selectedMac, _editingProfile, true);
            _manager.ApplyEmulationMode(_selectedMac, _editingProfile, false);

            SetSaveDirty(false);
            RefreshPlayStatusUI();
            RefreshControllerList();
        }

        private void OnDeleteProfileClick(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedMac)) return;
            ActiveController active = _manager.GetActive(_selectedMac);
            if (active != null)
            {
                DialogResult res = MessageBox.Show(
                    "Este mando está conectado. ¿Quieres restablecer su perfil guardado a valores predeterminados?",
                    "DualSense Hub", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res != DialogResult.Yes) return;
                _store.DeleteProfile(_selectedMac);
                ControllerProfile def = ControllerProfile.CreateDefaultForMac(_selectedMac);
                _store.UpsertProfile(def);
                _manager.ApplyProfile(_selectedMac, def, true);
                _manager.ApplyEmulationMode(_selectedMac, def, false);
                RefreshControllerList();
                LoadControllerIntoEditor(_selectedMac);
            }
            else
            {
                _store.DeleteProfile(_selectedMac);
                _selectedMac = "";
                RefreshControllerList();
            }
        }

        private void OnDisconnectBtClick(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedMac)) return;
            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null || !ac.Info.IsBluetooth)
            {
                MessageBox.Show("Esta acción solo aplica a mandos conectados por Bluetooth.", "DualSense Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!_manager.DisconnectBluetooth(_selectedMac))
            {
                MessageBox.Show("Windows no permitió desconectar el enlace Bluetooth automáticamente. Puedes mantener pulsado el botón PS durante 10 segundos para apagarlo.", "DualSense Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnRumbleSliderChanged(object sender, EventArgs e)
        {
            if (_suppressUiEvents) return;
            _rumblePulseTimer.Stop();
            _lblMotorLeftVal.Text = _trkMotorLeft.Value.ToString();
            _lblMotorRightVal.Text = _trkMotorRight.Value.ToString();
            if (!string.IsNullOrEmpty(_selectedMac))
            {
                _manager.SetRumble(_selectedMac, (byte)_trkMotorLeft.Value, (byte)_trkMotorRight.Value);
            }
        }

        private void TriggerTestRumblePulse(byte left, byte right, int durationMs)
        {
            if (string.IsNullOrEmpty(_selectedMac)) return;
            _suppressUiEvents = true;
            _trkMotorLeft.Value = left;
            _trkMotorRight.Value = right;
            _lblMotorLeftVal.Text = left.ToString();
            _lblMotorRightVal.Text = right.ToString();
            _suppressUiEvents = false;

            _manager.SetRumble(_selectedMac, left, right);
            _rumblePulseTimer.Stop();
            _rumblePulseTimer.Interval = durationMs;
            _rumblePulseTimer.Start();
        }

        private static string FormatModeShort(string mode)
        {
            if (string.Equals(mode, "DS4", StringComparison.OrdinalIgnoreCase)) return "DS4";
            if (string.Equals(mode, "Xbox360", StringComparison.OrdinalIgnoreCase)) return "Xbox";
            return "PS5";
        }

        private void UpdateHeaderBanner()
        {
            if (string.IsNullOrEmpty(_selectedMac))
            {
                _lblStatusBanner.Text = "Conecta un mando o abre 'Buscar mandos' en el panel izquierdo";
                _lblStatusBanner.ForeColor = UiTheme.TextSecondary;
                return;
            }

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null)
            {
                _lblStatusBanner.Text = string.Format("● Desconectado  ·  MAC {0}  ·  El perfil se aplicará automáticamente al conectar", _selectedMac);
                _lblStatusBanner.ForeColor = UiTheme.TextSecondary;
            }
            else
            {
                DualSenseTelemetry t = ac.GetTelemetrySnapshot();
                string link = ac.Info.IsBluetooth ? "Bluetooth" : "USB";
                string bat = t.BatteryPercent >= 0 ? (t.BatteryPercent + "%") : "--%";
                _lblStatusBanner.Text = string.Format("● Conectado vía {0}  ·  Batería {1}  ·  Modo {2}  ·  {3}",
                    link, bat, FormatModeShort(ac.ActiveEmulationMode), ac.Info.MacAddress);
                _lblStatusBanner.ForeColor = UiTheme.AccentGreen;
            }
        }

        private void RefreshTelemetryViews()
        {
            UpdateHeaderBanner();

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null)
            {
                _lblBatteryText.Text = "Mando desconectado";
                _lblFirmwareText.Text = "Firmware: --";
                _lblAudioStatus.Text = "Jack 3.5mm / Mic: --";
                _lblButtonsLive.Text = "Botones: --";
                _lblImuLive.Text = "IMU: sin datos";
            }
            else
            {
                DualSenseTelemetry t = ac.GetTelemetrySnapshot();
                string chargeTxt = "Descargando";
                if (t.ChargingState == 1) chargeTxt = "Cargando";
                else if (t.ChargingState == 2) chargeTxt = "Carga completa";
                else if (t.ChargingState < 0) chargeTxt = "Esperando reporte";

                _lblBatteryText.Text = t.BatteryPercent >= 0
                    ? string.Format("Batería: {0}% ({1})", t.BatteryPercent, chargeTxt)
                    : "Batería: esperando reporte extendido...";

                _lblFirmwareText.Text = !string.IsNullOrEmpty(ac.Info.FirmwareSummary)
                    ? ac.Info.FirmwareSummary
                    : "Firmware: disponible por USB/BT";

                _lblAudioStatus.Text = string.Format("Jack 3.5mm: {0}  ·  Mic: {1}",
                    t.HeadphonesConnected ? "Sí" : "No",
                    t.MicConnected ? "Sí" : "No");

                _lblButtonsLive.Text = "Botones: " + t.GetActiveButtonsSummary();
                _lblImuLive.Text = string.Format("IMU ({0})  ·  Gyro: ({1}, {2}, {3})  ·  Accel: ({4}, {5}, {6})",
                    t.ReportId > 0 ? ("0x" + t.ReportId.ToString("X2")) : "--",
                    t.GyroX, t.GyroY, t.GyroZ,
                    t.AccelX, t.AccelY, t.AccelZ);

                for (int i = 0; i < _lstControllers.Items.Count; i++)
                {
                    ControllerListItem item = _lstControllers.Items[i] as ControllerListItem;
                    if (item != null && string.Equals(item.MacAddress, ac.Info.MacAddress, StringComparison.OrdinalIgnoreCase))
                    {
                        if (item.BatteryPercent != t.BatteryPercent || item.ChargingState != t.ChargingState || item.EmulationMode != ac.ActiveEmulationMode)
                        {
                            item.BatteryPercent = t.BatteryPercent;
                            item.ChargingState = t.ChargingState;
                            item.EmulationMode = ac.ActiveEmulationMode;
                            _lstControllers.Invalidate(_lstControllers.GetItemRectangle(i));
                        }
                        break;
                    }
                }
            }

            if (_viewController.Visible && _panelMonitor.Visible)
            {
                _pnlBatteryBar.Invalidate();
                _pnlLiveCanvas.Invalidate();
            }
        }

        // ==================== PINTADO CUSTOM DE TARJETAS Y MONITOR ====================
        private void OnDrawControllerItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstControllers.Items.Count) return;
            ControllerListItem item = _lstControllers.Items[e.Index] as ControllerListItem;
            if (item == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            bool selected = !_isDiscoverViewActive && ((e.State & DrawItemState.Selected) != 0);

            using (SolidBrush outer = new SolidBrush(UiTheme.BgSidebar))
            {
                g.FillRectangle(outer, e.Bounds);
            }

            RectangleF card = new RectangleF(e.Bounds.X + 8f, e.Bounds.Y + 3f, e.Bounds.Width - 16f, e.Bounds.Height - 6f);
            Color bg = selected ? Color.FromArgb(26, 40, 68) : Color.FromArgb(20, 26, 39);
            Color border = selected ? UiTheme.AccentBlue : Color.FromArgb(30, 39, 58);

            using (SolidBrush br = new SolidBrush(bg))
            using (Pen pen = new Pen(border, selected ? 1.4f : 1f))
            {
                UiGfx.FillRoundedRect(g, br, card, 10f);
                UiGfx.DrawRoundedRect(g, pen, card, 10f);
            }

            if (selected)
            {
                using (SolidBrush accent = new SolidBrush(UiTheme.AccentBlue))
                {
                    UiGfx.FillRoundedRect(g, accent, new RectangleF(card.X + 4f, card.Y + 10f, 3.2f, card.Height - 20f), 2f);
                }
            }

            Color dotColor = item.IsConnected ? UiTheme.AccentGreen : UiTheme.TextMuted;
            using (SolidBrush dot = new SolidBrush(dotColor))
            {
                g.FillEllipse(dot, card.X + 13f, card.Y + 14f, 8f, 8f);
            }

            using (Font fName = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (SolidBrush bName = new SolidBrush(UiTheme.TextPrimary))
            using (StringFormat sfName = new StringFormat())
            {
                sfName.Trimming = StringTrimming.EllipsisCharacter;
                sfName.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(item.Name, fName, bName, new RectangleF(card.X + 26f, card.Y + 9f, card.Width - 88f, 20f), sfName);
            }

            // Bateria a color en esquina superior derecha
            if (item.IsConnected)
            {
                string batText;
                Color batColor;
                if (item.BatteryPercent >= 0)
                {
                    batText = (item.ChargingState == 1 ? "⚡" : "") + item.BatteryPercent + "%";
                    if (item.ChargingState == 1) batColor = Color.FromArgb(96, 165, 250);
                    else if (item.BatteryPercent >= 60) batColor = UiTheme.AccentGreen;
                    else if (item.BatteryPercent >= 25) batColor = UiTheme.AccentAmber;
                    else batColor = UiTheme.AccentRed;
                }
                else
                {
                    batText = "--%";
                    batColor = UiTheme.TextSecondary;
                }

                RectangleF batRect = new RectangleF(card.Right - 62f, card.Y + 8f, 52f, 20f);
                using (Font fBat = new Font("Segoe UI", 9.3f, FontStyle.Bold))
                using (SolidBrush bBat = new SolidBrush(batColor))
                using (StringFormat sfBat = new StringFormat())
                {
                    sfBat.Alignment = StringAlignment.Far;
                    sfBat.LineAlignment = StringAlignment.Center;
                    g.DrawString(batText, fBat, bBat, batRect, sfBat);
                }
            }

            // Pill redondeado de modo (PS5 / DS4 / Xbox) en esquina inferior derecha
            string modeTag = FormatModeShort(item.EmulationMode);
            RectangleF pillRect = new RectangleF(card.Right - 48f, card.Y + 35f, 38f, 18f);
            Color pillBg = string.Equals(modeTag, "PS5") ? UiTheme.BgControl : UiTheme.AccentBlue;
            using (SolidBrush pBr = new SolidBrush(pillBg))
            using (Font fPill = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (SolidBrush pTxt = new SolidBrush(UiTheme.TextPrimary))
            using (StringFormat sfPill = new StringFormat())
            {
                UiGfx.FillRoundedRect(g, pBr, pillRect, 5f);
                sfPill.Alignment = StringAlignment.Center;
                sfPill.LineAlignment = StringAlignment.Center;
                g.DrawString(modeTag, fPill, pTxt, pillRect, sfPill);
            }

            string sub;
            if (item.IsConnected)
            {
                string link = item.IsBluetooth ? "BT" : "USB";
                sub = string.Format("{0} · {1}", link, item.MacAddress);
            }
            else
            {
                sub = string.Format("Desconectado · {0}", item.MacAddress);
            }

            using (Font fSub = new Font("Segoe UI", 8f))
            using (SolidBrush bSub = new SolidBrush(UiTheme.TextSecondary))
            using (StringFormat sfSub = new StringFormat())
            {
                sfSub.Trimming = StringTrimming.EllipsisCharacter;
                sfSub.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(sub, fSub, bSub, new RectangleF(card.X + 26f, card.Y + 36f, card.Width - 80f, 18f), sfSub);
            }
        }

        private void OnPaintBatteryBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(UiTheme.BgSurface);
            RectangleF rect = new RectangleF(0.5f, 0.5f, _pnlBatteryBar.Width - 1.5f, _pnlBatteryBar.Height - 1.5f);

            using (SolidBrush bg = new SolidBrush(UiTheme.BgInput))
            using (Pen border = new Pen(UiTheme.BorderHairline))
            {
                UiGfx.FillRoundedRect(g, bg, rect, 7f);
                UiGfx.DrawRoundedRect(g, border, rect, 7f);
            }

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null) return;
            DualSenseTelemetry t = ac.GetTelemetrySnapshot();
            if (t.BatteryPercent < 0) return;

            float fillW = (float)Math.Round((rect.Width - 4f) * (t.BatteryPercent / 100.0));
            Color fillColor = t.BatteryPercent >= 55 ? UiTheme.AccentGreen : (t.BatteryPercent >= 25 ? UiTheme.AccentAmber : UiTheme.AccentRed);
            if (t.ChargingState == 1) fillColor = UiTheme.AccentBlue;

            if (fillW > 2f)
            {
                using (SolidBrush br = new SolidBrush(fillColor))
                {
                    UiGfx.FillRoundedRect(g, br, new RectangleF(2.5f, 2.5f, fillW, rect.Height - 4f), 5f);
                }
            }
        }

        private void OnPaintLiveCanvas(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(UiTheme.BgSurface);

            RectangleF canvasCard = new RectangleF(0.5f, 0.5f, _pnlLiveCanvas.Width - 1.5f, _pnlLiveCanvas.Height - 1.5f);
            using (SolidBrush cBg = new SolidBrush(UiTheme.BgInput))
            using (Pen cPen = new Pen(UiTheme.BorderHairline))
            {
                UiGfx.FillRoundedRect(g, cBg, canvasCard, 10f);
                UiGfx.DrawRoundedRect(g, cPen, canvasCard, 10f);
            }

            ActiveController ac = _manager.GetActive(_selectedMac);
            DualSenseTelemetry t = ac != null ? ac.GetTelemetrySnapshot() : new DualSenseTelemetry();

            DrawStickCircle(g, new Point(94, 96), 58, t.LeftX, t.LeftY, "Stick L");
            DrawStickCircle(g, new Point(252, 96), 58, t.RightX, t.RightY, "Stick R");

            DrawTriggerBar(g, new Rectangle(346, 26, 22, 136), t.L2, "L2");
            DrawTriggerBar(g, new Rectangle(388, 26, 22, 136), t.R2, "R2");

            RectangleF tpRect = new RectangleF(442, 26, 184, 118);
            using (SolidBrush tpBg = new SolidBrush(UiTheme.BgControl))
            using (Pen tpBorder = new Pen(UiTheme.BorderHairline))
            {
                UiGfx.FillRoundedRect(g, tpBg, tpRect, 9f);
                UiGfx.DrawRoundedRect(g, tpBorder, tpRect, 9f);
            }
            using (Font f = new Font("Segoe UI", 8.2f))
            using (SolidBrush b = new SolidBrush(UiTheme.TextSecondary))
            {
                g.DrawString("Touchpad", f, b, tpRect.X + 64, tpRect.Bottom + 8);
            }

            if (t.Touch0Active)
            {
                float px = tpRect.X + (Math.Min(1920, t.Touch0X) / 1920.0f) * tpRect.Width;
                float py = tpRect.Y + (Math.Min(1080, t.Touch0Y) / 1080.0f) * tpRect.Height;
                using (SolidBrush dot = new SolidBrush(UiTheme.AccentBlue))
                {
                    g.FillEllipse(dot, px - 6, py - 6, 12, 12);
                }
            }
            if (t.Touch1Active)
            {
                float px = tpRect.X + (Math.Min(1920, t.Touch1X) / 1920.0f) * tpRect.Width;
                float py = tpRect.Y + (Math.Min(1080, t.Touch1Y) / 1080.0f) * tpRect.Height;
                using (SolidBrush dot = new SolidBrush(UiTheme.AccentGreen))
                {
                    g.FillEllipse(dot, px - 6, py - 6, 12, 12);
                }
            }
        }

        private static void DrawStickCircle(Graphics g, Point center, int radius, byte xVal, byte yVal, string label)
        {
            Rectangle outer = new Rectangle(center.X - radius, center.Y - radius, radius * 2, radius * 2);
            using (SolidBrush bg = new SolidBrush(UiTheme.BgControl))
            using (Pen pen = new Pen(UiTheme.BorderHairline))
            using (Pen cross = new Pen(Color.FromArgb(46, 58, 82)))
            {
                g.FillEllipse(bg, outer);
                g.DrawEllipse(pen, outer);
                g.DrawLine(cross, center.X - radius, center.Y, center.X + radius, center.Y);
                g.DrawLine(cross, center.X, center.Y - radius, center.X, center.Y + radius);
            }

            float nx = (xVal - 128) / 128.0f;
            float ny = (yVal - 128) / 128.0f;
            float dx = center.X + nx * (radius - 8);
            float dy = center.Y + ny * (radius - 8);

            using (SolidBrush dot = new SolidBrush(UiTheme.AccentBlue))
            {
                g.FillEllipse(dot, dx - 6, dy - 6, 12, 12);
            }

            using (Font f = new Font("Segoe UI", 8.2f))
            using (SolidBrush b = new SolidBrush(UiTheme.TextSecondary))
            {
                g.DrawString(string.Format("{0} ({1},{2})", label, xVal, yVal), f, b, center.X - 38, center.Y + radius + 8);
            }
        }

        private static void DrawTriggerBar(Graphics g, Rectangle rect, byte val, string label)
        {
            RectangleF r = new RectangleF(rect.X, rect.Y, rect.Width, rect.Height);
            using (SolidBrush bg = new SolidBrush(UiTheme.BgControl))
            using (Pen border = new Pen(UiTheme.BorderHairline))
            {
                UiGfx.FillRoundedRect(g, bg, r, 6f);
                UiGfx.DrawRoundedRect(g, border, r, 6f);
            }

            float fillH = (float)Math.Round((rect.Height - 4) * (val / 255.0));
            if (fillH > 1f)
            {
                using (SolidBrush fill = new SolidBrush(UiTheme.AccentBlue))
                {
                    UiGfx.FillRoundedRect(g, fill, new RectangleF(rect.X + 2f, rect.Bottom - 2f - fillH, rect.Width - 4f, fillH), 4f);
                }
            }

            using (Font f = new Font("Segoe UI", 8.2f))
            using (SolidBrush b = new SolidBrush(UiTheme.TextSecondary))
            {
                g.DrawString(label, f, b, rect.X + 3, rect.Bottom + 6);
            }
        }
    }
}
