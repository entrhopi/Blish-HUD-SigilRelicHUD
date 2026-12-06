using Microsoft.Xna.Framework;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Computes the default overlay position next to the weapon skill bar.
    /// All offsets are in Blish HUD UI units relative to the bottom-center of the screen. Because
    /// both the game UI and Blish HUD scale with the UI size and resolution, the offsets hold for
    /// every UI size and resolution.
    /// </summary>
    internal static class SkillBarAnchor
    {
        /// <summary>
        /// Right edge of weapon skill slot 5, relative to the horizontal center of the screen.
        /// Measured at 2560x1440 with the Normal UI size (Blish HUD UI scale 0.897).
        /// </summary>
        public const int AnchorRightFromCenter = -85;

        /// <summary>
        /// Top edge of the weapon skill bar, relative to the bottom of the screen.
        /// Measured at 2560x1440 with the Normal UI size (Blish HUD UI scale 0.897).
        /// </summary>
        public const int AnchorTopFromBottom = -83;

        /// <summary>
        /// Gap between the bottom of the overlay and the top of the weapon skill bar.
        /// </summary>
        public const int DefaultGap = 4;

        /// <summary>
        /// Returns the top-left location of the overlay so that its right edge sits above weapon
        /// skill slot 5 and its bottom edge sits just above the weapon skill bar.
        /// </summary>
        public static Point GetLocation(Point screenSize, Point overlaySize, int offsetX, int offsetY) {
            int right  = (screenSize.X / 2) + AnchorRightFromCenter + offsetX;
            int bottom = screenSize.Y + AnchorTopFromBottom - DefaultGap + offsetY;

            return new Point(right - overlaySize.X, bottom - overlaySize.Y);
        }
    }
}
