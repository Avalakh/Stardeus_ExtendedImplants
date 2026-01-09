using System.Reflection;
using Game.Systems.BodyParts;
using Game.Data;
using Game.Systems.Items;
using HarmonyLib;
using Game.Components;
using KL.Utils;
using Game;

namespace ExtendedImplants.Patches {
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(ObjData) })]
    public static class HappinessChipMoodPatch {
        static void Postfix(BodyPartSlot __instance, GameState s, ObjData partData) {
            // Проверяем, установлен ли имплант HappinessChip
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/HappinessChip" && !implantDefId.Contains("HappinessChip")) {
                return;
            }
            
            // Получаем Entity существа
            var entity = __instance.Body?.Owner?.Being;
            if (entity == null) {
                return;
            }
            
            // Ищем компонент HappinessChipComp на Entity существа
            var happinessComp = entity.GetComponent<HappinessChipComp>();
            
            // Если компонент не найден, создаем его
            if (happinessComp == null) {
                // Получаем конфигурацию компонента из определения Obj
                ComponentConfig compConfig = null;
                if (partData?.Obj?.Definition != null) {
                    var objDef = partData.Obj.Definition;
                    if (objDef.Components != null) {
                        foreach (var cfg in objDef.Components) {
                            if (cfg.Component == "HappinessChip" || cfg.Component == "HappinessChipComp") {
                                compConfig = cfg;
                                break;
                            }
                        }
                    }
                }
                
                // Если не нашли в Obj, создаем базовую конфигурацию
                if (compConfig == null) {
                    compConfig = new ComponentConfig {
                        Component = "HappinessChip",
                        Properties = new SerializableProperty[0]
                    };
                }
                
                // Создаем компонент
                var createdComp = The.Defs.CreateComponent(compConfig, entity);
                if (createdComp != null && createdComp is HappinessChipComp createdHappinessComp) {
                    // Устанавливаем Config вручную через reflection
                    var configField = typeof(BaseComponent<HappinessChipComp>).GetField("Config", 
                        BindingFlags.NonPublic | BindingFlags.Instance);
                    if (configField != null) {
                        configField.SetValue(createdHappinessComp, compConfig);
                    }
                    
                    // Устанавливаем entity и S вручную через reflection
                    var entityField = typeof(BaseComponent<HappinessChipComp>).GetField("entity", 
                        BindingFlags.NonPublic | BindingFlags.Instance);
                    var sField = typeof(BaseComponent<HappinessChipComp>).GetField("S", 
                        BindingFlags.NonPublic | BindingFlags.Instance);
                    if (entityField != null) {
                        entityField.SetValue(createdHappinessComp, entity);
                    }
                    if (sField != null && entity != null) {
                        sField.SetValue(createdHappinessComp, entity.S);
                    }
                    
                    // Вызываем OnConfig перед добавлением
                    var onConfigMethod = typeof(HappinessChipComp).GetMethod("OnConfig", 
                        BindingFlags.NonPublic | BindingFlags.Instance);
                    if (onConfigMethod != null) {
                        onConfigMethod.Invoke(createdHappinessComp, null);
                    }
                    
                    // Добавляем компонент на Entity
                    if (entity.AddComponent(createdHappinessComp)) {
                        // Инициализируем счетчик проверки
                        createdHappinessComp.lastCheckTick = s.Ticks;
                        
                        // Вызываем OnReady и OnLateReady для инициализации
                        var onReadyMethod = typeof(HappinessChipComp).GetMethod("OnReady", 
                            BindingFlags.Public | BindingFlags.Instance);
                        var onLateReadyMethod = typeof(HappinessChipComp).GetMethod("OnLateReady", 
                            BindingFlags.Public | BindingFlags.Instance);
                        
                        if (onReadyMethod != null) {
                            onReadyMethod.Invoke(createdHappinessComp, new object[] { false });
                        }
                        if (onLateReadyMethod != null) {
                            onLateReadyMethod.Invoke(createdHappinessComp, new object[] { false });
                        }
                    }
                }
            }
        }
    }
}
