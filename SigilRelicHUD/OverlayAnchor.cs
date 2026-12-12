using Microsoft.Xna.Framework;

namespace entrhopi.SigilRelicHUD
{
    public enum OverlayAlignment
    {
        Left,
        Center,
        Right
    }

    /// <summary>
    /// Computes the overlay position from a screen anchor: horizontal center of the screen plus
    /// the horizontal offset, and the bottom of the screen minus the vertical offset. The
    /// alignment decides how the icon row is placed relative to the horizontal anchor. All values
    /// are in Blish HUD UI units, so the position follows UI size, UI scale and resolution changes.
    /// </summary>
    internal static class OverlayAnchor
    {
        public const int DefaultOffsetX = 0;
        public const int DefaultOffsetY = 150;

        public const int DefaultIconSize = 32;
        public const int MinIconSize     = 32;
        public const int MaxIconSize     = 96;

        public const int MinOffsetX = -2500;
        public const int MaxOffsetX = 2500;
        public const int MinOffsetY = 0;
        public const int MaxOffsetY = 2500;

        public static Point GetLocation(Point screenSize, Point overlaySize, OverlayAlignment alignment, int offsetX, int offsetY) {
            int anchorX      = (screenSize.X / 2) + offsetX;
            int anchorBottom = screenSize.Y - offsetY;

            int left;

            switch (alignment) {
                case OverlayAlignment.Left:
                    left = anchorX;
                    break;
                case OverlayAlignment.Right:
                    left = anchorX - overlaySize.X;
                    break;
                default:
                    left = anchorX - (overlaySize.X / 2);
                    break;
            }

            return new Point(left, anchorBottom - overlaySize.Y);
        }
    }
}
