using Microsoft.Xna.Framework;
using System;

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
        /// Computes the size of the icon row for the given equipment and visibility settings.
        /// Matches the layout built by <see cref="SigilRelicOverlay"/>.
        /// </summary>
        public static Point ComputeSize(CharacterEquipment equipment, bool showRelic, bool showWeaponSet2, bool showAquatic, int iconSize) {
            if (equipment == null) return Point.Zero;

            int icons  = 0;
            int groups = 0;
            int gaps   = 0;

            AddGroup(equipment.WeaponSet1Sigils, ref icons, ref groups, ref gaps);

            if (showWeaponSet2) {
                AddGroup(equipment.WeaponSet2Sigils, ref icons, ref groups, ref gaps);
            }

            if (showAquatic) {
                AddGroup(equipment.AquaticSigils, ref icons, ref groups, ref gaps);
            }

            if (showRelic && equipment.RelicItemId.HasValue) {
                AddGroup(new[] { equipment.RelicItemId.Value }, ref icons, ref groups, ref gaps);
            }

            if (icons == 0) return Point.Zero;

            int width  = (BorderSize * 2) + (icons * iconSize) + (gaps * GetIconSpacing(iconSize)) + ((groups - 1) * GetGroupSpacing(iconSize));
            int height = iconSize + (BorderSize * 2);

            return new Point(width, height);
        }

        private static void AddGroup(int[] itemIds, ref int icons, ref int groups, ref int gaps) {
            if (itemIds == null) return;

            int count = 0;

            foreach (int itemId in itemIds) {
                if (itemId > 0) count++;
            }

            if (count == 0) return;

            icons  += count;
            groups += 1;
            gaps   += count - 1;
        }
    }
}
