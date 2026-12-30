using Blish_HUD;
using Gw2Sharp;
using Gw2Sharp.WebApi.V2.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace entrhopi.SigilRelicHUD
{
    internal enum EquipmentGroupKind
    {
        WeaponSet1,
        WeaponSet2,
        AquaticSet1,
        AquaticSet2,
        Relic
    }

    /// <summary>
    /// A weapon equipped in one of the active weapon slots.
    /// </summary>
    internal sealed class EquippedWeapon
    {
        public string Slot { get; set; }
        public int ItemId { get; set; }
        public int[] Upgrades { get; set; } = Array.Empty<int>();
    }

    /// <summary>
    /// The sigils and relic currently equipped on a character (active equipment tab only).
    /// </summary>
    internal sealed class CharacterEquipment
    {
        public const int LegendaryRelicItemId = 101582;

        private static readonly string[] WeaponSlotNames = {
            "WeaponA1",
            "WeaponA2",
            "WeaponB1",
            "WeaponB2",
            "WeaponAquaticA",
            "WeaponAquaticB"
        };

        public string CharacterName { get; set; }
        public int[] WeaponSet1Sigils { get; set; } = Array.Empty<int>();
        public int[] WeaponSet2Sigils { get; set; } = Array.Empty<int>();
        public int[] AquaticSigils { get; set; } = Array.Empty<int>();
        public int? RelicItemId { get; set; }
        public EquippedWeapon[] Weapons { get; set; } = Array.Empty<EquippedWeapon>();

        /// <summary>
        /// Diagnostic description of the Relic slot entry as returned by the API.
        /// </summary>
        [JsonIgnore]
        public string RelicSlotDetails { get; set; }

        [JsonIgnore]
        public IEnumerable<int> AllItemIds {
            get {
                IEnumerable<int> ids = this.WeaponSet1Sigils
                                           .Concat(this.WeaponSet2Sigils)
                                           .Concat(this.AquaticSigils);

                if (this.RelicItemId.HasValue) {
                    ids = ids.Concat(new[] { this.RelicItemId.Value });
                }

                ids = ids.Concat(this.Weapons.Select(weapon => weapon.ItemId));

                return ids.Where(id => id > 0).Distinct();
            }
        }

        public static CharacterEquipment FromApi(string characterName, CharactersEquipment equipment) {
            var bySlot = new Dictionary<string, CharacterEquipmentItem>(StringComparer.Ordinal);

            if (equipment?.Equipment != null) {
                foreach (CharacterEquipmentItem entry in equipment.Equipment) {
                    if (entry == null || !IsInActiveTab(entry.Location)) continue;

                    string slot = entry.Slot?.RawValue;

                    if (string.IsNullOrEmpty(slot) || bySlot.ContainsKey(slot)) continue;

                    bySlot[slot] = entry;
                }
            }

            CharacterEquipmentItem relicEntry;
            bySlot.TryGetValue("Relic", out relicEntry);

            var weapons = new List<EquippedWeapon>();

            foreach (string slotName in WeaponSlotNames) {
                CharacterEquipmentItem weaponEntry;

                if (!bySlot.TryGetValue(slotName, out weaponEntry) || weaponEntry.Id <= 0) continue;

                weapons.Add(new EquippedWeapon {
                    Slot     = slotName,
                    ItemId   = weaponEntry.Id,
                    Upgrades = weaponEntry.Upgrades != null
                                   ? weaponEntry.Upgrades.Where(id => id > 0).ToArray()
                                   : Array.Empty<int>()
                });
            }

            return new CharacterEquipment {
                CharacterName    = characterName,
                WeaponSet1Sigils = CollectSigils(bySlot, "WeaponA1", "WeaponA2"),
                WeaponSet2Sigils = CollectSigils(bySlot, "WeaponB1", "WeaponB2"),
                AquaticSigils    = CollectSigils(bySlot, "WeaponAquaticA", "WeaponAquaticB"),
                RelicItemId      = ResolveRelicItemId(relicEntry),
                Weapons          = weapons.ToArray(),
                RelicSlotDetails = DescribeRelicEntry(relicEntry)
            };
        }

        private static string DescribeRelicEntry(CharacterEquipmentItem relicEntry) {
            if (relicEntry == null) return "none";

            string stats = relicEntry.Stats == null
                               ? "none"
                               : $"{relicEntry.Stats.Id} {JsonConvert.SerializeObject(relicEntry.Stats.Attributes)}";

            return $"id={relicEntry.Id} slot={relicEntry.Slot?.RawValue} location={relicEntry.Location?.RawValue} "
                 + $"upgrades=[{string.Join(",", relicEntry.Upgrades ?? (IReadOnlyList<int>)Array.Empty<int>())}] "
                 + $"infusions=[{string.Join(",", relicEntry.Infusions ?? (IReadOnlyList<int>)Array.Empty<int>())}] "
                 + $"tabs=[{string.Join(",", relicEntry.Tabs ?? (IReadOnlyList<int>)Array.Empty<int>())}] stats={stats}";
        }

        private static bool IsInActiveTab(ApiEnum<ItemEquipmentLocationType> location) {
            if (location == null) return true;

            // Entries from inactive equipment tabs are stored in the legendary armory.
            return location.Value != ItemEquipmentLocationType.Armory
                && location.Value != ItemEquipmentLocationType.LegendaryArmory;
        }

        private static int[] CollectSigils(Dictionary<string, CharacterEquipmentItem> bySlot, params string[] slotNames) {
            var sigils = new List<int>(2);

            foreach (string slotName in slotNames) {
                CharacterEquipmentItem entry;

                if (!bySlot.TryGetValue(slotName, out entry) || entry.Upgrades == null) continue;

                foreach (int upgradeId in entry.Upgrades) {
                    if (upgradeId > 0 && sigils.Count < 2) {
                        sigils.Add(upgradeId);
                    }
                }
            }

            return sigils.ToArray();
        }

        private static int? ResolveRelicItemId(CharacterEquipmentItem relicEntry) {
            if (relicEntry == null) return null;

            if (relicEntry.Id == LegendaryRelicItemId) {
                // The Legendary Relic takes on the selected relic effect. Depending on the API schema the
                // selected relic is reported as the equipped item itself or as the first upgrade.
                if (relicEntry.Upgrades != null) {
                    int selectedRelicId = relicEntry.Upgrades.FirstOrDefault(id => id > 0);

                    if (selectedRelicId > 0) {
                        return selectedRelicId;
                    }
                }
            }

            return relicEntry.Id > 0 ? relicEntry.Id : (int?)null;
        }
    }

    /// <summary>
    /// Display information for an equipped sigil or relic, resolved from /v2/items.
    /// </summary>
    internal sealed class ItemInfo
    {
        private static readonly Regex LineBreakRegex = new Regex(@"<br\s*/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex MarkupTagRegex = new Regex(@"<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex MultiLineBreakRegex = new Regex(@"\n{3,}", RegexOptions.Compiled);

        public int Id { get; set; }
        public string Name { get; set; }
        public string IconUrl { get; set; }
        public string Effect { get; set; }
        public string Rarity { get; set; }
        public bool IsRelic { get; set; }
        public bool IsTwoHanded { get; set; }

        public static ItemInfo FromApi(Item item) {
            if (item == null) return null;

            string effect = null;
            var upgradeComponent = item as ItemUpgradeComponent;

            if (upgradeComponent != null) {
                // Sigil effects are not part of the item description but of the infix upgrade buff.
                effect = CleanText(upgradeComponent.Details?.InfixUpgrade?.Buff?.Description);
            } else {
                // Relics and other items describe their effect in the item description.
                effect = CleanText(item.Description);
            }

            var weapon = item as ItemWeapon;

            return new ItemInfo {
                Id         = item.Id,
                Name       = item.Name,
                IconUrl    = item.Icon.Url?.ToString(),
                Effect     = effect,
                Rarity     = item.Rarity?.RawValue,
                IsRelic    = string.Equals(item.Type?.RawValue, "Relic", StringComparison.OrdinalIgnoreCase),
                IsTwoHanded = weapon != null && IsTwoHandedWeapon(weapon.Details?.Type)
            };
        }

        private static bool IsTwoHandedWeapon(ApiEnum<ItemWeaponType> weaponType) {
            if (weaponType == null) return false;

            switch (weaponType.Value) {
                case ItemWeaponType.Greatsword:
                case ItemWeaponType.Hammer:
                case ItemWeaponType.LongBow:
                case ItemWeaponType.Rifle:
                case ItemWeaponType.ShortBow:
                case ItemWeaponType.Staff:
                case ItemWeaponType.Harpoon:
                case ItemWeaponType.Speargun:
                case ItemWeaponType.Trident:
                case ItemWeaponType.ToyTwoHanded:
                    return true;
                default:
                    return false;
            }
        }

        public static string CleanText(string text) {
            if (string.IsNullOrWhiteSpace(text)) return null;

            string cleaned = LineBreakRegex.Replace(text, "\n");
            cleaned = MarkupTagRegex.Replace(cleaned, string.Empty);
            cleaned = cleaned.Replace("&nbsp;", " ")
                             .Replace("&amp;", "&")
                             .Replace("&lt;", "<")
                             .Replace("&gt;", ">")
                             .Replace("&quot;", "\"");
            cleaned = MultiLineBreakRegex.Replace(cleaned, "\n\n").Trim();

            return cleaned.Length > 0 ? cleaned : null;
        }
    }
}
