using System.Reflection;
using System.Collections.Generic;
using Game.Systems.BodyParts;
using Game.Systems.Creatures.Surgeries;
using HarmonyLib;
using Game.Components;
using Game.Data;
using Game.Utils;
using KL.Utils;
using ExtendedImplants.Patches;

namespace ExtendedImplants.Patches {
    // Патч для перехвата регистрации операции удаления сплиттера
    // Перед регистрацией операции удаления сплиттера создает задачи на удаление всех имплантов из слотов сплиттера
    [HarmonyPatch(typeof(BodyPartSlotUI), nameof(BodyPartSlotUI.TryOrderRemove))]
    public static class SurgicalOperationRegisterPatch {
        
        static bool Prefix(BodyPartSlot slot, out string failReason, BodyPartSlotUI __instance, ref bool __result) {
            failReason = null;
            
            // Проверяем, является ли удаляемый имплант сплитером
            if (slot?.InstalledDef == null) {
                return true; // Продолжаем выполнение оригинального метода
            }
            
            var implantDefId = slot.InstalledDef.Id;
            if (implantDefId != "Implant/SplitterImplant" && 
                (implantDefId == null || !implantDefId.Contains("SplitterImplant"))) {
                return true; // Это не сплитер, продолжаем выполнение
            }
            
            var body = slot.Body;
            if (body == null) {
                return true;
            }
            
            var entity = body.Owner?.Being;
            if (entity == null) {
                return true;
            }
            
            // Получаем список слотов сплиттера
            var splitterSlots = BodyPartSlotInstallPatch.GetSplitterSlots(entity.Id);
            if (splitterSlots == null || splitterSlots.Count == 0) {
                return true; // Нет слотов сплиттера, продолжаем
            }
            
            // Проверяем, что слоты сплиттера привязаны к этому слоту
            bool isSplitterSlot = false;
            foreach (var splitterSlot in splitterSlots) {
                if (splitterSlot?.AttachedToPart == slot) {
                    isSplitterSlot = true;
                    break;
                }
            }
            
            if (!isSplitterSlot) {
                return true; // Это не слот сплиттера, продолжаем
            }
            
            // Получаем GameState из BodyPartSlotUI (это публичное поле S)
            var s = __instance.S;
            if (s == null) {
                return true;
            }
            
            // ШАГ 1: Создаем задачи на удаление всех имплантов из слотов сплиттера
            // Эти задачи должны выполниться ПЕРЕД удалением сплиттера
            foreach (var splitterSlot in splitterSlots) {
                if (splitterSlot == null) {
                    continue;
                }
                
                // Проверяем, есть ли установленный имплант в слоте
                if (splitterSlot.InstalledDef != null && !splitterSlot.IsPartRemoved && splitterSlot.CanRemovePart(false)) {
                    // Проверяем, нет ли уже операции для этого слота
                    var existingOp = s.Query.FindSurgicalOperation.Ask(splitterSlot, true);
                    if (existingOp != null) {
                        continue; // Уже есть операция для этого слота
                    }
                    
                    // Создаем операцию удаления для импланта в слоте
                    var removeOp = new SurgicalOperation();
                    removeOp.TargetBeing = entity.Data;
                    removeOp.TargetSlot = splitterSlot;
                    removeOp.OpType = SurgicalOpType.Remove;
                    removeOp.UpdateDesc();
                    
                    // Регистрируем операцию удаления импланта из слота
                    if (s.Query.RegisterSurgicalOperation.Ask(removeOp, true)) {
                        // Создаем задачу на удаление импланта из слота
                        // Получаем BodyComp для создания задачи
                        var bodyComp = entity.GetComponent<BodyComp>();
                        if (bodyComp != null) {
                            // Используем reflection для вызова TryOrderRemove в BodyComp
                            var tryOrderRemoveMethod = typeof(BodyComp).GetMethod("TryOrderRemove", 
                                BindingFlags.NonPublic | BindingFlags.Instance,
                                null,
                                new System.Type[] { typeof(BodyPartSlot), typeof(SurgicalOperation) },
                                null);
                            
                            if (tryOrderRemoveMethod != null) {
                                try {
                                    // Вызываем TryOrderRemove для создания задачи на удаление импланта
                                    var taskResult = tryOrderRemoveMethod.Invoke(bodyComp, new object[] { splitterSlot, removeOp });
                                    // Задача создана, операция будет выполнена перед удалением сплиттера
                                } catch (System.Exception e) {
                                    D.Warn("ExtendedImplants: Failed to create task for removing implant from splitter slot: {0}", e.Message);
                                }
                            }
                        }
                    }
                }
            }
            
            // ШАГ 2: Теперь разрешаем создание задачи на удаление сплиттера
            // Оригинальный метод TryOrderRemove будет вызван для сплиттера
            // Задачи на удаление имплантов уже созданы и будут выполнены первыми
            return true; // Продолжаем выполнение оригинального метода для сплиттера
        }
    }
}
