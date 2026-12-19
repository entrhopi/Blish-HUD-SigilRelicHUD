using Blish_HUD;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Maps the item ids of legendary sigil and relic variants to the item ids of their exotic
    /// counterparts. When a legendary sigil or the Legendary Relic is used, the API reports the
    /// legendary variant item (for example "Superior Sigil of Force" with id 91439), and all of
    /// those variants share the same generic legendary icon. The exotic counterpart provides the
    /// icon of the selected sigil or relic.
    /// </summary>
    internal static class LegendaryItemMap
    {
        private const string ResourceName = "entrhopi.SigilRelicHUD.LegendaryItemMap.json";

        private static readonly Logger Logger = Logger.GetLogger(typeof(LegendaryItemMap));

        private static readonly IReadOnlyDictionary<int, int> Map = Load();

        public static bool TryGetBaseItemId(int legendaryItemId, out int baseItemId) {
            return Map.TryGetValue(legendaryItemId, out baseItemId);
        }

        private static IReadOnlyDictionary<int, int> Load() {
            try {
                Assembly assembly = typeof(LegendaryItemMap).Assembly;

                using (Stream stream = assembly.GetManifestResourceStream(ResourceName)) {
                    if (stream == null) {
                        Logger.Warn("Legendary item map resource {resourceName} was not found.", ResourceName);
                        return new Dictionary<int, int>();
                    }

                    using (var reader = new StreamReader(stream)) {
                        Dictionary<int, int> map = JsonConvert.DeserializeObject<Dictionary<int, int>>(reader.ReadToEnd());

                        return map ?? new Dictionary<int, int>();
                    }
                }
            } catch (Exception ex) {
                Logger.Warn(ex, "Could not load the legendary item map.");
                return new Dictionary<int, int>();
            }
        }
    }
}
