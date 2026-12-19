using Blish_HUD;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Persists resolved item names, icons and effect texts per locale so that restarts and
    /// refreshes only have to request item ids that have not been seen before.
    /// </summary>
    internal sealed class ItemCache
    {
        private static readonly Logger Logger = Logger.GetLogger<ItemCache>();

        private const string CacheFileName = "item-cache-v2.json";

        private readonly string _cacheFilePath;
        private readonly object _sync = new object();
        private readonly Dictionary<string, Dictionary<int, ItemInfo>> _locales =
            new Dictionary<string, Dictionary<int, ItemInfo>>(StringComparer.OrdinalIgnoreCase);

        public ItemCache(string directoryPath) {
            if (string.IsNullOrWhiteSpace(directoryPath)) return;

            _cacheFilePath = Path.Combine(directoryPath, CacheFileName);
            Load();
        }

        public Dictionary<int, ItemInfo> GetItems(string localeKey) {
            lock (_sync) {
                Dictionary<int, ItemInfo> items;

                return _locales.TryGetValue(localeKey, out items)
                           ? new Dictionary<int, ItemInfo>(items)
                           : new Dictionary<int, ItemInfo>();
            }
        }

        public void Store(string localeKey, IEnumerable<ItemInfo> items) {
            if (string.IsNullOrWhiteSpace(localeKey) || items == null) return;

            bool changed = false;

            lock (_sync) {
                Dictionary<int, ItemInfo> localeItems;

                if (!_locales.TryGetValue(localeKey, out localeItems)) {
                    localeItems = new Dictionary<int, ItemInfo>();
                    _locales[localeKey] = localeItems;
                }

                foreach (ItemInfo item in items) {
                    if (item == null || item.Id <= 0) continue;

                    localeItems[item.Id] = item;
                    changed = true;
                }
            }

            if (changed) {
                Save();
            }
        }

        private void Load() {
            try {
                if (!File.Exists(_cacheFilePath)) return;

                string json = File.ReadAllText(_cacheFilePath);
                Dictionary<string, Dictionary<int, ItemInfo>> loaded =
                    JsonConvert.DeserializeObject<Dictionary<string, Dictionary<int, ItemInfo>>>(json);

                if (loaded == null) return;

                lock (_sync) {
                    foreach (KeyValuePair<string, Dictionary<int, ItemInfo>> locale in loaded) {
                        if (locale.Value == null) continue;

                        _locales[locale.Key] = locale.Value;
                    }
                }
            } catch (Exception ex) {
                Logger.Warn(ex, "Could not load the item cache from {path}.", _cacheFilePath);
            }
        }

        private void Save() {
            if (string.IsNullOrWhiteSpace(_cacheFilePath)) return;

            try {
                string directory = Path.GetDirectoryName(_cacheFilePath);

                if (!string.IsNullOrEmpty(directory)) {
                    Directory.CreateDirectory(directory);
                }

                string json;

                lock (_sync) {
                    json = JsonConvert.SerializeObject(_locales, Formatting.Indented);
                }

                File.WriteAllText(_cacheFilePath, json);
            } catch (Exception ex) {
                Logger.Warn(ex, "Could not save the item cache to {path}.", _cacheFilePath);
            }
        }
    }
}
