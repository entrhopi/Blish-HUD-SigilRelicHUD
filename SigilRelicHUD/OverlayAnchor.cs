using Microsoft.Xna.Framework;

namespace entrhopi.SigilRelicHUD
{
    public enum OverlayAlignment
    {
        Left,
        Center,
        Right
    }

    public enum OverlayIconSize
    {
        Small,
        Medium,
        Large
    }

    internal struct OffsetLimits
    {
        public int MinX;
        public int MaxX;
        public int MinY;
        public int MaxY;
    }

    /// <summary>
    /// Computes the overlay position from a screen anchor: horizontal center of the screen plus
    /// the horizontal offset, and the bottom of the screen minus the vertical offset. The
    /// alignment decides how the icon row is placed relative to the horizontal anchor. All values
    /// are in Blish HUD UI units, so the position follows UI size, UI scale and resolution changes.
    /// Offsets are limited to the game window so the overlay can only be moved within it.
    /// </summary>
    internal static class OverlayAnchor
    {
        public const int DefaultOffsetX = 73;
        public const int DefaultOffsetY = 175;

        public const int SmallIconSize  = 32;
        public const int MediumIconSize = 48;
        public const int LargeIconSize  = 64;

        public static int GetIconSize(OverlayIconSize size) {
            switch (size) {
                case OverlayIconSize.Small:  return SmallIconSize;
                case OverlayIconSize.Large:  return LargeIconSize;
                default:                     return MediumIconSize;
            }
        }

        /// <summary>
        /// Returns the offset range for which the overlay stays completely inside the game window.
        /// </summary>
        public static OffsetLimits GetOffsetLimits(Point screenSize, Point overlaySize, OverlayAlignment alignment) {
            int halfWidth  = screenSize.X / 2;
            int rightWidth = screenSize.X - halfWidth;
            int width      = overlaySize.X;
            int height     = overlaySize.Y;

            int minX;
            int maxX;

            switch (alignment) {
                case OverlayAlignment.Left:
                    // Left edge = screen center + offsetX.
                    minX = -halfWidth;
                    maxX = rightWidth - width;
                    break;
                case OverlayAlignment.Right:
                    // Right edge = screen center + offsetX.
                    minX = width - halfWidth;
                    maxX = rightWidth;
                    break;
                default:
                    // Center = screen center + offsetX.
                    minX = (width / 2) - halfWidth;
                    maxX = rightWidth - (width - (width / 2));
                    break;
            }

            if (maxX < minX) {
                int center = (minX + maxX) / 2;
                minX = center;
                maxX = center;
            }

            int maxY = screenSize.Y - height;

            if (maxY < 0) {
                maxY = 0;
            }

            return new OffsetLimits {
                MinX = minX,
                MaxX = maxX,
                MinY = 0,
                MaxY = maxY
            };
        }

        public static Point GetLocation(Point screenSize, Point overlaySize, OverlayAlignment alignment, int offsetX, int offsetY) {
            OffsetLimits limits = GetOffsetLimits(screenSize, overlaySize, alignment);

            offsetX = Clamp(offsetX, limits.MinX, limits.MaxX);
            offsetY = Clamp(offsetY, limits.MinY, limits.MaxY);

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

        private static int Clamp(int value, int min, int max) {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
