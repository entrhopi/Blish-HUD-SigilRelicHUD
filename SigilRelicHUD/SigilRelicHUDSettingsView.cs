using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Input;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework;
using System;
using System.Globalization;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Module settings view shown in Blish HUD's module settings panel with the overlay visibility
    /// toggles, tooltip toggle and the X/Y offset controls.
    /// </summary>
    internal sealed class SigilRelicHUDSettingsView : View
    {
        public const int MinOffset = -400;
        public const int MaxOffset = 400;

        private const int CONTENT_PADDING    = 10;
        private const int ROW_HEIGHT         = 32;
        private const int CONTROL_HEIGHT     = 27;
        private const int ROW_SPACING        = 6;
        private const int LABEL_WIDTH        = 170;
        private const int TEXTBOX_WIDTH      = 70;
        private const int UNIT_WIDTH         = 22;
        private const int SLIDER_MIN_WIDTH   = 80;
        private const int RESET_BUTTON_WIDTH = 200;
        private const int RESET_BUTTON_HEIGHT = 30;
        private const int CHECKBOX_HEIGHT    = 24;

        private readonly EquipmentService _service;
        private readonly SettingEntry<bool> _showOverlay;
        private readonly SettingEntry<bool> _showRelic;
        private readonly SettingEntry<bool> _showWeaponSet2;
        private readonly SettingEntry<bool> _showAquatic;
        private readonly SettingEntry<bool> _showTooltips;
        private readonly SettingEntry<int> _offsetX;
        private readonly SettingEntry<int> _offsetY;

        private readonly object _refreshLock = new object();

        private FlowPanel _root;
        private Label _hintLabel;
        private Label _statusLabel;
        private Checkbox _showOverlayCheckbox;
        private Checkbox _showRelicCheckbox;
        private Checkbox _showWeaponSet2Checkbox;
        private Checkbox _showAquaticCheckbox;
        private Checkbox _showTooltipsCheckbox;
        private OffsetRow _xRow;
        private OffsetRow _yRow;
        private StandardButton _resetButton;

        private bool _syncing;
        private bool _refreshQueued;
        private bool _unloaded;

        public SigilRelicHUDSettingsView(
            EquipmentService service,
            SettingEntry<bool> showOverlay,
            SettingEntry<bool> showRelic,
            SettingEntry<bool> showWeaponSet2,
            SettingEntry<bool> showAquatic,
            SettingEntry<bool> showTooltips,
            SettingEntry<int> offsetX,
            SettingEntry<int> offsetY)
        {
            _service        = service ?? throw new ArgumentNullException(nameof(service));
            _showOverlay    = showOverlay ?? throw new ArgumentNullException(nameof(showOverlay));
            _showRelic      = showRelic ?? throw new ArgumentNullException(nameof(showRelic));
            _showWeaponSet2 = showWeaponSet2 ?? throw new ArgumentNullException(nameof(showWeaponSet2));
            _showAquatic    = showAquatic ?? throw new ArgumentNullException(nameof(showAquatic));
            _showTooltips   = showTooltips ?? throw new ArgumentNullException(nameof(showTooltips));
            _offsetX        = offsetX ?? throw new ArgumentNullException(nameof(offsetX));
            _offsetY        = offsetY ?? throw new ArgumentNullException(nameof(offsetY));
        }

        protected override void Build(Container buildPanel) {
            _unloaded = false;

            _root = new FlowPanel {
                Location            = Point.Zero,
                Size                = buildPanel.Size,
                FlowDirection       = ControlFlowDirection.SingleTopToBottom,
                ControlPadding      = new Vector2(0, ROW_SPACING),
                OuterControlPadding = new Vector2(CONTENT_PADDING, 12),
                WidthSizingMode     = SizingMode.Fill,
                HeightSizingMode    = SizingMode.AutoSize,
                Parent              = buildPanel
            };

            int contentWidth = Math.Max(1, buildPanel.Width - (CONTENT_PADDING * 2) - 2);

            _hintLabel = new Label {
                Text           = SigilRelicHUDStrings.SettingsHint,
                Width          = contentWidth,
                TextColor      = Color.LightGray,
                WrapText       = true,
                AutoSizeWidth  = false,
                AutoSizeHeight = true,
                Parent         = _root
            };

            _statusLabel = new Label {
                Text           = BuildStatusText(),
                Width          = contentWidth,
                TextColor      = GetStatusColor(),
                WrapText       = true,
                AutoSizeWidth  = false,
                AutoSizeHeight = true,
                Parent         = _root
            };

            _showOverlayCheckbox = MakeCheckbox(SigilRelicHUDStrings.ShowOverlayLabel, SigilRelicHUDStrings.ShowOverlayDescription, _showOverlay, contentWidth);
            _showRelicCheckbox = MakeCheckbox(SigilRelicHUDStrings.ShowRelicLabel, SigilRelicHUDStrings.ShowRelicDescription, _showRelic, contentWidth);
            _showWeaponSet2Checkbox = MakeCheckbox(SigilRelicHUDStrings.ShowWeaponSet2Label, SigilRelicHUDStrings.ShowWeaponSet2Description, _showWeaponSet2, contentWidth);
            _showAquaticCheckbox = MakeCheckbox(SigilRelicHUDStrings.ShowAquaticLabel, SigilRelicHUDStrings.ShowAquaticDescription, _showAquatic, contentWidth);
            _showTooltipsCheckbox = MakeCheckbox(SigilRelicHUDStrings.ShowTooltipsLabel, SigilRelicHUDStrings.ShowTooltipsDescription, _showTooltips, contentWidth);

            _xRow = MakeOffsetRow(SigilRelicHUDStrings.OffsetXLabel, SigilRelicHUDStrings.OffsetXDescription, _offsetX, contentWidth);
            _yRow = MakeOffsetRow(SigilRelicHUDStrings.OffsetYLabel, SigilRelicHUDStrings.OffsetYDescription, _offsetY, contentWidth);

            _resetButton = new StandardButton {
                Text             = SigilRelicHUDStrings.ResetOffsetButton,
                Width            = RESET_BUTTON_WIDTH,
                Height           = RESET_BUTTON_HEIGHT,
                BasicTooltipText = SigilRelicHUDStrings.ResetOffsetTooltip,
                Parent           = _root
            };

            _resetButton.Click += OnResetButtonClick;

            _showOverlay.SettingChanged    += OnSettingChanged;
            _showRelic.SettingChanged      += OnSettingChanged;
            _showWeaponSet2.SettingChanged += OnSettingChanged;
            _showAquatic.SettingChanged    += OnSettingChanged;
            _showTooltips.SettingChanged   += OnSettingChanged;
            _offsetX.SettingChanged        += OnOffsetSettingChanged;
            _offsetY.SettingChanged        += OnOffsetSettingChanged;

            _service.Changed                   += OnServiceChanged;
            GameService.Overlay.UserLocaleChanged += OnUserLocaleChanged;

            SyncControls();
        }

        private Checkbox MakeCheckbox(string label, string description, SettingEntry<bool> setting, int width) {
            var checkbox = new Checkbox {
                Text             = label,
                Checked          = setting.Value,
                Size             = new Point(width, CHECKBOX_HEIGHT),
                BasicTooltipText = description,
                Parent           = _root
            };

            checkbox.CheckedChanged += (sender, e) => {
                if (_syncing) return;
                setting.Value = e.Checked;
            };

            return checkbox;
        }

        private OffsetRow MakeOffsetRow(string label, string description, SettingEntry<int> setting, int rowWidth) {
            var row = new Panel {
                Size   = new Point(rowWidth, ROW_HEIGHT),
                Parent = _root
            };

            int controlTop = (ROW_HEIGHT - CONTROL_HEIGHT) / 2;

            new Label {
                Text              = label,
                Location          = new Point(0, controlTop),
                Size              = new Point(LABEL_WIDTH, CONTROL_HEIGHT),
                VerticalAlignment = VerticalAlignment.Middle,
                BasicTooltipText = description,
                Parent            = row
            };

            int fixedWidth  = LABEL_WIDTH + TEXTBOX_WIDTH + UNIT_WIDTH + (ROW_SPACING * 3);
            int sliderWidth = Math.Max(SLIDER_MIN_WIDTH, rowWidth - fixedWidth);
            int sliderLeft  = LABEL_WIDTH + ROW_SPACING;
            int boxLeft     = sliderLeft + sliderWidth + ROW_SPACING;
            int unitLeft    = boxLeft + TEXTBOX_WIDTH + ROW_SPACING;

            var data = new OffsetRow {
                Row      = row,
                Setting  = setting,
                Label    = label,
                Description = description
            };

            data.Bar = new TrackBar {
                MinValue         = MinOffset,
                MaxValue         = MaxOffset,
                Location         = new Point(sliderLeft, (ROW_HEIGHT - 16) / 2),
                Size             = new Point(sliderWidth, 16),
                BasicTooltipText = description,
                Parent           = row
            };

            data.Box = new TextBox {
                Location         = new Point(boxLeft, controlTop),
                Size             = new Point(TEXTBOX_WIDTH, CONTROL_HEIGHT),
                BasicTooltipText = description,
                Parent           = row
            };

            new Label {
                Text              = "px",
                Location          = new Point(unitLeft, controlTop),
                Size              = new Point(UNIT_WIDTH, CONTROL_HEIGHT),
                VerticalAlignment = VerticalAlignment.Middle,
                Parent            = row
            };

            data.Bar.ValueChanged += (sender, e) => {
                if (_syncing) return;

                setting.Value = MathHelper.Clamp((int)Math.Round(e.Value), MinOffset, MaxOffset);
                SyncOffsetRows();
            };

            EventHandler<EventArgs> commit = (sender, e) => CommitOffsetText(data);
            data.Box.EnterPressed    += commit;
            data.Box.InputFocusChanged += (sender, e) => {
                if (!e.Value) CommitOffsetText(data);
            };

            return data;
        }

        private void CommitOffsetText(OffsetRow row) {
            if (_syncing) return;

            int value;

            if (!int.TryParse((row.Box.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) {
                value = row.Setting.Value;
            }

            value = MathHelper.Clamp(value, MinOffset, MaxOffset);
            row.Setting.Value = value;

            // Also snaps invalid or out-of-range text back to a valid number.
            SyncOffsetRows();
        }

        private void OnResetButtonClick(object sender, MouseEventArgs e) {
            _offsetX.Value = 0;
            _offsetY.Value = 0;
            SyncOffsetRows();
        }

        private void OnSettingChanged(object sender, ValueChangedEventArgs<bool> e) {
            QueueRefresh();
        }

        private void OnOffsetSettingChanged(object sender, ValueChangedEventArgs<int> e) {
            QueueRefresh();
        }

        private void OnServiceChanged(object sender, EventArgs e) {
            QueueRefresh();
        }

        private void OnUserLocaleChanged(object sender, ValueEventArgs<CultureInfo> e) {
            QueueRefresh();
        }

        private void QueueRefresh() {
            if (_unloaded) return;

            lock (_refreshLock) {
                if (_refreshQueued) return;
                _refreshQueued = true;
            }

            GameService.Overlay.QueueMainThreadUpdate(_ => {
                lock (_refreshLock) {
                    _refreshQueued = false;
                }

                if (!_unloaded) {
                    RefreshView();
                }
            });
        }

        private void RefreshView() {
            if (_root == null) return;

            int contentWidth = Math.Max(1, _root.Width - (CONTENT_PADDING * 2));

            _hintLabel.Text  = SigilRelicHUDStrings.SettingsHint;
            _hintLabel.Width = contentWidth;

            _statusLabel.Text      = BuildStatusText();
            _statusLabel.TextColor = GetStatusColor();
            _statusLabel.Width     = contentWidth;

            _showOverlayCheckbox.Text             = SigilRelicHUDStrings.ShowOverlayLabel;
            _showOverlayCheckbox.BasicTooltipText = SigilRelicHUDStrings.ShowOverlayDescription;
            _showRelicCheckbox.Text               = SigilRelicHUDStrings.ShowRelicLabel;
            _showRelicCheckbox.BasicTooltipText   = SigilRelicHUDStrings.ShowRelicDescription;
            _showWeaponSet2Checkbox.Text             = SigilRelicHUDStrings.ShowWeaponSet2Label;
            _showWeaponSet2Checkbox.BasicTooltipText = SigilRelicHUDStrings.ShowWeaponSet2Description;
            _showAquaticCheckbox.Text             = SigilRelicHUDStrings.ShowAquaticLabel;
            _showAquaticCheckbox.BasicTooltipText = SigilRelicHUDStrings.ShowAquaticDescription;
            _showTooltipsCheckbox.Text             = SigilRelicHUDStrings.ShowTooltipsLabel;
            _showTooltipsCheckbox.BasicTooltipText = SigilRelicHUDStrings.ShowTooltipsDescription;

            UpdateOffsetRowTexts(_xRow, SigilRelicHUDStrings.OffsetXLabel, SigilRelicHUDStrings.OffsetXDescription);
            UpdateOffsetRowTexts(_yRow, SigilRelicHUDStrings.OffsetYLabel, SigilRelicHUDStrings.OffsetYDescription);

            _resetButton.Text             = SigilRelicHUDStrings.ResetOffsetButton;
            _resetButton.BasicTooltipText = SigilRelicHUDStrings.ResetOffsetTooltip;

            SyncControls();
        }

        private static void UpdateOffsetRowTexts(OffsetRow row, string label, string description) {
            if (row == null) return;

            row.Label             = label;
            row.Description       = description;
            row.Bar.BasicTooltipText = description;
            row.Box.BasicTooltipText = description;

            foreach (Control child in row.Row.Children) {
                var labelControl = child as Label;

                if (labelControl != null && labelControl.Text != "px") {
                    labelControl.Text             = label;
                    labelControl.BasicTooltipText = description;
                }
            }
        }

        private void SyncControls() {
            if (_root == null) return;

            _syncing = true;

            try {
                _showOverlayCheckbox.Checked    = _showOverlay.Value;
                _showRelicCheckbox.Checked      = _showRelic.Value;
                _showWeaponSet2Checkbox.Checked = _showWeaponSet2.Value;
                _showAquaticCheckbox.Checked    = _showAquatic.Value;
                _showTooltipsCheckbox.Checked   = _showTooltips.Value;

                SyncOffsetRows();
            } finally {
                _syncing = false;
            }
        }

        private void SyncOffsetRows() {
            _syncing = true;

            try {
                SyncOffsetRow(_xRow);
                SyncOffsetRow(_yRow);
            } finally {
                _syncing = false;
            }
        }

        private static void SyncOffsetRow(OffsetRow row) {
            if (row == null) return;

            int value = MathHelper.Clamp(row.Setting.Value, MinOffset, MaxOffset);

            row.Bar.MinValue = MinOffset;
            row.Bar.MaxValue = MaxOffset;
            row.Bar.Value    = value;
            row.Box.Text     = value.ToString(CultureInfo.InvariantCulture);
        }

        private string BuildStatusText() {
            switch (_service.Status) {
                case EquipmentStatus.WaitingForCharacter:
                    return SigilRelicHUDStrings.StatusWaitingForCharacter;
                case EquipmentStatus.WaitingForApi:
                    return SigilRelicHUDStrings.StatusWaitingForApi;
                case EquipmentStatus.Loading:
                    return string.Format(SigilRelicHUDStrings.StatusLoading, _service.CharacterName);
                case EquipmentStatus.Loaded:
                    return string.Format(SigilRelicHUDStrings.StatusLoaded,
                                         _service.CharacterName,
                                         _service.LastUpdatedLocal.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
                case EquipmentStatus.Error:
                    return string.Format(SigilRelicHUDStrings.StatusError,
                                         _service.CharacterName,
                                         _service.ErrorMessage ?? string.Empty);
                default:
                    return string.Empty;
            }
        }

        private Color GetStatusColor() {
            switch (_service.Status) {
                case EquipmentStatus.Loaded:
                    return new Color(150, 220, 150);
                case EquipmentStatus.Error:
                case EquipmentStatus.WaitingForApi:
                    return Control.StandardColors.Yellow;
                default:
                    return Color.LightGray;
            }
        }

        protected override void Unload() {
            _unloaded = true;

            _showOverlay.SettingChanged    -= OnSettingChanged;
            _showRelic.SettingChanged      -= OnSettingChanged;
            _showWeaponSet2.SettingChanged -= OnSettingChanged;
            _showAquatic.SettingChanged    -= OnSettingChanged;
            _showTooltips.SettingChanged   -= OnSettingChanged;
            _offsetX.SettingChanged        -= OnOffsetSettingChanged;
            _offsetY.SettingChanged        -= OnOffsetSettingChanged;

            _service.Changed                   -= OnServiceChanged;
            GameService.Overlay.UserLocaleChanged -= OnUserLocaleChanged;

            if (_resetButton != null) {
                _resetButton.Click -= OnResetButtonClick;
                _resetButton = null;
            }

            _root?.Dispose();
            _root = null;

            _hintLabel = null;
            _statusLabel = null;
            _showOverlayCheckbox = null;
            _showRelicCheckbox = null;
            _showWeaponSet2Checkbox = null;
            _showAquaticCheckbox = null;
            _showTooltipsCheckbox = null;
            _xRow = null;
            _yRow = null;

            base.Unload();
        }

        private sealed class OffsetRow
        {
            public Panel Row;
            public TrackBar Bar;
            public TextBox Box;
            public SettingEntry<int> Setting;
            public string Label;
            public string Description;
        }
    }
}
