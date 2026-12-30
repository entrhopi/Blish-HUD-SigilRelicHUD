using System;
using System.Collections.Generic;

namespace entrhopi.SigilRelicHUD
{
    /// <summary>
    /// Expands the equipped weapons of a weapon group into sigil slot positions. A 0 marks an
    /// empty sigil slot on an equipped weapon that has no sigil applied.
    /// </summary>
    internal static class EquipmentSlots
    {
        public static List<int> GetSigilSlots(CharacterEquipment equipment, EquipmentGroupKind group, Func<int, ItemInfo> getItemInfo) {
            var slots = new List<int>();

            if (equipment == null || equipment.Weapons == null) return slots;

            string[] slotNames;

            switch (group) {
                case EquipmentGroupKind.WeaponSet1:
                    slotNames = new[] { "WeaponA1", "WeaponA2" };
                    break;
                case EquipmentGroupKind.WeaponSet2:
                    slotNames = new[] { "WeaponB1", "WeaponB2" };
                    break;
                case EquipmentGroupKind.AquaticSet1:
                    slotNames = new[] { "WeaponAquaticA" };
                    break;
                case EquipmentGroupKind.AquaticSet2:
                    slotNames = new[] { "WeaponAquaticB" };
                    break;
                default:
                    return slots;
            }

            foreach (string slotName in slotNames) {
                EquippedWeapon weapon = null;

                foreach (EquippedWeapon candidate in equipment.Weapons) {
                    if (candidate != null && string.Equals(candidate.Slot, slotName, StringComparison.Ordinal)) {
                        weapon = candidate;
                        break;
                    }
                }

                if (weapon == null) continue;

                int[] upgrades = weapon.Upgrades ?? Array.Empty<int>();
                ItemInfo weaponInfo = getItemInfo != null ? getItemInfo(weapon.ItemId) : null;
                int expectedSlots;

                if (weaponInfo != null) {
                    expectedSlots = weaponInfo.IsTwoHanded ? 2 : 1;
                } else {
                    // Without the weapon item details, assume the number of applied sigils.
                    expectedSlots = Math.Max(1, upgrades.Length);
                }

                for (int i = 0; i < expectedSlots; i++) {
                    int sigilId = i < upgrades.Length ? upgrades[i] : 0;
                    slots.Add(sigilId > 0 ? sigilId : 0);
                }
            }

            return slots;
        }
    }
}
