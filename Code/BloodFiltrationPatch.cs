using System.Reflection;
using Game.Systems.BodyParts;
using Game.Data;
using Game.Systems.Items;
using HarmonyLib;
using Game.Utils;
using Game.Constants;
using KL.Utils;
using Game;
using Game.Systems.Creatures;
using UnityEngine;
using Game.Systems.Stats;
using ExtendedImplants.Utils;

namespace ExtendedImplants.Patches {
    /// <summary>
    /// Патч для применения модификатора фильтрации крови
    /// для импланта Фильтрация крови
    /// </summary>
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(BodyPartDef), typeof(BodyPartState) })]
    public static class BloodFiltrationInstallPatch {
        static void Postfix(BodyPartSlot __instance) {
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/BloodFiltration" && !implantDefId.Contains("BloodFiltration")) {
                return;
            }
            
            // Определяем уровень и множитель импланта
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            float multiplier = ImplantLevelUtils.GetLevelMultiplierFromDef(__instance.InstalledDef);
            // Получаем базовое значение из конфигурации JSON
            float baseValue = ImplantLevelUtils.GetBaseValue(implantDefId);
            // Получаем качество предмета
            float quality = __instance.Quality;
            
            // Вычисляем значение фильтрации: базовое значение * уровень * множитель * качество
            float filterValue = ImplantLevelUtils.CalculateEffectValue(baseValue, level, multiplier, quality);
            
            // Применяем модификатор
            var statsBeing = __instance.Body?.Owner?.StatsBeing;
            if (statsBeing == null) {
                return;
            }
            
            // Обновляем модификатор фильтрации крови
            UpdateBloodFilterModifier(__instance, statsBeing, filterValue);
            
            // Применяем модификатор
            statsBeing.BloodFilterRate?.Apply();
        }
        
        internal static void UpdateBloodFilterModifier(BodyPartSlot slot, StatsBeing statsBeing, float filterValue) {
            if (slot?.InstalledDef == null || statsBeing == null) {
                return;
            }
            
            // Получаем имя импланта для идентификации модификаторов
            string implantNameT = slot.InstalledDef.NameT;
            
            // Обновляем модификатор в определении импланта
            if (slot.InstalledDef.AddsStatModifiers != null) {
                foreach (var modifier in slot.InstalledDef.AddsStatModifiers) {
                    if (modifier.Component == "BloodFilterRate") {
                        // Обновляем значение модификатора в определении
                        if (modifier.Properties != null) {
                            foreach (var prop in modifier.Properties) {
                                object key = prop.Key;
                                bool isValueKey = false;
                                
                                if (key is string) {
                                    isValueKey = ((string)key) == "Value";
                                } else if (key is int) {
                                    isValueKey = ((int)key) == Hashes.S("Value");
                                }
                                
                                if (isValueKey) {
                                    prop.Float = filterValue;
                                }
                            }
                        }
                    }
                }
            }
            
            // Обновляем уже примененные модификаторы в StatsBeing
            var stat = statsBeing.BloodFilterRate;
            if (stat?.Modifiers != null) {
                // Находим и удаляем модификаторы от этого импланта
                var modifiersToRemove = new System.Collections.Generic.List<StatModifier>();
                foreach (var mod in stat.Modifiers) {
                    if (mod != null && mod.NameT == implantNameT) {
                        modifiersToRemove.Add(mod);
                    }
                }
                
                // Удаляем старые модификаторы
                foreach (var mod in modifiersToRemove) {
                    stat.RemoveModifier(mod, warnIfMissing: false);
                }
                
                // Добавляем новый модификатор с правильным значением
                var newModifier = StatModifier.Add(filterValue, implantNameT);
                stat.AddModifier(newModifier, applyImmediately: true);
            }
        }
    }
    
    /// <summary>
    /// Дополнительный патч для метода InstallPart с ObjData
    /// </summary>
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(ObjData) })]
    public static class BloodFiltrationInstallPatchObjData {
        static void Postfix(BodyPartSlot __instance) {
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/BloodFiltration" && !implantDefId.Contains("BloodFiltration")) {
                return;
            }
            
            // Определяем уровень и множитель импланта
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            float multiplier = ImplantLevelUtils.GetLevelMultiplierFromDef(__instance.InstalledDef);
            float baseValue = ImplantLevelUtils.GetBaseValue(implantDefId);
            float quality = __instance.Quality;
            
            float filterValue = ImplantLevelUtils.CalculateEffectValue(baseValue, level, multiplier, quality);
            
            var statsBeing = __instance.Body?.Owner?.StatsBeing;
            if (statsBeing == null) {
                return;
            }
            
            BloodFiltrationInstallPatch.UpdateBloodFilterModifier(__instance, statsBeing, filterValue);
            statsBeing.BloodFilterRate?.Apply();
        }
    }
}
