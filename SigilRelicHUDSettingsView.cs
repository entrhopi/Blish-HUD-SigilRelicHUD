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
    /// toggles, tooltip toggle, icon size, alignment and the offset controls.
    /// </summary>
    internal sealed class SigilRelicHUDSettingsView : View
    {
        private const int CONTENT_PADDING     = 10;
        private const int ROW_HEIGHT          = 32;
        private const int CONTROL_HEIGHT      = 27;
        private const int ROW_SPACING         = 6;
        private const int LABEL_WIDTH         = 170;
        private const int TEXTBOX_WIDTH       = 70;
        private const int UNIT_WIDTH          = 22;
        private const int SLIDER_MIN_WIDTH    = 80;
        private const int DROPDOWN_WIDTH      = 180;
        private const int RESET_BUTTON_WIDTH  = 200;
        private const int RESET_BUTTON_HEIGHT = 30;
        private const int CHECKBOX_HEIGHT     = 24;

        private static readonly OverlayIconSize[] IconSizeValues = {
            OverlayIconSize.Small,
            OverlayIconSize.Medium,
            OverlayIconSize.Large
        };

        private static readonly OverlayAlignment[] AlignmentValues = {
            OverlayAlignment.Left,
            OverlayAlignment.Center,
            OverlayAlignment.Right
        };

        private readonly EquipmentService _service;
        private readonly SettingEntry<bool> _showOverlay;
        private readonly SettingEntry<bool> _showRelic;
        private readonly SettingEntry<bool> _showWeaponSet2;
        private readonly SettingEntry<bool> _showAquatic;
        private readonly SettingEntry<bool> _showMissingSigils;
        private readonly SettingEntry<bool> _showTooltips;
        private readonly SettingEntry<OverlayIconSize> _iconSize;
        private readonly SettingEntry<OverlayAlignment> _alignment;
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
        private Checkbox _showMissingSigilsCheckbox;
        private Checkbox _showTooltipsCheckbox;
        private DropdownRow<OverlayIconSize> _iconSizeRow;
        private DropdownRow<OverlayAlignment> _alignmentRow;
        private SliderRow _xRow;
        private SliderRow _yRow;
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
            SettingEntry<bool> showMissingSigils,
            SettingEntry<bool> showTooltips,
            SettingEntry<OverlayIconSize> iconSize,
            SettingEntry<OverlayAlignment> alignment,
            SettingEntry<int> offsetX,
            SettingEntry<int> offsetY)
        {
            _service        = service ?? throw new ArgumentNullException(nameof(service));
            _showOverlay    = showOverlay ?? throw new ArgumentNullException(nameof(showOverlay));
            _showRelic      = showRelic ?? throw new ArgumentNullException(nameof(showRelic));
            _showWeaponSet2 = showWeaponSet2 ?? throw new ArgumentNullException(nameof(showWeaponSet2));
            _showAquatic       = showAquatic ?? throw new ArgumentNullException(nameof(showAquatic));
            _showMissingSigils = showMissingSigils ?? throw new ArgumentNullException(nameof(showMissingSigils));
            _showTooltips      = showTooltips ?? throw new ArgumentNullException(nameof(showTooltips));
            _iconSize       = iconSize ?? throw new ArgumentNullException(nameof(iconSize));
            _alignment      = alignment ?? throw new ArgumentNullException(nameof(alignment));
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
            _showMissingSigilsCheckbox = MakeCheckbox(SigilRelicHUDStrings.ShowMissingSigilsLabel, SigilRelicHUDStrings.ShowMissingSigilsDescription, _showMissingSigils, contentWidth);
            _showTooltipsCheckbox = MakeCheckbox(SigilRelicHUDStrings.ShowTooltipsLabel, SigilRelicHUDStrings.ShowTooltipsDescription, _showTooltips, contentWidth);

            _iconSizeRow = MakeDropdownRow(SigilRelicHUDStrings.IconSizeLabel,
                                           SigilRelicHUDStrings.IconSizeDescription,
                                           _iconSize,
                                           IconSizeValues,
                                           GetIconSizeLabel,
                                           contentWidth);

            _alignmentRow = MakeDropdownRow(SigilRelicHUDStrings.AlignmentLabel,
                                            SigilRelicHUDStrings.AlignmentDescription,
                                            _alignment,
                                            AlignmentValues,
                                            GetAlignmentLabel,
                                            contentWidth);

            _xRow = MakeSliderRow(SigilRelicHUDStrings.OffsetXLabel,
                                  SigilRelicHUDStrings.OffsetXDescription,
                                  _offsetX,
                                  () => GetOffsetLimits().MinX,
                                  () => GetOffsetLimits().MaxX,
                                  contentWidth);

            _yRow = MakeSliderRow(SigilRelicHUDStrings.OffsetYLabel,
                                  SigilRelicHUDStrings.OffsetYDescription,
                                  _offsetY,
                                  () => GetOffsetLimits().MinY,
                                  () => GetOffsetLimits().MaxY,
                                  contentWidth);

            _resetButton = new StandardButton {
                Text             = SigilRelicHUDStrings.ResetOffsetButton,
                Width            = RESET_BUTTON_WIDTH,
                Height           = RESET_BUTTON_HEIGHT,
                BasicTooltipText = SigilRelicHUDStrings.ResetOffsetTooltip,
                Parent           = _root
            };

            _resetButton.Click += OnResetButtonClick;

            _showOverlay.SettingChanged    += OnBoolSettingChanged;
            _showRelic.SettingChanged      += OnBoolSettingChanged;
            _showWeaponSet2.SettingChanged += OnBoolSettingChanged;
            _showAquatic.SettingChanged       += OnBoolSettingChanged;
            _showMissingSigils.SettingChanged += OnBoolSettingChanged;
            _showTooltips.SettingChanged      += OnBoolSettingChanged;
            _iconSize.SettingChanged       += OnIconSizeSettingChanged;
            _offsetX.SettingChanged        += OnIntSettingChanged;
            _offsetY.SettingChanged        += OnIntSettingChanged;
            _alignment.SettingChanged      += OnAlignmentSettingChanged;

            _service.Changed                      += OnServiceChanged;
            GameService.Overlay.UserLocaleChanged += OnUserLocaleChanged;
            GameService.Graphics.SpriteScreen.Resized += OnScreenResized;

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

        private SliderRow MakeSliderRow(string label, string description, SettingEntry<int> setting, Func<int> getMin, Func<int> getMax, int rowWidth) {
            var row = new Panel {
                Size   = new Point(rowWidth, ROW_HEIGHT),
                Parent = _root
            };

            int controlTop = (ROW_HEIGHT - CONTROL_HEIGHT) / 2;

            var labelControl = new Label {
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

            var data = new SliderRow {
                Row     = row,
                Setting = setting,
                GetMin  = getMin,
                GetMax  = getMax,
                Label   = labelControl
            };

            int initialMin = getMin();
            int initialMax = Math.Max(initialMin, getMax());

            data.Bar = new TrackBar {
                MinValue         = initialMin,
                MaxValue         = initialMax,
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

                int min = getMin();
                int max = Math.Max(min, getMax());

                setting.Value = MathHelper.Clamp((int)Math.Round(e.Value), min, max);
                SyncSliderRows();
            };

            EventHandler<EventArgs> commit = (sender, e) => CommitSliderText(data);
            data.Box.EnterPressed     += commit;
            data.Box.InputFocusChanged += (sender, e) => {
                if (!e.Value) CommitSliderText(data);
            };

            return data;
        }

        private DropdownRow<T> MakeDropdownRow<T>(string label, string description, SettingEntry<T> setting, T[] values, Func<T, string> labelSelector, int rowWidth) {
            var row = new Panel {
                Size   = new Point(rowWidth, ROW_HEIGHT),
                Parent = _root
            };

            var labelControl = new Label {
                Text              = label,
                Location          = new Point(0, (ROW_HEIGHT - CONTROL_HEIGHT) / 2),
                Size              = new Point(LABEL_WIDTH, CONTROL_HEIGHT),
                VerticalAlignment = VerticalAlignment.Middle,
                BasicTooltipText = description,
                Parent            = row
            };

            var dropdown = new Dropdown {
                Location         = new Point(LABEL_WIDTH + ROW_SPACING, 0),
                Size             = new Point(DROPDOWN_WIDTH, ROW_HEIGHT),
                BasicTooltipText = description,
                Parent           = row
            };

            foreach (T value in values) {
                dropdown.Items.Add(labelSelector(value));
            }

            var data = new DropdownRow<T> {
                Row           = row,
                Label         = labelControl,
                Dropdown      = dropdown,
                Setting       = setting,
                Values        = values,
                LabelSelector = labelSelector
            };

            dropdown.ValueChanged += (sender, e) => {
                if (_syncing) return;

                int index = dropdown.Items.IndexOf(dropdown.SelectedItem);

                if (index >= 0 && index < data.Values.Length) {
                    setting.Value = data.Values[index];
                }

                SyncDropdownRow(data);
            };

            return data;
        }

        private void CommitSliderText(SliderRow row) {
            if (_syncing) return;

            int value;

            if (!int.TryParse((row.Box.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) {
                value = row.Setting.Value;
            }

            int min = row.GetMin();
            int max = Math.Max(min, row.GetMax());

            value = MathHelper.Clamp(value, min, max);
            row.Setting.Value = value;

            // Also snaps invalid or out-of-range text back to a valid number.
            SyncSliderRows();
        }

        private OffsetLimits GetOffsetLimits() {
            Point screenSize = GameService.Graphics.SpriteScreen.Size;
            int iconSize = OverlayAnchor.GetIconSize(_iconSize.Value);
            Point overlaySize = OverlayMetrics.ComputeSize(_service.Equipment,
                                                           _service.GetItem,
                                                           _showRelic.Value,
                                                           _showWeaponSet2.Value,
                                                           _showAquatic.Value,
                                                           _showMissingSigils.Value,
                                                           iconSize);

            return OverlayAnchor.GetOffsetLimits(screenSize, overlaySize, _alignment.Value);
        }

        private void OnResetButtonClick(object sender, MouseEventArgs e) {
            _offsetX.Value = OverlayAnchor.DefaultOffsetX;
            _offsetY.Value = OverlayAnchor.DefaultOffsetY;
            SyncSliderRows();
        }

        private void OnBoolSettingChanged(object sender, ValueChangedEventArgs<bool> e) {
            QueueRefresh();
        }

        private void OnIntSettingChanged(object sender, ValueChangedEventArgs<int> e) {
            QueueRefresh();
        }

        private void OnIconSizeSettingChanged(object sender, ValueChangedEventArgs<OverlayIconSize> e) {
            QueueRefresh();
        }

        private void OnAlignmentSettingChanged(object sender, ValueChangedEventArgs<OverlayAlignment> e) {
            QueueRefresh();
        }

        private void OnServiceChanged(object sender, EventArgs e) {
            QueueRefresh();
        }

        private void OnUserLocaleChanged(object sender, ValueEventArgs<CultureInfo> e) {
            QueueRefresh();
        }

        private void OnScreenResized(object sender, EventArgs e) {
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

            _showOverlayCheckbox.Text                = SigilRelicHUDStrings.ShowOverlayLabel;
            _showOverlayCheckbox.BasicTooltipText    = SigilRelicHUDStrings.ShowOverlayDescription;
            _showRelicCheckbox.Text                  = SigilRelicHUDStrings.ShowRelicLabel;
            _showRelicCheckbox.BasicTooltipText      = SigilRelicHUDStrings.ShowRelicDescription;
            _showWeaponSet2Checkbox.Text             = SigilRelicHUDStrings.ShowWeaponSet2Label;
            _showWeaponSet2Checkbox.BasicTooltipText = SigilRelicHUDStrings.ShowWeaponSet2Description;
            _showAquaticCheckbox.Text                = SigilRelicHUDStrings.ShowAquaticLabel;
            _showAquaticCheckbox.BasicTooltipText    = SigilRelicHUDStrings.ShowAquaticDescription;
            _showMissingSigilsCheckbox.Text             = SigilRelicHUDStrings.ShowMissingSigilsLabel;
            _showMissingSigilsCheckbox.BasicTooltipText = SigilRelicHUDStrings.ShowMissingSigilsDescription;
            _showTooltipsCheckbox.Text               = SigilRelicHUDStrings.ShowTooltipsLabel;
            _showTooltipsCheckbox.BasicTooltipText   = SigilRelicHUDStrings.ShowTooltipsDescription;

            UpdateDropdownRowTexts(_iconSizeRow, SigilRelicHUDStrings.IconSizeLabel, SigilRelicHUDStrings.IconSizeDescription);
            UpdateDropdownRowTexts(_alignmentRow, SigilRelicHUDStrings.AlignmentLabel, SigilRelicHUDStrings.AlignmentDescription);
            UpdateSliderRowTexts(_xRow, SigilRelicHUDStrings.OffsetXLabel, SigilRelicHUDStrings.OffsetXDescription);
            UpdateSliderRowTexts(_yRow, SigilRelicHUDStrings.OffsetYLabel, SigilRelicHUDStrings.OffsetYDescription);

            _resetButton.Text             = SigilRelicHUDStrings.ResetOffsetButton;
            _resetButton.BasicTooltipText = SigilRelicHUDStrings.ResetOffsetTooltip;

            SyncControls();
        }

        private static void UpdateSliderRowTexts(SliderRow row, string label, string description) {
            if (row == null) return;

            row.Label.Text             = label;
            row.Label.BasicTooltipText = description;
            row.Bar.BasicTooltipText   = description;
            row.Box.BasicTooltipText   = description;
        }

        private void UpdateDropdownRowTexts<T>(DropdownRow<T> row, string label, string description) {
            if (row == null) return;

            row.Label.Text             = label;
            row.Label.BasicTooltipText = description;
            row.Dropdown.BasicTooltipText = description;

            bool wasSyncing = _syncing;
            _syncing = true;

            try {
                row.Dropdown.Items.Clear();

                foreach (T value in row.Values) {
                    row.Dropdown.Items.Add(row.LabelSelector(value));
                }

                row.Dropdown.SelectedItem = row.LabelSelector(row.Setting.Value);
            } finally {
                _syncing = wasSyncing;
            }
        }

        private void SyncControls() {
            if (_root == null) return;

            _syncing = true;

            try {
                _showOverlayCheckbox.Checked    = _showOverlay.Value;
                _showRelicCheckbox.Checked      = _showRelic.Value;
                _showWeaponSet2Checkbox.Checked = _showWeaponSet2.Value;
                _showAquaticCheckbox.Checked       = _showAquatic.Value;
                _showMissingSigilsCheckbox.Checked = _showMissingSigils.Value;
                _showTooltipsCheckbox.Checked      = _showTooltips.Value;

                SyncDropdownRow(_iconSizeRow);
                SyncDropdownRow(_alignmentRow);
                SyncSliderRow(_xRow);
                SyncSliderRow(_yRow);
            } finally {
                _syncing = false;
            }
        }

        private void SyncSliderRows() {
            bool wasSyncing = _syncing;
            _syncing = true;

            try {
                SyncSliderRow(_xRow);
                SyncSliderRow(_yRow);
            } finally {
                _syncing = wasSyncing;
            }
        }

        private static void SyncSliderRow(SliderRow row) {
            if (row == null) return;

            int min = row.GetMin();
            int max = Math.Max(min, row.GetMax());
            int value = MathHelper.Clamp(row.Setting.Value, min, max);

            row.Bar.MinValue = min;
            row.Bar.MaxValue = max;
            row.Bar.Value    = value;
            row.Box.Text     = value.ToString(CultureInfo.InvariantCulture);
        }

        private void SyncDropdownRow<T>(DropdownRow<T> row) {
            if (row == null) return;

            bool wasSyncing = _syncing;
            _syncing = true;

            try {
                int index = Array.IndexOf(row.Values, row.Setting.Value);

                row.Dropdown.SelectedItem = index >= 0
                                                ? row.LabelSelector(row.Setting.Value)
                                                : (row.Dropdown.Items.Count > 0 ? row.Dropdown.Items[0] : null);
            } finally {
                _syncing = wasSyncing;
            }
        }

        private static string GetIconSizeLabel(OverlayIconSize size) {
            switch (size) {
                case OverlayIconSize.Small: return SigilRelicHUDStrings.SizeSmall;
                case OverlayIconSize.Large: return SigilRelicHUDStrings.SizeLarge;
                default:                    return SigilRelicHUDStrings.SizeMedium;
            }
        }

        private static string GetAlignmentLabel(OverlayAlignment alignment) {
            switch (alignment) {
                case OverlayAlignment.Left:  return SigilRelicHUDStrings.AlignLeft;
                case OverlayAlignment.Right: return SigilRelicHUDStrings.AlignRight;
                default:                     return SigilRelicHUDStrings.AlignCenter;
            }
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

            _showOverlay.SettingChanged    -= OnBoolSettingChanged;
            _showRelic.SettingChanged      -= OnBoolSettingChanged;
            _showWeaponSet2.SettingChanged -= OnBoolSettingChanged;
            _showAquatic.SettingChanged       -= OnBoolSettingChanged;
            _showMissingSigils.SettingChanged -= OnBoolSettingChanged;
            _showTooltips.SettingChanged      -= OnBoolSettingChanged;
            _iconSize.SettingChanged       -= OnIconSizeSettingChanged;
            _offsetX.SettingChanged        -= OnIntSettingChanged;
            _offsetY.SettingChanged        -= OnIntSettingChanged;
            _alignment.SettingChanged      -= OnAlignmentSettingChanged;

            _service.Changed                      -= OnServiceChanged;
            GameService.Overlay.UserLocaleChanged -= OnUserLocaleChanged;
            GameService.Graphics.SpriteScreen.Resized -= OnScreenResized;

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
            _showMissingSigilsCheckbox = null;
            _showTooltipsCheckbox = null;
            _iconSizeRow = null;
            _alignmentRow = null;
            _xRow = null;
            _yRow = null;

            base.Unload();
        }

        private sealed class SliderRow
        {
            public Panel Row;
            public TrackBar Bar;
            public TextBox Box;
            public Label Label;
            public SettingEntry<int> Setting;
            public Func<int> GetMin;
            public Func<int> GetMax;
        }

        private sealed class DropdownRow<T>
        {
            public Panel Row;
            public Label Label;
            public Dropdown Dropdown;
            public SettingEntry<T> Setting;
            public T[] Values;
            public Func<T, string> LabelSelector;
        }
    }
}
