using Blish_HUD;
using Blish_HUD.Modules.Managers;
using Gw2Sharp.WebApi;
using Gw2Sharp.WebApi.V2;
using Gw2Sharp.WebApi.V2.Models;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace entrhopi.SigilRelicHUD
{
    internal enum EquipmentStatus
    {
        WaitingForCharacter,
        WaitingForApi,
        Loading,
        Loaded,
        Error
    }

    /// <summary>
    /// Loads the equipment of the active character from the Guild Wars 2 API. The active character
    /// is read from Mumble; equipment is refreshed on character changes, when the API subtoken
    /// changes and every 30 seconds while in game.
    /// </summary>
    internal sealed class EquipmentService
    {
        private static readonly Logger Logger = Logger.GetLogger<EquipmentService>();
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

        private readonly Gw2ApiManager _apiManager;
        private readonly ItemCache _itemCache;
        private readonly object _itemLock = new object();

        private Dictionary<int, ItemInfo> _items = new Dictionary<int, ItemInfo>();

        // Main-thread state.
        private string _characterName = string.Empty;
        private string _localeKey = string.Empty;
        private string _requestCharacterName = string.Empty;
        private CharacterEquipment _equipment;
        private EquipmentStatus _status = EquipmentStatus.WaitingForCharacter;
        private string _errorMessage;
        private DateTime _lastUpdatedLocal;
        private DateTime _lastRequestStartedUtc = DateTime.MinValue;
        private Task<FetchResult> _inFlight;
        private bool _refreshRequested;
        private bool _started;

        /// <summary>
        /// Raised on the main thread whenever the displayed equipment or status changes.
        /// </summary>
        public event EventHandler Changed;

        public EquipmentStatus Status => _status;
        public string ErrorMessage => _errorMessage;
        public CharacterEquipment Equipment => _equipment;
        public string CharacterName => _characterName;
        public DateTime LastUpdatedLocal => _lastUpdatedLocal;

        public EquipmentService(Gw2ApiManager apiManager, ItemCache itemCache) {
            _apiManager = apiManager ?? throw new ArgumentNullException(nameof(apiManager));
            _itemCache  = itemCache ?? throw new ArgumentNullException(nameof(itemCache));
        }

        public bool TryGetItem(int itemId, out ItemInfo itemInfo) {
            lock (_itemLock) {
                return _items.TryGetValue(itemId, out itemInfo);
            }
        }

        public ItemInfo GetItem(int itemId) {
            ItemInfo itemInfo;

            return this.TryGetItem(itemId, out itemInfo) ? itemInfo : null;
        }

        public void Start() {
            if (_started) return;

            _started = true;
            _localeKey = GetCurrentLocaleKey();
            LoadCachedItems(_localeKey);

            GameService.Gw2Mumble.PlayerCharacter.NameChanged += OnPlayerCharacterNameChanged;
            _apiManager.SubtokenUpdated                           += OnSubtokenUpdated;
            GameService.Overlay.UserLocaleChanged                 += OnUserLocaleChanged;

            _refreshRequested = true;
        }

        public void Shutdown() {
            if (!_started) return;

            _started = false;

            GameService.Gw2Mumble.PlayerCharacter.NameChanged -= OnPlayerCharacterNameChanged;
            _apiManager.SubtokenUpdated                           -= OnSubtokenUpdated;
            GameService.Overlay.UserLocaleChanged                 -= OnUserLocaleChanged;
        }

        public void RequestRefresh() {
            _refreshRequested = true;
        }

        public void Update(GameTime gameTime) {
            if (!_started) return;

            string currentName = GameService.Gw2Mumble.PlayerCharacter.Name ?? string.Empty;

            if (!string.Equals(currentName, _characterName, StringComparison.Ordinal)) {
                _characterName = currentName;
                _equipment     = null;
                _errorMessage  = null;
                _lastUpdatedLocal = default(DateTime);

                if (_characterName.Length == 0) {
                    _status = EquipmentStatus.WaitingForCharacter;
                } else {
                    _status           = EquipmentStatus.Loading;
                    _refreshRequested = true;
                }

                RaiseChanged();
            }

            PollInFlightRequest();

            if (_characterName.Length == 0) return;

            bool hasApiAccess = _apiManager.HasSubtoken
                             && _apiManager.HasPermission(TokenPermission.Characters)
                             && _apiManager.HasPermission(TokenPermission.Inventories);

            if (!hasApiAccess) {
                if (_equipment == null && _status != EquipmentStatus.WaitingForApi) {
                    _status = EquipmentStatus.WaitingForApi;
                    RaiseChanged();
                }

                return;
            }

            if (_inFlight != null) return;

            DateTime nowUtc = DateTime.UtcNow;
            bool pollDue = nowUtc - _lastRequestStartedUtc >= PollInterval;

            if (!_refreshRequested && !pollDue) return;

            _refreshRequested        = false;
            _lastRequestStartedUtc   = nowUtc;
            _requestCharacterName    = _characterName;
            string localeKey         = _localeKey;

            if (_equipment == null) {
                _status       = EquipmentStatus.Loading;
                _errorMessage = null;
                RaiseChanged();
            }

            _inFlight = FetchAsync(_requestCharacterName, localeKey);
        }

        private void PollInFlightRequest() {
            Task<FetchResult> task = _inFlight;

            if (task == null || !task.IsCompleted) return;

            _inFlight = null;

            if (task.Status == TaskStatus.RanToCompletion) {
                FetchResult result = task.Result;

                // The character or locale may have changed while the request was running.
                if (!string.Equals(result.CharacterName, _characterName, StringComparison.Ordinal)
                 || !string.Equals(result.LocaleKey, _localeKey, StringComparison.OrdinalIgnoreCase)) {
                    _refreshRequested = true;
                    return;
                }

                MergeItems(result.LocaleKey, result.Items);

                bool equipmentChanged = !EquipmentEquals(_equipment, result.Equipment);

                if (equipmentChanged) {
                    _equipment = result.Equipment;
                    LogEquipment(_equipment);
                }

                _status           = EquipmentStatus.Loaded;
                _errorMessage     = null;
                _lastUpdatedLocal = DateTime.Now;

                RaiseChanged();
                return;
            }

            if (task.IsCanceled) {
                _refreshRequested = true;
                return;
            }

            Exception error = task.IsFaulted
                                  ? (task.Exception?.GetBaseException() ?? task.Exception)
                                  : null;

            Logger.Warn(error, "Failed to load equipment for {character}.", _requestCharacterName);

            _errorMessage = DescribeError(error);
            _status       = EquipmentStatus.Error;
            RaiseChanged();
        }

        private async Task<FetchResult> FetchAsync(string characterName, string localeKey) {
            IGw2WebApiClient api = _apiManager.Gw2ApiClient;

            CharactersEquipment response = await api.V2.Characters[characterName].Equipment.GetAsync().ConfigureAwait(false);
            CharacterEquipment equipment = CharacterEquipment.FromApi(characterName, response);

            Dictionary<int, ItemInfo> cachedItems = _itemCache.GetItems(localeKey);
            var requiredIds = new HashSet<int>();

            foreach (int itemId in equipment.AllItemIds) {
                requiredIds.Add(itemId);

                int baseItemId;

                if (LegendaryItemMap.TryGetBaseItemId(itemId, out baseItemId)) {
                    requiredIds.Add(baseItemId);
                }
            }

            List<int> missingIds = requiredIds.Where(id => !cachedItems.ContainsKey(id)).ToList();
            var fetchedItems = new Dictionary<int, ItemInfo>();

            if (missingIds.Count > 0) {
                try {
                    IReadOnlyList<Item> items = await api.V2.Items.ManyAsync(missingIds).ConfigureAwait(false);

                    if (items != null) {
                        foreach (Item item in items) {
                            if (item == null) continue;

                            ItemInfo info = ItemInfo.FromApi(item);

                            if (info != null) {
                                fetchedItems[info.Id] = info;
                            }
                        }
                    }
                } catch (Exception ex) {
                    Logger.Warn(ex, "Bulk item request failed; retrying items individually.");

                    foreach (int itemId in missingIds) {
                        try {
                            Item item = await api.V2.Items.GetAsync(itemId).ConfigureAwait(false);
                            ItemInfo info = ItemInfo.FromApi(item);

                            if (info != null) {
                                fetchedItems[info.Id] = info;
                            }
                        } catch (Exception itemException) {
                            Logger.Debug(itemException, "Failed to load item {itemId}.", itemId);
                        }
                    }
                }
            }

            ResolveLegendaryIcons(fetchedItems, cachedItems);

            return new FetchResult {
                CharacterName = characterName,
                LocaleKey     = localeKey,
                Equipment     = equipment,
                Items         = fetchedItems.Values.ToList()
            };
        }

        /// <summary>
        /// Legendary sigil and relic variants share the generic legendary icon in the API. Use the
        /// icon of the exotic counterpart so the overlay shows the icon of the selected sigil/relic.
        /// </summary>
        private static void ResolveLegendaryIcons(Dictionary<int, ItemInfo> fetchedItems, Dictionary<int, ItemInfo> cachedItems) {
            foreach (ItemInfo item in fetchedItems.Values) {
                int baseItemId;

                if (!LegendaryItemMap.TryGetBaseItemId(item.Id, out baseItemId)) continue;

                ItemInfo baseItem;

                if (!fetchedItems.TryGetValue(baseItemId, out baseItem)) {
                    cachedItems.TryGetValue(baseItemId, out baseItem);
                }

                if (baseItem != null && !string.IsNullOrWhiteSpace(baseItem.IconUrl)) {
                    item.IconUrl = baseItem.IconUrl;
                }
            }
        }

        private void MergeItems(string localeKey, List<ItemInfo> items) {
            if (items == null || items.Count == 0) return;

            _itemCache.Store(localeKey, items);

            lock (_itemLock) {
                foreach (ItemInfo item in items) {
                    _items[item.Id] = item;
                }
            }
        }

        private void LoadCachedItems(string localeKey) {
            Dictionary<int, ItemInfo> cached = _itemCache.GetItems(localeKey);

            lock (_itemLock) {
                _items = new Dictionary<int, ItemInfo>(cached);
            }
        }

        private void OnPlayerCharacterNameChanged(object sender, ValueEventArgs<string> e) {
            _refreshRequested = true;
        }

        private void OnSubtokenUpdated(object sender, ValueEventArgs<IEnumerable<TokenPermission>> e) {
            _refreshRequested = true;
        }

        private void OnUserLocaleChanged(object sender, ValueEventArgs<CultureInfo> e) {
            string newLocaleKey = GetCurrentLocaleKey();

            if (string.Equals(newLocaleKey, _localeKey, StringComparison.OrdinalIgnoreCase)) return;

            _localeKey = newLocaleKey;
            LoadCachedItems(newLocaleKey);
            _refreshRequested = true;
            RaiseChanged();
        }

        private static string GetCurrentLocaleKey() {
            return (GameService.Overlay?.UserLocale?.Value ?? Locale.English).ToString();
        }

        private static bool EquipmentEquals(CharacterEquipment a, CharacterEquipment b) {
            if (a == null || b == null) return a == b;

            return a.RelicItemId == b.RelicItemId
                && a.WeaponSet1Sigils.SequenceEqual(b.WeaponSet1Sigils)
                && a.WeaponSet2Sigils.SequenceEqual(b.WeaponSet2Sigils)
                && a.AquaticSigils.SequenceEqual(b.AquaticSigils)
                && WeaponsEqual(a.Weapons, b.Weapons);
        }

        private static bool WeaponsEqual(EquippedWeapon[] a, EquippedWeapon[] b) {
            if (a == null || b == null) return a == b;
            if (a.Length != b.Length) return false;

            for (int i = 0; i < a.Length; i++) {
                EquippedWeapon left  = a[i];
                EquippedWeapon right = b[i];

                if (left == null || right == null) {
                    if (left != right) return false;
                    continue;
                }

                if (!string.Equals(left.Slot, right.Slot, StringComparison.Ordinal)
                 || left.ItemId != right.ItemId
                 || !(left.Upgrades ?? Array.Empty<int>()).SequenceEqual(right.Upgrades ?? Array.Empty<int>())) {
                    return false;
                }
            }

            return true;
        }

        private static string DescribeError(Exception ex) {
            if (ex == null) return string.Empty;

            Exception actual = ex.GetBaseException() ?? ex;

            return actual.Message;
        }

        private static void LogEquipment(CharacterEquipment equipment) {
            Logger.Debug("Loaded equipment for {character}: set1=[{set1}] set2=[{set2}] aquatic=[{aquatic}] relic={relic} weapons=[{weapons}] (relic slot: {relicDetails}).",
                         equipment.CharacterName,
                         string.Join(",", equipment.WeaponSet1Sigils),
                         string.Join(",", equipment.WeaponSet2Sigils),
                         string.Join(",", equipment.AquaticSigils),
                         equipment.RelicItemId?.ToString() ?? "none",
                         string.Join(" ", (equipment.Weapons ?? Array.Empty<EquippedWeapon>()).Select(w => w.Slot + ":" + w.ItemId + "[" + string.Join("/", w.Upgrades ?? Array.Empty<int>()) + "]")),
                         equipment.RelicSlotDetails ?? "none");
        }

        private void RaiseChanged() {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private sealed class FetchResult
        {
            public string CharacterName;
            public string LocaleKey;
            public CharacterEquipment Equipment;
            public List<ItemInfo> Items;
        }
    }
}
