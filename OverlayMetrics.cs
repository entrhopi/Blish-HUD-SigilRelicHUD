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
        public const int BaseSetSpacing   = 6;
        public const int BaseGroupSpacing = 12;

        public static int GetIconSpacing(int iconSize) {
            return Math.Max(2, (int)Math.Round(iconSize * (double)BaseIconSpacing / BaseIconSize));
        }

        public static int GetSetSpacing(int iconSize) {
            return Math.Max(4, (int)Math.Round(iconSize * (double)BaseSetSpacing / BaseIconSize));
        }

        public static int GetGroupSpacing(int iconSize) {
            return Math.Max(8, (int)Math.Round(iconSize * (double)BaseGroupSpacing / BaseIconSize));
        }

        /// <summary>
        /// Returns the gap between two adjacent icons in the row: normal icon spacing inside a set,
        /// the tighter set spacing between weapon set 1/2 (and between both aquatic sets), and the
        /// wider group spacing between land weapon sets, aquatic sets and the relic.
        /// </summary>
        public static int GetGap(EquipmentGroupKind previousGroup, EquipmentGroupKind nextGroup, int iconSize) {
            if (previousGroup == nextGroup) {
                return GetIconSpacing(iconSize);
            }

            if (IsSameCategory(previousGroup, nextGroup)) {
                return GetSetSpacing(iconSize);
            }

            return GetGroupSpacing(iconSize);
        }

        private static bool IsSameCategory(EquipmentGroupKind a, EquipmentGroupKind b) {
            return GetCategory(a) == GetCategory(b);
        }

        private static int GetCategory(EquipmentGroupKind group) {
            switch (group) {
                case EquipmentGroupKind.WeaponSet1:
                case EquipmentGroupKind.WeaponSet2:
                    return 0;
                case EquipmentGroupKind.AquaticSet1:
                case EquipmentGroupKind.AquaticSet2:
                    return 1;
                default:
                    return 2;
            }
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

            int width = BorderSize * 2;
            EquipmentGroupKind? previousGroup = null;

            void AddSegment(EquipmentGroupKind group, List<int> slotIds) {
                if (slotIds == null) return;

                foreach (int itemId in slotIds) {
                    if (itemId <= 0 && !showMissingSigils) continue;

                    if (previousGroup.HasValue) {
                        width += GetGap(previousGroup.Value, group, iconSize);
                    }

                    width += iconSize;
                    previousGroup = group;
                }
            }

            AddSegment(EquipmentGroupKind.WeaponSet1, EquipmentSlots.GetSigilSlots(equipment, EquipmentGroupKind.WeaponSet1, getItemInfo));

            if (showWeaponSet2) {
                AddSegment(EquipmentGroupKind.WeaponSet2, EquipmentSlots.GetSigilSlots(equipment, EquipmentGroupKind.WeaponSet2, getItemInfo));
            }

            if (showAquatic) {
                AddSegment(EquipmentGroupKind.AquaticSet1, EquipmentSlots.GetSigilSlots(equipment, EquipmentGroupKind.AquaticSet1, getItemInfo));
                AddSegment(EquipmentGroupKind.AquaticSet2, EquipmentSlots.GetSigilSlots(equipment, EquipmentGroupKind.AquaticSet2, getItemInfo));
            }

            if (showRelic && equipment.RelicItemId.HasValue) {
                AddSegment(EquipmentGroupKind.Relic, new List<int> { equipment.RelicItemId.Value });
            }

            if (!previousGroup.HasValue) return Point.Zero;

            return new Point(width, iconSize + (BorderSize * 2));
        }
    }
}
