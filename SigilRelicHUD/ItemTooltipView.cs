using Blish_HUD;
using Blish_HUD.Common.UI.Views;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Microsoft.Xna.Framework;
using System;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Tooltip view that mimics the in-game item tooltip: the item name is drawn in the color the
    /// game uses for the item's rarity, followed by the slot line and the effect text.
    /// </summary>
    internal sealed class ItemTooltipView : View, ITooltipView
    {
        private const int MAX_WIDTH      = 500;
        private const int SLOT_SPACING   = 2;
        private const int EFFECT_SPACING = 8;

        private static readonly Color SlotColor   = new Color(160, 160, 160);
        private static readonly Color EffectColor = new Color(125, 190, 255);

        private readonly object _sync = new object();

        private Container _tooltipContainer;
        private Label _titleLabel;
        private Label _slotLabel;
        private Label _effectLabel;

        private string _title = string.Empty;
        private Color _titleColor = Color.White;
        private string _slot = string.Empty;
        private string _effect = string.Empty;

        public void SetContent(string title, Color titleColor, string slotLine, string effect) {
            lock (_sync) {
                _title      = title ?? string.Empty;
                _titleColor = titleColor;
                _slot       = slotLine ?? string.Empty;
                _effect     = effect ?? string.Empty;

                UpdateControls();
            }
        }

        /// <summary>
        /// Returns the color the game uses for item names of the given rarity.
        /// </summary>
        public static Color GetRarityColor(string rarity) {
            switch ((rarity ?? string.Empty).ToLowerInvariant()) {
                case "junk":       return new Color(0x82, 0x82, 0x82);
                case "basic":      return new Color(0xFF, 0xFF, 0xFF);
                case "fine":       return new Color(0x62, 0xA4, 0xDA);
                case "masterwork": return new Color(0x1A, 0x93, 0x06);
                case "rare":       return new Color(0xFC, 0xD0, 0x0B);
                case "exotic":     return new Color(0xFF, 0xA4, 0x05);
                case "ascended":   return new Color(0xFB, 0x3E, 0x8D);
                case "legendary":  return new Color(0x97, 0x4E, 0xFF);
                default:           return Color.White;
            }
        }

        protected override void Build(Container buildPanel) {
            lock (_sync) {
                _tooltipContainer = buildPanel;

                _titleLabel  = CreateLabel(buildPanel, _titleColor);
                _titleLabel.Font = GameService.Content.DefaultFont16;
                _slotLabel   = CreateLabel(buildPanel, SlotColor);
                _effectLabel = CreateLabel(buildPanel, EffectColor);

                UpdateControls();
            }
        }

        private static Label CreateLabel(Container parent, Color color) {
            return new Label {
                ShowShadow     = true,
                AutoSizeWidth  = true,
                AutoSizeHeight = true,
                TextColor      = color,
                Parent         = parent
            };
        }

        private void UpdateControls() {
            if (_titleLabel == null) return;

            SetLabelText(_titleLabel, _title);
            _titleLabel.TextColor = _titleColor;
            _titleLabel.Location  = Point.Zero;

            int bottom = _titleLabel.Bottom;

            if (_slot.Length > 0) {
                SetLabelText(_slotLabel, _slot);
                _slotLabel.Location = new Point(0, bottom + SLOT_SPACING);
                _slotLabel.Visible  = true;
                bottom              = _slotLabel.Bottom;
            } else {
                _slotLabel.Visible = false;
            }

            if (_effect.Length > 0) {
                SetLabelText(_effectLabel, _effect);
                _effectLabel.Location = new Point(0, bottom + EFFECT_SPACING);
                _effectLabel.Visible  = true;
            } else {
                _effectLabel.Visible = false;
            }

            _tooltipContainer?.Invalidate();
        }

        private static void SetLabelText(Label label, string value) {
            // Same wrapping behavior as Blish HUD's BasicTooltipView.
            label.WrapText      = false;
            label.AutoSizeWidth = true;
            label.Text          = value;

            if (label.Width > MAX_WIDTH) {
                label.AutoSizeWidth = false;
                label.WrapText      = true;
                label.Width         = MAX_WIDTH;
            }
        }

        protected override void Unload() {
            lock (_sync) {
                _titleLabel       = null;
                _slotLabel        = null;
                _effectLabel      = null;
                _tooltipContainer = null;
            }
        }
    }
}
