using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Control that draws the equipped sigils and relic as a grouped icon row next to the skill bar.
    /// </summary>
    internal sealed class SigilRelicOverlay : Control
    {
        private const int BorderSize        = 1;
        private const int BaseIconSize      = 32;
        private const int BaseIconSpacing   = 3;
        private const int BaseGroupSpacing  = 12;

        private static readonly Logger Logger = Logger.GetLogger<SigilRelicOverlay>();

        private readonly EquipmentService _service;
        private readonly SettingEntry<bool> _showOverlay;
        private readonly SettingEntry<bool> _showRelic;
        private readonly SettingEntry<bool> _showWeaponSet2;
        private readonly SettingEntry<bool> _showAquatic;
        private readonly SettingEntry<bool> _showTooltips;
        private readonly SettingEntry<OverlayIconSize> _iconSize;
        private readonly SettingEntry<OverlayAlignment> _alignment;
        private readonly SettingEntry<int> _offsetX;
        private readonly SettingEntry<int> _offsetY;

        private readonly List<OverlayIcon> _icons = new List<OverlayIcon>();
        private readonly Dictionary<string, AsyncTexture2D> _textures = new Dictionary<string, AsyncTexture2D>(StringComparer.Ordinal);

        private readonly ItemTooltipView _itemTooltipView;
        private readonly Tooltip _itemTooltip;

        private CharacterEquipment _layoutEquipment;
        private bool _layoutShowRelic;
        private bool _layoutShowWeaponSet2;
        private bool _layoutShowAquatic;
        private int _layoutIconSize;
        private int _hoveredIconIndex = -1;
        private bool _disposed;

        public SigilRelicOverlay(
            EquipmentService service,
            SettingEntry<bool> showOverlay,
            SettingEntry<bool> showRelic,
            SettingEntry<bool> showWeaponSet2,
            SettingEntry<bool> showAquatic,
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
            _showAquatic    = showAquatic ?? throw new ArgumentNullException(nameof(showAquatic));
            _showTooltips   = showTooltips ?? throw new ArgumentNullException(nameof(showTooltips));
            _iconSize       = iconSize ?? throw new ArgumentNullException(nameof(iconSize));
            _alignment      = alignment ?? throw new ArgumentNullException(nameof(alignment));
            _offsetX        = offsetX ?? throw new ArgumentNullException(nameof(offsetX));
            _offsetY        = offsetY ?? throw new ArgumentNullException(nameof(offsetY));

            _itemTooltipView = new ItemTooltipView();
            _itemTooltip     = new Tooltip(_itemTooltipView);
            this.Tooltip     = _itemTooltip;

            this.Visible = false;
        }

        /// <summary>
        /// Called every frame from the module update to keep the overlay positioned, visible and
        /// its tooltip up to date.
        /// </summary>
        public void Sync() {
            if (_disposed) return;

            bool shouldShow = _showOverlay.Value
                           && _service.Equipment != null
                           && !string.IsNullOrWhiteSpace(_service.CharacterName)
                           && GameService.GameIntegration.Gw2Instance.IsInGame
                           && !GameService.Gw2Mumble.UI.IsMapOpen;

            if (shouldShow) {
                RebuildLayoutIfNeeded();
            }

            if (!shouldShow || _icons.Count == 0) {
                _hoveredIconIndex = -1;
                this.Visible      = false;
                HideTooltip();
                return;
            }

            Point location = OverlayAnchor.GetLocation(
                GameService.Graphics.SpriteScreen.Size,
                this.Size,
                _alignment.Value,
                _offsetX.Value,
                _offsetY.Value);

            if (this.Location != location) {
                this.Location = location;
            }

            if (!this.Visible) {
                this.Visible = true;
            }

            UpdateHover();
        }

        private void UpdateHover() {
            int hoveredIndex = -1;

            if (_showTooltips.Value && this.MouseOver) {
                Point relativeMouse = this.RelativeMousePosition;

                for (int i = 0; i < _icons.Count; i++) {
                    if (_icons[i].Bounds.Contains(relativeMouse)) {
                        hoveredIndex = i;
                        break;
                    }
                }
            }

            if (hoveredIndex == _hoveredIconIndex) return;

            _hoveredIconIndex = hoveredIndex;

            if (hoveredIndex >= 0) {
                UpdateTooltipContent(_icons[hoveredIndex]);
            } else {
                HideTooltip();
            }
        }

        private void HideTooltip() {
            if (_itemTooltip != null && _itemTooltip.Visible) {
                _itemTooltip.Hide();
            }
        }

        private void RebuildLayoutIfNeeded() {
            CharacterEquipment equipment = _service.Equipment;
            int iconSize = OverlayAnchor.GetIconSize(_iconSize.Value);

            if (ReferenceEquals(equipment, _layoutEquipment)
             && _layoutShowRelic == _showRelic.Value
             && _layoutShowWeaponSet2 == _showWeaponSet2.Value
             && _layoutShowAquatic == _showAquatic.Value
             && _layoutIconSize == iconSize) {
                return;
            }

            _layoutEquipment      = equipment;
            _layoutShowRelic      = _showRelic.Value;
            _layoutShowWeaponSet2 = _showWeaponSet2.Value;
            _layoutShowAquatic    = _showAquatic.Value;
            _layoutIconSize       = iconSize;

            _icons.Clear();

            if (equipment != null) {
                AddGroupIcons(equipment.WeaponSet1Sigils, EquipmentGroupKind.WeaponSet1);

                if (_layoutShowWeaponSet2) {
                    AddGroupIcons(equipment.WeaponSet2Sigils, EquipmentGroupKind.WeaponSet2);
                }

                if (_layoutShowAquatic) {
                    AddGroupIcons(equipment.AquaticSigils, EquipmentGroupKind.Aquatic);
                }

                if (_layoutShowRelic && equipment.RelicItemId.HasValue) {
                    AddGroupIcons(new[] { equipment.RelicItemId.Value }, EquipmentGroupKind.Relic);
                }
            }

            int iconSpacing  = Math.Max(2, (int)Math.Round(iconSize * (double)BaseIconSpacing / BaseIconSize));
            int groupSpacing = Math.Max(8, (int)Math.Round(iconSize * (double)BaseGroupSpacing / BaseIconSize));

            int x = BorderSize;
            EquipmentGroupKind? previousGroup = null;

            foreach (OverlayIcon icon in _icons) {
                if (previousGroup.HasValue) {
                    x += previousGroup.Value == icon.Group ? iconSpacing : groupSpacing;
                }

                icon.Bounds = new Rectangle(x, BorderSize, iconSize, iconSize);
                x += iconSize;
                previousGroup = icon.Group;
            }

            this.Size = _icons.Count == 0
                            ? Point.Zero
                            : new Point(x + BorderSize, iconSize + (BorderSize * 2));

            // Retry textures that could not be resolved during the previous layout.
            List<string> missingTextures = null;

            foreach (KeyValuePair<string, AsyncTexture2D> texture in _textures) {
                if (texture.Value == null) {
                    if (missingTextures == null) missingTextures = new List<string>();
                    missingTextures.Add(texture.Key);
                }
            }

            if (missingTextures != null) {
                foreach (string key in missingTextures) {
                    _textures.Remove(key);
                }
            }

            _hoveredIconIndex = -1;
            HideTooltip();
        }

        private void AddGroupIcons(int[] itemIds, EquipmentGroupKind group) {
            if (itemIds == null) return;

            int slotIndex = 0;

            foreach (int itemId in itemIds) {
                if (itemId <= 0) continue;

                _icons.Add(new OverlayIcon {
                    ItemId    = itemId,
                    Group     = group,
                    SlotIndex = slotIndex++
                });
            }
        }

        private void UpdateTooltipContent(OverlayIcon icon) {
            ItemInfo itemInfo;
            bool hasItem = _service.TryGetItem(icon.ItemId, out itemInfo) && itemInfo != null;

            string title = hasItem && !string.IsNullOrWhiteSpace(itemInfo.Name)
                               ? itemInfo.Name
                               : string.Format(SigilRelicHUDStrings.UnknownItem, icon.ItemId);

            Color titleColor = hasItem
                                   ? ItemTooltipView.GetRarityColor(itemInfo.Rarity)
                                   : Color.White;

            string groupLabel = GetGroupLabel(icon.Group);
            string slotLine   = icon.Group == EquipmentGroupKind.Relic
                                    ? groupLabel
                                    : string.Format(SigilRelicHUDStrings.SlotFormat,
                                                    groupLabel,
                                                    icon.SlotIndex == 0 ? SigilRelicHUDStrings.SlotSigil1 : SigilRelicHUDStrings.SlotSigil2);

            string effect = hasItem ? itemInfo.Effect : null;

            _itemTooltipView.SetContent(title, titleColor, slotLine, effect);
        }

        private static string GetGroupLabel(EquipmentGroupKind group) {
            switch (group) {
                case EquipmentGroupKind.WeaponSet1: return SigilRelicHUDStrings.GroupWeaponSet1;
                case EquipmentGroupKind.WeaponSet2: return SigilRelicHUDStrings.GroupWeaponSet2;
                case EquipmentGroupKind.Aquatic:    return SigilRelicHUDStrings.GroupAquatic;
                case EquipmentGroupKind.Relic:      return SigilRelicHUDStrings.GroupRelic;
                default:                            return group.ToString();
            }
        }

        private AsyncTexture2D GetTexture(string iconUrl) {
            if (string.IsNullOrWhiteSpace(iconUrl)) return null;

            AsyncTexture2D texture;

            if (_textures.TryGetValue(iconUrl, out texture)) {
                return texture;
            }

            try {
                texture = GameService.Content.GetRenderServiceTexture(iconUrl);
            } catch (Exception ex) {
                Logger.Debug(ex, "Could not request the icon texture for {iconUrl}.", iconUrl);
                texture = null;
            }

            _textures[iconUrl] = texture;

            return texture;
        }

        protected override void Paint(SpriteBatch spriteBatch, Rectangle bounds) {
            Color hoverBorder  = new Color(235, 235, 235, 255);
            Color normalBorder = new Color(16, 16, 16, 235);
            Color background   = new Color(26, 28, 32, 225);

            for (int i = 0; i < _icons.Count; i++) {
                OverlayIcon icon = _icons[i];
                Rectangle rect = icon.Bounds;

                bool hovered = i == _hoveredIconIndex;

                spriteBatch.DrawOnCtrl(this,
                                       ContentService.Textures.Pixel,
                                       new Rectangle(rect.X - BorderSize, rect.Y - BorderSize, rect.Width + (BorderSize * 2), rect.Height + (BorderSize * 2)),
                                       hovered ? hoverBorder : normalBorder);

                spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, rect, background);

                ItemInfo itemInfo;

                if (_service.TryGetItem(icon.ItemId, out itemInfo) && itemInfo != null) {
                    AsyncTexture2D texture = GetTexture(itemInfo.IconUrl);

                    if (texture != null) {
                        spriteBatch.DrawOnCtrl(this, texture, rect, Color.White);
                    }
                }
            }
        }

        protected override void DisposeControl() {
            _disposed = true;

            this.Tooltip = null;

            if (_itemTooltip != null) {
                _itemTooltip.Hide();
                _itemTooltip.Dispose();
            }

            _icons.Clear();
            _textures.Clear();
            base.DisposeControl();
        }

        private sealed class OverlayIcon
        {
            public int ItemId;
            public EquipmentGroupKind Group;
            public int SlotIndex;
            public Rectangle Bounds;
        }
    }
}
