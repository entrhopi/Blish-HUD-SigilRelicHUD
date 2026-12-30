using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.BitmapFonts;
using System;
using System.Collections.Generic;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Control that draws the equipped sigils and relic as a grouped icon row next to the skill bar.
    /// </summary>
    internal sealed class SigilRelicOverlay : Control
    {
        private const int BorderSize           = OverlayMetrics.BorderSize;
        private const int MarkerCornerInset    = 1;
        private const int MarkerStrokeDistance = 1;
        private const int BaseDropOverlap      = 5;

        private static readonly Logger Logger = Logger.GetLogger<SigilRelicOverlay>();

        private readonly EquipmentService _service;
        private readonly Texture2D _underwaterMarker;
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

        private readonly List<OverlayIcon> _icons = new List<OverlayIcon>();
        private readonly Dictionary<string, AsyncTexture2D> _textures = new Dictionary<string, AsyncTexture2D>(StringComparer.Ordinal);

        private readonly ItemTooltipView _itemTooltipView;
        private readonly Tooltip _itemTooltip;

        private CharacterEquipment _layoutEquipment;
        private bool _layoutShowRelic;
        private bool _layoutShowWeaponSet2;
        private bool _layoutShowAquatic;
        private bool _layoutShowMissingSigils;
        private int _layoutIconSize;
        private int _hoveredIconIndex = -1;
        private bool _disposed;

        public SigilRelicOverlay(
            EquipmentService service,
            Texture2D underwaterMarker,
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
            _service           = service ?? throw new ArgumentNullException(nameof(service));
            _underwaterMarker  = underwaterMarker;
            _showOverlay       = showOverlay ?? throw new ArgumentNullException(nameof(showOverlay));
            _showRelic         = showRelic ?? throw new ArgumentNullException(nameof(showRelic));
            _showWeaponSet2    = showWeaponSet2 ?? throw new ArgumentNullException(nameof(showWeaponSet2));
            _showAquatic       = showAquatic ?? throw new ArgumentNullException(nameof(showAquatic));
            _showMissingSigils = showMissingSigils ?? throw new ArgumentNullException(nameof(showMissingSigils));
            _showTooltips      = showTooltips ?? throw new ArgumentNullException(nameof(showTooltips));
            _iconSize          = iconSize ?? throw new ArgumentNullException(nameof(iconSize));
            _alignment         = alignment ?? throw new ArgumentNullException(nameof(alignment));
            _offsetX           = offsetX ?? throw new ArgumentNullException(nameof(offsetX));
            _offsetY           = offsetY ?? throw new ArgumentNullException(nameof(offsetY));

            _itemTooltipView = new ItemTooltipView();
            _itemTooltip     = new Tooltip(_itemTooltipView);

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

            if (hoveredIndex >= 0) {
                if (hoveredIndex != _hoveredIconIndex || !_itemTooltip.Visible) {
                    _hoveredIconIndex = hoveredIndex;
                    UpdateTooltipContent(_icons[hoveredIndex]);
                    ShowTooltip();
                }
            } else {
                _hoveredIconIndex = -1;
                HideTooltip();
            }
        }

        private void ShowTooltip() {
            if (_itemTooltip == null) return;

            _itemTooltip.CurrentControl = this;

            if (!_itemTooltip.Visible) {
                _itemTooltip.Show(GetTooltipLocation());
            }
        }

        private Point GetTooltipLocation() {
            const int mouseVerticalMargin = 36;

            Point mouse = GameService.Input.Mouse.Position;

            int top = mouse.Y - mouseVerticalMargin - _itemTooltip.Height > 0
                          ? -mouseVerticalMargin - _itemTooltip.Height
                          : mouseVerticalMargin;

            int left = mouse.X + _itemTooltip.Width < GameService.Graphics.SpriteScreen.Width
                           ? 0
                           : -_itemTooltip.Width;

            return mouse + new Point(left, top);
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
             && _layoutShowMissingSigils == _showMissingSigils.Value
             && _layoutIconSize == iconSize) {
                return;
            }

            _layoutEquipment         = equipment;
            _layoutShowRelic         = _showRelic.Value;
            _layoutShowWeaponSet2    = _showWeaponSet2.Value;
            _layoutShowAquatic       = _showAquatic.Value;
            _layoutShowMissingSigils = _showMissingSigils.Value;
            _layoutIconSize          = iconSize;

            _icons.Clear();

            if (equipment != null) {
                AddWeaponGroupIcons(equipment, EquipmentGroupKind.WeaponSet1);

                if (_layoutShowWeaponSet2) {
                    AddWeaponGroupIcons(equipment, EquipmentGroupKind.WeaponSet2);
                }

                if (_layoutShowAquatic) {
                    AddWeaponGroupIcons(equipment, EquipmentGroupKind.AquaticSet1);
                    AddWeaponGroupIcons(equipment, EquipmentGroupKind.AquaticSet2);
                }

                if (_layoutShowRelic && equipment.RelicItemId.HasValue) {
                    AddGroupIcons(new[] { equipment.RelicItemId.Value }, EquipmentGroupKind.Relic);
                }
            }

            int x = BorderSize;
            EquipmentGroupKind? previousGroup = null;

            foreach (OverlayIcon icon in _icons) {
                if (previousGroup.HasValue) {
                    x += OverlayMetrics.GetGap(previousGroup.Value, icon.Group, iconSize);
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

        private void AddWeaponGroupIcons(CharacterEquipment equipment, EquipmentGroupKind group) {
            List<int> slotIds = EquipmentSlots.GetSigilSlots(equipment, group, _service.GetItem);

            for (int i = 0; i < slotIds.Count; i++) {
                int itemId = slotIds[i];

                if (itemId <= 0 && !_layoutShowMissingSigils) continue;

                _icons.Add(new OverlayIcon {
                    ItemId    = itemId,
                    IsMissing = itemId <= 0,
                    Group     = group,
                    SlotIndex = i
                });
            }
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
            string groupLabel = GetGroupLabel(icon.Group);
            string slotLine   = icon.Group == EquipmentGroupKind.Relic
                                    ? groupLabel
                                    : string.Format(SigilRelicHUDStrings.SlotFormat,
                                                    groupLabel,
                                                    icon.SlotIndex == 0 ? SigilRelicHUDStrings.SlotSigil1 : SigilRelicHUDStrings.SlotSigil2);

            if (icon.IsMissing) {
                _itemTooltipView.SetContent(SigilRelicHUDStrings.MissingSigilTitle,
                                            new Color(255, 196, 96),
                                            slotLine,
                                            SigilRelicHUDStrings.MissingSigilHint);
                return;
            }

            ItemInfo itemInfo;
            bool hasItem = _service.TryGetItem(icon.ItemId, out itemInfo) && itemInfo != null;

            string title = hasItem && !string.IsNullOrWhiteSpace(itemInfo.Name)
                               ? itemInfo.Name
                               : string.Format(SigilRelicHUDStrings.UnknownItem, icon.ItemId);

            Color titleColor = hasItem
                                   ? ItemTooltipView.GetRarityColor(itemInfo.Rarity)
                                   : Color.White;

            string effect = hasItem ? itemInfo.Effect : null;

            _itemTooltipView.SetContent(title, titleColor, slotLine, effect);
        }

        private static string GetGroupLabel(EquipmentGroupKind group) {
            switch (group) {
                case EquipmentGroupKind.WeaponSet1: return SigilRelicHUDStrings.GroupWeaponSet1;
                case EquipmentGroupKind.WeaponSet2: return SigilRelicHUDStrings.GroupWeaponSet2;
                case EquipmentGroupKind.AquaticSet1:
                case EquipmentGroupKind.AquaticSet2: return SigilRelicHUDStrings.GroupAquatic;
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

                if (icon.IsMissing) {
                    PaintMissingIcon(spriteBatch, rect, hovered);
                } else {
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

                switch (icon.Group) {
                    case EquipmentGroupKind.WeaponSet1:
                        PaintWeaponSetMarker(spriteBatch, rect, "1");
                        break;
                    case EquipmentGroupKind.WeaponSet2:
                        PaintWeaponSetMarker(spriteBatch, rect, "2");
                        break;
                    case EquipmentGroupKind.AquaticSet1: {
                        int numberLeft = GetWeaponSetMarkerLeft(rect, "1");
                        PaintAquaticMarker(spriteBatch, rect, numberLeft);
                        PaintWeaponSetMarker(spriteBatch, rect, "1");
                        break;
                    }
                    case EquipmentGroupKind.AquaticSet2: {
                        int numberLeft = GetWeaponSetMarkerLeft(rect, "2");
                        PaintAquaticMarker(spriteBatch, rect, numberLeft);
                        PaintWeaponSetMarker(spriteBatch, rect, "2");
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Draws the weapon set number on sigil icons (including empty placeholder slots) in the
        /// bottom-right corner.
        /// </summary>
        private void PaintWeaponSetMarker(SpriteBatch spriteBatch, Rectangle rect, string number) {
            int iconSize = Math.Min(rect.Width, rect.Height);
            BitmapFont font = GetWeaponSetMarkerFont(iconSize);

            if (font == null) return;

            BitmapFontRegion glyph = font.GetCharacterRegion(number[0]);

            if (glyph == null) return;

            // DrawStringOnCtrl offsets glyphs by XOffset/YOffset; compensate so the visible glyph
            // (plus its 1 px stroke) ends up one pixel from the icon's right and bottom edges.
            int glyphRight  = rect.Right - MarkerCornerInset - MarkerStrokeDistance;
            int glyphBottom = rect.Bottom - MarkerCornerInset - MarkerStrokeDistance;
            var destination = new Rectangle(glyphRight - glyph.Width - glyph.XOffset,
                                            glyphBottom - glyph.Height - glyph.YOffset,
                                            glyph.Width,
                                            glyph.Height);

            spriteBatch.DrawStringOnCtrl(this,
                                         number,
                                         font,
                                         destination,
                                         Color.White,
                                         false,
                                         true,
                                         MarkerStrokeDistance,
                                         HorizontalAlignment.Left,
                                         VerticalAlignment.Top);
        }

        private int GetWeaponSetMarkerLeft(Rectangle rect, string number) {
            int iconSize = Math.Min(rect.Width, rect.Height);
            BitmapFont font = GetWeaponSetMarkerFont(iconSize);

            if (font == null) return -1;

            BitmapFontRegion glyph = font.GetCharacterRegion(number[0]);

            if (glyph == null) return -1;

            return rect.Right - MarkerCornerInset - (MarkerStrokeDistance * 2) - glyph.Width;
        }

        private static BitmapFont GetWeaponSetMarkerFont(int iconSize) {
            ContentService.FontSize fontSize;

            if (iconSize <= 40) {
                fontSize = ContentService.FontSize.Size12;
            } else if (iconSize <= 56) {
                fontSize = ContentService.FontSize.Size24;
            } else {
                fontSize = ContentService.FontSize.Size36;
            }

            return GameService.Content.GetFont(ContentService.FontFace.Menomonia, fontSize, ContentService.FontStyle.Bold);
        }

        /// <summary>
        /// Draws the underwater marker on aquatic sigil icons (including empty placeholder slots)
        /// in the bottom-right corner, layered above the icon and below the set number. The drop
        /// is positioned relative to the number's left edge so the same part of it sticks out
        /// under both set numbers.
        /// </summary>
        private void PaintAquaticMarker(SpriteBatch spriteBatch, Rectangle rect, int numberOuterLeft) {
            if (_underwaterMarker == null) return;

            // Underwater.png is a 20x20 texture; crop to the visible drop (3,1,14,18) so it sits
            // flush in the icon's bottom-right corner despite the transparent margins.
            const int sourceX      = 3;
            const int sourceY      = 1;
            const int sourceWidth  = 14;
            const int sourceHeight = 18;

            int iconSize      = Math.Min(rect.Width, rect.Height);
            int markerSize    = Math.Max(12, (int)Math.Round(iconSize * 0.5));
            int visibleWidth  = Math.Max(1, (int)Math.Round(sourceWidth * (double)markerSize / _underwaterMarker.Width));
            int visibleHeight = Math.Max(1, (int)Math.Round(sourceHeight * (double)markerSize / _underwaterMarker.Height));
            int overlap       = Math.Max(2, (int)Math.Round(iconSize * (double)BaseDropOverlap / OverlayMetrics.BaseIconSize));

            int rightEdge = numberOuterLeft > 0
                                ? numberOuterLeft + overlap
                                : rect.Right - MarkerCornerInset;

            var sourceRect = new Rectangle(sourceX, sourceY, sourceWidth, sourceHeight);
            var markerRect = new Rectangle(rightEdge - visibleWidth,
                                           rect.Bottom - MarkerCornerInset - visibleHeight,
                                           visibleWidth,
                                           visibleHeight);

            spriteBatch.DrawOnCtrl(this, _underwaterMarker, markerRect, sourceRect, Color.White);
        }

        /// <summary>
        /// Draws a dim placeholder for an empty weapon sigil slot: a dark slot with a thin inner
        /// frame and a centered plus sign.
        /// </summary>
        private void PaintMissingIcon(SpriteBatch spriteBatch, Rectangle rect, bool hovered) {
            Color borderColor = hovered ? new Color(235, 235, 235, 255) : new Color(122, 98, 58, 235);
            Color innerColor  = hovered ? new Color(214, 186, 128, 225) : new Color(142, 116, 72, 185);
            Color plusColor   = hovered ? new Color(255, 244, 208, 235) : new Color(196, 168, 112, 205);
            Color fillColor   = new Color(22, 18, 28, 220);

            spriteBatch.DrawOnCtrl(this,
                                   ContentService.Textures.Pixel,
                                   new Rectangle(rect.X - BorderSize, rect.Y - BorderSize, rect.Width + (BorderSize * 2), rect.Height + (BorderSize * 2)),
                                   borderColor);

            spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, rect, fillColor);

            int inset = Math.Max(3, rect.Width / 8);
            var inner = new Rectangle(rect.X + inset, rect.Y + inset, rect.Width - (inset * 2), rect.Height - (inset * 2));

            spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, new Rectangle(inner.X, inner.Y, inner.Width, 1), innerColor);
            spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, new Rectangle(inner.X, inner.Bottom - 1, inner.Width, 1), innerColor);
            spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, new Rectangle(inner.X, inner.Y, 1, inner.Height), innerColor);
            spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, new Rectangle(inner.Right - 1, inner.Y, 1, inner.Height), innerColor);

            int thickness = Math.Max(2, rect.Width / 16);
            int arm       = Math.Max(4, rect.Width / 4);
            int cx        = rect.Center.X;
            int cy        = rect.Center.Y;

            spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, new Rectangle(cx - arm, cy - (thickness / 2), arm * 2, thickness), plusColor);
            spriteBatch.DrawOnCtrl(this, ContentService.Textures.Pixel, new Rectangle(cx - (thickness / 2), cy - arm, thickness, arm * 2), plusColor);
        }

        protected override void DisposeControl() {
            _disposed = true;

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
            public bool IsMissing;
            public EquipmentGroupKind Group;
            public int SlotIndex;
            public Rectangle Bounds;
        }
    }
}
