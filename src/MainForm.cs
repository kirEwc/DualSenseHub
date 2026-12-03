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

        // Tray y branding
        private NotifyIcon _trayIcon;
        private Icon _appIcon;
        private Image _brandLogo;
        private ContextMenuStrip _trayMenu;
        private Font _fontListName;
        private Font _fontListBat;
        private Font _fontListPill;
        private Font _fontListSub;

        // Timers
        private System.Windows.Forms.Timer _scanBackupTimer;
        private System.Windows.Forms.Timer _deviceDebounceTimer;
        private System.Windows.Forms.Timer _uiTelemetryTimer;
        private System.Windows.Forms.Timer _throttleSendTimer;
        private System.Windows.Forms.Timer _rumblePulseTimer;
        private bool _pendingSendForceSetup;

        // Sidebar izquierdo
        private DoubleBufferedPanel _btnNavDiscover;
        private ListBox _lstControllers;
        private ModernButton _btnGlobalGameRumble;

        // Contenedores principales mutuamente excluyentes
        private Panel _mainHost;
        private Panel _viewController;
        private Panel _viewDiscover;
        private RoundedCard _cardNoController;
        private Panel _controllerActiveHost;
        private Panel _contentHost;

        // Cabecera de mando
        private RoundedCard _headerCard;
        private RoundedTextBox _txtControllerName;
        private ModernButton _btnSaveProfile;
        private ModernButton _btnMoreActions;
        private ContextMenuStrip _moreActionsMenu;
        private ToolStripMenuItem _menuAutoApply;
        private Label _lblStatusBanner;

        // Navegacion 4 pestanas propias del mando (Buscar esta fuera)
        private ModernSegmented _tabsController;
        private DarkScrollPanel _panelPlay;
        private DarkScrollPanel _panelLights;
        private DarkScrollPanel _panelTriggers;
        private DarkScrollPanel _panelMonitor;

        // Pestana 1: Jugar
        private RoundedCard _cardModes;
        private RoundedCard _cardGuard;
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
        private DoubleBufferedPanel[] _swatchBtns = new DoubleBufferedPanel[8];
        private Color[] _swatchColors = new Color[]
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
        private ModernButton _btnPlayerOff;
        private Panel _sepSecondaryLeds;
        private Label _lblBrightnessCaption;
        private Label _lblMuteCaption;
        private ModernSegmented _segLedBrightness;
        private ModernSegmented _segMuteLed;
        private Label _lblSecondaryNote;

        // Sincronizacion de arcoiris con LEDs de las patas (mandos compatibles)
        private Panel _pnlRainbowSyncHost;
        private ModernToggle _chkRainbowSync;
        private RoundedCard _pnlRainbowSyncControls;
        private ModernButton _btnTapMeasure;
        private ModernButton _btnSyncNow;
        private Label _lblSyncHint;
        private ModernSlider _trkRainbowSpeed;
        private Label _lblRainbowSpeedVal;
        private ModernSlider _trkRainbowPhase;
        private Label _lblRainbowPhaseVal;
        private ModernToggle _chkRainbowReverse;
        private ModernSegmented _segRainbowStyle;
        private Label _lblRainbowPaletteCap;
        private DoubleBufferedPanel[] _rainbowPaletteBtns = new DoubleBufferedPanel[8];
        private bool _tapMeasureActive;
        private Stopwatch _tapMeasureWatch;

        // Pestana 3: Gatillos
        private RoundedCard _cardTriggersMain;
        private RoundedCard _cardRumble;
        private RoundedCard _pnlR2Block;
        private RoundedCard _pnlL2Block;
        private ModernToggle _chkLinkTriggers;
        private ModernButton _btnResetTrigs;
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
        private RoundedCard _cardBat;
        private RoundedCard _cardLive;
        private DoubleBufferedPanel _pnlBatteryBar;
        private Label _lblBatteryText;
        private Label _lblFirmwareText;
        private Label _lblAudioStatus;
        private DoubleBufferedPanel _pnlLiveCanvas;
        private Label _lblButtonsLive;
        private Label _lblImuLive;

        // Seccion global: Buscar y emparejar mandos
        private Label _lblDiscoverTitle;
        private Label _lblDiscoverSub;
        private RoundedCard _cardDiscoverSearch;
        private ModernToggle _chkDiscoverOnlyControllers;
        private ModernToggle _chkAutoAuthListen;
        private ListBox _lstDiscover;
        private Label _lblDiscoverStatus;
        private ModernButton _btnDiscoverScan;
        private ModernButton _btnDiscoverPair;
        private ModernButton _btnDiscoverRemove;
        private ModernButton _btnDiscoverWinBt;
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
            UpdateResponsiveLayout();
            UpdateDiscoverLayout();
            SetupTimers();

            _manager.ControllersChanged += OnManagerControllersChanged;
            RefreshControllerList();
            SelectInitialController();
            _manager.ScanDevicesAsync(true);
        }

        private void InitializeFormStyle()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = AppVersion.AppName + " · v" + AppVersion.Version;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1060, 720);
            MinimumSize = new Size(980, 650);
            BackColor = UiTheme.BgCanvas;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            _appIcon = AppAssets.LoadAppIcon();
            _brandLogo = AppAssets.LoadAppLogoImage();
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
            NativeHid.EnableDarkTitleBar(Handle);
            UpdateResponsiveLayout();
            UpdateDiscoverLayout();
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
                _manager.StopRumbleAsync(active[i].Info.MacAddress);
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
                if (_throttleSendTimer != null) _throttleSendTimer.Dispose();
                if (_rumblePulseTimer != null) _rumblePulseTimer.Dispose();
                if (_trayIcon != null) _trayIcon.Dispose();
                if (_trayMenu != null) _trayMenu.Dispose();
                if (_moreActionsMenu != null) _moreActionsMenu.Dispose();
                if (_authListener != null) _authListener.Dispose();
                if (_appIcon != null) _appIcon.Dispose();
                if (_brandLogo != null) _brandLogo.Dispose();
                if (_fontListName != null) _fontListName.Dispose();
                if (_fontListBat != null) _fontListBat.Dispose();
                if (_fontListPill != null) _fontListPill.Dispose();
                if (_fontListSub != null) _fontListSub.Dispose();
            }
            base.Dispose(disposing);
        }

        private void BuildTrayIcon()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.Renderer = new DarkMenuRenderer();
            _trayMenu.BackColor = UiTheme.BgSurface;
            _trayMenu.ForeColor = UiTheme.TextPrimary;
            _trayMenu.Opening += delegate { RebuildTrayMenu(); };

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon;
            _trayIcon.Text = AppVersion.AppName;
            _trayIcon.Visible = true;
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RebuildTrayMenu()
        {
            _trayMenu.Items.Clear();

            ToolStripMenuItem openItem = new ToolStripMenuItem("Abrir " + AppVersion.AppName);
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            openItem.ForeColor = UiTheme.TextPrimary;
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

            ToolStripMenuItem rumbleToggle = new ToolStripMenuItem(
                _store.Config.GlobalDisableGameRumble ? "✓ Vibración en juegos desactivada" : "Desactivar vibración en juegos");
            rumbleToggle.ForeColor = UiTheme.TextPrimary;
            rumbleToggle.Click += delegate { ToggleGlobalGameRumble(); };
            _trayMenu.Items.Add(rumbleToggle);

            ToolStripMenuItem reapply = new ToolStripMenuItem("Reaplicar perfiles");
            reapply.ForeColor = UiTheme.TextPrimary;
            reapply.Click += delegate
            {
                _manager.ReapplyAllProfilesAsync(delegate
                {
                    SafeUiInvoke(delegate
                    {
                        RefreshPlayStatusUI();
                        RefreshControllerList();
                    });
                });
            };
            _trayMenu.Items.Add(reapply);

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Salir");
            exitItem.ForeColor = UiTheme.TextPrimary;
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
                _manager.ScanDevicesAsync(true);
            };

            _scanBackupTimer = new System.Windows.Forms.Timer();
            _scanBackupTimer.Interval = 5000;
            _scanBackupTimer.Tick += delegate { _manager.ScanDevicesAsync(false); };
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
                if (!string.IsNullOrEmpty(_selectedMac)) _manager.StopRumbleAsync(_selectedMac);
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
            sidebar.Width = 284;
            sidebar.BackColor = UiTheme.BgSidebar;
            sidebar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen p = new Pen(UiTheme.BorderHairline))
                {
                    e.Graphics.DrawLine(p, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
                }
            };
            Controls.Add(sidebar);

            _mainHost = new Panel();
            _mainHost.Dock = DockStyle.Fill;
            _mainHost.BackColor = UiTheme.BgCanvas;
            _mainHost.Padding = new Padding(24, 18, 24, 18);
            _mainHost.Resize += delegate
            {
                UpdateResponsiveLayout();
                UpdateDiscoverLayout();
            };
            Controls.Add(_mainHost);
            _mainHost.BringToFront();

            BuildSidebar(sidebar);
            BuildMainHost(_mainHost);
        }

        private void BuildSidebar(Panel parent)
        {
            DoubleBufferedPanel brandRow = new DoubleBufferedPanel();
            brandRow.Location = new Point(14, 14);
            brandRow.Size = new Size(256, 44);
            brandRow.BackColor = UiTheme.BgSidebar;
            brandRow.Paint += delegate(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                RectangleF logoRect = new RectangleF(1f, 4f, 36f, 36f);
                if (_brandLogo != null)
                {
                    GraphicsState saved = g.Save();
                    using (GraphicsPath clip = UiGfx.CreateRoundedRect(logoRect, 8f))
                    {
                        g.SetClip(clip);
                        g.DrawImage(_brandLogo, logoRect);
                    }
                    g.Restore(saved);
                    using (Pen logoBorder = new Pen(UiTheme.BorderStrong, 1f))
                    {
                        UiGfx.DrawRoundedRect(g, logoBorder, logoRect, 8f);
                    }
                }

                using (Font fBrand = new Font("Segoe UI", 10.6f, FontStyle.Bold))
                using (SolidBrush bBrand = new SolidBrush(UiTheme.TextPrimary))
                {
                    g.DrawString(AppVersion.BrandLine1, fBrand, bBrand, 46f, 3f);
                }

                using (Font fSub = new Font("Segoe UI", 8.8f, FontStyle.Bold))
                using (SolidBrush bSub = new SolidBrush(UiTheme.AccentCyan))
                {
                    g.DrawString(AppVersion.BrandLine2, fSub, bSub, 46f, 23f);
                }

                RectangleF verBadge = new RectangleF(202f, 22f, 52f, 18f);
                using (SolidBrush vbBg = new SolidBrush(UiTheme.BgSurfaceElevated))
                using (Pen vbBorder = new Pen(UiTheme.BorderHairline, 1f))
                using (Font fVer = new Font("Segoe UI", 7.3f, FontStyle.Bold))
                using (SolidBrush bVer = new SolidBrush(UiTheme.TextSecondary))
                using (StringFormat sf = new StringFormat())
                {
                    UiGfx.FillRoundedRect(g, vbBg, verBadge, 5f);
                    UiGfx.DrawRoundedRect(g, vbBorder, verBadge, 5f);
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("v" + AppVersion.Version, fVer, bVer, verBadge, sf);
                }
            };
            parent.Controls.Add(brandRow);

            // Seccion global: Buscar mandos (fuera de los mandos)
            _btnNavDiscover = new DoubleBufferedPanel();
            _btnNavDiscover.Location = new Point(12, 68);
            _btnNavDiscover.Size = new Size(258, 44);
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

                Color icoColor = _isDiscoverViewActive ? UiTheme.AccentCyan : UiTheme.AccentBlue;
                using (Pen lupa = new Pen(icoColor, 1.8f))
                {
                    g.DrawEllipse(lupa, 16, 14, 11, 11);
                    g.DrawLine(lupa, 25, 23, 30, 28);
                }

                using (Font fLbl = new Font("Segoe UI", 9.5f, FontStyle.Bold))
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

            Panel divider = new Panel();
            divider.Location = new Point(14, 124);
            divider.Size = new Size(254, 1);
            divider.BackColor = UiTheme.BorderHairline;
            parent.Controls.Add(divider);

            Label lblMyControllers = new Label();
            lblMyControllers.Text = "MIS MANDOS";
            lblMyControllers.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            lblMyControllers.ForeColor = UiTheme.TextMuted;
            lblMyControllers.Location = new Point(14, 137);
            lblMyControllers.Size = new Size(180, 18);
            parent.Controls.Add(lblMyControllers);

            ModernButton btnRefresh = new ModernButton();
            btnRefresh.Text = "↻";
            btnRefresh.Variant = ModernButtonVariant.Ghost;
            btnRefresh.NoRestBorder = true;
            btnRefresh.CornerRadius = 7;
            btnRefresh.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            btnRefresh.Location = new Point(240, 130);
            btnRefresh.Size = new Size(28, 28);
            btnRefresh.Click += delegate { _manager.ScanDevicesAsync(true); };
            parent.Controls.Add(btnRefresh);

            _lstControllers = new ListBox();
            _lstControllers.Location = new Point(4, 162);
            _lstControllers.Size = new Size(274, 412);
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

            _btnGlobalGameRumble = new ModernButton();
            _btnGlobalGameRumble.Variant = ModernButtonVariant.Secondary;
            _btnGlobalGameRumble.CornerRadius = 9;
            _btnGlobalGameRumble.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            _btnGlobalGameRumble.Location = new Point(14, 584);
            _btnGlobalGameRumble.Size = new Size(254, 36);
            _btnGlobalGameRumble.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnGlobalGameRumble.Click += delegate { ToggleGlobalGameRumble(); };
            parent.Controls.Add(_btnGlobalGameRumble);
            UpdateGlobalRumbleButtonVisual();

            ModernButton btnSettings = new ModernButton();
            btnSettings.Text = "Ajustes y carpeta de perfiles";
            btnSettings.Variant = ModernButtonVariant.Secondary;
            btnSettings.CornerRadius = 9;
            btnSettings.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnSettings.Location = new Point(14, 628);
            btnSettings.Size = new Size(254, 36);
            btnSettings.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnSettings.Click += delegate
            {
                using (SettingsDialog dlg = new SettingsDialog(_store, _exePath))
                {
                    dlg.ShowDialog(this);
                    if (dlg.DataDirectoryChanged)
                    {
                        _manager.SetGlobalDisableGameRumbleAsync(_store.Config.GlobalDisableGameRumble);
                        UpdateGlobalRumbleButtonVisual();
                        _manager.ReapplyAllProfilesAsync(delegate
                        {
                            SafeUiInvoke(delegate
                            {
                                RefreshPlayStatusUI();
                                RefreshControllerList();
                                if (!string.IsNullOrEmpty(_selectedMac))
                                {
                                    LoadControllerIntoEditor(_selectedMac);
                                }
                            });
                        });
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
            _viewController = new Panel();
            _viewController.Dock = DockStyle.Fill;
            _viewController.BackColor = UiTheme.BgCanvas;
            parent.Controls.Add(_viewController);

            _viewDiscover = new Panel();
            _viewDiscover.Dock = DockStyle.Fill;
            _viewDiscover.BackColor = UiTheme.BgCanvas;
            _viewDiscover.Visible = false;
            _viewDiscover.Resize += delegate { UpdateDiscoverLayout(); };
            parent.Controls.Add(_viewDiscover);

            BuildControllerWorkspace(_viewController);
            BuildDiscoverWorkspace(_viewDiscover);
        }

        private void BuildControllerWorkspace(Panel parent)
        {
            _cardNoController = new RoundedCard();
            _cardNoController.CardTitle = "Ningún mando DualSense seleccionado";
            _cardNoController.CardSubtitle = "Conecta un mando por USB o Bluetooth, o abre 'Buscar mandos' para emparejarlo.";
            _cardNoController.Location = new Point(0, 12);
            _cardNoController.Size = new Size(700, 152);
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

            _controllerActiveHost = new Panel();
            _controllerActiveHost.Dock = DockStyle.Fill;
            _controllerActiveHost.BackColor = UiTheme.BgCanvas;
            parent.Controls.Add(_controllerActiveHost);

            _headerCard = new RoundedCard();
            _headerCard.Dock = DockStyle.Top;
            _headerCard.Height = 84;
            _headerCard.CornerRadius = 12;
            _controllerActiveHost.Controls.Add(_headerCard);

            _txtControllerName = new RoundedTextBox();
            _txtControllerName.Location = new Point(16, 12);
            _txtControllerName.Size = new Size(380, 34);
            _txtControllerName.Padding = new Padding(12, 6, 12, 5);
            _txtControllerName.ValueTextChanged += OnAnyProfileInputChanged;
            _headerCard.Controls.Add(_txtControllerName);

            _btnSaveProfile = new ModernButton();
            _btnSaveProfile.Text = "Guardado ✓";
            _btnSaveProfile.Variant = ModernButtonVariant.Secondary;
            _btnSaveProfile.Location = new Point(408, 12);
            _btnSaveProfile.Size = new Size(148, 34);
            _btnSaveProfile.Click += OnSaveProfileClick;
            _headerCard.Controls.Add(_btnSaveProfile);

            BuildMoreActionsMenu();
            _btnMoreActions = new ModernButton();
            _btnMoreActions.Text = "⋯";
            _btnMoreActions.Variant = ModernButtonVariant.Secondary;
            _btnMoreActions.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _btnMoreActions.Location = new Point(564, 12);
            _btnMoreActions.Size = new Size(42, 34);
            _btnMoreActions.Click += delegate
            {
                if (_editingProfile != null)
                {
                    _menuAutoApply.Checked = _editingProfile.AutoApplyOnConnect;
                }
                _moreActionsMenu.Show(_btnMoreActions, new Point(0, _btnMoreActions.Height + 4));
            };
            _headerCard.Controls.Add(_btnMoreActions);

            _lblStatusBanner = new Label();
            _lblStatusBanner.Text = "Selecciona o conecta un mando";
            _lblStatusBanner.ForeColor = UiTheme.TextSecondary;
            _lblStatusBanner.Font = new Font("Segoe UI", 8.8f);
            _lblStatusBanner.Location = new Point(16, 54);
            _lblStatusBanner.Size = new Size(650, 20);
            _lblStatusBanner.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _headerCard.Controls.Add(_lblStatusBanner);

            Panel navHost = new Panel();
            navHost.Dock = DockStyle.Top;
            navHost.Height = 50;
            navHost.BackColor = UiTheme.BgCanvas;
            _controllerActiveHost.Controls.Add(navHost);
            navHost.BringToFront();

            _tabsController = new ModernSegmented();
            _tabsController.Items = new string[] { "Jugar", "Luces", "Gatillos", "Monitor" };
            _tabsController.AccentActive = true;
            _tabsController.Location = new Point(0, 9);
            _tabsController.Size = new Size(520, 34);
            _tabsController.SelectedIndex = 0;
            _tabsController.SelectedIndexChanged += delegate
            {
                SwitchControllerTab(_tabsController.SelectedIndex);
            };
            navHost.Controls.Add(_tabsController);

            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = UiTheme.BgCanvas;
            _contentHost.Resize += delegate { UpdateResponsiveLayout(); };
            _controllerActiveHost.Controls.Add(_contentHost);
            _contentHost.BringToFront();

            _panelPlay = CreateTabPanel(_contentHost);
            _panelLights = CreateTabPanel(_contentHost);
            _panelTriggers = CreateTabPanel(_contentHost);
            _panelMonitor = CreateTabPanel(_contentHost);

            BuildPlaySection(_panelPlay.ContentPanel);
            BuildLightsSection(_panelLights.ContentPanel);
            BuildTriggersSection(_panelTriggers.ContentPanel);
            BuildMonitorSection(_panelMonitor.ContentPanel);
            SwitchControllerTab(0);
        }

        private static DarkScrollPanel CreateTabPanel(Panel host)
        {
            DarkScrollPanel p = new DarkScrollPanel();
            p.Dock = DockStyle.Fill;
            host.Controls.Add(p);
            return p;
        }

        private DarkScrollPanel GetActiveScrollPanel()
        {
            if (_selectedTabIndex == 1) return _panelLights;
            if (_selectedTabIndex == 2) return _panelTriggers;
            if (_selectedTabIndex == 3) return _panelMonitor;
            return _panelPlay;
        }

        private void UpdateResponsiveLayout()
        {
            if (_contentHost == null || _cardModes == null) return;

            DarkScrollPanel activeScroll = GetActiveScrollPanel();
            if (activeScroll != null)
            {
                activeScroll.UpdateScrollBounds();
            }

            // Ancho exacto disponible dentro del panel derecho (descontando solo el scrollbar fino oscuro si aplica)
            int totalW = Math.Max(580, _contentHost.ClientSize.Width);
            int reserve = (activeScroll != null && activeScroll.NeedsScroll) ? 14 : 0;
            int cardW = Math.Max(560, totalW - reserve);

            // Cabecera y barra de pestanas alineadas en la misma rejilla derecha
            if (_headerCard != null && _headerCard.Width > 200)
            {
                int hw = Math.Max(560, _headerCard.Width);
                _btnMoreActions.Location = new Point(hw - 58, 12);
                _btnSaveProfile.Location = new Point(hw - 214, 12);
                _txtControllerName.Width = Math.Max(200, hw - 242);
            }
            if (_tabsController != null)
            {
                _tabsController.Width = Math.Min(540, totalW);
            }

            // Pestana Jugar
            if (_cardModes != null && _cardGuard != null)
            {
                _cardModes.Width = cardW;
                _cardGuard.Width = cardW;
                int gap = 12;
                int mW = (cardW - 36 - gap * 2) / 3;
                for (int i = 0; i < 3; i++)
                {
                    if (_modeCards[i] != null)
                    {
                        _modeCards[i].Location = new Point(18 + i * (mW + gap), 64);
                        _modeCards[i].Width = mW;
                    }
                }
                _chkAutoHidHide.Width = cardW - 36;
                _chkGameRumble.Width = cardW - 36;
                _btnActivateHidHide.Location = new Point(cardW - 194, 128);
                UpdatePlayStatusLabelBounds();
                _panelPlay.UpdateScrollBounds();
            }

            // Pestana Luces
            if (_cardLightMain != null && _cardLightSecondary != null)
            {
                _cardLightMain.Width = cardW;
                _cardLightSecondary.Width = cardW;
                _heroLightPreview.Width = cardW - 36;
                int swatchesW = 8 * 27 - 5;
                _segLightbarMode.Width = Math.Max(290, cardW - 36 - swatchesW - 14);
                int swStartX = 18 + _segLightbarMode.Width + 14;
                for (int i = 0; i < _swatchBtns.Length; i++)
                {
                    if (_swatchBtns[i] != null) _swatchBtns[i].Location = new Point(swStartX + i * 27, 181);
                }
                _hueBar.Width = cardW - 36;
                _btnColorPicker.Location = new Point(cardW - 172, 268);
                _pnlFineRgbArea.Width = cardW - 36;
                int sldW = Math.Max(260, _pnlFineRgbArea.Width - 122);
                _trkR.Width = sldW; _lblRVal.Location = new Point(74 + sldW, 4);
                _trkG.Width = sldW; _lblGVal.Location = new Point(74 + sldW, 34);
                _trkB.Width = sldW; _lblBVal.Location = new Point(74 + sldW, 64);
                _chkCalibrateLed.Width = _pnlFineRgbArea.Width;

                // Panel sincronizacion arcoiris con patas
                if (_pnlRainbowSyncHost != null)
                {
                    int syncW = cardW - 36;
                    _pnlRainbowSyncHost.Width = syncW;
                    _chkRainbowSync.Width = syncW;
                    _pnlRainbowSyncControls.Width = syncW;

                    int ctrlW = syncW - 24;
                    int tapW = Math.Max(215, Math.Min(260, ctrlW - 320));
                    _btnTapMeasure.Width = tapW;
                    _btnSyncNow.Location = new Point(12 + tapW + 10, 12);
                    _lblSyncHint.Location = new Point(12 + tapW + 10 + _btnSyncNow.Width + 10, 14);
                    _lblSyncHint.Width = Math.Max(90, ctrlW - tapW - _btnSyncNow.Width - 20);

                    int speedSldW = Math.Max(200, ctrlW - 186);
                    _trkRainbowSpeed.Location = new Point(120, 52);
                    _trkRainbowSpeed.Width = speedSldW;
                    _lblRainbowSpeedVal.Location = new Point(120 + speedSldW + 6, 54);

                    int phaseSldW = Math.Max(150, ctrlW - 310);
                    _trkRainbowPhase.Location = new Point(120, 84);
                    _trkRainbowPhase.Width = phaseSldW;
                    _lblRainbowPhaseVal.Location = new Point(120 + phaseSldW + 6, 86);
                    _chkRainbowReverse.Location = new Point(120 + phaseSldW + 58, 84);

                    _segRainbowStyle.Width = Math.Max(240, ctrlW - 108);
                    _lblRainbowPaletteCap.Width = ctrlW;
                    int pGap = 6;
                    int pW = Math.Max(56, (ctrlW - pGap * 7) / 8);
                    for (int i = 0; i < _rainbowPaletteBtns.Length; i++)
                    {
                        if (_rainbowPaletteBtns[i] != null)
                        {
                            _rainbowPaletteBtns[i].Location = new Point(12 + i * (pW + pGap), 176);
                            _rainbowPaletteBtns[i].Width = pW;
                        }
                    }
                }

                // LEDs secundarios con separador vertical limpio
                _sepSecondaryLeds.Location = new Point(290, 62);
                int rightStart = 304;
                int rightArea = Math.Max(300, cardW - rightStart - 18);
                int segW = (rightArea - 14) / 2;
                _lblBrightnessCaption.Location = new Point(rightStart, 58);
                _lblBrightnessCaption.Width = segW;
                _segLedBrightness.Location = new Point(rightStart, 78);
                _segLedBrightness.Width = segW;
                _lblMuteCaption.Location = new Point(rightStart + segW + 14, 58);
                _lblMuteCaption.Width = segW;
                _segMuteLed.Location = new Point(rightStart + segW + 14, 78);
                _segMuteLed.Width = segW;
                _lblSecondaryNote.Width = cardW - 36;
                _panelLights.UpdateScrollBounds();
            }

            // Pestana Gatillos
            if (_cardTriggersMain != null && _cardRumble != null)
            {
                _cardTriggersMain.Width = cardW;
                _cardRumble.Width = cardW;
                _btnResetTrigs.Location = new Point(cardW - 182, 60);
                int blkW = cardW - 36;
                // Alinear columna derecha de valores (R2, L2 y Prueba de vibracion) exactamente igual
                int valColXInBlk = blkW - 56;
                ResizeTriggerBlock(_pnlR2Block, _segR2Mode, _trkR2P1, _trkR2P2, _trkR2P3, _lblR2P1Val, _lblR2P2Val, _lblR2P3Val, blkW, valColXInBlk);
                ResizeTriggerBlock(_pnlL2Block, _segL2Mode, _trkL2P1, _trkL2P2, _trkL2P3, _lblL2P1Val, _lblL2P2Val, _lblL2P3Val, blkW, valColXInBlk);

                int valColXInCard = cardW - 18 - 56;
                int mSldW = Math.Max(260, valColXInCard - 148 - 8);
                _trkMotorLeft.Location = new Point(148, 60);
                _trkMotorLeft.Width = mSldW;
                _lblMotorLeftVal.Location = new Point(valColXInCard, 62);
                _trkMotorRight.Location = new Point(148, 92);
                _trkMotorRight.Width = mSldW;
                _lblMotorRightVal.Location = new Point(valColXInCard, 94);
                _panelTriggers.UpdateScrollBounds();
            }

            // Pestana Monitor
            if (_cardBat != null && _cardLive != null)
            {
                _cardBat.Width = cardW;
                _cardLive.Width = cardW;
                _lblBatteryText.Width = Math.Max(220, cardW - 254);
                _pnlLiveCanvas.Width = cardW - 36;
                _lblButtonsLive.Width = cardW - 36;
                _lblImuLive.Width = cardW - 36;
                _lblAudioStatus.Location = new Point(Math.Max(320, cardW - 280), 96);
                _lblAudioStatus.Width = 262;
                _panelMonitor.UpdateScrollBounds();
            }
        }

        private static void ResizeTriggerBlock(
            RoundedCard blk, ModernSegmented seg,
            ModernSlider t1, ModernSlider t2, ModernSlider t3,
            Label v1, Label v2, Label v3, int blkW, int valColX)
        {
            if (blk == null) return;
            blk.Width = blkW;
            seg.Width = Math.Max(300, blkW - 144);
            int sldW = Math.Max(240, valColX - 130 - 8);
            t1.Location = new Point(130, 48); t1.Width = sldW; v1.Location = new Point(valColX, 50);
            t2.Location = new Point(130, 76); t2.Width = sldW; v2.Location = new Point(valColX, 78);
            t3.Location = new Point(130, 104); t3.Width = sldW; v3.Location = new Point(valColX, 106);
        }

        private void UpdateDiscoverLayout()
        {
            if (_viewDiscover == null || _cardDiscoverSearch == null) return;
            int w = _viewDiscover.ClientSize.Width;
            int h = _viewDiscover.ClientSize.Height;
            if (w < 300 || h < 260) return;

            _lblDiscoverTitle.Location = new Point(0, 2);
            _lblDiscoverTitle.Size = new Size(w, 30);

            _lblDiscoverSub.Location = new Point(0, 34);
            _lblDiscoverSub.Size = new Size(w, 36);

            int cardTop = 78;
            int cardH = Math.Max(260, h - cardTop);
            _cardDiscoverSearch.Location = new Point(0, cardTop);
            _cardDiscoverSearch.Size = new Size(w, cardH);

            int btnY = cardH - 52;
            int statusY = btnY - 34;
            int listH = Math.Max(120, statusY - 68 - 10);

            _lstDiscover.Location = new Point(18, 68);
            _lstDiscover.Size = new Size(Math.Max(260, w - 36), listH);

            _lblDiscoverStatus.Location = new Point(18, statusY);
            _lblDiscoverStatus.Size = new Size(Math.Max(260, w - 36), 28);

            _btnDiscoverPair.Location = new Point(18, btnY);
            _btnDiscoverRemove.Location = new Point(226, btnY);
            _btnDiscoverWinBt.Location = new Point(Math.Max(426, w - 198), btnY);
        }

        private void ShowDiscoverView()
        {
            _isDiscoverViewActive = true;
            _viewController.Visible = false;
            _viewDiscover.Visible = true;
            UpdateDiscoverLayout();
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
            UpdateResponsiveLayout();
        }

        private void SwitchControllerTab(int index)
        {
            if (index < 0 || index > 3) index = 0;
            _selectedTabIndex = index;
            _panelPlay.Visible = (index == 0);
            _panelLights.Visible = (index == 1);
            _panelTriggers.Visible = (index == 2);
            _panelMonitor.Visible = (index == 3);
            UpdateResponsiveLayout();
        }

        private void BuildMoreActionsMenu()
        {
            _moreActionsMenu = new ContextMenuStrip();
            _moreActionsMenu.Renderer = new DarkMenuRenderer();
            _moreActionsMenu.BackColor = UiTheme.BgSurface;
            _moreActionsMenu.ForeColor = UiTheme.TextPrimary;

            _menuAutoApply = new ToolStripMenuItem("Auto-aplicar perfil al conectar");
            _menuAutoApply.CheckOnClick = true;
            _menuAutoApply.ForeColor = UiTheme.TextPrimary;
            _menuAutoApply.Click += delegate
            {
                if (_editingProfile == null) return;
                _editingProfile.AutoApplyOnConnect = _menuAutoApply.Checked;
                SetSaveDirty(true);
            };
            _moreActionsMenu.Items.Add(_menuAutoApply);

            ToolStripMenuItem menuBtOff = new ToolStripMenuItem("Apagar mando (desconectar Bluetooth)");
            menuBtOff.ForeColor = UiTheme.TextPrimary;
            menuBtOff.Click += OnDisconnectBtClick;
            _moreActionsMenu.Items.Add(menuBtOff);

            _moreActionsMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem menuDelete = new ToolStripMenuItem("Restablecer / Eliminar perfil");
            menuDelete.ForeColor = UiTheme.TextPrimary;
            menuDelete.Click += OnDeleteProfileClick;
            _moreActionsMenu.Items.Add(menuDelete);
        }

        // ==================== PESTANA 1: JUGAR ====================
        private void BuildPlaySection(Panel parent)
        {
            _cardModes = new RoundedCard();
            _cardModes.CardTitle = "Modo de juego en Windows";
            _cardModes.CardSubtitle = "Elige cómo detectan los juegos este mando. Se guarda por dirección MAC.";
            _cardModes.Location = new Point(0, 4);
            _cardModes.Size = new Size(684, 210);
            parent.Controls.Add(_cardModes);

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
                card.Location = new Point(18 + i * 220, 64);
                card.Size = new Size(208, 128);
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
                    using (Font fTitle = new Font("Segoe UI", 9.6f, FontStyle.Bold))
                    using (SolidBrush bTitle = new SolidBrush(UiTheme.TextPrimary))
                    using (StringFormat sfTitle = new StringFormat())
                    {
                        sfTitle.Trimming = StringTrimming.EllipsisCharacter;
                        sfTitle.FormatFlags = StringFormatFlags.NoWrap;
                        g.DrawString(title, fTitle, bTitle, new RectangleF(28, 12, card.Width - 92, 20), sfTitle);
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
                        _manager.ApplyEmulationModeAsync(_selectedMac, _editingProfile, false, delegate
                        {
                            SafeUiInvoke(delegate
                            {
                                RefreshPlayStatusUI();
                                RefreshControllerList();
                            });
                        });
                    }
                };
                _modeCards[idx] = card;
                _cardModes.Controls.Add(card);
            }

            _cardGuard = new RoundedCard();
            _cardGuard.CardTitle = "Protección anti-doble mando y vibración";
            _cardGuard.CardSubtitle = "HidHide oculta el DualSense físico al emular para que los juegos solo detecten 1 mando.";
            _cardGuard.Location = new Point(0, 228);
            _cardGuard.Size = new Size(684, 166);
            parent.Controls.Add(_cardGuard);

            _chkAutoHidHide = new ModernToggle();
            _chkAutoHidHide.Text = "Ocultar mando físico automáticamente con HidHide al emular";
            _chkAutoHidHide.Location = new Point(18, 64);
            _chkAutoHidHide.Size = new Size(640, 28);
            _chkAutoHidHide.CheckedChanged += delegate
            {
                if (_suppressUiEvents || _editingProfile == null) return;
                _editingProfile.DisableAutoHidHide = !_chkAutoHidHide.Checked;
                SetSaveDirty(true);
                if (!string.IsNullOrEmpty(_selectedMac))
                {
                    _manager.ApplyEmulationModeAsync(_selectedMac, _editingProfile, false, delegate
                    {
                        SafeUiInvoke(RefreshPlayStatusUI);
                    });
                }
            };
            _cardGuard.Controls.Add(_chkAutoHidHide);

            _chkGameRumble = new ModernToggle();
            _chkGameRumble.Text = "Reenviar vibración de juegos hacia los motores del DualSense";
            _chkGameRumble.Location = new Point(18, 96);
            _chkGameRumble.Size = new Size(640, 28);
            _chkGameRumble.CheckedChanged += delegate
            {
                if (_suppressUiEvents || _editingProfile == null) return;
                _editingProfile.DisableGameRumble = !_chkGameRumble.Checked;
                SetSaveDirty(true);
                if (!string.IsNullOrEmpty(_selectedMac))
                {
                    _manager.ApplyProfileAsync(_selectedMac, _editingProfile, false);
                    if (_editingProfile.DisableGameRumble)
                    {
                        _manager.StopRumbleAsync(_selectedMac);
                    }
                }
            };
            _cardGuard.Controls.Add(_chkGameRumble);

            _lblPlayStatus = new Label();
            _lblPlayStatus.Text = "Estado: Listo";
            _lblPlayStatus.ForeColor = UiTheme.TextSecondary;
            _lblPlayStatus.Font = new Font("Segoe UI", 8.8f);
            _lblPlayStatus.Location = new Point(18, 132);
            _lblPlayStatus.Size = new Size(460, 22);
            _cardGuard.Controls.Add(_lblPlayStatus);

            _btnActivateHidHide = new ModernButton();
            _btnActivateHidHide.Text = "Activar HidHide (Admin)";
            _btnActivateHidHide.CustomFillColor = UiTheme.AccentAmber;
            _btnActivateHidHide.CustomTextColor = Color.FromArgb(16, 18, 22);
            _btnActivateHidHide.Location = new Point(490, 128);
            _btnActivateHidHide.Size = new Size(176, 34);
            _btnActivateHidHide.Visible = false;
            _btnActivateHidHide.Click += delegate
            {
                if (_editingProfile == null || string.IsNullOrEmpty(_selectedMac)) return;
                _manager.ApplyEmulationModeAsync(_selectedMac, _editingProfile, true, delegate
                {
                    SafeUiInvoke(RefreshPlayStatusUI);
                });
            };
            _cardGuard.Controls.Add(_btnActivateHidHide);
        }

        private void InvalidateModeCards()
        {
            for (int i = 0; i < _modeCards.Length; i++)
            {
                if (_modeCards[i] != null) _modeCards[i].Invalidate();
            }
        }

        private void ToggleGlobalGameRumble()
        {
            bool nextDisabled = !_store.Config.GlobalDisableGameRumble;
            _store.SetGlobalDisableGameRumble(nextDisabled);
            _manager.SetGlobalDisableGameRumbleAsync(nextDisabled);
            UpdateGlobalRumbleButtonVisual();
            RefreshPlayStatusUI();
        }

        private void UpdateGlobalRumbleButtonVisual()
        {
            if (_btnGlobalGameRumble == null) return;
            bool disabled = _store.Config.GlobalDisableGameRumble;
            _btnGlobalGameRumble.Variant = ModernButtonVariant.Secondary;
            if (disabled)
            {
                _btnGlobalGameRumble.Text = "Vibración juegos: DESACTIVADA";
                _btnGlobalGameRumble.CustomFillColor = Color.FromArgb(68, 28, 36);
                _btnGlobalGameRumble.CustomBorderColor = UiTheme.AccentRed;
                _btnGlobalGameRumble.CustomTextColor = Color.FromArgb(254, 202, 202);
            }
            else
            {
                _btnGlobalGameRumble.Text = "Vibración juegos: Activa";
                _btnGlobalGameRumble.CustomFillColor = Color.Empty;
                _btnGlobalGameRumble.CustomBorderColor = Color.Empty;
                _btnGlobalGameRumble.CustomTextColor = UiTheme.TextPrimary;
            }
        }

        private void UpdatePlayStatusLabelBounds()
        {
            if (_cardGuard == null || _lblPlayStatus == null || _btnActivateHidHide == null) return;
            int availW = _btnActivateHidHide.Visible
                ? Math.Max(260, _cardGuard.Width - _btnActivateHidHide.Width - 48)
                : Math.Max(260, _cardGuard.Width - 36);
            _lblPlayStatus.Width = availW;
            bool multiLine = _btnActivateHidHide.Visible ||
                (!string.IsNullOrEmpty(_lblPlayStatus.Text) && _lblPlayStatus.Text.Length > 68);
            _lblPlayStatus.Height = multiLine ? 40 : 22;
            _cardGuard.Height = multiLine ? 184 : 166;
        }

        private void RefreshPlayStatusUI()
        {
            bool globalOff = _store.Config.GlobalDisableGameRumble;
            if (string.IsNullOrEmpty(_selectedMac))
            {
                _lblPlayStatus.Text = globalOff
                    ? "Selecciona un mando para configurar su modo. (Vibración en juegos desactivada globalmente)"
                    : "Selecciona un mando para configurar su modo de juego.";
                _lblPlayStatus.ForeColor = globalOff ? UiTheme.AccentAmber : UiTheme.TextSecondary;
                _btnActivateHidHide.Visible = false;
                UpdatePlayStatusLabelBounds();
                _panelPlay.UpdateScrollBounds();
                return;
            }

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null)
            {
                _lblPlayStatus.Text = globalOff
                    ? "Mando desconectado. Vibración en juegos desactivada globalmente."
                    : "Mando desconectado. El modo seleccionado se activará al conectarlo.";
                _lblPlayStatus.ForeColor = globalOff ? UiTheme.AccentAmber : UiTheme.TextSecondary;
                _btnActivateHidHide.Visible = false;
                UpdatePlayStatusLabelBounds();
                _panelPlay.UpdateScrollBounds();
                return;
            }

            _lblPlayStatus.Text = globalOff
                ? (ac.EmulationStatusMessage + "  ·  Vibración juegos desactivada.")
                : ac.EmulationStatusMessage;
            _lblPlayStatus.ForeColor = ac.HidHideNeedsAdmin ? UiTheme.AccentAmber : UiTheme.AccentGreen;
            _btnActivateHidHide.Visible = ac.HidHideNeedsAdmin;
            UpdatePlayStatusLabelBounds();
            _panelPlay.UpdateScrollBounds();
        }

        // ==================== PESTANA 2: LUCES ====================
        private void BuildLightsSection(Panel parent)
        {
            _cardLightMain = new RoundedCard();
            _cardLightMain.CardTitle = "Barra de luz RGB";
            _cardLightMain.CardSubtitle = "Vista previa en tiempo real, selector continuo de tono y efectos.";
            _cardLightMain.Location = new Point(0, 4);
            _cardLightMain.Size = new Size(684, 308);
            parent.Controls.Add(_cardLightMain);

            _heroLightPreview = new DualSenseHeroPreview();
            _heroLightPreview.Location = new Point(18, 62);
            _heroLightPreview.Size = new Size(648, 104);
            _cardLightMain.Controls.Add(_heroLightPreview);

            _segLightbarMode = new ModernSegmented();
            _segLightbarMode.Items = new string[] { "Color fijo", "Respiración", "Arcoíris", "Según batería" };
            _segLightbarMode.AccentActive = false;
            _segLightbarMode.Location = new Point(18, 176);
            _segLightbarMode.Size = new Size(424, 34);
            _segLightbarMode.SelectedIndexChanged += OnAnyProfileInputChanged;
            _cardLightMain.Controls.Add(_segLightbarMode);

            for (int i = 0; i < _swatchColors.Length; i++)
            {
                Color c = _swatchColors[i];
                bool isOffSwatch = (c.R == 0 && c.G == 0 && c.B == 0);
                DoubleBufferedPanel sw = new DoubleBufferedPanel();
                sw.Location = new Point(454 + i * 27, 181);
                sw.Size = new Size(24, 24);
                sw.Cursor = Cursors.Hand;
                sw.BackColor = UiTheme.BgSurface;
                sw.Paint += delegate(object sender, PaintEventArgs e)
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(UiTheme.BgSurface);
                    bool isActive = (_trkR != null && _trkR.Value == c.R && _trkG.Value == c.G && _trkB.Value == c.B);
                    RectangleF r = new RectangleF(1f, 1f, 21f, 21f);
                    using (SolidBrush br = new SolidBrush(c))
                    using (Pen p = new Pen(isActive ? Color.White : UiTheme.BorderStrong, isActive ? 1.8f : 1f))
                    {
                        UiGfx.FillRoundedRect(g, br, r, 6f);
                        UiGfx.DrawRoundedRect(g, p, r, 6f);
                    }
                    if (isOffSwatch)
                    {
                        using (Pen slash = new Pen(Color.FromArgb(220, 239, 68, 68), 1.7f))
                        {
                            g.DrawLine(slash, 5.5f, 17.5f, 17.5f, 5.5f);
                        }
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
                _swatchBtns[i] = sw;
                _cardLightMain.Controls.Add(sw);
            }

            Label lblTone = new Label();
            lblTone.Text = "Barra de tono (mueve hacia la derecha para morado → magenta → rojo):";
            lblTone.ForeColor = UiTheme.TextSecondary;
            lblTone.Font = new Font("Segoe UI", 8.4f);
            lblTone.Location = new Point(18, 216);
            lblTone.Size = new Size(648, 17);
            _cardLightMain.Controls.Add(lblTone);

            _hueBar = new ModernHueBar();
            _hueBar.Location = new Point(18, 235);
            _hueBar.Size = new Size(648, 26);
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
            _btnToggleFineRgb.NoRestBorder = true;
            _btnToggleFineRgb.TextAlignment = StringAlignment.Near;
            _btnToggleFineRgb.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            _btnToggleFineRgb.Location = new Point(12, 268);
            _btnToggleFineRgb.Size = new Size(256, 30);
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
            _btnColorPicker.Location = new Point(512, 268);
            _btnColorPicker.Size = new Size(154, 30);
            _btnColorPicker.Click += OnColorPickerClick;
            _cardLightMain.Controls.Add(_btnColorPicker);

            _pnlFineRgbArea = new Panel();
            _pnlFineRgbArea.Location = new Point(18, 304);
            _pnlFineRgbArea.Size = new Size(648, 130);
            _pnlFineRgbArea.BackColor = UiTheme.BgSurface;
            _pnlFineRgbArea.Visible = false;
            _cardLightMain.Controls.Add(_pnlFineRgbArea);

            CreateRgbSliderRow(_pnlFineRgbArea, "Rojo (R)", UiTheme.AccentRed, 2, out _trkR, out _lblRVal);
            CreateRgbSliderRow(_pnlFineRgbArea, "Verde (G)", UiTheme.AccentGreen, 32, out _trkG, out _lblGVal);
            CreateRgbSliderRow(_pnlFineRgbArea, "Azul (B)", UiTheme.AccentBlue, 62, out _trkB, out _lblBVal);

            _chkCalibrateLed = new ModernToggle();
            _chkCalibrateLed.Text = "Calibración real para LED DualSense (evita tinte azulado en morados)";
            _chkCalibrateLed.Location = new Point(0, 98);
            _chkCalibrateLed.Size = new Size(640, 26);
            _chkCalibrateLed.Checked = true;
            _chkCalibrateLed.CheckedChanged += OnAnyProfileInputChanged;
            _pnlFineRgbArea.Controls.Add(_chkCalibrateLed);

            BuildRainbowSyncArea();

            // Tarjeta 2: LEDs secundarios
            _cardLightSecondary = new RoundedCard();
            _cardLightSecondary.CardTitle = "LEDs secundarios";
            _cardLightSecondary.CardSubtitle = "5 LEDs de jugador bajo el touchpad y LED naranja del botón Mute.";
            _cardLightSecondary.Location = new Point(0, 320);
            _cardLightSecondary.Size = new Size(684, 146);
            parent.Controls.Add(_cardLightSecondary);

            Label lblPlayerLedsCap = new Label();
            lblPlayerLedsCap.Text = "LEDs de jugador (1–5)";
            lblPlayerLedsCap.ForeColor = UiTheme.TextSecondary;
            lblPlayerLedsCap.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            lblPlayerLedsCap.Location = new Point(18, 58);
            lblPlayerLedsCap.Size = new Size(200, 16);
            _cardLightSecondary.Controls.Add(lblPlayerLedsCap);

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                ModernButton b = new ModernButton();
                b.Text = (i + 1).ToString();
                b.Variant = ModernButtonVariant.Secondary;
                b.CornerRadius = 8;
                b.Location = new Point(18 + i * 42, 78);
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

            _btnPlayerOff = new ModernButton();
            _btnPlayerOff.Text = "Off";
            _btnPlayerOff.Variant = ModernButtonVariant.Ghost;
            _btnPlayerOff.CornerRadius = 8;
            _btnPlayerOff.Location = new Point(232, 78);
            _btnPlayerOff.Size = new Size(46, 34);
            _btnPlayerOff.Click += delegate
            {
                if (_editingProfile == null) return;
                _editingProfile.PlayerLedsMask = 0x00;
                UpdatePlayerLedButtonsVisual();
                MarkUnsavedAndSend(true);
            };
            _cardLightSecondary.Controls.Add(_btnPlayerOff);

            _sepSecondaryLeds = new Panel();
            _sepSecondaryLeds.Location = new Point(290, 62);
            _sepSecondaryLeds.Size = new Size(1, 50);
            _sepSecondaryLeds.BackColor = UiTheme.BorderHairline;
            _cardLightSecondary.Controls.Add(_sepSecondaryLeds);

            _lblBrightnessCaption = new Label();
            _lblBrightnessCaption.Text = "Brillo de LEDs";
            _lblBrightnessCaption.ForeColor = UiTheme.TextSecondary;
            _lblBrightnessCaption.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            _lblBrightnessCaption.Location = new Point(304, 58);
            _lblBrightnessCaption.Size = new Size(168, 16);
            _cardLightSecondary.Controls.Add(_lblBrightnessCaption);

            _segLedBrightness = new ModernSegmented();
            _segLedBrightness.Items = new string[] { "Alto", "Medio", "Bajo" };
            _segLedBrightness.AccentActive = false;
            _segLedBrightness.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _segLedBrightness.Location = new Point(304, 78);
            _segLedBrightness.Size = new Size(172, 34);
            _segLedBrightness.SelectedIndexChanged += OnAnyProfileInputChanged;
            _cardLightSecondary.Controls.Add(_segLedBrightness);

            _lblMuteCaption = new Label();
            _lblMuteCaption.Text = "LED botón Mute";
            _lblMuteCaption.ForeColor = UiTheme.TextSecondary;
            _lblMuteCaption.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            _lblMuteCaption.Location = new Point(490, 58);
            _lblMuteCaption.Size = new Size(180, 16);
            _cardLightSecondary.Controls.Add(_lblMuteCaption);

            _segMuteLed = new ModernSegmented();
            _segMuteLed.Items = new string[] { "Off", "Fijo", "Pulso" };
            _segMuteLed.AccentActive = false;
            _segMuteLed.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _segMuteLed.Location = new Point(490, 78);
            _segMuteLed.Size = new Size(176, 34);
            _segMuteLed.SelectedIndexChanged += OnAnyProfileInputChanged;
            _cardLightSecondary.Controls.Add(_segMuteLed);

            _lblSecondaryNote = new Label();
            _lblSecondaryNote.Text = "Los 5 LEDs inferiores son blanco-azulados por hardware; apágalos ('Off') para apreciar morados puros.";
            _lblSecondaryNote.ForeColor = UiTheme.TextMuted;
            _lblSecondaryNote.Font = new Font("Segoe UI", 8.2f);
            _lblSecondaryNote.Location = new Point(18, 120);
            _lblSecondaryNote.Size = new Size(648, 18);
            _cardLightSecondary.Controls.Add(_lblSecondaryNote);

            UpdateLightsDisclosureLayout();
        }

        private void CreateRgbSliderRow(Panel host, string label, Color accent, int y, out ModernSlider trk, out Label valLbl)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.ForeColor = accent;
            lbl.Font = new Font("Segoe UI", 9.1f, FontStyle.Bold);
            lbl.Location = new Point(0, y + 2);
            lbl.Size = new Size(64, 22);
            host.Controls.Add(lbl);

            trk = new ModernSlider();
            trk.Minimum = 0;
            trk.Maximum = 255;
            trk.AccentColor = accent;
            trk.Location = new Point(68, y);
            trk.Size = new Size(524, 24);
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

        private void BuildRainbowSyncArea()
        {
            _pnlRainbowSyncHost = new Panel();
            _pnlRainbowSyncHost.Location = new Point(18, 304);
            _pnlRainbowSyncHost.Size = new Size(648, 32);
            _pnlRainbowSyncHost.BackColor = UiTheme.BgSurface;
            _pnlRainbowSyncHost.Visible = false;
            _cardLightMain.Controls.Add(_pnlRainbowSyncHost);

            _chkRainbowSync = new ModernToggle();
            _chkRainbowSync.Text = "Sincronizar arcoíris con LEDs de las patas (mandos compatibles)";
            _chkRainbowSync.Location = new Point(0, 2);
            _chkRainbowSync.Size = new Size(648, 28);
            _chkRainbowSync.CheckedChanged += delegate
            {
                if (!_suppressUiEvents)
                {
                    if (_chkRainbowSync.Checked && !string.IsNullOrEmpty(_selectedMac))
                    {
                        _manager.ResetRainbowSyncOriginAsync(_selectedMac);
                    }
                    OnAnyProfileInputChanged(_chkRainbowSync, EventArgs.Empty);
                }
                UpdateLightsDisclosureLayout();
                UpdateResponsiveLayout();
            };
            _pnlRainbowSyncHost.Controls.Add(_chkRainbowSync);

            _pnlRainbowSyncControls = new RoundedCard();
            _pnlRainbowSyncControls.SurfaceColor = UiTheme.BgControl;
            _pnlRainbowSyncControls.CornerRadius = 10;
            _pnlRainbowSyncControls.Location = new Point(0, 36);
            _pnlRainbowSyncControls.Size = new Size(648, 224);
            _pnlRainbowSyncControls.Visible = false;
            _pnlRainbowSyncHost.Controls.Add(_pnlRainbowSyncControls);

            _btnTapMeasure = new ModernButton();
            _btnTapMeasure.Text = "1. Marcar inicio (Rojo)";
            _btnTapMeasure.Variant = ModernButtonVariant.Primary;
            _btnTapMeasure.Location = new Point(12, 12);
            _btnTapMeasure.Size = new Size(236, 32);
            _btnTapMeasure.Click += OnTapMeasureClick;
            _pnlRainbowSyncControls.Controls.Add(_btnTapMeasure);

            _btnSyncNow = new ModernButton();
            _btnSyncNow.Text = "Sincronizar ahora";
            _btnSyncNow.Variant = ModernButtonVariant.Secondary;
            _btnSyncNow.Location = new Point(258, 12);
            _btnSyncNow.Size = new Size(146, 32);
            _btnSyncNow.Click += delegate
            {
                CancelTapMeasure();
                if (!string.IsNullOrEmpty(_selectedMac))
                {
                    _manager.ResetRainbowSyncOriginAsync(_selectedMac);
                }
                _lblSyncHint.ForeColor = UiTheme.AccentGreen;
                _lblSyncHint.Text = "✓ Fase reiniciada en vivo";
            };
            _pnlRainbowSyncControls.Controls.Add(_btnSyncNow);

            _lblSyncHint = new Label();
            _lblSyncHint.Text = "Mide 1 vuelta completa en 2 clics";
            _lblSyncHint.ForeColor = UiTheme.TextSecondary;
            _lblSyncHint.Font = new Font("Segoe UI", 8.2f);
            _lblSyncHint.TextAlign = ContentAlignment.MiddleLeft;
            _lblSyncHint.Location = new Point(414, 14);
            _lblSyncHint.Size = new Size(220, 28);
            _pnlRainbowSyncControls.Controls.Add(_lblSyncHint);

            Label lblSpeed = new Label();
            lblSpeed.Text = "Duración vuelta:";
            lblSpeed.ForeColor = UiTheme.TextSecondary;
            lblSpeed.Location = new Point(12, 54);
            lblSpeed.Size = new Size(106, 20);
            _pnlRainbowSyncControls.Controls.Add(lblSpeed);

            _trkRainbowSpeed = new ModernSlider();
            _trkRainbowSpeed.Minimum = 10;
            _trkRainbowSpeed.Maximum = 300;
            _trkRainbowSpeed.Value = 65;
            _trkRainbowSpeed.AccentColor = UiTheme.AccentBlue;
            _trkRainbowSpeed.Location = new Point(120, 52);
            _trkRainbowSpeed.Size = new Size(456, 24);
            _trkRainbowSpeed.ValueChanged += OnAnyProfileInputChanged;
            _pnlRainbowSyncControls.Controls.Add(_trkRainbowSpeed);

            _lblRainbowSpeedVal = new Label();
            _lblRainbowSpeedVal.Text = "6.5 s";
            _lblRainbowSpeedVal.ForeColor = UiTheme.TextPrimary;
            _lblRainbowSpeedVal.Font = new Font("Consolas", 9f, FontStyle.Bold);
            _lblRainbowSpeedVal.TextAlign = ContentAlignment.MiddleRight;
            _lblRainbowSpeedVal.Location = new Point(582, 54);
            _lblRainbowSpeedVal.Size = new Size(52, 20);
            _pnlRainbowSyncControls.Controls.Add(_lblRainbowSpeedVal);

            Label lblPhase = new Label();
            lblPhase.Text = "Ajuste de fase:";
            lblPhase.ForeColor = UiTheme.TextSecondary;
            lblPhase.Location = new Point(12, 86);
            lblPhase.Size = new Size(106, 20);
            _pnlRainbowSyncControls.Controls.Add(lblPhase);

            _trkRainbowPhase = new ModernSlider();
            _trkRainbowPhase.Minimum = 0;
            _trkRainbowPhase.Maximum = 359;
            _trkRainbowPhase.Value = 0;
            _trkRainbowPhase.AccentColor = UiTheme.AccentCyan;
            _trkRainbowPhase.Location = new Point(120, 84);
            _trkRainbowPhase.Size = new Size(320, 24);
            _trkRainbowPhase.ValueChanged += OnAnyProfileInputChanged;
            _pnlRainbowSyncControls.Controls.Add(_trkRainbowPhase);

            _lblRainbowPhaseVal = new Label();
            _lblRainbowPhaseVal.Text = "0°";
            _lblRainbowPhaseVal.ForeColor = UiTheme.TextPrimary;
            _lblRainbowPhaseVal.Font = new Font("Consolas", 9f, FontStyle.Bold);
            _lblRainbowPhaseVal.TextAlign = ContentAlignment.MiddleRight;
            _lblRainbowPhaseVal.Location = new Point(446, 86);
            _lblRainbowPhaseVal.Size = new Size(44, 20);
            _pnlRainbowSyncControls.Controls.Add(_lblRainbowPhaseVal);

            _chkRainbowReverse = new ModernToggle();
            _chkRainbowReverse.Text = "Invertir orden";
            _chkRainbowReverse.Location = new Point(500, 84);
            _chkRainbowReverse.Size = new Size(138, 24);
            _chkRainbowReverse.CheckedChanged += OnAnyProfileInputChanged;
            _pnlRainbowSyncControls.Controls.Add(_chkRainbowReverse);

            Label lblStyle = new Label();
            lblStyle.Text = "Transición:";
            lblStyle.ForeColor = UiTheme.TextSecondary;
            lblStyle.Location = new Point(12, 120);
            lblStyle.Size = new Size(106, 20);
            _pnlRainbowSyncControls.Controls.Add(lblStyle);

            _segRainbowStyle = new ModernSegmented();
            _segRainbowStyle.Items = new string[] { "Continuo", "Fundido colores", "Por pasos" };
            _segRainbowStyle.AccentActive = false;
            _segRainbowStyle.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _segRainbowStyle.Location = new Point(120, 114);
            _segRainbowStyle.Size = new Size(514, 30);
            _segRainbowStyle.SelectedIndexChanged += OnAnyProfileInputChanged;
            _pnlRainbowSyncControls.Controls.Add(_segRainbowStyle);

            _lblRainbowPaletteCap = new Label();
            _lblRainbowPaletteCap.Text = "Colores permitidos (activos en orden del ciclo — pulsa para activar o quitar):";
            _lblRainbowPaletteCap.ForeColor = UiTheme.TextSecondary;
            _lblRainbowPaletteCap.Font = new Font("Segoe UI", 8.2f);
            _lblRainbowPaletteCap.Location = new Point(12, 152);
            _lblRainbowPaletteCap.Size = new Size(620, 18);
            _pnlRainbowSyncControls.Controls.Add(_lblRainbowPaletteCap);

            for (int i = 0; i < RainbowEngine.PaletteColors.Length; i++)
            {
                int idx = i;
                Color c = RainbowEngine.PaletteColors[i];
                string cname = RainbowEngine.PaletteNames[i];
                DoubleBufferedPanel pbtn = new DoubleBufferedPanel();
                pbtn.Location = new Point(12 + i * 76, 176);
                pbtn.Size = new Size(70, 32);
                pbtn.Cursor = Cursors.Hand;
                pbtn.BackColor = UiTheme.BgControl;
                pbtn.Paint += delegate(object sender, PaintEventArgs e)
                {
                    bool enabled = _editingProfile != null && ((_editingProfile.RainbowColorsMask & (1 << idx)) != 0);
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    g.Clear(UiTheme.BgControl);

                    RectangleF rect = new RectangleF(1f, 1f, pbtn.Width - 2.5f, pbtn.Height - 2.5f);
                    Color bg = enabled ? UiTheme.BgSurfaceElevated : UiTheme.BgInput;
                    Color border = enabled ? c : UiTheme.BorderHairline;
                    using (SolidBrush brBg = new SolidBrush(bg))
                    using (Pen pen = new Pen(border, enabled ? 1.4f : 1f))
                    {
                        UiGfx.FillRoundedRect(g, brBg, rect, 7f);
                        UiGfx.DrawRoundedRect(g, pen, rect, 7f);
                    }

                    RectangleF dotRect = new RectangleF(7f, 9f, 13f, 13f);
                    Color dotCol = enabled ? c : Color.FromArgb(80, c);
                    using (SolidBrush dotBr = new SolidBrush(dotCol))
                    {
                        UiGfx.FillRoundedRect(g, dotBr, dotRect, 4f);
                    }
                    if (!enabled)
                    {
                        using (Pen slash = new Pen(UiTheme.TextMuted, 1.3f))
                        {
                            g.DrawLine(slash, 6f, 22f, 20f, 8f);
                        }
                    }

                    using (Font f = new Font("Segoe UI", 7.8f, enabled ? FontStyle.Bold : FontStyle.Regular))
                    using (SolidBrush bTxt = new SolidBrush(enabled ? UiTheme.TextPrimary : UiTheme.TextMuted))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(cname, f, bTxt, new RectangleF(23f, 0f, pbtn.Width - 25f, pbtn.Height), sf);
                    }
                };
                pbtn.Click += delegate
                {
                    if (_editingProfile == null) return;
                    byte bit = (byte)(1 << idx);
                    byte nextMask = (byte)(_editingProfile.RainbowColorsMask ^ bit);
                    if (nextMask == 0)
                    {
                        _lblSyncHint.ForeColor = UiTheme.AccentAmber;
                        _lblSyncHint.Text = "Deja al menos 1 color activo";
                        return;
                    }
                    _editingProfile.RainbowColorsMask = nextMask;
                    if (_segRainbowStyle.SelectedIndex == 0)
                    {
                        _suppressUiEvents = true;
                        _segRainbowStyle.SelectedIndex = 1;
                        _suppressUiEvents = false;
                        _editingProfile.RainbowStyle = "PaletteFade";
                    }
                    UpdateRainbowPaletteVisuals();
                    MarkUnsavedAndSend(false);
                };
                _rainbowPaletteBtns[i] = pbtn;
                _pnlRainbowSyncControls.Controls.Add(pbtn);
            }
        }

        private void OnTapMeasureClick(object sender, EventArgs e)
        {
            if (_editingProfile == null) return;
            string firstColor = RainbowEngine.GetFirstEnabledColorName(_editingProfile.RainbowColorsMask);

            if (!_tapMeasureActive)
            {
                _tapMeasureActive = true;
                _tapMeasureWatch = Stopwatch.StartNew();
                if (!string.IsNullOrEmpty(_selectedMac))
                {
                    _manager.ResetRainbowSyncOriginAsync(_selectedMac);
                }
                _btnTapMeasure.CustomFillColor = UiTheme.AccentAmber;
                _btnTapMeasure.CustomTextColor = Color.FromArgb(16, 18, 22);
                _btnTapMeasure.Text = string.Format("2. Pulsa al volver a {0} (0.0s)", firstColor);
                _lblSyncHint.ForeColor = UiTheme.AccentCyan;
                _lblSyncHint.Text = "Esperando 2do clic al completar 1 vuelta...";
            }
            else
            {
                double secs = _tapMeasureWatch != null ? _tapMeasureWatch.Elapsed.TotalSeconds : 6.5;
                CancelTapMeasure();
                if (secs < 1.0) secs = 1.0;
                if (secs > 30.0) secs = 30.0;

                _suppressUiEvents = true;
                _trkRainbowSpeed.Value = Math.Max(10, Math.Min(300, (int)Math.Round(secs * 10.0)));
                _trkRainbowPhase.Value = 0;
                _suppressUiEvents = false;

                ReadUiIntoEditingProfile();
                UpdateRainbowSyncLabels();
                if (!string.IsNullOrEmpty(_selectedMac))
                {
                    _manager.ResetRainbowSyncOriginAsync(_selectedMac);
                }
                MarkUnsavedAndSend(false);

                _lblSyncHint.ForeColor = UiTheme.AccentGreen;
                _lblSyncHint.Text = string.Format("✓ Sincronizado: {0:0.0}s por vuelta", _editingProfile.RainbowCycleSeconds);
            }
        }

        private void CancelTapMeasure()
        {
            _tapMeasureActive = false;
            if (_btnTapMeasure != null)
            {
                _btnTapMeasure.Variant = ModernButtonVariant.Primary;
                _btnTapMeasure.CustomFillColor = Color.Empty;
                _btnTapMeasure.CustomTextColor = Color.Empty;
                string firstColor = _editingProfile != null
                    ? RainbowEngine.GetFirstEnabledColorName(_editingProfile.RainbowColorsMask)
                    : "Rojo";
                _btnTapMeasure.Text = string.Format("1. Marcar inicio ({0})", firstColor);
            }
        }

        private void UpdateRainbowSyncLabels()
        {
            if (_trkRainbowSpeed == null) return;
            double secs = _trkRainbowSpeed.Value / 10.0;
            _lblRainbowSpeedVal.Text = string.Format("{0:0.0} s", secs);
            _lblRainbowPhaseVal.Text = _trkRainbowPhase.Value + "°";
            UpdateRainbowPaletteVisuals();
        }

        private void UpdateRainbowPaletteVisuals()
        {
            if (!_tapMeasureActive && _btnTapMeasure != null)
            {
                string firstColor = _editingProfile != null
                    ? RainbowEngine.GetFirstEnabledColorName(_editingProfile.RainbowColorsMask)
                    : "Rojo";
                _btnTapMeasure.Text = string.Format("1. Marcar inicio ({0})", firstColor);
            }
            for (int i = 0; i < _rainbowPaletteBtns.Length; i++)
            {
                if (_rainbowPaletteBtns[i] != null) _rainbowPaletteBtns[i].Invalidate();
            }
        }

        private void UpdateLightsDisclosureLayout()
        {
            bool isRainbow = (_segLightbarMode != null && _segLightbarMode.SelectedIndex == 2);
            bool showSyncControls = isRainbow && _chkRainbowSync != null && _chkRainbowSync.Checked;

            _pnlFineRgbArea.Visible = _isFineRgbExpanded;
            _btnToggleFineRgb.Text = _isFineRgbExpanded ? "▾ Ocultar ajuste fino RGB" : "▸ Ajuste fino RGB y calibración";

            int yAfterBase = _isFineRgbExpanded ? (_pnlFineRgbArea.Bottom + 6) : 304;
            if (_pnlRainbowSyncHost != null)
            {
                _pnlRainbowSyncHost.Visible = isRainbow;
                _pnlRainbowSyncHost.Top = yAfterBase;
                _pnlRainbowSyncControls.Visible = showSyncControls;
                _pnlRainbowSyncHost.Height = showSyncControls ? 264 : 32;
            }

            int cardH = yAfterBase + (isRainbow ? (_pnlRainbowSyncHost.Height + 10) : 4);
            _cardLightMain.Height = Math.Max(308, cardH);
            _cardLightSecondary.Location = new Point(0, _cardLightMain.Bottom + 12);
            if (_panelLights != null) _panelLights.UpdateScrollBounds();
        }

        // ==================== PESTANA 3: GATILLOS ====================
        private void BuildTriggersSection(Panel parent)
        {
            _cardTriggersMain = new RoundedCard();
            _cardTriggersMain.CardTitle = "Gatillos adaptativos";
            _cardTriggersMain.CardSubtitle = "Resistencia física, topes y retroceso en R2 y L2.";
            _cardTriggersMain.Location = new Point(0, 4);
            _cardTriggersMain.Size = new Size(684, 246);
            parent.Controls.Add(_cardTriggersMain);

            _chkLinkTriggers = new ModernToggle();
            _chkLinkTriggers.Text = "Sincronizar L2 y R2 con los mismos ajustes";
            _chkLinkTriggers.Location = new Point(18, 62);
            _chkLinkTriggers.Size = new Size(340, 26);
            _chkLinkTriggers.CheckedChanged += OnLinkTriggersChanged;
            _cardTriggersMain.Controls.Add(_chkLinkTriggers);

            _btnResetTrigs = new ModernButton();
            _btnResetTrigs.Text = "Soltar ambos (Off)";
            _btnResetTrigs.Variant = ModernButtonVariant.Secondary;
            _btnResetTrigs.Location = new Point(502, 60);
            _btnResetTrigs.Size = new Size(164, 30);
            _btnResetTrigs.Click += delegate
            {
                _suppressUiEvents = true;
                _segR2Mode.SelectedIndex = 0;
                _segL2Mode.SelectedIndex = 0;
                _suppressUiEvents = false;
                UpdateTriggerParamLabels(true);
                UpdateTriggerParamLabels(false);
                OnAnyProfileInputChanged(null, EventArgs.Empty);
            };
            _cardTriggersMain.Controls.Add(_btnResetTrigs);

            _pnlR2Block = new RoundedCard();
            _pnlR2Block.SurfaceColor = UiTheme.BgControl;
            _pnlR2Block.CornerRadius = 10;
            _pnlR2Block.Location = new Point(18, 98);
            _pnlR2Block.Size = new Size(648, 134);
            _cardTriggersMain.Controls.Add(_pnlR2Block);

            BuildSingleTriggerControls(_pnlR2Block, "Gatillo R2", true, out _segR2Mode, out _trkR2P1, out _trkR2P2, out _trkR2P3,
                out _lblR2P1Name, out _lblR2P2Name, out _lblR2P3Name, out _lblR2P1Val, out _lblR2P2Val, out _lblR2P3Val);

            _pnlL2Block = new RoundedCard();
            _pnlL2Block.SurfaceColor = UiTheme.BgControl;
            _pnlL2Block.CornerRadius = 10;
            _pnlL2Block.Location = new Point(18, 242);
            _pnlL2Block.Size = new Size(648, 134);
            _cardTriggersMain.Controls.Add(_pnlL2Block);

            BuildSingleTriggerControls(_pnlL2Block, "Gatillo L2", false, out _segL2Mode, out _trkL2P1, out _trkL2P2, out _trkL2P3,
                out _lblL2P1Name, out _lblL2P2Name, out _lblL2P3Name, out _lblL2P1Val, out _lblL2P2Val, out _lblL2P3Val);

            _cardRumble = new RoundedCard();
            _cardRumble.CardTitle = "Prueba de vibración";
            _cardRumble.CardSubtitle = "Comprueba los motores izquierdo y derecho en directo.";
            _cardRumble.Location = new Point(0, 262);
            _cardRumble.Size = new Size(684, 174);
            parent.Controls.Add(_cardRumble);

            Label lblML = new Label();
            lblML.Text = "Motor izquierdo:";
            lblML.ForeColor = UiTheme.TextSecondary;
            lblML.Location = new Point(18, 62);
            lblML.Size = new Size(124, 22);
            _cardRumble.Controls.Add(lblML);

            _trkMotorLeft = new ModernSlider();
            _trkMotorLeft.Minimum = 0;
            _trkMotorLeft.Maximum = 255;
            _trkMotorLeft.AccentColor = UiTheme.AccentBlue;
            _trkMotorLeft.Location = new Point(148, 60);
            _trkMotorLeft.Size = new Size(462, 24);
            _trkMotorLeft.ValueChanged += OnRumbleSliderChanged;
            _cardRumble.Controls.Add(_trkMotorLeft);

            _lblMotorLeftVal = new Label();
            _lblMotorLeftVal.Text = "0";
            _lblMotorLeftVal.ForeColor = UiTheme.TextPrimary;
            _lblMotorLeftVal.Font = new Font("Consolas", 9.2f, FontStyle.Bold);
            _lblMotorLeftVal.TextAlign = ContentAlignment.MiddleRight;
            _lblMotorLeftVal.Location = new Point(618, 62);
            _lblMotorLeftVal.Size = new Size(44, 22);
            _cardRumble.Controls.Add(_lblMotorLeftVal);

            Label lblMR = new Label();
            lblMR.Text = "Motor derecho:";
            lblMR.ForeColor = UiTheme.TextSecondary;
            lblMR.Location = new Point(18, 94);
            lblMR.Size = new Size(124, 22);
            _cardRumble.Controls.Add(lblMR);

            _trkMotorRight = new ModernSlider();
            _trkMotorRight.Minimum = 0;
            _trkMotorRight.Maximum = 255;
            _trkMotorRight.AccentColor = UiTheme.AccentCyan;
            _trkMotorRight.Location = new Point(148, 92);
            _trkMotorRight.Size = new Size(462, 24);
            _trkMotorRight.ValueChanged += OnRumbleSliderChanged;
            _cardRumble.Controls.Add(_trkMotorRight);

            _lblMotorRightVal = new Label();
            _lblMotorRightVal.Text = "0";
            _lblMotorRightVal.ForeColor = UiTheme.TextPrimary;
            _lblMotorRightVal.Font = new Font("Consolas", 9.2f, FontStyle.Bold);
            _lblMotorRightVal.TextAlign = ContentAlignment.MiddleRight;
            _lblMotorRightVal.Location = new Point(618, 94);
            _lblMotorRightVal.Size = new Size(44, 22);
            _cardRumble.Controls.Add(_lblMotorRightVal);

            ModernButton btnSoft = new ModernButton();
            btnSoft.Text = "Pulso suave";
            btnSoft.Variant = ModernButtonVariant.Secondary;
            btnSoft.Location = new Point(18, 128);
            btnSoft.Size = new Size(134, 32);
            btnSoft.Click += delegate { TriggerTestRumblePulse(90, 110, 500); };
            _cardRumble.Controls.Add(btnSoft);

            ModernButton btnHard = new ModernButton();
            btnHard.Text = "Pulso fuerte";
            btnHard.Variant = ModernButtonVariant.Secondary;
            btnHard.Location = new Point(162, 128);
            btnHard.Size = new Size(134, 32);
            btnHard.Click += delegate { TriggerTestRumblePulse(210, 210, 500); };
            _cardRumble.Controls.Add(btnHard);

            ModernButton btnStop = new ModernButton();
            btnStop.Text = "Detener";
            btnStop.Variant = ModernButtonVariant.Danger;
            btnStop.Location = new Point(306, 128);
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
                if (!string.IsNullOrEmpty(_selectedMac)) _manager.StopRumbleAsync(_selectedMac);
            };
            _cardRumble.Controls.Add(btnStop);

            UpdateTriggersLayout();
        }

        private void UpdateTriggersLayout()
        {
            bool showL2 = !_chkLinkTriggers.Checked;
            _pnlL2Block.Visible = showL2;
            _cardTriggersMain.Height = showL2 ? 390 : 246;
            _cardRumble.Location = new Point(0, _cardTriggersMain.Bottom + 12);
            if (_panelTriggers != null) _panelTriggers.UpdateScrollBounds();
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
            lblTitle.Location = new Point(14, 13);
            lblTitle.Size = new Size(106, 22);
            grp.Controls.Add(lblTitle);

            segMode = new ModernSegmented();
            segMode.Items = new string[] { "Apagado", "Continuo", "Disparo", "Vibración" };
            segMode.AccentActive = false;
            segMode.Font = new Font("Segoe UI", 8.4f, FontStyle.Bold);
            segMode.Location = new Point(128, 9);
            segMode.Size = new Size(504, 30);
            segMode.SelectedIndexChanged += delegate
            {
                UpdateTriggerParamLabels(isRight);
                OnAnyProfileInputChanged(null, EventArgs.Empty);
            };
            grp.Controls.Add(segMode);

            CreateTriggerParamRow(grp, 48, out n1, out t1, out v1);
            CreateTriggerParamRow(grp, 76, out n2, out t2, out v2);
            CreateTriggerParamRow(grp, 104, out n3, out t3, out v3);
        }

        private void CreateTriggerParamRow(Panel grp, int y, out Label nameLbl, out ModernSlider trk, out Label valLbl)
        {
            nameLbl = new Label();
            nameLbl.Text = "Inicio:";
            nameLbl.ForeColor = UiTheme.TextSecondary;
            nameLbl.Location = new Point(14, y + 2);
            nameLbl.Size = new Size(108, 20);
            grp.Controls.Add(nameLbl);

            trk = new ModernSlider();
            trk.Minimum = 0;
            trk.Maximum = 255;
            trk.AccentColor = UiTheme.AccentBlue;
            trk.Location = new Point(130, y);
            trk.Size = new Size(454, 24);
            trk.ValueChanged += OnAnyProfileInputChanged;
            grp.Controls.Add(trk);

            valLbl = new Label();
            valLbl.Text = "0";
            valLbl.ForeColor = UiTheme.TextPrimary;
            valLbl.Font = new Font("Consolas", 9f, FontStyle.Bold);
            valLbl.TextAlign = ContentAlignment.MiddleRight;
            valLbl.Location = new Point(592, y + 2);
            valLbl.Size = new Size(44, 20);
            grp.Controls.Add(valLbl);
        }

        // ==================== PESTANA 4: MONITOR ====================
        private void BuildMonitorSection(Panel parent)
        {
            _cardBat = new RoundedCard();
            _cardBat.CardTitle = "Estado del hardware";
            _cardBat.CardSubtitle = "Nivel de batería, versión de firmware y accesorios.";
            _cardBat.Location = new Point(0, 4);
            _cardBat.Size = new Size(684, 128);
            parent.Controls.Add(_cardBat);

            _pnlBatteryBar = new DoubleBufferedPanel();
            _pnlBatteryBar.Location = new Point(18, 62);
            _pnlBatteryBar.Size = new Size(208, 24);
            _pnlBatteryBar.Paint += OnPaintBatteryBar;
            _cardBat.Controls.Add(_pnlBatteryBar);

            _lblBatteryText = new Label();
            _lblBatteryText.Text = "Batería: --%";
            _lblBatteryText.ForeColor = UiTheme.TextPrimary;
            _lblBatteryText.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            _lblBatteryText.Location = new Point(238, 63);
            _lblBatteryText.Size = new Size(428, 22);
            _cardBat.Controls.Add(_lblBatteryText);

            _lblFirmwareText = new Label();
            _lblFirmwareText.Text = "Firmware: --";
            _lblFirmwareText.ForeColor = UiTheme.TextSecondary;
            _lblFirmwareText.Font = new Font("Segoe UI", 8.5f);
            _lblFirmwareText.Location = new Point(18, 96);
            _lblFirmwareText.Size = new Size(370, 20);
            _cardBat.Controls.Add(_lblFirmwareText);

            _lblAudioStatus = new Label();
            _lblAudioStatus.Text = "Jack 3.5mm / Mic: --";
            _lblAudioStatus.ForeColor = UiTheme.TextSecondary;
            _lblAudioStatus.Font = new Font("Segoe UI", 8.5f);
            _lblAudioStatus.TextAlign = ContentAlignment.MiddleRight;
            _lblAudioStatus.Location = new Point(404, 96);
            _lblAudioStatus.Size = new Size(262, 20);
            _cardBat.Controls.Add(_lblAudioStatus);

            _cardLive = new RoundedCard();
            _cardLive.CardTitle = "Telemetría en vivo";
            _cardLive.CardSubtitle = "Joysticks, gatillos, panel táctil y sensores de movimiento.";
            _cardLive.Location = new Point(0, 144);
            _cardLive.Size = new Size(684, 336);
            parent.Controls.Add(_cardLive);

            _pnlLiveCanvas = new DoubleBufferedPanel();
            _pnlLiveCanvas.Location = new Point(18, 60);
            _pnlLiveCanvas.Size = new Size(648, 202);
            _pnlLiveCanvas.BackColor = UiTheme.BgSurface;
            _pnlLiveCanvas.Paint += OnPaintLiveCanvas;
            _cardLive.Controls.Add(_pnlLiveCanvas);

            _lblButtonsLive = new Label();
            _lblButtonsLive.Text = "Botones: --";
            _lblButtonsLive.ForeColor = UiTheme.TextPrimary;
            _lblButtonsLive.Location = new Point(18, 272);
            _lblButtonsLive.Size = new Size(648, 22);
            _cardLive.Controls.Add(_lblButtonsLive);

            _lblImuLive = new Label();
            _lblImuLive.Text = "IMU: Gyro (0, 0, 0) | Accel (0, 0, 0)";
            _lblImuLive.ForeColor = UiTheme.TextSecondary;
            _lblImuLive.Font = new Font("Segoe UI", 8.5f);
            _lblImuLive.Location = new Point(18, 298);
            _lblImuLive.Size = new Size(648, 22);
            _cardLive.Controls.Add(_lblImuLive);
        }

        // ==================== SECCION GLOBAL: BUSCAR MANDOS ====================
        private void BuildDiscoverWorkspace(Panel parent)
        {
            _lblDiscoverTitle = new Label();
            _lblDiscoverTitle.Text = "Buscar y emparejar mandos";
            _lblDiscoverTitle.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            _lblDiscoverTitle.ForeColor = UiTheme.TextPrimary;
            _lblDiscoverTitle.Location = new Point(0, 2);
            _lblDiscoverTitle.Size = new Size(680, 30);
            parent.Controls.Add(_lblDiscoverTitle);

            _lblDiscoverSub = new Label();
            _lblDiscoverSub.Text = "Detecta mandos DualSense cercanos (Create + PS 3s), reconecta mandos guardados desemparejados o acepta solicitudes Bluetooth automáticamente.";
            _lblDiscoverSub.Font = new Font("Segoe UI", 9f);
            _lblDiscoverSub.ForeColor = UiTheme.TextSecondary;
            _lblDiscoverSub.Location = new Point(0, 34);
            _lblDiscoverSub.Size = new Size(680, 36);
            parent.Controls.Add(_lblDiscoverSub);

            _cardDiscoverSearch = new RoundedCard();
            _cardDiscoverSearch.Location = new Point(0, 78);
            _cardDiscoverSearch.Size = new Size(680, 520);
            parent.Controls.Add(_cardDiscoverSearch);

            _btnDiscoverScan = new ModernButton();
            _btnDiscoverScan.Text = "Buscar cercanos (~5s)";
            _btnDiscoverScan.Variant = ModernButtonVariant.Primary;
            _btnDiscoverScan.Location = new Point(18, 18);
            _btnDiscoverScan.Size = new Size(188, 36);
            _btnDiscoverScan.Click += delegate
            {
                RunDiscoverScanAsync(true, 4, "Buscando mandos Bluetooth cercanos (~5 segundos)...");
            };
            _cardDiscoverSearch.Controls.Add(_btnDiscoverScan);

            _chkDiscoverOnlyControllers = new ModernToggle();
            _chkDiscoverOnlyControllers.Text = "Solo mandos";
            _chkDiscoverOnlyControllers.Checked = true;
            _chkDiscoverOnlyControllers.Location = new Point(220, 22);
            _chkDiscoverOnlyControllers.Size = new Size(146, 28);
            _chkDiscoverOnlyControllers.CheckedChanged += delegate { PopulateDiscoverList(); };
            _cardDiscoverSearch.Controls.Add(_chkDiscoverOnlyControllers);

            _chkAutoAuthListen = new ModernToggle();
            _chkAutoAuthListen.Text = "Escucha automática";
            _chkAutoAuthListen.Checked = true;
            _chkAutoAuthListen.Location = new Point(378, 22);
            _chkAutoAuthListen.Size = new Size(230, 28);
            _chkAutoAuthListen.CheckedChanged += delegate { UpdateAuthListenerState(); };
            _cardDiscoverSearch.Controls.Add(_chkAutoAuthListen);

            _lstDiscover = new ListBox();
            _lstDiscover.Location = new Point(18, 68);
            _lstDiscover.Size = new Size(644, 344);
            _lstDiscover.BackColor = UiTheme.BgSurface;
            _lstDiscover.ForeColor = UiTheme.TextPrimary;
            _lstDiscover.BorderStyle = BorderStyle.None;
            _lstDiscover.DrawMode = DrawMode.OwnerDrawFixed;
            _lstDiscover.ItemHeight = 64;
            _lstDiscover.DrawItem += OnDrawDiscoverItem;
            _lstDiscover.SelectedIndexChanged += delegate { UpdateDiscoverActionButtons(); };
            _cardDiscoverSearch.Controls.Add(_lstDiscover);

            _lblDiscoverStatus = new Label();
            _lblDiscoverStatus.Text = "Pulsa 'Buscar cercanos (~5s)' para detectar mandos disponibles.";
            _lblDiscoverStatus.ForeColor = UiTheme.TextSecondary;
            _lblDiscoverStatus.Font = new Font("Segoe UI", 8.8f);
            _lblDiscoverStatus.Location = new Point(18, 434);
            _lblDiscoverStatus.Size = new Size(644, 28);
            _cardDiscoverSearch.Controls.Add(_lblDiscoverStatus);

            _btnDiscoverPair = new ModernButton();
            _btnDiscoverPair.Text = "Emparejar y conectar";
            _btnDiscoverPair.Variant = ModernButtonVariant.Success;
            _btnDiscoverPair.Location = new Point(18, 468);
            _btnDiscoverPair.Size = new Size(196, 36);
            _btnDiscoverPair.Click += OnDiscoverPairClick;
            _cardDiscoverSearch.Controls.Add(_btnDiscoverPair);

            _btnDiscoverRemove = new ModernButton();
            _btnDiscoverRemove.Text = "Olvidar / Desemparejar";
            _btnDiscoverRemove.Variant = ModernButtonVariant.Danger;
            _btnDiscoverRemove.Location = new Point(226, 468);
            _btnDiscoverRemove.Size = new Size(188, 36);
            _btnDiscoverRemove.Click += OnDiscoverRemoveClick;
            _cardDiscoverSearch.Controls.Add(_btnDiscoverRemove);

            _btnDiscoverWinBt = new ModernButton();
            _btnDiscoverWinBt.Text = "Bluetooth de Windows";
            _btnDiscoverWinBt.Variant = ModernButtonVariant.Secondary;
            _btnDiscoverWinBt.Location = new Point(482, 468);
            _btnDiscoverWinBt.Size = new Size(180, 36);
            _btnDiscoverWinBt.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true }); }
                catch { }
            };
            _cardDiscoverSearch.Controls.Add(_btnDiscoverWinBt);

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
                                _manager.ScanDevicesAsync(true);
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
            _btnDiscoverScan.Text = _discoverBusy ? "Buscando..." : "Buscar cercanos (~5s)";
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
                            _manager.ScanDevicesAsync(true);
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
                        _manager.ScanDevicesAsync(true);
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
            string lastMac = ProfileStore.GetLastSelectedMac();
            if (string.IsNullOrEmpty(lastMac))
            {
                lastMac = _store.Config.LastSelectedMac;
            }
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
            ProfileStore.SetLastSelectedMac(_selectedMac);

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

            _chkRainbowSync.Checked = _editingProfile.RainbowSyncEnabled;
            _trkRainbowSpeed.Value = Math.Max(10, Math.Min(300, (int)Math.Round(_editingProfile.RainbowCycleSeconds * 10.0)));
            _trkRainbowPhase.Value = Math.Max(0, Math.Min(359, _editingProfile.RainbowPhaseOffsetDeg));
            _chkRainbowReverse.Checked = _editingProfile.RainbowReverse;
            if (string.Equals(_editingProfile.RainbowStyle, "PaletteFade", StringComparison.OrdinalIgnoreCase)) _segRainbowStyle.SelectedIndex = 1;
            else if (string.Equals(_editingProfile.RainbowStyle, "PaletteStep", StringComparison.OrdinalIgnoreCase)) _segRainbowStyle.SelectedIndex = 2;
            else _segRainbowStyle.SelectedIndex = 0;
            CancelTapMeasure();
            UpdateRainbowSyncLabels();
            UpdateHeroLightPreview();

            _chkLinkTriggers.Checked = _editingProfile.LinkTriggers;
            LoadTriggerIntoControls(true, _editingProfile.RightTrigger);
            LoadTriggerIntoControls(false, _editingProfile.LeftTrigger);
            _suppressUiEvents = false;

            UpdateLightsDisclosureLayout();
            UpdateResponsiveLayout();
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

            n1.ForeColor = t1.Enabled ? UiTheme.TextSecondary : UiTheme.TextMuted;
            n2.ForeColor = t2.Enabled ? UiTheme.TextSecondary : UiTheme.TextMuted;
            n3.ForeColor = t3.Enabled ? UiTheme.TextSecondary : UiTheme.TextMuted;

            v1.ForeColor = t1.Enabled ? UiTheme.TextPrimary : UiTheme.TextMuted;
            v2.ForeColor = t2.Enabled ? UiTheme.TextPrimary : UiTheme.TextMuted;
            v3.ForeColor = t3.Enabled ? UiTheme.TextPrimary : UiTheme.TextMuted;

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
            for (int i = 0; i < _swatchBtns.Length; i++)
            {
                if (_swatchBtns[i] != null) _swatchBtns[i].Invalidate();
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
            UpdateRainbowSyncLabels();
            UpdateTriggerParamLabels(true);
            UpdateTriggerParamLabels(false);

            if (sender == _segLightbarMode)
            {
                UpdateLightsDisclosureLayout();
                UpdateResponsiveLayout();
            }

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

            if (_chkRainbowSync != null)
            {
                _editingProfile.RainbowSyncEnabled = _chkRainbowSync.Checked;
                _editingProfile.RainbowCycleSeconds = _trkRainbowSpeed.Value / 10.0;
                _editingProfile.RainbowPhaseOffsetDeg = _trkRainbowPhase.Value;
                _editingProfile.RainbowReverse = _chkRainbowReverse.Checked;
                int sIdx = _segRainbowStyle.SelectedIndex;
                if (sIdx == 1) _editingProfile.RainbowStyle = "PaletteFade";
                else if (sIdx == 2) _editingProfile.RainbowStyle = "PaletteStep";
                else _editingProfile.RainbowStyle = "Smooth";
            }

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
                _btnSaveProfile.CustomBorderColor = Color.Empty;
                _btnSaveProfile.CustomTextColor = Color.Empty;
                _btnSaveProfile.Cursor = Cursors.Hand;
                _btnSaveProfile.Text = "Guardar cambios";
            }
            else
            {
                _btnSaveProfile.Variant = ModernButtonVariant.Secondary;
                _btnSaveProfile.CustomFillColor = UiTheme.BgSurfaceElevated;
                _btnSaveProfile.CustomBorderColor = UiTheme.BorderHairline;
                _btnSaveProfile.CustomTextColor = UiTheme.AccentGreen;
                _btnSaveProfile.Cursor = Cursors.Default;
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

        private void SafeUiInvoke(Action action)
        {
            if (action == null || IsDisposed) return;
            try
            {
                if (IsHandleCreated)
                {
                    BeginInvoke(action);
                }
            }
            catch
            {
            }
        }

        private static void SetLabelText(Label lbl, string text)
        {
            if (lbl != null && !string.Equals(lbl.Text, text, StringComparison.Ordinal))
            {
                lbl.Text = text;
            }
        }

        private static void SetLabelColor(Label lbl, Color color)
        {
            if (lbl != null && lbl.ForeColor != color)
            {
                lbl.ForeColor = color;
            }
        }

        private void SendEditingProfileNow(bool forceSetup)
        {
            if (_editingProfile == null || string.IsNullOrEmpty(_selectedMac)) return;
            _manager.ApplyProfileAsync(_selectedMac, _editingProfile, forceSetup);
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
            _manager.ApplyProfileAsync(_selectedMac, _editingProfile, true);
            _manager.ApplyEmulationModeAsync(_selectedMac, _editingProfile, false, delegate
            {
                SafeUiInvoke(delegate
                {
                    RefreshPlayStatusUI();
                    RefreshControllerList();
                });
            });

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
                    AppVersion.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res != DialogResult.Yes) return;
                _store.DeleteProfile(_selectedMac);
                ControllerProfile def = ControllerProfile.CreateDefaultForMac(_selectedMac);
                _store.UpsertProfile(def);
                _manager.ApplyProfileAsync(_selectedMac, def, true);
                _manager.ApplyEmulationModeAsync(_selectedMac, def, false, delegate
                {
                    SafeUiInvoke(delegate
                    {
                        RefreshPlayStatusUI();
                        RefreshControllerList();
                    });
                });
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
                MessageBox.Show("Esta acción solo aplica a mandos conectados por Bluetooth.", AppVersion.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _manager.DisconnectBluetoothAsync(_selectedMac, delegate(bool ok)
            {
                if (!ok)
                {
                    SafeUiInvoke(delegate
                    {
                        MessageBox.Show("Windows no permitió desconectar el enlace Bluetooth automáticamente. Puedes mantener pulsado el botón PS durante 10 segundos para apagarlo.", AppVersion.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    });
                }
            });
        }

        private void OnRumbleSliderChanged(object sender, EventArgs e)
        {
            if (_suppressUiEvents) return;
            _rumblePulseTimer.Stop();
            _lblMotorLeftVal.Text = _trkMotorLeft.Value.ToString();
            _lblMotorRightVal.Text = _trkMotorRight.Value.ToString();
            if (!string.IsNullOrEmpty(_selectedMac))
            {
                _manager.SetRumbleAsync(_selectedMac, (byte)_trkMotorLeft.Value, (byte)_trkMotorRight.Value);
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

            _manager.SetRumbleAsync(_selectedMac, left, right);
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
                SetLabelText(_lblStatusBanner, "Conecta un mando o abre 'Buscar mandos' en el panel izquierdo");
                SetLabelColor(_lblStatusBanner, UiTheme.TextSecondary);
                return;
            }

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null)
            {
                SetLabelText(_lblStatusBanner, string.Format("● Sin conexión  ·  MAC {0}  ·  El perfil se aplicará automáticamente al conectar", _selectedMac));
                SetLabelColor(_lblStatusBanner, UiTheme.TextSecondary);
            }
            else
            {
                DualSenseTelemetry t = ac.GetTelemetrySnapshot();
                string link = ac.Info.IsBluetooth ? "Bluetooth" : "USB";
                string bat = t.BatteryPercent >= 0 ? (t.BatteryPercent + "%") : "--%";
                SetLabelText(_lblStatusBanner, string.Format("● Conectado vía {0}  ·  Batería {1}  ·  Modo {2}  ·  {3}",
                    link, bat, FormatModeShort(ac.ActiveEmulationMode), ac.Info.MacAddress));
                SetLabelColor(_lblStatusBanner, UiTheme.AccentGreen);
            }
        }

        private void RefreshTelemetryViews()
        {
            UpdateHeaderBanner();

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac != null)
            {
                DualSenseTelemetry t = ac.GetTelemetrySnapshot();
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

            if (_viewController.Visible && _panelLights.Visible && _editingProfile != null &&
                string.Equals(_editingProfile.LightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase))
            {
                double origin = ac != null ? ac.GetRainbowSyncOrigin() : 0.0;
                byte rr, rg, rb;
                RainbowEngine.ComputeColor(_editingProfile, _manager.EffectClockSeconds, origin, out rr, out rg, out rb);
                Color nextCol = Color.FromArgb(rr, rg, rb);
                if (_heroLightPreview.PreviewColor != nextCol)
                {
                    _heroLightPreview.PreviewColor = nextCol;
                }

                if (_tapMeasureActive && _tapMeasureWatch != null)
                {
                    string firstColor = RainbowEngine.GetFirstEnabledColorName(_editingProfile.RainbowColorsMask);
                    string nextTxt = string.Format("2. Pulsa al volver a {0} ({1:0.0}s)", firstColor, _tapMeasureWatch.Elapsed.TotalSeconds);
                    if (!string.Equals(_btnTapMeasure.Text, nextTxt, StringComparison.Ordinal))
                    {
                        _btnTapMeasure.Text = nextTxt;
                    }
                }
            }

            if (_viewController.Visible && _panelMonitor.Visible)
            {
                if (ac == null)
                {
                    SetLabelText(_lblBatteryText, "Mando desconectado");
                    SetLabelText(_lblFirmwareText, "Firmware: --");
                    SetLabelText(_lblAudioStatus, "Jack 3.5mm / Mic: --");
                    SetLabelText(_lblButtonsLive, "Botones: --");
                    SetLabelText(_lblImuLive, "IMU: sin datos");
                }
                else
                {
                    DualSenseTelemetry t = ac.GetTelemetrySnapshot();
                    string chargeTxt = "Descargando";
                    if (t.ChargingState == 1) chargeTxt = "Cargando";
                    else if (t.ChargingState == 2) chargeTxt = "Carga completa";
                    else if (t.ChargingState < 0) chargeTxt = "Esperando reporte";

                    SetLabelText(_lblBatteryText, t.BatteryPercent >= 0
                        ? string.Format("Batería: {0}% ({1})", t.BatteryPercent, chargeTxt)
                        : "Batería: esperando reporte extendido...");

                    SetLabelText(_lblFirmwareText, !string.IsNullOrEmpty(ac.Info.FirmwareSummary)
                        ? ac.Info.FirmwareSummary
                        : "Firmware: disponible por USB/BT");

                    SetLabelText(_lblAudioStatus, string.Format("Jack 3.5mm: {0}  ·  Mic: {1}",
                        t.HeadphonesConnected ? "Sí" : "No",
                        t.MicConnected ? "Sí" : "No"));

                    SetLabelText(_lblButtonsLive, "Botones: " + t.GetActiveButtonsSummary());
                    SetLabelText(_lblImuLive, string.Format("IMU ({0})  ·  Gyro: ({1}, {2}, {3})  ·  Accel: ({4}, {5}, {6})",
                        t.ReportId > 0 ? ("0x" + t.ReportId.ToString("X2")) : "--",
                        t.GyroX, t.GyroY, t.GyroZ,
                        t.AccelX, t.AccelY, t.AccelZ));
                }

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

            if (_fontListName == null) _fontListName = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            if (_fontListBat == null) _fontListBat = new Font("Segoe UI", 9.3f, FontStyle.Bold);
            if (_fontListPill == null) _fontListPill = new Font("Segoe UI", 7.1f, FontStyle.Bold);
            if (_fontListSub == null) _fontListSub = new Font("Segoe UI", 7.8f);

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

            using (SolidBrush bName = new SolidBrush(UiTheme.TextPrimary))
            using (StringFormat sfName = new StringFormat())
            {
                sfName.Trimming = StringTrimming.EllipsisCharacter;
                sfName.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(item.Name, _fontListName, bName, new RectangleF(card.X + 26f, card.Y + 9f, card.Width - 88f, 20f), sfName);
            }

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
                using (SolidBrush bBat = new SolidBrush(batColor))
                using (StringFormat sfBat = new StringFormat())
                {
                    sfBat.Alignment = StringAlignment.Far;
                    sfBat.LineAlignment = StringAlignment.Center;
                    g.DrawString(batText, _fontListBat, bBat, batRect, sfBat);
                }
            }

            string modeTag = FormatModeShort(item.EmulationMode);
            RectangleF pillRect = new RectangleF(card.Right - 46f, card.Y + 35f, 36f, 18f);
            Color pillBg = string.Equals(modeTag, "PS5") ? UiTheme.BgControl : UiTheme.AccentBlue;
            using (SolidBrush pBr = new SolidBrush(pillBg))
            using (SolidBrush pTxt = new SolidBrush(UiTheme.TextPrimary))
            using (StringFormat sfPill = new StringFormat())
            {
                UiGfx.FillRoundedRect(g, pBr, pillRect, 5f);
                sfPill.Alignment = StringAlignment.Center;
                sfPill.LineAlignment = StringAlignment.Center;
                g.DrawString(modeTag, _fontListPill, pTxt, pillRect, sfPill);
            }

            string sub;
            if (item.IsConnected)
            {
                string link = item.IsBluetooth ? "BT" : "USB";
                sub = string.Format("{0} · {1}", link, item.MacAddress);
            }
            else
            {
                sub = string.Format("Offline · {0}", item.MacAddress);
            }

            using (SolidBrush bSub = new SolidBrush(UiTheme.TextSecondary))
            using (StringFormat sfSub = new StringFormat())
            {
                sfSub.Trimming = StringTrimming.EllipsisCharacter;
                sfSub.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(sub, _fontListSub, bSub, new RectangleF(card.X + 26f, card.Y + 36f, card.Width - 76f, 18f), sfSub);
            }
        }

        private void OnPaintBatteryBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(UiTheme.BgSurface);

            // Cuerpo estilo pila con borne derecho para que nunca parezca un TextBox vacio
            RectangleF bodyRect = new RectangleF(0.5f, 1f, _pnlBatteryBar.Width - 8.5f, _pnlBatteryBar.Height - 2.5f);
            RectangleF capRect = new RectangleF(bodyRect.Right + 1f, bodyRect.Y + 6f, 4.5f, bodyRect.Height - 12f);

            using (SolidBrush bg = new SolidBrush(UiTheme.BgInput))
            using (Pen border = new Pen(UiTheme.BorderStrong, 1f))
            using (SolidBrush capBr = new SolidBrush(UiTheme.BorderStrong))
            {
                UiGfx.FillRoundedRect(g, bg, bodyRect, 6f);
                UiGfx.DrawRoundedRect(g, border, bodyRect, 6f);
                UiGfx.FillRoundedRect(g, capBr, capRect, 2f);
            }

            ActiveController ac = _manager.GetActive(_selectedMac);
            if (ac == null)
            {
                DrawBatteryPlaceholder(g, bodyRect, "Sin señal");
                return;
            }
            DualSenseTelemetry t = ac.GetTelemetrySnapshot();
            if (t.BatteryPercent < 0)
            {
                DrawBatteryPlaceholder(g, bodyRect, "Esperando...");
                return;
            }

            float fillW = (float)Math.Round((bodyRect.Width - 4f) * (t.BatteryPercent / 100.0));
            Color fillColor = t.BatteryPercent >= 55 ? UiTheme.AccentGreen : (t.BatteryPercent >= 25 ? UiTheme.AccentAmber : UiTheme.AccentRed);
            if (t.ChargingState == 1) fillColor = UiTheme.AccentBlue;

            if (fillW > 2f)
            {
                using (SolidBrush br = new SolidBrush(fillColor))
                {
                    UiGfx.FillRoundedRect(g, br, new RectangleF(bodyRect.X + 2f, bodyRect.Y + 2f, fillW, bodyRect.Height - 4f), 4f);
                }
            }
        }

        private static void DrawBatteryPlaceholder(Graphics g, RectangleF bodyRect, string txt)
        {
            using (Font f = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(UiTheme.TextMuted))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(txt, f, b, bodyRect, sf);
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

            int offsetX = Math.Max(0, (_pnlLiveCanvas.Width - 610) / 2);

            DrawStickCircle(g, new Point(offsetX + 86, 94), 56, t.LeftX, t.LeftY, "Stick L");
            DrawStickCircle(g, new Point(offsetX + 236, 94), 56, t.RightX, t.RightY, "Stick R");

            DrawTriggerBar(g, new Rectangle(offsetX + 324, 26, 22, 134), t.L2, "L2");
            DrawTriggerBar(g, new Rectangle(offsetX + 362, 26, 22, 134), t.R2, "R2");

            RectangleF tpRect = new RectangleF(offsetX + 414, 26, 178, 118);
            using (SolidBrush tpBg = new SolidBrush(UiTheme.BgControl))
            using (Pen tpBorder = new Pen(UiTheme.BorderHairline))
            {
                UiGfx.FillRoundedRect(g, tpBg, tpRect, 9f);
                UiGfx.DrawRoundedRect(g, tpBorder, tpRect, 9f);
            }
            using (Font f = new Font("Segoe UI", 8.2f))
            using (SolidBrush b = new SolidBrush(UiTheme.TextSecondary))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.DrawString("Touchpad", f, b, new RectangleF(tpRect.X, tpRect.Bottom + 7, tpRect.Width, 18f), sf);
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
            using (Pen cross = new Pen(Color.FromArgb(72, 90, 124)))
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
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.DrawString(string.Format("{0} ({1},{2})", label, xVal, yVal), f, b,
                    new RectangleF(center.X - 70f, center.Y + radius + 8f, 140f, 18f), sf);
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
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.DrawString(label, f, b, new RectangleF(rect.X - 8f, rect.Bottom + 6f, rect.Width + 16f, 18f), sf);
            }
        }
    }
}
