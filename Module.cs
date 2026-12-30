using Blish_HUD;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Modules;
using Blish_HUD.Modules.Managers;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework;
using System;
using System.ComponentModel.Composition;

namespace entrhopi.SigilRelicHUD
{
    [Export(typeof(Blish_HUD.Modules.Module))]
    public class Module : Blish_HUD.Modules.Module
    {
        private const string ShowOverlaySetting      = "ShowOverlay";
        private const string ShowRelicSetting        = "ShowRelic";
        private const string ShowWeaponSet2Setting   = "ShowWeaponSet2";
        private const string ShowAquaticSetting      = "ShowAquaticSigils";
        private const string ShowMissingSigilsSetting = "ShowMissingSigils";
        private const string ShowTooltipsSetting     = "ShowTooltips";
        private const string IconSizePresetSetting   = "IconSizePreset";
        private const string AlignmentSetting        = "Alignment";
        private const string HorizontalOffsetSetting = "HorizontalOffset";
        private const string VerticalOffsetSetting   = "VerticalOffset";
        private const string ModuleDirectory         = "sigil-relic-hud";

        private static readonly Logger Logger = Logger.GetLogger<Module>();

        #region Service Managers
        internal SettingsManager    SettingsManager    => this.ModuleParameters.SettingsManager;
        internal ContentsManager    ContentsManager    => this.ModuleParameters.ContentsManager;
        internal DirectoriesManager DirectoriesManager => this.ModuleParameters.DirectoriesManager;
        internal Gw2ApiManager      Gw2ApiManager      => this.ModuleParameters.Gw2ApiManager;
        #endregion

        private SettingEntry<bool> _showOverlay;
        private SettingEntry<bool> _showRelic;
        private SettingEntry<bool> _showWeaponSet2;
        private SettingEntry<bool> _showAquatic;
        private SettingEntry<bool> _showMissingSigils;
        private SettingEntry<bool> _showTooltips;
        private SettingEntry<OverlayIconSize> _iconSize;
        private SettingEntry<OverlayAlignment> _alignment;
        private SettingEntry<int> _offsetX;
        private SettingEntry<int> _offsetY;

        private ItemCache _itemCache;
        private EquipmentService _service;
        private SigilRelicOverlay _overlay;

        [ImportingConstructor]
        public Module([Import("ModuleParameters")] ModuleParameters moduleParameters) : base(moduleParameters) { }

        protected override void DefineSettings(SettingCollection settings) {
            _showOverlay = settings.DefineSetting(
                ShowOverlaySetting,
                true,
                () => SigilRelicHUDStrings.ShowOverlayLabel,
                () => SigilRelicHUDStrings.ShowOverlayDescription);

            _showRelic = settings.DefineSetting(
                ShowRelicSetting,
                true,
                () => SigilRelicHUDStrings.ShowRelicLabel,
                () => SigilRelicHUDStrings.ShowRelicDescription);

            _showWeaponSet2 = settings.DefineSetting(
                ShowWeaponSet2Setting,
                true,
                () => SigilRelicHUDStrings.ShowWeaponSet2Label,
                () => SigilRelicHUDStrings.ShowWeaponSet2Description);

            _showAquatic = settings.DefineSetting(
                ShowAquaticSetting,
                true,
                () => SigilRelicHUDStrings.ShowAquaticLabel,
                () => SigilRelicHUDStrings.ShowAquaticDescription);

            _showMissingSigils = settings.DefineSetting(
                ShowMissingSigilsSetting,
                true,
                () => SigilRelicHUDStrings.ShowMissingSigilsLabel,
                () => SigilRelicHUDStrings.ShowMissingSigilsDescription);

            _showTooltips = settings.DefineSetting(
                ShowTooltipsSetting,
                true,
                () => SigilRelicHUDStrings.ShowTooltipsLabel,
                () => SigilRelicHUDStrings.ShowTooltipsDescription);

            _iconSize = settings.DefineSetting(
                IconSizePresetSetting,
                OverlayIconSize.Small,
                () => SigilRelicHUDStrings.IconSizeLabel,
                () => SigilRelicHUDStrings.IconSizeDescription);

            _alignment = settings.DefineSetting(
                AlignmentSetting,
                OverlayAlignment.Left,
                () => SigilRelicHUDStrings.AlignmentLabel,
                () => SigilRelicHUDStrings.AlignmentDescription);

            _offsetX = settings.DefineSetting(
                HorizontalOffsetSetting,
                OverlayAnchor.DefaultOffsetX,
                () => SigilRelicHUDStrings.OffsetXLabel,
                () => SigilRelicHUDStrings.OffsetXDescription);

            _offsetY = settings.DefineSetting(
                VerticalOffsetSetting,
                OverlayAnchor.DefaultOffsetY,
                () => SigilRelicHUDStrings.OffsetYLabel,
                () => SigilRelicHUDStrings.OffsetYDescription);

        }

        protected override void Initialize() {
            _itemCache = new ItemCache(DirectoriesManager.GetFullDirectoryPath(ModuleDirectory));
            _service   = new EquipmentService(Gw2ApiManager, _itemCache);

            _overlay = new SigilRelicOverlay(
                _service,
                ContentsManager.GetTexture("underwater.png", null),
                _showOverlay,
                _showRelic,
                _showWeaponSet2,
                _showAquatic,
                _showMissingSigils,
                _showTooltips,
                _iconSize,
                _alignment,
                _offsetX,
                _offsetY) {
                Parent = GameService.Graphics.SpriteScreen
            };

            _service.Start();
        }

        protected override void OnModuleLoaded(EventArgs e) {
            LogEnvironment();
            _service?.RequestRefresh();

            // Base handler must be called
            base.OnModuleLoaded(e);
        }

        protected override void Update(GameTime gameTime) {
            _service?.Update(gameTime);
            _overlay?.Sync();
        }

        public override IView GetSettingsView() {
            return new SigilRelicHUDSettingsView(
                _service,
                _showOverlay,
                _showRelic,
                _showWeaponSet2,
                _showAquatic,
                _showMissingSigils,
                _showTooltips,
                _iconSize,
                _alignment,
                _offsetX,
                _offsetY);
        }

        /// <inheritdoc />
        protected override void Unload() {
            _service?.Shutdown();

            if (_overlay != null) {
                _overlay.Parent = null;
                _overlay.Dispose();
                _overlay = null;
            }

            _service = null;
            _itemCache = null;
        }

        private static void LogEnvironment() {
            try {
                Logger.Debug("UI scale: multiplier={multiplier}, spriteScreen={width}x{height}, uiSize={uiSize}, resolution={resX}x{resY}, dpiScale={dpiScale}.",
                             GameService.Graphics.UIScaleMultiplier,
                             GameService.Graphics.SpriteScreen.Width,
                             GameService.Graphics.SpriteScreen.Height,
                             GameService.Gw2Mumble.UI.UISize,
                             GameService.Graphics.WindowWidth,
                             GameService.Graphics.WindowHeight,
                             GameService.Graphics.GetDpiScaleRatio());
            } catch (Exception ex) {
                Logger.Debug(ex, "Could not log the UI environment.");
            }
        }
    }
}
