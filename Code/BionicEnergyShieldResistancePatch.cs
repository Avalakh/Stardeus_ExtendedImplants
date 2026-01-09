using System.Reflection;
using Game.Systems.BodyParts;
using Game.Data;
using Game.Systems.Items;
using HarmonyLib;
using Game.Components;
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
    /// Патч для применения модификатора сопротивлений +5
    /// для импланта Бионический энергощит
    /// 
    /// Проблема: Модификаторы добавляются через AddStatModifiers(), но Apply() не вызывается
    /// сразу, из-за чего итоговое сопротивление рассчитывается неверно.
    /// Решение: Принудительно применяем модификаторы сопротивления после установки импланта.
    /// </summary>
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(BodyPartDef), typeof(BodyPartState) })]
    public static class BionicEnergyShieldInstallPatch {
        static void Postfix(BodyPartSlot __instance) {
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/BionicEnergyShield" && !implantDefId.Contains("BionicEnergyShield")) {
                return;
            }
            
            // Определяем уровень и множитель импланта
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            float multiplier = ImplantLevelUtils.GetLevelMultiplierFromDef(__instance.InstalledDef);
            // Получаем базовое значение из конфигурации JSON
            float baseValue = ImplantLevelUtils.GetBaseValue(implantDefId);
            // Получаем качество предмета
            float quality = __instance.Quality;
            
            // Логирование для отладки
            D.Log("ExtendedImplants: BionicEnergyShield - ID: {0}, Level: {1}, BaseValue: {2}, Multiplier: {3}, Quality: {4}", 
                implantDefId, level, baseValue, multiplier, quality);
            
            // Вычисляем значение сопротивления: базовое значение * уровень * множитель * качество, округление вверх
            // quality уже в диапазоне 0-1 (не 0-100)
            float resistanceValue = ImplantLevelUtils.CalculateEffectValue(baseValue, level, multiplier, quality);
            
            D.Log("ExtendedImplants: BionicEnergyShield - Calculated resistance: {0}", resistanceValue);
            
            // Принудительно применяем модификаторы сопротивления
            // Это гарантирует, что они будут учтены в итоговом сопротивлении
            var statsBeing = __instance.Body?.Owner?.StatsBeing;
            if (statsBeing == null) {
                return;
            }
            
            // Обновляем модификаторы сопротивления с учетом уровня
            UpdateResistanceModifiers(__instance, statsBeing, resistanceValue);
            
            // Применяем модификаторы для всех типов сопротивления
            statsBeing.ArmorEnergy?.Apply();
            statsBeing.ArmorBlunt?.Apply();
            statsBeing.ArmorPiercing?.Apply();
            statsBeing.ArmorSharp?.Apply();
        }
        
        internal static void UpdateResistanceModifiers(BodyPartSlot slot, Game.Systems.Stats.StatsBeing statsBeing, float resistanceValue) {
            if (slot?.InstalledDef == null || statsBeing == null) {
                return;
            }
            
            // Получаем имя импланта для идентификации модификаторов
            string implantNameT = slot.InstalledDef.NameT;
            
            // Обновляем модификаторы в определении импланта
            if (slot.InstalledDef.AddsStatModifiers != null) {
                foreach (var modifier in slot.InstalledDef.AddsStatModifiers) {
                    if (modifier.Component == "ArmorEnergy" || modifier.Component == "ArmorBlunt" || 
                        modifier.Component == "ArmorPiercing" || modifier.Component == "ArmorSharp") {
                        // Обновляем значение модификатора в определении
                        if (modifier.Properties != null) {
                            foreach (var prop in modifier.Properties) {
                                // Проверяем ключ как строку или как хеш
                                object key = prop.Key;
                                bool isValueKey = false;
                                
                                if (key is string) {
                                    isValueKey = ((string)key) == "Value";
                                } else if (key is int) {
                                    isValueKey = ((int)key) == Hashes.S("Value");
                                }
                                
                                if (isValueKey) {
                                    prop.Float = resistanceValue;
                                }
                            }
                        }
                    }
                }
            }
            
            // Обновляем уже примененные модификаторы в StatsBeing
            // Удаляем старые модификаторы и добавляем новые с правильными значениями
            string[] armorComponents = { "ArmorEnergy", "ArmorBlunt", "ArmorPiercing", "ArmorSharp" };
            Game.Systems.Stats.Stat[] armorStats = { 
                statsBeing.ArmorEnergy, 
                statsBeing.ArmorBlunt, 
                statsBeing.ArmorPiercing, 
                statsBeing.ArmorSharp 
            };
            
            for (int i = 0; i < armorComponents.Length; i++) {
                var stat = armorStats[i];
                if (stat?.Modifiers != null) {
                    // Находим и удаляем модификаторы от этого импланта
                    var modifiersToRemove = new System.Collections.Generic.List<Game.Systems.Stats.StatModifier>();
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
                    var newModifier = Game.Systems.Stats.StatModifier.Add(resistanceValue, implantNameT);
                    stat.AddModifier(newModifier, applyImmediately: true);
                }
            }
        }
    }
    
    /// <summary>
    /// Дополнительный патч для метода InstallPart с ObjData,
    /// чтобы обработать случай установки через объект
    /// </summary>
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(ObjData) })]
    public static class BionicEnergyShieldInstallPatchObjData {
        static void Postfix(BodyPartSlot __instance) {
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/BionicEnergyShield" && !implantDefId.Contains("BionicEnergyShield")) {
                return;
            }
            
            // Определяем уровень и множитель импланта
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            float multiplier = ImplantLevelUtils.GetLevelMultiplierFromDef(__instance.InstalledDef);
            // Получаем базовое значение из конфигурации JSON
            float baseValue = ImplantLevelUtils.GetBaseValue(implantDefId);
            // Получаем качество предмета
            float quality = __instance.Quality;
            
            // Логирование для отладки
            D.Log("ExtendedImplants: BionicEnergyShield (ObjData) - ID: {0}, Level: {1}, BaseValue: {2}, Multiplier: {3}, Quality: {4}", 
                implantDefId, level, baseValue, multiplier, quality);
            
            // Вычисляем значение сопротивления: базовое значение * уровень * множитель * качество, округление вверх
            // quality уже в диапазоне 0-1 (не 0-100)
            float resistanceValue = ImplantLevelUtils.CalculateEffectValue(baseValue, level, multiplier, quality);
            
            D.Log("ExtendedImplants: BionicEnergyShield (ObjData) - Calculated resistance: {0}", resistanceValue);
            
            // Принудительно применяем модификаторы сопротивления
            var statsBeing = __instance.Body?.Owner?.StatsBeing;
            if (statsBeing == null) {
                return;
            }
            
            // Обновляем модификаторы сопротивления с учетом уровня
            BionicEnergyShieldInstallPatch.UpdateResistanceModifiers(__instance, statsBeing, resistanceValue);
            
            // Применяем модификаторы для всех типов сопротивления
            statsBeing.ArmorEnergy?.Apply();
            statsBeing.ArmorBlunt?.Apply();
            statsBeing.ArmorPiercing?.Apply();
            statsBeing.ArmorSharp?.Apply();
        }
    }
}
