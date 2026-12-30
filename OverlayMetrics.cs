using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Layout metrics of the overlay icon row, shared between the overlay control and the
    /// settings view (which needs the row size to limit the offset range to the game window).
    /// </summary>
    internal static class OverlayMetrics
    {
        public const int BorderSize       = 1;
        public const int BaseIconSize     = 32;
        public const int BaseIconSpacing  = 3;
        public const int BaseGroupSpacing = 12;

        public static int GetIconSpacing(int iconSize) {
            return Math.Max(2, (int)Math.Round(iconSize * (double)BaseIconSpacing / BaseIconSize));
        }

        public static int GetGroupSpacing(int iconSize) {
            return Math.Max(8, (int)Math.Round(iconSize * (double)BaseGroupSpacing / BaseIconSize));
        }

        /// <summary>
        /// Computes the size of the icon row for the given equipment, item lookup and visibility
        /// settings. Matches the layout built by <see cref="SigilRelicOverlay"/>.
        /// </summary>
        public static Point ComputeSize(
            CharacterEquipment equipment,
            Func<int, ItemInfo> getItemInfo,
            bool showRelic,
            bool showWeaponSet2,
            bool showAquatic,
            bool showMissingSigils,
            int iconSize) {
            if (equipment == null) return Point.Zero;

            int icons  = 0;
            int groups = 0;
            int gaps   = 0;

            AddGroup(EquipmentSlots.GetSigilSlots(equipment, EquipmentGroupKind.WeaponSet1, getItemInfo), showMissingSigils, ref icons, ref groups, ref gaps);

            if (showWeaponSet2) {
                AddGroup(EquipmentSlots.GetSigilSlots(equipment, EquipmentGroupKind.WeaponSet2, getItemInfo), showMissingSigils, ref icons, ref groups, ref gaps);
            }

            if (showAquatic) {
                AddGroup(EquipmentSlots.GetSigilSlots(equipment, EquipmentGroupKind.Aquatic, getItemInfo), showMissingSigils, ref icons, ref groups, ref gaps);
            }

            if (showRelic && equipment.RelicItemId.HasValue) {
                AddGroup(new List<int> { equipment.RelicItemId.Value }, showMissingSigils, ref icons, ref groups, ref gaps);
            }

            if (icons == 0) return Point.Zero;

            int width  = (BorderSize * 2) + (icons * iconSize) + (gaps * GetIconSpacing(iconSize)) + ((groups - 1) * GetGroupSpacing(iconSize));
            int height = iconSize + (BorderSize * 2);

            return new Point(width, height);
        }

        private static void AddGroup(List<int> slotIds, bool includeMissing, ref int icons, ref int groups, ref int gaps) {
            if (slotIds == null) return;

            int count = 0;

            foreach (int itemId in slotIds) {
                if (itemId > 0 || includeMissing) count++;
            }

            if (count == 0) return;

            icons  += count;
            groups += 1;
            gaps   += count - 1;
        }
    }
}
