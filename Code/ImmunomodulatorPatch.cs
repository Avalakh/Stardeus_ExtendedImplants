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
    /// Патч для применения модификатора скорости увеличения иммунитета
    /// для импланта Имуномодулятор
    /// </summary>
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(BodyPartDef), typeof(BodyPartState) })]
    public static class ImmunomodulatorInstallPatch {
        static void Postfix(BodyPartSlot __instance) {
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/Immunomodulator" && !implantDefId.Contains("Immunomodulator")) {
                return;
            }
            
            // Определяем уровень и множитель импланта
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            float multiplier = ImplantLevelUtils.GetLevelMultiplierFromDef(__instance.InstalledDef);
            // Получаем базовое значение из конфигурации JSON
            float baseValue = ImplantLevelUtils.GetBaseValue(implantDefId);
            // Получаем качество предмета
            float quality = __instance.Quality;
            
            // Вычисляем значение процента: базовое значение * уровень * множитель * качество
            // Для иммуномодулятора базовое значение 1.0 означает 100% увеличение (AddsPercent)
            float immunityPercent = ImplantLevelUtils.CalculateEffectValue(baseValue, level, multiplier, quality);
            
            // Применяем модификатор
            var statsBeing = __instance.Body?.Owner?.StatsBeing;
            if (statsBeing == null) {
                return;
            }
            
            // Обновляем модификатор скорости иммунитета
            UpdateImmunityModifier(__instance, statsBeing, immunityPercent);
            
            // Применяем модификатор
            statsBeing.ImmunityGainRate?.Apply();
        }
        
        internal static void UpdateImmunityModifier(BodyPartSlot slot, StatsBeing statsBeing, float immunityPercent) {
            if (slot?.InstalledDef == null || statsBeing == null) {
                return;
            }
            
            // Получаем имя импланта для идентификации модификаторов
            string implantNameT = slot.InstalledDef.NameT;
            
            // Обновляем модификатор в определении импланта
            if (slot.InstalledDef.AddsStatModifiers != null) {
                foreach (var modifier in slot.InstalledDef.AddsStatModifiers) {
                    if (modifier.Component == "ImmunityGainRate") {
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
                                    prop.Float = immunityPercent;
                                }
                            }
                        }
                    }
                }
            }
            
            // Обновляем уже примененные модификаторы в StatsBeing
            var stat = statsBeing.ImmunityGainRate;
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
                
                // Добавляем новый модификатор с правильным значением (процент)
                var newModifier = StatModifier.AddPercent(immunityPercent, implantNameT);
                stat.AddModifier(newModifier, applyImmediately: true);
            }
        }
    }
    
    /// <summary>
    /// Дополнительный патч для метода InstallPart с ObjData
    /// </summary>
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(ObjData) })]
    public static class ImmunomodulatorInstallPatchObjData {
        static void Postfix(BodyPartSlot __instance) {
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/Immunomodulator" && !implantDefId.Contains("Immunomodulator")) {
                return;
            }
            
            // Определяем уровень и множитель импланта
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            float multiplier = ImplantLevelUtils.GetLevelMultiplierFromDef(__instance.InstalledDef);
            float baseValue = ImplantLevelUtils.GetBaseValue(implantDefId);
            float quality = __instance.Quality;
            
            float immunityPercent = ImplantLevelUtils.CalculateEffectValue(baseValue, level, multiplier, quality);
            
            var statsBeing = __instance.Body?.Owner?.StatsBeing;
            if (statsBeing == null) {
                return;
            }
            
            ImmunomodulatorInstallPatch.UpdateImmunityModifier(__instance, statsBeing, immunityPercent);
            statsBeing.ImmunityGainRate?.Apply();
        }
    }
}
