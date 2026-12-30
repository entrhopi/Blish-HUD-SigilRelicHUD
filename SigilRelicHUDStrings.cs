using Blish_HUD;
using Gw2Sharp.WebApi;
using System.Globalization;
using System.Resources;

namespace entrhopi.SigilRelicHUD
{
    internal static class SigilRelicHUDStrings
    {
        private static readonly ResourceManager Resources =
            new ResourceManager("entrhopi.SigilRelicHUD.Strings.Common", typeof(SigilRelicHUDStrings).Assembly);

        private static CultureInfo ResourceCulture
        {
            get
            {
                Locale locale = GameService.Overlay?.UserLocale?.Value ?? Locale.English;

                switch (locale)
                {
                    case Locale.German: return CultureInfo.GetCultureInfo("de");
                    case Locale.French: return CultureInfo.GetCultureInfo("fr");
                    case Locale.Spanish: return CultureInfo.GetCultureInfo("es");
                    default: return CultureInfo.InvariantCulture;
                }
            }
        }

        private static string Get(string name)
        {
            return Resources.GetString(name, ResourceCulture) ?? name;
        }

        public static string SettingsHint => Get(nameof(SettingsHint));
        public static string StatusWaitingForCharacter => Get(nameof(StatusWaitingForCharacter));
        public static string StatusWaitingForApi => Get(nameof(StatusWaitingForApi));
        public static string StatusLoading => Get(nameof(StatusLoading));
        public static string StatusLoaded => Get(nameof(StatusLoaded));
        public static string StatusError => Get(nameof(StatusError));

        public static string ShowOverlayLabel => Get(nameof(ShowOverlayLabel));
        public static string ShowOverlayDescription => Get(nameof(ShowOverlayDescription));
        public static string ShowRelicLabel => Get(nameof(ShowRelicLabel));
        public static string ShowRelicDescription => Get(nameof(ShowRelicDescription));
        public static string ShowWeaponSet2Label => Get(nameof(ShowWeaponSet2Label));
        public static string ShowWeaponSet2Description => Get(nameof(ShowWeaponSet2Description));
        public static string ShowAquaticLabel => Get(nameof(ShowAquaticLabel));
        public static string ShowAquaticDescription => Get(nameof(ShowAquaticDescription));
        public static string ShowMissingSigilsLabel => Get(nameof(ShowMissingSigilsLabel));
        public static string ShowMissingSigilsDescription => Get(nameof(ShowMissingSigilsDescription));
        public static string ShowTooltipsLabel => Get(nameof(ShowTooltipsLabel));
        public static string ShowTooltipsDescription => Get(nameof(ShowTooltipsDescription));

        public static string IconSizeLabel => Get(nameof(IconSizeLabel));
        public static string IconSizeDescription => Get(nameof(IconSizeDescription));
        public static string SizeSmall => Get(nameof(SizeSmall));
        public static string SizeMedium => Get(nameof(SizeMedium));
        public static string SizeLarge => Get(nameof(SizeLarge));

        public static string AlignmentLabel => Get(nameof(AlignmentLabel));
        public static string AlignmentDescription => Get(nameof(AlignmentDescription));
        public static string AlignLeft => Get(nameof(AlignLeft));
        public static string AlignCenter => Get(nameof(AlignCenter));
        public static string AlignRight => Get(nameof(AlignRight));

        public static string OffsetXLabel => Get(nameof(OffsetXLabel));
        public static string OffsetXDescription => Get(nameof(OffsetXDescription));
        public static string OffsetYLabel => Get(nameof(OffsetYLabel));
        public static string OffsetYDescription => Get(nameof(OffsetYDescription));
        public static string ResetOffsetButton => Get(nameof(ResetOffsetButton));
        public static string ResetOffsetTooltip => Get(nameof(ResetOffsetTooltip));

        public static string GroupWeaponSet1 => Get(nameof(GroupWeaponSet1));
        public static string GroupWeaponSet2 => Get(nameof(GroupWeaponSet2));
        public static string GroupAquatic => Get(nameof(GroupAquatic));
        public static string GroupRelic => Get(nameof(GroupRelic));
        public static string SlotSigil1 => Get(nameof(SlotSigil1));
        public static string SlotSigil2 => Get(nameof(SlotSigil2));
        public static string SlotFormat => Get(nameof(SlotFormat));
        public static string UnknownItem => Get(nameof(UnknownItem));
        public static string MissingSigilTitle => Get(nameof(MissingSigilTitle));
        public static string MissingSigilHint => Get(nameof(MissingSigilHint));
    }
}
