using System.Reflection;
using System.Collections.Generic;
using Game.Systems.BodyParts;
using Game.Systems.Creatures;
using Game.Data;
using HarmonyLib;
using Game.Components;
using Game.Utils;
using Game.Constants;
using KL.Utils;
using Game;

namespace ExtendedImplants.Patches {
    [HarmonyPatch(typeof(BodyData), nameof(BodyData.TryDeserialize))]
    public static class BodyDataLoadPatch {
        static void Postfix(BeingData owner, BodyData d, ref Body body, ref bool __result) {
            // В Harmony для методов с out параметрами, параметр передается как ref в Postfix
            // __result содержит возвращаемое значение (bool)
            
            if (!__result || body == null || d == null || d.Slots == null) {
                return;
            }
            
            // Ищем сохраненные слоты сплиттера в BodyData
            var splitterSlotsData = new List<BodyPartSlotData>();
            BodyPartSlot splitterSlot = null;
            
            foreach (var slotData in d.Slots) {
                if (string.IsNullOrEmpty(slotData.Id)) {
                    continue;
                }
                
                // Проверяем, является ли это слотом сплиттера (дополнительные слоты для имплантов)
                if (slotData.Id.StartsWith("SplitterImplantSlot") && slotData.Id.Contains("Slot")) {
                    splitterSlotsData.Add(slotData);
                }
                // Ищем основной слот сплиттера (имплант сплиттера) - проверяем по ID слота, а не по установленному импланту
                // Основной слот сплиттера будет иметь обычный ID слота вида (например, "Implant") и установленный имплант SplitterImplant
                else if (slotData.InstalledId == "Implant/SplitterImplant" || 
                         (slotData.InstalledId != null && slotData.InstalledId.Contains("SplitterImplant"))) {
                    // Находим соответствующий слот в body по ID
                    if (body.TryGetSlot(slotData.Id, out var foundSlot)) {
                        splitterSlot = foundSlot;
                    }
                }
            }
            
            if (splitterSlotsData.Count == 0) {
                // Нет сохраненных слотов сплиттера
                return;
            }
            
            // Если splitterSlot не найден, пытаемся найти его в body
            if (splitterSlot == null) {
                foreach (var slot in body.Slots) {
                    if (slot?.InstalledDef != null) {
                        var implantDefId = slot.InstalledDef.Id;
                        if (implantDefId == "Implant/SplitterImplant" || implantDefId.Contains("SplitterImplant")) {
                            splitterSlot = slot;
                            break;
                        }
                    }
                }
            }
            
            if (splitterSlot == null) {
                return;
            }
            
            var entity = owner?.Being;
            if (entity == null) {
                return;
            }
            
            // Получаем тип "Implant" для создания слотов
            var implantType = BodyPartType.Get("Implant");
            if (implantType == null) {
                return;
            }
            
            // Проверяем, какие слоты уже существуют в body
            var existingSlots = new Dictionary<string, BodyPartSlot>();
            foreach (var slot in body.Slots) {
                if (slot != null && !string.IsNullOrEmpty(slot.Id)) {
                    existingSlots[slot.Id] = slot;
                }
            }
            
            // Создаем недостающие слоты сплиттера
            var slotConstructor = typeof(BodyPartSlot).GetConstructor(
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                new System.Type[] { typeof(string), typeof(Body), typeof(BodyPartType) },
                null);
            
            if (slotConstructor == null) {
                return;
            }
            
            var slotsToAdd = new List<BodyPartSlot>();
            var newSlotsArray = new List<BodyPartSlot>(body.Slots);
            
            foreach (var slotData in splitterSlotsData) {
                if (existingSlots.TryGetValue(slotData.Id, out var existingSlot)) {
                    // Слот уже существует, просто восстанавливаем его данные
                    BodyPartSlotData.TryDeserialize(slotData, existingSlot);
                    slotsToAdd.Add(existingSlot);
                } else {
                    // Создаем новый слот
                    var newSlot = (BodyPartSlot)slotConstructor.Invoke(new object[] { slotData.Id, body, implantType });
                    
                    // Исправляем SideH и SideT
                    var sideHField = typeof(BodyPartSlot).GetField("SideH", 
                        BindingFlags.Public | BindingFlags.Instance);
                    var sideTField = typeof(BodyPartSlot).GetField("SideT", 
                        BindingFlags.Public | BindingFlags.Instance);
                    var nameTField = typeof(BodyPartSlot).GetField("NameT", 
                        BindingFlags.Public | BindingFlags.Instance);
                    
                    if (sideHField != null) {
                        sideHField.SetValue(newSlot, 0);
                    }
                    if (sideTField != null) {
                        sideTField.SetValue(newSlot, null);
                    }
                    if (nameTField != null) {
                        nameTField.SetValue(newSlot, implantType.NameT);
                    }
                    
                    // Инициализируем необходимые поля
                    var attachedPartsField = typeof(BodyPartSlot).GetField("AttachedParts", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (attachedPartsField != null) {
                        var attachedParts = attachedPartsField.GetValue(newSlot);
                        if (attachedParts == null) {
                            attachedPartsField.SetValue(newSlot, new BodyPartSlot[0]);
                        }
                    }
                    
                    // Привязываем слот к импланту сплиттера
                    var attachedToPartField = typeof(BodyPartSlot).GetField("AttachedToPart", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (attachedToPartField != null) {
                        attachedToPartField.SetValue(newSlot, splitterSlot);
                    }
                    
                    // Добавляем слот в AttachedParts импланта сплиттера
                    if (attachedPartsField != null) {
                        var splitterAttachedParts = attachedPartsField.GetValue(splitterSlot) as BodyPartSlot[];
                        if (splitterAttachedParts != null) {
                            var newAttachedParts = new BodyPartSlot[splitterAttachedParts.Length + 1];
                            System.Array.Copy(splitterAttachedParts, newAttachedParts, splitterAttachedParts.Length);
                            newAttachedParts[splitterAttachedParts.Length] = newSlot;
                            attachedPartsField.SetValue(splitterSlot, newAttachedParts);
                        } else {
                            attachedPartsField.SetValue(splitterSlot, new BodyPartSlot[] { newSlot });
                        }
                    }
                    
                    // Восстанавливаем данные слота
                    BodyPartSlotData.TryDeserialize(slotData, newSlot);
                    
                    // Добавляем новый слот в массив
                    newSlotsArray.Add(newSlot);
                    slotsToAdd.Add(newSlot);
                }
            }
            
            // Заменяем массив слотов через reflection
            var slotsField = typeof(Body).GetField("Slots", BindingFlags.Public | BindingFlags.Instance);
            if (slotsField != null) {
                slotsField.SetValue(body, newSlotsArray.ToArray());
            } else {
                return;
            }
            
            // Сохраняем ссылки на созданные слоты в BodyPartSlotInstallPatch
            BodyPartSlotInstallPatch.RestoreSplitterSlotsAfterLoad(entity.Id, slotsToAdd);
            
            // Обновляем компонент ImplantSplitterComp, если он существует
            var splitterComp = entity.GetComponent<ImplantSplitterComp>();
            if (splitterComp != null) {
                var setSlotsMethod = typeof(ImplantSplitterComp).GetMethod("SetSplitterSlots", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (setSlotsMethod != null) {
                    setSlotsMethod.Invoke(splitterComp, new object[] { slotsToAdd });
                }
            }
        }
    }
}
