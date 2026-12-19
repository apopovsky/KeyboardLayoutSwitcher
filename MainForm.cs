using System.Drawing;
using System.Windows.Forms;

namespace KeyboardLayoutSwitcher;

internal sealed class MainForm : Form
{
    private readonly TableLayoutPanel _root = new();
    private readonly TableLayoutPanel _header = new();
    private readonly StatusBadgeControl _monitoringStatusBadge = new();
    private readonly FlowLayoutPanel _headerActions = new();
    private readonly RefreshIconButton _refreshButton = new();
    private readonly ThemeToggleButton _themeToggleButton = new();
    private readonly FluentActionButton _toggleMonitoringButton = new();

    private readonly RoundedCardPanel _detectCard = new();
    private readonly TableLayoutPanel _detectLayout = new();
    private readonly DeviceIconBox _detectIcon = new() { IsDetectIcon = true };
    private readonly DetectWatermarkBox _detectWatermark = new();
    private readonly TableLayoutPanel _detectTextPanel = new();
    private readonly Label _detectTitleLabel = new();
    private readonly Label _detectStatusLabel = new();
    private readonly Panel _pendingDevicePanel = new();
    private readonly FluentComboBox _pendingLayoutCombo = new();

    private readonly TableLayoutPanel _configuredSection = new();
    private readonly Label _configuredTitleLabel = new();
    private readonly FluentScrollPanel _configuredListContainer = new();

    private readonly FlowLayoutPanel _footer = new();
    private readonly FluentToggleSwitch _startWithWindowsSwitch = new();
    private readonly FluentToggleSwitch _startMinimizedSwitch = new();

    private readonly ToolTip _toolTip = new();
    private readonly ContextMenuStrip _themeContextMenu = new();
    private readonly ToolStripMenuItem _themePopupSystemItem = new();
    private readonly ToolStripMenuItem _themePopupLightItem = new();
    private readonly ToolStripMenuItem _themePopupDarkItem = new();

    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _trayMenu = new();
    private readonly ToolStripMenuItem _trayPlayItem = new(Localization.Get("trayActivate"));
    private readonly ToolStripMenuItem _trayPauseItem = new(Localization.Get("trayPause"));
    private readonly ToolStripMenuItem _trayThemeMenu = new(Localization.Get("themeMenu"));
    private readonly ToolStripMenuItem _trayThemeSystemItem = new(Localization.Get("themeSystem"));
    private readonly ToolStripMenuItem _trayThemeLightItem = new(Localization.Get("themeLight"));
    private readonly ToolStripMenuItem _trayThemeDarkItem = new(Localization.Get("themeDark"));
    private readonly ToolStripMenuItem _trayStartupItem = new(Localization.Get("startup"));
    private readonly ToolStripMenuItem _trayStartMinimizedItem = new(Localization.Get("startMinimized"));
    private readonly Icon _applicationIcon;
    private readonly AppConfig _config;

    private ThemePalette _palette = ThemePalette.Light;
    private IReadOnlyList<KeyboardDevice> _devices = Array.Empty<KeyboardDevice>();
    private Dictionary<IntPtr, KeyboardDevice> _devicesByHandle = new();
    private Dictionary<string, KeyboardDevice> _devicesByPath = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<KeyboardLayoutInfo> _layouts = Array.Empty<KeyboardLayoutInfo>();
    private readonly Dictionary<string, ConfiguredRowControls> _rowControlsByPath = new(StringComparer.OrdinalIgnoreCase);

    private KeyboardDevice? _pendingNewDevice;
    private string? _lastDetectedDevicePath;
    private bool _suppressComboEvents;
    private bool _uiDirty;
    private bool _exitRequested;
    private bool _startupVisibilityApplied;
    private bool _userResizedWindow;
    private bool _adjustingWindowSize;
    private readonly IMessageFilter _wheelFilter;

    private sealed record ConfiguredRowControls(
        RoundedCardPanel Card,
        TableLayoutPanel InnerTable,
        DeviceIconBox IconBox,
        FlowLayoutPanel TopLine,
        Label NameLabel,
        InlinePillBadge StatusBadge,
        FluentComboBox LayoutCombo,
        FlowLayoutPanel ActionsPanel,
        CircularIconButton RenameButton);

    private sealed class LayoutChoice(KeyboardLayoutInfo? layout, string displayText)
    {
        public KeyboardLayoutInfo? Layout { get; } = layout;
        public override string ToString() => displayText;
    }

    public MainForm()
    {
        Text = "Keyboard Layout Switcher";
        AutoScaleMode = AutoScaleMode.Dpi;
        Width = 760;
        Height = 590;
        MinimumSize = new Size(640, 380);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        DoubleBuffered = true;

        _wheelFilter = new ListWheelMessageFilter(this, _configuredListContainer);
        Application.AddMessageFilter(_wheelFilter);

        _applicationIcon = LoadApplicationIcon();
        Icon = _applicationIcon;
        _config = ConfigStore.Load();
        _palette = ThemePalette.Resolve(_config.Theme);
        _notifyIcon = CreateNotifyIcon();

        BuildThemeContextMenu();
        BuildUi();

        _startWithWindowsSwitch.Checked = StartupManager.IsEnabled(Application.ExecutablePath);
        _startWithWindowsSwitch.CheckedChanged += StartWithWindowsSwitchChanged;
        _startMinimizedSwitch.Checked = _config.StartMinimized;
        _trayStartMinimizedItem.Checked = _config.StartMinimized;
        _startMinimizedSwitch.CheckedChanged += (_, _) => SetStartMinimized(_startMinimizedSwitch.Checked);

        ApplyTheme();
        RefreshMonitoringUi();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.ApplyWindowTitleBarTheme(Handle, _palette.IsDark, _palette.TitleBarBack, _palette.TitleBarText);
        NativeMethods.ApplyControlScrollBarTheme(_configuredListContainer.Handle, _palette.IsDark);
    }

    protected override void SetVisibleCore(bool value)
    {
        if (value && !_startupVisibilityApplied)
        {
            _startupVisibilityApplied = true;
            // Raw Input needs a window handle even when starting hidden in the tray.
            CreateHandle();
            InitializeInputMonitoring();
            value = !_config.StartMinimized;
        }

        base.SetVisibleCore(value);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        UpdateDetectLabelWrapWidth();
        _configuredListContainer.RefreshLayout();
        AdjustWindowHeightForContent();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (IsHandleCreated)
        {
            UpdateDetectLabelWrapWidth();
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && _uiDirty)
        {
            _uiDirty = false;
            RebuildConfiguredList();
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_INPUT)
        {
            var keyboardEvent = NativeMethods.ReadKeyboardEvent(m.LParam);
            if (keyboardEvent is { IsKeyDown: true })
            {
                HandleKeyDown(keyboardEvent.Value.DeviceHandle);
            }
        }
        else if (m.Msg == NativeMethods.WM_INPUT_DEVICE_CHANGE)
        {
            BeginInvoke(RefreshDevices);
        }
        else if (NativeMethods.WM_SHOWME != 0 && m.Msg == NativeMethods.WM_SHOWME)
        {
            ShowWindowFromTray();
        }
        else if (m.Msg == NativeMethods.WM_SETTINGCHANGE && _config.Theme == ThemeMode.System)
        {
            BeginInvoke(SyncSystemThemeIfNeeded);
        }

        base.WndProc(ref m);
    }

    protected override void OnResizeEnd(EventArgs e)
    {
        base.OnResizeEnd(e);
        if (!_adjustingWindowSize)
        {
            _userResizedWindow = true;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_exitRequested)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        Application.RemoveMessageFilter(_wheelFilter);
        _toolTip.Dispose();
        _themeContextMenu.Dispose();
        _trayMenu.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _applicationIcon.Dispose();
        base.OnFormClosing(e);
    }

    private void BuildThemeContextMenu()
    {
        _themePopupSystemItem.Text = Localization.Get("themeSystem");
        _themePopupLightItem.Text = Localization.Get("themeLight");
        _themePopupDarkItem.Text = Localization.Get("themeDark");

        _themePopupSystemItem.Click += (_, _) => SetThemeMode(ThemeMode.System);
        _themePopupLightItem.Click += (_, _) => SetThemeMode(ThemeMode.Light);
        _themePopupDarkItem.Click += (_, _) => SetThemeMode(ThemeMode.Dark);

        _themeContextMenu.Items.AddRange(new ToolStripItem[]
        {
            _themePopupSystemItem,
            _themePopupLightItem,
            _themePopupDarkItem
        });
    }

    private void BuildUi()
    {
        _root.Dock = DockStyle.Fill;
        _root.Padding = new Padding(22, 16, 22, 16);
        _root.ColumnCount = 1;
        _root.RowCount = 4;
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Header bar
        _header.Dock = DockStyle.Top;
        _header.AutoSize = true;
        _header.ColumnCount = 2;
        _header.RowCount = 1;
        _header.Margin = new Padding(0, 0, 0, 14);
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _monitoringStatusBadge.Anchor = AnchorStyles.Left;
        _monitoringStatusBadge.Margin = new Padding(0, 1, 0, 0);

        _headerActions.AutoSize = true;
        _headerActions.FlowDirection = FlowDirection.LeftToRight;
        _headerActions.WrapContents = false;
        _headerActions.Margin = new Padding(0);

        _refreshButton.Margin = new Padding(0, 0, 8, 0);
        _refreshButton.Click += (_, _) => RefreshAll();
        _toolTip.SetToolTip(_refreshButton, Localization.Get("refreshTooltip"));

        _themeToggleButton.Margin = new Padding(0, 0, 8, 0);
        _themeToggleButton.Click += (_, _) => CycleThemeMode();
        _themeToggleButton.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                _themeContextMenu.Show(_themeToggleButton, new Point(0, _themeToggleButton.Height + 4));
            }
        };

        _toggleMonitoringButton.Margin = new Padding(0);
        _toggleMonitoringButton.Click += (_, _) => SetMonitoringEnabled(!_config.IsMonitoringEnabled);

        _headerActions.Controls.Add(_refreshButton);
        _headerActions.Controls.Add(_themeToggleButton);
        _headerActions.Controls.Add(_toggleMonitoringButton);

        _header.Controls.Add(_monitoringStatusBadge, 0, 0);
        _header.Controls.Add(_headerActions, 1, 0);

        // 2. Detection card
        _detectCard.Dock = DockStyle.Top;
        _detectCard.AutoSize = true;
        _detectCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _detectCard.Padding = new Padding(16, 14, 16, 14);
        _detectCard.Margin = new Padding(0, 0, 0, 16);
        _detectCard.CornerRadius = 10f;

        _detectLayout.Dock = DockStyle.Top;
        _detectLayout.AutoSize = true;
        _detectLayout.ColumnCount = 3;
        _detectLayout.RowCount = 1;
        _detectLayout.Margin = new Padding(0);
        _detectLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _detectLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _detectLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _detectIcon.Size = new Size(LogicalToDeviceUnits(34), LogicalToDeviceUnits(34));
        _detectIcon.Anchor = AnchorStyles.Left;
        _detectIcon.Margin = new Padding(2, 2, 14, 0);

        _detectWatermark.Size = new Size(LogicalToDeviceUnits(74), LogicalToDeviceUnits(50));
        _detectWatermark.Anchor = AnchorStyles.Right;
        _detectWatermark.Margin = new Padding(12, 0, 2, 0);

        _detectTextPanel.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _detectTextPanel.AutoSize = true;
        _detectTextPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _detectTextPanel.ColumnCount = 1;
        _detectTextPanel.RowCount = 3;
        _detectTextPanel.Margin = new Padding(0);
        _detectTextPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _detectTitleLabel.Text = Localization.Get("detectTitle");
        _detectTitleLabel.Font = new Font(Font.FontFamily, 10f, FontStyle.Bold);
        _detectTitleLabel.AutoSize = true;
        _detectTitleLabel.Margin = new Padding(0, 0, 0, 3);

        _detectStatusLabel.Text = Localization.Get("detectPrompt");
        _detectStatusLabel.AutoSize = true;
        _detectStatusLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _detectStatusLabel.Margin = new Padding(0, 1, 0, 0);

        _pendingDevicePanel.Dock = DockStyle.Top;
        _pendingDevicePanel.AutoSize = true;
        _pendingDevicePanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pendingDevicePanel.Visible = false;
        _pendingDevicePanel.Padding = new Padding(0, 10, 0, 0);

        _pendingLayoutCombo.Dock = DockStyle.Top;
        _pendingLayoutCombo.SelectedIndexChanged += PendingLayoutComboSelectedIndexChanged;
        _pendingDevicePanel.Controls.Add(_pendingLayoutCombo);

        _detectTextPanel.Controls.Add(_detectTitleLabel, 0, 0);
        _detectTextPanel.Controls.Add(_detectStatusLabel, 0, 1);
        _detectTextPanel.Controls.Add(_pendingDevicePanel, 0, 2);

        _detectLayout.Controls.Add(_detectIcon, 0, 0);
        _detectLayout.Controls.Add(_detectTextPanel, 1, 0);
        _detectLayout.Controls.Add(_detectWatermark, 2, 0);
        _detectCard.Controls.Add(_detectLayout);

        // 3. Configured keyboards section
        _configuredSection.Dock = DockStyle.Fill;
        _configuredSection.ColumnCount = 1;
        _configuredSection.RowCount = 2;
        _configuredSection.Margin = new Padding(0, 0, 0, 12);
        _configuredSection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _configuredSection.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _configuredSection.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _configuredTitleLabel.Text = Localization.Get("configuredKeyboards");
        _configuredTitleLabel.Font = new Font(Font.FontFamily, 10f, FontStyle.Bold);
        _configuredTitleLabel.AutoSize = true;
        _configuredTitleLabel.Margin = new Padding(2, 0, 0, 10);

        _configuredListContainer.Dock = DockStyle.Fill;

        _configuredSection.Controls.Add(_configuredTitleLabel, 0, 0);
        _configuredSection.Controls.Add(_configuredListContainer, 0, 1);

        // 4. Footer bar
        _footer.Dock = DockStyle.Fill;
        _footer.AutoSize = true;
        _footer.FlowDirection = FlowDirection.LeftToRight;
        _footer.WrapContents = true;
        _footer.Margin = new Padding(0, 4, 0, 0);

        _startWithWindowsSwitch.Text = Localization.Get("startup");
        _startWithWindowsSwitch.Margin = new Padding(2, 2, 24, 0);
        _startMinimizedSwitch.Text = Localization.Get("startMinimized");
        _startMinimizedSwitch.Margin = new Padding(0, 2, 0, 0);

        _footer.Controls.Add(_startWithWindowsSwitch);
        _footer.Controls.Add(_startMinimizedSwitch);

        _root.Controls.Add(_header, 0, 0);
        _root.Controls.Add(_detectCard, 0, 1);
        _root.Controls.Add(_configuredSection, 0, 2);
        _root.Controls.Add(_footer, 0, 3);

        Controls.Add(_root);
    }

    private void CycleThemeMode()
    {
        var next = _config.Theme switch
        {
            ThemeMode.System => ThemeMode.Light,
            ThemeMode.Light => ThemeMode.Dark,
            _ => ThemeMode.System
        };
        SetThemeMode(next);
    }

    private void SetThemeMode(ThemeMode mode)
    {
        if (_config.Theme == mode)
        {
            return;
        }

        _config.Theme = mode;
        ConfigStore.Save(_config);
        ApplyTheme();
    }

    private void SyncSystemThemeIfNeeded()
    {
        if (_config.Theme != ThemeMode.System)
        {
            return;
        }

        var resolved = ThemePalette.Resolve(ThemeMode.System);
        if (resolved.IsDark != _palette.IsDark)
        {
            ApplyTheme();
        }
    }

    private void ApplyTheme()
    {
        _palette = ThemePalette.Resolve(_config.Theme);

        if (IsHandleCreated)
        {
            NativeMethods.ApplyWindowTitleBarTheme(Handle, _palette.IsDark, _palette.TitleBarBack, _palette.TitleBarText);
            NativeMethods.ApplyControlScrollBarTheme(_configuredListContainer.Handle, _palette.IsDark);
        }

        SuspendLayout();

        BackColor = _palette.WindowBack;
        ForeColor = _palette.TextPrimary;
        _root.BackColor = _palette.WindowBack;
        _header.BackColor = _palette.WindowBack;
        _headerActions.BackColor = _palette.WindowBack;
        _configuredSection.BackColor = _palette.WindowBack;
        _configuredListContainer.ApplyTheme(_palette);
        _footer.BackColor = _palette.WindowBack;

        // Detect card
        _detectCard.FillColor = _palette.DetectCardBack;
        _detectCard.BorderColor = _palette.DetectCardBorder;
        _detectCard.DashedBorder = _palette.DetectCardDashed;
        _detectCard.BackColor = _palette.DetectCardBack;
        _detectLayout.BackColor = _palette.DetectCardBack;
        _detectTextPanel.BackColor = _palette.DetectCardBack;
        _pendingDevicePanel.BackColor = _palette.DetectCardBack;

        _detectIcon.Visible = !_palette.DetectIconOnRight;
        _detectIcon.BackColor = _palette.DetectCardBack;
        _detectIcon.ApplyTheme(_palette);

        _detectWatermark.Visible = _palette.DetectIconOnRight;
        _detectWatermark.ApplyTheme(_palette);

        _detectTitleLabel.ForeColor = _palette.TextPrimary;
        _detectTitleLabel.BackColor = _palette.DetectCardBack;
        _detectStatusLabel.BackColor = _palette.DetectCardBack;
        RefreshDetectStatusColor();
        _pendingLayoutCombo.ApplyTheme(_palette);
        _detectCard.Invalidate();

        // Section & footer
        _configuredTitleLabel.ForeColor = _palette.TextPrimary;
        _startWithWindowsSwitch.ApplyTheme(_palette);
        _startMinimizedSwitch.ApplyTheme(_palette);

        // Theme toggle & refresh buttons
        _refreshButton.ApplyTheme(_palette);
        _themeToggleButton.UpdateState(_config.Theme, _palette);
        var themeLabel = _config.Theme switch
        {
            ThemeMode.Light => Localization.Get("themeLight"),
            ThemeMode.Dark => Localization.Get("themeDark"),
            _ => Localization.Get("themeSystem")
        };
        _toolTip.SetToolTip(_themeToggleButton, Localization.Format("themeTooltip", themeLabel));

        // Sync checkmarks in both menus
        _themePopupSystemItem.Checked = _config.Theme == ThemeMode.System;
        _themePopupLightItem.Checked = _config.Theme == ThemeMode.Light;
        _themePopupDarkItem.Checked = _config.Theme == ThemeMode.Dark;
        _trayThemeSystemItem.Checked = _config.Theme == ThemeMode.System;
        _trayThemeLightItem.Checked = _config.Theme == ThemeMode.Light;
        _trayThemeDarkItem.Checked = _config.Theme == ThemeMode.Dark;

        var menuRenderer = new ThemedMenuRenderer(_palette);
        _themeContextMenu.Renderer = menuRenderer;
        _trayMenu.Renderer = menuRenderer;

        RefreshMonitoringUi();

        // Update existing configured rows or empty label
        if (_rowControlsByPath.Count > 0)
        {
            foreach (Control child in _configuredListContainer.Content.Controls)
            {
                if (child is Panel spacer && child is not RoundedCardPanel)
                {
                    spacer.BackColor = _palette.WindowBack;
                }
            }

            foreach (var (devicePath, controls) in _rowControlsByPath)
            {
                var isConnected = _devicesByPath.ContainsKey(devicePath);
                controls.NameLabel.ForeColor = isConnected ? _palette.TextPrimary : _palette.TextMuted;
                controls.IconBox.ApplyTheme(_palette);
                controls.LayoutCombo.ApplyTheme(_palette);
                controls.RenameButton.ApplyTheme(_palette);
            }

            UpdateRowActiveHighlights();
        }
        else
        {
            foreach (Control child in _configuredListContainer.Content.Controls)
            {
                if (child is Label emptyLabel)
                {
                    emptyLabel.ForeColor = _palette.TextMuted;
                    emptyLabel.BackColor = _palette.WindowBack;
                }
            }
        }

        _configuredListContainer.RefreshLayout();

        ResumeLayout(true);
        UpdateDetectLabelWrapWidth();
        Invalidate(true);
    }

    private void UpdateDetectLabelWrapWidth()
    {
        var iconSpace = _detectIcon.Visible
            ? _detectIcon.Width + _detectIcon.Margin.Horizontal
            : _detectWatermark.Visible
                ? _detectWatermark.Width + _detectWatermark.Margin.Horizontal
                : 0;
        var available = ClientSize.Width
            - _root.Padding.Horizontal
            - _detectCard.Padding.Horizontal
            - iconSpace
            - LogicalToDeviceUnits(12);

        if (available > 120)
        {
            _detectStatusLabel.MaximumSize = new Size(available, 0);
        }
    }

    private void RefreshAll()
    {
        try
        {
            _layouts = NativeMethods.EnumerateInstalledLayouts();
            PopulatePendingLayoutCombo();
            RefreshDevices();
        }
        catch
        {
            // Ignore transient enumeration errors on manual refresh.
        }
    }

    private void RefreshDetectStatusColor()
    {
        if (_pendingNewDevice is not null)
        {
            _detectStatusLabel.ForeColor = _palette.AccentBlue;
        }
        else if (_lastDetectedDevicePath is not null && _config.Mappings.ContainsKey(_lastDetectedDevicePath))
        {
            _detectStatusLabel.ForeColor = _palette.BadgeConnectedText;
        }
        else
        {
            _detectStatusLabel.ForeColor = _palette.TextSecondary;
        }
    }

    private void InitializeInputMonitoring()
    {
        try
        {
            NativeMethods.RegisterKeyboardInput(Handle);
            _layouts = NativeMethods.EnumerateInstalledLayouts();
            PopulatePendingLayoutCombo();
            RefreshDevices();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, Localization.Get("startupErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshDevices()
    {
        try
        {
            _devices = NativeMethods.EnumerateKeyboards();
            _devicesByHandle = _devices.ToDictionary(d => d.Handle);
            _devicesByPath = _devices.ToDictionary(d => d.DevicePath, StringComparer.OrdinalIgnoreCase);

            var updatedNames = false;
            foreach (var (devicePath, mapping) in _config.Mappings)
            {
                if (_devicesByPath.TryGetValue(devicePath, out var connected) &&
                    !string.Equals(mapping.LastKnownName, connected.DisplayName, StringComparison.Ordinal))
                {
                    mapping.LastKnownName = connected.DisplayName;
                    updatedNames = true;
                }
            }

            if (updatedNames)
            {
                ConfigStore.Save(_config);
            }

            if (Visible)
            {
                RebuildConfiguredList();
            }
            else
            {
                _uiDirty = true;
            }
        }
        catch
        {
            // Device enumeration errors during hot-plug should not crash the tray utility.
        }
    }

    private void HandleKeyDown(IntPtr deviceHandle)
    {
        if (!_devicesByHandle.TryGetValue(deviceHandle, out var device))
        {
            return;
        }

        var isSameDevice = device.DevicePath.Equals(_lastDetectedDevicePath, StringComparison.OrdinalIgnoreCase);
        _lastDetectedDevicePath = device.DevicePath;

        if (_config.IsMonitoringEnabled && _config.Mappings.TryGetValue(device.DevicePath, out var mapping))
        {
            var layout = FindLayout(mapping.LayoutId);
            if (layout is not null)
            {
                NativeMethods.SwitchForegroundKeyboardLayoutIfNeeded(layout);
            }
        }

        // Never touch UI controls while minimized/hidden in the tray.
        if (Visible && WindowState != FormWindowState.Minimized && !isSameDevice)
        {
            UpdateDetectedKeyboardUi(device);
        }
    }

    private void UpdateDetectedKeyboardUi(KeyboardDevice device)
    {
        if (_config.Mappings.ContainsKey(device.DevicePath))
        {
            if (!_pendingLayoutCombo.DroppedDown)
            {
                _pendingNewDevice = null;
                _pendingDevicePanel.Visible = false;
                var displayName = ResolveMappingDisplayName(device.DevicePath, _config.Mappings[device.DevicePath], device);
                _detectStatusLabel.Text = Localization.Format("detectDetectedConfigured", displayName);
                _detectStatusLabel.ForeColor = _palette.BadgeConnectedText;
                AdjustWindowHeightForContent();
            }
        }
        else if (!_pendingLayoutCombo.DroppedDown)
        {
            _pendingNewDevice = device;
            _detectStatusLabel.Text = Localization.Format("detectDetectedNew", device.DisplayName);
            _detectStatusLabel.ForeColor = _palette.AccentBlue;
            _suppressComboEvents = true;
            if (_pendingLayoutCombo.Items.Count > 0)
            {
                _pendingLayoutCombo.SelectedIndex = 0;
            }
            _suppressComboEvents = false;
            _pendingDevicePanel.Visible = true;
            AdjustWindowHeightForContent();
        }

        UpdateRowActiveHighlights();
    }

    private void PopulatePendingLayoutCombo()
    {
        _suppressComboEvents = true;
        _pendingLayoutCombo.Items.Clear();
        _pendingLayoutCombo.Items.Add(new LayoutChoice(null, Localization.Get("chooseLayoutPlaceholder")));
        foreach (var layout in _layouts)
        {
            _pendingLayoutCombo.Items.Add(new LayoutChoice(layout, layout.DisplayName));
        }
        _pendingLayoutCombo.SelectedIndex = 0;
        _suppressComboEvents = false;
    }

    private void PendingLayoutComboSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_suppressComboEvents || _pendingNewDevice is null)
        {
            return;
        }

        if (_pendingLayoutCombo.SelectedItem is not LayoutChoice { Layout: { } layout })
        {
            return;
        }

        var device = _pendingNewDevice;
        _config.Mappings[device.DevicePath] = new DeviceMapping
        {
            LayoutId = layout.Id,
            LastKnownName = device.DisplayName
        };
        ConfigStore.Save(_config);

        _pendingNewDevice = null;
        _pendingDevicePanel.Visible = false;
        _detectStatusLabel.Text = Localization.Format("detectDetectedConfigured", device.DisplayName);
        _detectStatusLabel.ForeColor = _palette.BadgeConnectedText;

        RebuildConfiguredList();
    }

    private void RebuildConfiguredList()
    {
        var listContent = _configuredListContainer.Content;
        listContent.SuspendLayout();
        listContent.Controls.Clear();
        _rowControlsByPath.Clear();

        var orderedEntries = _config.Mappings
            .Where(entry => _devicesByPath.ContainsKey(entry.Key))
            .OrderBy(entry => ResolveMappingDisplayName(entry.Key, entry.Value, _devicesByPath.GetValueOrDefault(entry.Key)), StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        if (orderedEntries.Count == 0)
        {
            var emptyLabel = new Label
            {
                Text = Localization.Get("emptyState"),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = _palette.TextMuted,
                BackColor = _palette.WindowBack
            };
            listContent.Controls.Add(emptyLabel);
            listContent.ResumeLayout();
            _configuredListContainer.RefreshLayout(resetScroll: true);
            AdjustWindowHeightForContent();
            return;
        }

        // DockStyle.Top stacks controls in reverse insertion order.
        for (var i = orderedEntries.Count - 1; i >= 0; i--)
        {
            if (i < orderedEntries.Count - 1)
            {
                listContent.Controls.Add(new Panel
                {
                    Dock = DockStyle.Top,
                    Height = LogicalToDeviceUnits(10),
                    BackColor = _palette.WindowBack
                });
            }

            var (devicePath, mapping) = orderedEntries[i];
            var rowCard = CreateConfiguredRow(devicePath, mapping);
            listContent.Controls.Add(rowCard);
        }

        listContent.ResumeLayout(true);
        UpdateRowActiveHighlights();
        _configuredListContainer.RefreshLayout();
        AdjustWindowHeightForContent();
    }

    private void AdjustWindowHeightForContent()
    {
        if (_userResizedWindow || WindowState != FormWindowState.Normal || !IsHandleCreated)
        {
            return;
        }

        var listContentHeight = _rowControlsByPath.Count == 0
            ? LogicalToDeviceUnits(96)
            : _configuredListContainer.ContentHeight + LogicalToDeviceUnits(4);

        var chromeHeight =
            _root.Padding.Vertical +
            _header.Height + _header.Margin.Vertical +
            _detectCard.Height + _detectCard.Margin.Vertical +
            _configuredTitleLabel.Height + _configuredTitleLabel.Margin.Vertical +
            _configuredSection.Margin.Vertical +
            _footer.Height + _footer.Margin.Vertical;

        var workingArea = Screen.FromControl(this).WorkingArea;
        var maxWindowHeight = Math.Min(LogicalToDeviceUnits(740), (int)(workingArea.Height * 0.82));
        var nonClientHeight = Height - ClientSize.Height;
        var desiredWindowHeight = Math.Clamp(
            chromeHeight + listContentHeight + nonClientHeight,
            MinimumSize.Height,
            Math.Max(MinimumSize.Height, maxWindowHeight));

        if (Math.Abs(Height - desiredWindowHeight) <= 2)
        {
            return;
        }

        _adjustingWindowSize = true;
        try
        {
            Height = desiredWindowHeight;
        }
        finally
        {
            _adjustingWindowSize = false;
        }

        _configuredListContainer.RefreshLayout();
    }

    private Control CreateConfiguredRow(string devicePath, DeviceMapping mapping)
    {
        var connectedDevice = _devicesByPath.GetValueOrDefault(devicePath);
        var displayName = ResolveMappingDisplayName(devicePath, mapping, connectedDevice);
        var kind = connectedDevice?.Kind ?? NativeMethods.InferKeyboardKind(devicePath);

        var card = new RoundedCardPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            CornerRadius = 10f,
            FillColor = _palette.CardBack,
            BorderColor = _palette.CardBorder,
            BackColor = _palette.CardBack,
            Padding = new Padding(16, 11, 14, 12),
            Margin = new Padding(0)
        };

        var inner = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = _palette.CardBack,
            Margin = new Padding(0)
        };
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var iconBox = new DeviceIconBox
        {
            Kind = kind,
            Size = new Size(LogicalToDeviceUnits(34), LogicalToDeviceUnits(34)),
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 0, 14, 0),
            BackColor = _palette.CardBack
        };
        iconBox.ApplyTheme(_palette);

        var topLine = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Dock = DockStyle.Fill,
            BackColor = _palette.CardBack,
            Margin = new Padding(0, 0, 10, 6)
        };

        var nameLabel = new Label
        {
            Text = displayName,
            Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
            AutoSize = true,
            ForeColor = connectedDevice is not null ? _palette.TextPrimary : _palette.TextMuted,
            Margin = new Padding(0, 2, 10, 0)
        };

        var statusBadge = new InlinePillBadge
        {
            Margin = new Padding(0, 1, 0, 0)
        };

        var detailTooltip = connectedDevice?.Detail ?? devicePath;
        _toolTip.SetToolTip(nameLabel, detailTooltip);
        _toolTip.SetToolTip(statusBadge, detailTooltip);

        topLine.Controls.Add(nameLabel);
        topLine.Controls.Add(statusBadge);

        var layoutCombo = new FluentComboBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 14, 0)
        };
        layoutCombo.ApplyTheme(_palette);

        var mappedLayout = FindLayout(mapping.LayoutId);
        var selectedIndex = -1;
        for (var i = 0; i < _layouts.Count; i++)
        {
            var layout = _layouts[i];
            layoutCombo.Items.Add(new LayoutChoice(layout, layout.DisplayName));
            if (mappedLayout is not null && layout.Id.Equals(mappedLayout.Id, StringComparison.OrdinalIgnoreCase))
            {
                selectedIndex = i;
            }
        }

        if (selectedIndex < 0)
        {
            layoutCombo.Items.Insert(0, new LayoutChoice(null, Localization.Format("layoutMissingOption", mapping.LayoutId)));
            selectedIndex = 0;
        }

        layoutCombo.SelectedIndex = selectedIndex;
        layoutCombo.SelectedIndexChanged += (_, _) =>
        {
            if (layoutCombo.SelectedItem is LayoutChoice { Layout: { } chosenLayout } &&
                _config.Mappings.TryGetValue(devicePath, out var currentMapping) &&
                !currentMapping.LayoutId.Equals(chosenLayout.Id, StringComparison.OrdinalIgnoreCase))
            {
                currentMapping.LayoutId = chosenLayout.Id;
                ConfigStore.Save(_config);
            }
        };

        var actionsPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Anchor = AnchorStyles.None,
            BackColor = _palette.CardBack,
            Margin = new Padding(4, 0, 0, 0)
        };

        var renameButton = new CircularIconButton(CircularIconKind.Edit) { Margin = new Padding(0) };
        renameButton.ApplyTheme(_palette);
        _toolTip.SetToolTip(renameButton, Localization.Get("renameTooltip"));
        renameButton.Click += (_, _) => RenameMapping(devicePath);

        actionsPanel.Controls.Add(renameButton);

        inner.Controls.Add(iconBox, 0, 0);
        inner.SetRowSpan(iconBox, 2);
        inner.Controls.Add(topLine, 1, 0);
        inner.Controls.Add(layoutCombo, 1, 1);
        inner.Controls.Add(actionsPanel, 2, 0);
        inner.SetRowSpan(actionsPanel, 2);

        card.Controls.Add(inner);

        _rowControlsByPath[devicePath] = new ConfiguredRowControls(
            card, inner, iconBox, topLine, nameLabel, statusBadge, layoutCombo, actionsPanel, renameButton);
        return card;
    }

    private void UpdateRowActiveHighlights()
    {
        foreach (var (devicePath, controls) in _rowControlsByPath)
        {
            var isConnected = _devicesByPath.ContainsKey(devicePath);
            var isTyping = isConnected && devicePath.Equals(_lastDetectedDevicePath, StringComparison.OrdinalIgnoreCase);

            var cardBack = isTyping ? _palette.ActiveRowBack : _palette.CardBack;
            var cardBorder = isTyping ? _palette.ActiveRowBorder : _palette.CardBorder;

            controls.Card.FillColor = cardBack;
            controls.Card.BorderColor = cardBorder;
            controls.Card.BackColor = cardBack;
            controls.InnerTable.BackColor = cardBack;
            controls.IconBox.BackColor = cardBack;
            controls.TopLine.BackColor = cardBack;
            controls.ActionsPanel.BackColor = cardBack;

            if (isTyping)
            {
                controls.StatusBadge.UpdateBadge(Localization.Get("typingNow"), BadgeTone.Typing, _palette);
            }
            else if (isConnected)
            {
                controls.StatusBadge.UpdateBadge(Localization.Get("connected"), BadgeTone.Connected, _palette);
            }
            else
            {
                controls.StatusBadge.UpdateBadge(Localization.Get("disconnected"), BadgeTone.Disconnected, _palette);
            }

            controls.Card.Invalidate(true);
        }
    }

    private void RenameMapping(string devicePath)
    {
        if (!_config.Mappings.TryGetValue(devicePath, out var mapping))
        {
            return;
        }

        var connected = _devicesByPath.GetValueOrDefault(devicePath);
        var currentText = mapping.CustomName ?? connected?.DisplayName ?? mapping.LastKnownName ?? "";
        var updatedName = ShowRenameDialog(currentText);
        if (updatedName is null)
        {
            return;
        }

        var trimmed = updatedName.Trim();
        mapping.CustomName = string.IsNullOrEmpty(trimmed) ? null : trimmed;
        ConfigStore.Save(_config);
        RebuildConfiguredList();
    }

    private string? ShowRenameDialog(string initialValue)
    {
        using var dialog = new Form
        {
            Text = Localization.Get("renamePromptTitle"),
            Width = 430,
            Height = 180,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            Font = Font,
            BackColor = _palette.WindowBack,
            ForeColor = _palette.TextPrimary
        };
        dialog.HandleCreated += (_, _) =>
            NativeMethods.ApplyWindowTitleBarTheme(dialog.Handle, _palette.IsDark, _palette.TitleBarBack, _palette.TitleBarText);

        var label = new Label
        {
            Text = Localization.Get("renamePromptMessage"),
            Left = 18,
            Top = 14,
            Width = 378,
            Height = 36,
            ForeColor = _palette.TextSecondary,
            BackColor = _palette.WindowBack
        };
        var textBox = new TextBox
        {
            Text = initialValue,
            Left = 18,
            Top = 56,
            Width = 378,
            BackColor = _palette.InputBack,
            ForeColor = _palette.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle
        };

        var okButton = new FluentActionButton
        {
            Left = 216,
            Top = 96,
            Font = Font
        };
        okButton.Configure(Localization.Get("ok"), showPauseIcon: false, _palette, showIcon: false);
        okButton.Click += (_, _) =>
        {
            dialog.DialogResult = DialogResult.OK;
            dialog.Close();
        };

        var cancelButton = new FluentActionButton
        {
            Left = 310,
            Top = 96,
            Font = Font
        };
        cancelButton.Configure(Localization.Get("cancel"), showPauseIcon: false, _palette, showIcon: false);
        cancelButton.Click += (_, _) =>
        {
            dialog.DialogResult = DialogResult.Cancel;
            dialog.Close();
        };

        dialog.KeyPreview = true;
        dialog.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                dialog.DialogResult = DialogResult.Cancel;
                dialog.Close();
            }
        };

        dialog.Controls.AddRange(new Control[] { label, textBox, okButton, cancelButton });
        return dialog.ShowDialog(this) == DialogResult.OK ? textBox.Text : null;
    }

    private string ResolveMappingDisplayName(string devicePath, DeviceMapping mapping, KeyboardDevice? connectedDevice)
    {
        if (!string.IsNullOrWhiteSpace(mapping.CustomName))
        {
            return mapping.CustomName;
        }

        if (connectedDevice is not null)
        {
            return connectedDevice.DisplayName;
        }

        if (!string.IsNullOrWhiteSpace(mapping.LastKnownName))
        {
            return mapping.LastKnownName;
        }

        return NativeMethods.FormatFallbackDeviceName(devicePath);
    }

    private KeyboardLayoutInfo? FindLayout(string id)
    {
        return _layouts.FirstOrDefault(layout => layout.Id.Equals(id, StringComparison.OrdinalIgnoreCase) ||
                                                 layout.ActiveHklId.Equals(id, StringComparison.OrdinalIgnoreCase));
    }

    private NotifyIcon CreateNotifyIcon()
    {
        _trayPlayItem.Click += (_, _) => SetMonitoringEnabled(true);
        _trayPauseItem.Click += (_, _) => SetMonitoringEnabled(false);
        _trayThemeSystemItem.Click += (_, _) => SetThemeMode(ThemeMode.System);
        _trayThemeLightItem.Click += (_, _) => SetThemeMode(ThemeMode.Light);
        _trayThemeDarkItem.Click += (_, _) => SetThemeMode(ThemeMode.Dark);
        _trayThemeMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            _trayThemeSystemItem,
            _trayThemeLightItem,
            _trayThemeDarkItem
        });

        _trayStartupItem.Click += (_, _) => SetStartWithWindows(!_trayStartupItem.Checked);
        _trayStartMinimizedItem.Click += (_, _) => SetStartMinimized(!_trayStartMinimizedItem.Checked);

        _trayMenu.Items.Add(_trayPlayItem);
        _trayMenu.Items.Add(_trayPauseItem);
        _trayMenu.Items.Add(_trayThemeMenu);
        _trayMenu.Items.Add(_trayStartupItem);
        _trayMenu.Items.Add(_trayStartMinimizedItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(Localization.Get("show"), null, (_, _) => ShowWindowFromTray());
        _trayMenu.Items.Add(Localization.Get("exit"), null, (_, _) => { _exitRequested = true; Application.Exit(); });

        var icon = new NotifyIcon
        {
            Icon = _applicationIcon,
            Text = "Keyboard Layout Switcher",
            Visible = true,
            ContextMenuStrip = _trayMenu
        };
        icon.DoubleClick += (_, _) => ShowWindowFromTray();
        return icon;
    }

    private void ShowWindowFromTray()
    {
        if (!Visible)
        {
            Show();
        }

        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Activate();
    }

    private void SetStartMinimized(bool enabled)
    {
        if (_config.StartMinimized == enabled)
        {
            return;
        }

        _config.StartMinimized = enabled;
        ConfigStore.Save(_config);
        _startMinimizedSwitch.Checked = enabled;
        _trayStartMinimizedItem.Checked = enabled;
    }

    private void SetStartWithWindows(bool enabled)
    {
        try
        {
            StartupManager.SetEnabled(enabled, Application.ExecutablePath);
            _startWithWindowsSwitch.Checked = enabled;
            _trayStartupItem.Checked = enabled;
        }
        catch (Exception exception)
        {
            _startWithWindowsSwitch.CheckedChanged -= StartWithWindowsSwitchChanged;
            _startWithWindowsSwitch.Checked = !enabled;
            _startWithWindowsSwitch.CheckedChanged += StartWithWindowsSwitchChanged;
            MessageBox.Show(this, exception.Message, Localization.Get("startupChangeErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StartWithWindowsSwitchChanged(object? sender, EventArgs e)
    {
        SetStartWithWindows(_startWithWindowsSwitch.Checked);
    }

    private void SetMonitoringEnabled(bool enabled)
    {
        if (_config.IsMonitoringEnabled == enabled)
        {
            return;
        }

        _config.IsMonitoringEnabled = enabled;
        ConfigStore.Save(_config);
        RefreshMonitoringUi();
    }

    private void RefreshMonitoringUi()
    {
        var enabled = _config.IsMonitoringEnabled;
        _monitoringStatusBadge.UpdateState(
            enabled,
            enabled ? Localization.Get("active") : Localization.Get("paused"),
            _palette);
        _toggleMonitoringButton.Configure(
            enabled ? Localization.Get("pause") : Localization.Get("activate"),
            showPauseIcon: enabled,
            _palette);

        _trayPlayItem.Enabled = !enabled;
        _trayPauseItem.Enabled = enabled;
        _trayPlayItem.Checked = enabled;
        _trayPauseItem.Checked = !enabled;
        _trayStartupItem.Checked = StartupManager.IsEnabled(Application.ExecutablePath);
        _notifyIcon.Text = enabled ? Localization.Get("trayActive") : Localization.Get("trayPaused");
    }

    private static Icon LoadApplicationIcon()
    {
        // Icon(string) expects an .ico file, while the application icon is embedded in the executable.
        return Icon.ExtractAssociatedIcon(Application.ExecutablePath) is { } icon
            ? (Icon)icon.Clone()
            : SystemIcons.Application;
    }

    private sealed class ListWheelMessageFilter(MainForm owner, FluentScrollPanel scrollPanel) : IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL || !owner.Visible || !scrollPanel.Visible)
            {
                return false;
            }

            // Do not hijack mouse wheel while a layout dropdown popup is open.
            if (owner._pendingLayoutCombo.DroppedDown ||
                owner._rowControlsByPath.Values.Any(row => row.LayoutCombo.DroppedDown))
            {
                return false;
            }

            var screenPoint = Cursor.Position;
            var clientPoint = scrollPanel.PointToClient(screenPoint);
            if (!scrollPanel.ClientRectangle.Contains(clientPoint))
            {
                return false;
            }

            var delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            var step = (int)Math.Ceiling(48f * (scrollPanel.DeviceDpi / 96f));
            scrollPanel.ScrollBy(delta > 0 ? -step : step);
            return true;
        }
    }
}
