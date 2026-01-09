using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.BodyParts;
using HarmonyLib;
using Game.Components;
using Game.Data;
using Game.Utils;
using KL.Utils;
using ExtendedImplants.Patches;

namespace ExtendedImplants.Patches {
    // Патч для отслеживания удаления импланта сплиттера
    // Патчим метод TryRemovePart через Prefix и Postfix
    // Prefix удаляет импланты из слотов сплиттера и сами слоты ПЕРЕД удалением сплиттера
    // Postfix очищает оставшиеся ссылки (компонент, словарь)
    // Примечание: Этот патч применяется явно в HarmonyInit из-за проблем с out параметрами
    public static class BodyPartSlotRemovePatch {
        // Временное хранилище для entityId между Prefix и Postfix
        private static System.Collections.Generic.Dictionary<BodyPartSlot, int> entityIds = 
            new System.Collections.Generic.Dictionary<BodyPartSlot, int>();
        
        static void Prefix(BodyPartSlot __instance, GameState s, out bool __state) {
            __state = false;
            
            // Проверяем, является ли удаляемый имплант сплитером
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId == "Implant/SplitterImplant" || 
                (implantDefId != null && implantDefId.Contains("SplitterImplant"))) {
                __state = true;
                
                var body = __instance.Body;
                if (body == null) {
                    return;
                }
                
                var entity = body.Owner?.Being;
                if (entity == null) {
                    return;
                }
                
                // Сохраняем entityId для использования в Postfix
                entityIds[__instance] = entity.Id;
                
                // Получаем список слотов сплиттера ДО удаления импланта
                var splitterSlots = BodyPartSlotInstallPatch.GetSplitterSlots(entity.Id);
                if (splitterSlots == null || splitterSlots.Count == 0) {
                    return;
                }
                
                // Фильтруем только те слоты, которые действительно привязаны к этому импланту сплиттера
                var slotsToRemove = splitterSlots
                    .Where(slot => slot != null && slot.AttachedToPart == __instance)
                    .ToList();
                
                if (slotsToRemove.Count == 0) {
                    // Если нет слотов, привязанных к этому импланту, возможно это другой имплант сплиттера
                    // или слоты уже были удалены. Проверяем все слоты сплиттера для этого entity
                    slotsToRemove = splitterSlots.Where(slot => slot != null).ToList();
                }
                
                if (slotsToRemove.Count == 0) {
                    return;
                }
                
                // ШАГ 1: Удаляем импланты из слотов сплиттера ПЕРЕД удалением сплиттера
                foreach (var splitterSlot in slotsToRemove) {
                    if (splitterSlot == null) {
                        continue;
                    }
                    
                    // Проверяем, есть ли установленный имплант в слоте
                    if (splitterSlot.InstalledDef != null && !splitterSlot.IsPartRemoved) {
                        // Удаляем имплант стандартным методом
                        splitterSlot.TryRemovePart(s, out var spawnedImplant);
                    }
                }
                
                // ШАГ 2: Удаляем слоты из AttachedParts импланта сплиттера и очищаем AttachedToPart
                var attachedPartsField = typeof(BodyPartSlot).GetField("AttachedParts", 
                    BindingFlags.Public | BindingFlags.Instance);
                var attachedToPartField = typeof(BodyPartSlot).GetField("AttachedToPart", 
                    BindingFlags.Public | BindingFlags.Instance);
                
                if (attachedPartsField != null) {
                    var currentAttachedParts = attachedPartsField.GetValue(__instance) as BodyPartSlot[];
                    if (currentAttachedParts != null && currentAttachedParts.Length > 0) {
                        // Создаем новый массив без слотов сплиттера
                        var attachedPartsToKeep = currentAttachedParts
                            .Where(slot => slot != null && !slotsToRemove.Contains(slot))
                            .ToArray();
                        attachedPartsField.SetValue(__instance, attachedPartsToKeep);
                    }
                }
                
                // Очищаем AttachedToPart у каждого слота сплиттера
                if (attachedToPartField != null) {
                    foreach (var splitterSlot in slotsToRemove) {
                        if (splitterSlot != null) {
                            attachedToPartField.SetValue(splitterSlot, null);
                        }
                    }
                }
                
                // ШАГ 3: Удаляем слоты из Body.Slots ПЕРЕД удалением сплиттера
                var currentSlots = body.Slots;
                if (currentSlots != null && currentSlots.Length > 0) {
                    var slotsToKeep = currentSlots
                        .Where(slot => slot != null && !slotsToRemove.Contains(slot))
                        .ToArray();
                    
                    var slotsField = typeof(Body).GetField("Slots", BindingFlags.Public | BindingFlags.Instance);
                    if (slotsField != null) {
                        slotsField.SetValue(body, slotsToKeep);
                    }
                }
                
                // ШАГ 4: Удаляем ссылки на удаленные слоты из словаря
                // Обновляем словарь, оставляя только те слоты, которые не были удалены
                var remainingSlots = splitterSlots
                    .Where(slot => slot != null && !slotsToRemove.Contains(slot))
                    .ToList();
                
                if (remainingSlots.Count == 0) {
                    // Если все слоты удалены, удаляем запись из словаря
                    BodyPartSlotInstallPatch.RemoveSplitterSlots(entity.Id);
                } else {
                    // Обновляем словарь, оставляя только оставшиеся слоты
                    // Это нужно для случая, если есть несколько имплантов сплиттера
                    // Но в текущей реализации обычно один имплант сплиттера на entity
                    // Поэтому просто удаляем все
                    BodyPartSlotInstallPatch.RemoveSplitterSlots(entity.Id);
                }
                
                // Теперь оригинальный метод TryRemovePart может удалить сам сплитер
            }
        }
        
        static void Postfix(BodyPartSlot __instance, GameState s, Obj spawnedPart, bool __result, bool __state) {
            // Выполняем только если удаление прошло успешно и это был сплитер
            if (!__result || !__state) {
                // Очищаем сохраненный entityId
                entityIds.Remove(__instance);
                return;
            }
            
            // Получаем entityId из временного хранилища
            if (!entityIds.TryGetValue(__instance, out int entityId)) {
                return;
            }
            
            // Очищаем сохраненный entityId
            entityIds.Remove(__instance);
            
            // Пытаемся получить entity и body через __instance.Body
            // После удаления импланта __instance.Body может быть null
            if (__instance.Body == null) {
                // Если body недоступен, просто очищаем словарь и компонент по entityId
                BodyPartSlotInstallPatch.RemoveSplitterSlots(entityId);
                return;
            }
            
            var entity = __instance.Body.Owner?.Being;
            var body = __instance.Body;
            
            if (entity == null || body == null) {
                BodyPartSlotInstallPatch.RemoveSplitterSlots(entityId);
                return;
            }
            
            // Дополнительная проверка: удаляем оставшиеся слоты сплиттера из Body.Slots
            // Это нужно на случай, если оригинальный метод что-то восстановил
            var splitterSlots = BodyPartSlotInstallPatch.GetSplitterSlots(entity.Id);
            var slotsToRemove = new List<BodyPartSlot>();
            
            if (splitterSlots != null && splitterSlots.Count > 0) {
                slotsToRemove.AddRange(splitterSlots);
            }
            
            // Также ищем слоты по ID (на случай, если они не в словаре)
            var currentSlots = body.Slots;
            if (currentSlots != null && currentSlots.Length > 0) {
                var entityIdStr = entity.Id.ToString();
                foreach (var slot in currentSlots) {
                    if (slot != null && slot.Id != null && 
                        slot.Id.StartsWith($"SplitterImplantSlot{entityIdStr}Slot") &&
                        !slotsToRemove.Contains(slot)) {
                        slotsToRemove.Add(slot);
                    }
                }
            }
            
            // Удаляем все найденные слоты сплиттера из Body.Slots
            if (slotsToRemove.Count > 0 && currentSlots != null && currentSlots.Length > 0) {
                var slotsToKeep = currentSlots
                    .Where(slot => slot != null && !slotsToRemove.Contains(slot))
                    .ToArray();
                
                var slotsField = typeof(Body).GetField("Slots", BindingFlags.Public | BindingFlags.Instance);
                if (slotsField != null) {
                    slotsField.SetValue(body, slotsToKeep);
                }
            }
            
            // Удаляем все ссылки на слоты сплиттера из словаря
            BodyPartSlotInstallPatch.RemoveSplitterSlots(entity.Id);
            
            // Очищаем компонент, если он остался
            var splitterComp = entity.GetComponent<ImplantSplitterComp>();
            if (splitterComp != null) {
                entity.RemoveComponent(splitterComp);
            }
        }
    }
}
