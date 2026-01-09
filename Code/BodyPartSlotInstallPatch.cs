using System.Reflection;
using System.Collections.Generic;
using Game.Systems.BodyParts;
using Game.Data;
using HarmonyLib;
using Game.Components;
using Game.Systems.Items;
using Game.Utils;
using Game.Constants;
using KL.Utils;
using Game;
using ExtendedImplants.Utils;

namespace ExtendedImplants.Patches {
    [HarmonyPatch(typeof(BodyPartSlot), nameof(BodyPartSlot.InstallPart), new System.Type[] { typeof(GameState), typeof(ObjData) })]
    public static class BodyPartSlotInstallPatch {
        // Словарь для хранения созданных слотов сплиттера по Entity ID
        private static Dictionary<int, List<BodyPartSlot>> splitterSlots = new Dictionary<int, List<BodyPartSlot>>();
        
        static void Postfix(BodyPartSlot __instance, GameState s, ObjData partData) {
            // Проверяем, является ли это имплантом сплиттера
            if (__instance?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = __instance.InstalledDef.Id;
            if (implantDefId != "Implant/SplitterImplant" && !implantDefId.Contains("SplitterImplant")) {
                return;
            }
            
            // Получаем Body
            var body = __instance.Body;
            if (body == null) {
                return;
            }
            
            // Получаем Entity существа
            var entity = body.Owner?.Being;
            if (entity == null) {
                return;
            }
            
            // Определяем уровень импланта сплиттера
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            // Получаем количество слотов из конфигурации JSON
            int slotsToCreate = ExtendedImplants.Utils.ImplantConfigLoader.GetSplitterSlots(level);
            
            // Ограничиваем от 1 до 4
            if (slotsToCreate < 1) slotsToCreate = 1;
            if (slotsToCreate > 4) slotsToCreate = 4;
            
            // Получаем тип "Implant" для создания слотов
            var implantType = BodyPartType.Get("Implant");
            if (implantType == null) {
                return;
            }
            
            // Создаем слоты в зависимости от уровня
            var newSlots = new List<BodyPartSlot>();
            var currentSlots = body.Slots;
            var newSlotsArray = new BodyPartSlot[currentSlots.Length + slotsToCreate];
            
            // Копируем существующие слоты
            for (int i = 0; i < currentSlots.Length; i++) {
                newSlotsArray[i] = currentSlots[i];
            }
            
            // Создаем новые слоты для сплиттера через reflection
            var slotConstructor = typeof(BodyPartSlot).GetConstructor(
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                new System.Type[] { typeof(string), typeof(Body), typeof(BodyPartType) },
                null);
            
            if (slotConstructor == null) {
                return;
            }
            
            for (int i = 0; i < slotsToCreate; i++) {
                // Используем ID без подчеркиваний, чтобы конструктор не парсил side
                var slotId = $"SplitterImplantSlot{entity.Id}Slot{i}";
                var newSlot = (BodyPartSlot)slotConstructor.Invoke(new object[] { slotId, body, implantType });
                
                // Исправляем SideH и SideT, так как конструктор мог неправильно их установить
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
                    // Устанавливаем правильное имя без side
                    nameTField.SetValue(newSlot, implantType.NameT);
                }
                
                // Инициализируем необходимые поля через reflection
                // Устанавливаем AttachedParts как пустой массив, если он null
                var attachedPartsField = typeof(BodyPartSlot).GetField("AttachedParts", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (attachedPartsField != null) {
                    var attachedParts = attachedPartsField.GetValue(newSlot);
                    if (attachedParts == null) {
                        attachedPartsField.SetValue(newSlot, new BodyPartSlot[0]);
                    }
                }
                
                // Привязываем слот к импланту сплиттера, чтобы избежать предупреждения
                // "Non-body is not attached to anything!"
                var attachedToPartField = typeof(BodyPartSlot).GetField("AttachedToPart", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (attachedToPartField != null) {
                    attachedToPartField.SetValue(newSlot, __instance);
                }
                
                // Также добавляем слот в AttachedParts импланта сплиттера
                var splitterAttachedParts = attachedPartsField?.GetValue(__instance) as BodyPartSlot[];
                if (splitterAttachedParts != null) {
                    var newAttachedParts = new BodyPartSlot[splitterAttachedParts.Length + 1];
                    System.Array.Copy(splitterAttachedParts, newAttachedParts, splitterAttachedParts.Length);
                    newAttachedParts[splitterAttachedParts.Length] = newSlot;
                    if (attachedPartsField != null) {
                        attachedPartsField.SetValue(__instance, newAttachedParts);
                    }
                } else if (attachedPartsField != null) {
                    attachedPartsField.SetValue(__instance, new BodyPartSlot[] { newSlot });
                }
                
                // Устанавливаем State как null и IsPartRemoved как true для пустого слота
                var stateField = typeof(BodyPartSlot).GetField("State", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (stateField != null) {
                    stateField.SetValue(newSlot, null);
                }
                
                var isPartRemovedField = typeof(BodyPartSlot).GetField("IsPartRemoved", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (isPartRemovedField != null) {
                    isPartRemovedField.SetValue(newSlot, true);
                }
                
                // Проверяем, что все основные поля установлены
                if (newSlot.Id == null || newSlot.Type == null || newSlot.Body == null) {
                    return;
                }
                
                newSlotsArray[currentSlots.Length + i] = newSlot;
                newSlots.Add(newSlot);
            }
            
            // Заменяем массив слотов через reflection
            var slotsField = typeof(Body).GetField("Slots", BindingFlags.Public | BindingFlags.Instance);
            if (slotsField != null) {
                slotsField.SetValue(body, newSlotsArray);
            } else {
                return;
            }
            
            // Важно: убеждаемся, что все слоты правильно инициализированы
            // и что тело знает о новых слотах. Это критично для того, чтобы
            // задачи установки не исчезали при первой попытке.
            // Проверяем, что каждый слот имеет правильные ссылки и готов к использованию
            foreach (var slot in newSlots) {
                if (slot != null) {
                    // Убеждаемся, что слот правильно привязан к телу
                    if (slot.Body != body) {
                        var bodyField = typeof(BodyPartSlot).GetField("Body", 
                            BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
                        if (bodyField != null && !bodyField.IsInitOnly) {
                            bodyField.SetValue(slot, body);
                        }
                    }
                    
                    // Убеждаемся, что AttachedToPart правильно установлен
                    var attachedToPartField = typeof(BodyPartSlot).GetField("AttachedToPart", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (attachedToPartField != null) {
                        var currentAttached = attachedToPartField.GetValue(slot);
                        if (currentAttached != __instance) {
                            attachedToPartField.SetValue(slot, __instance);
                        }
                    }
                    
                    // Убеждаемся, что InstalledDef установлен в null для пустого слота
                    var installedDefField = typeof(BodyPartSlot).GetField("InstalledDef", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (installedDefField != null && installedDefField.GetValue(slot) != null) {
                        installedDefField.SetValue(slot, null);
                    }
                    
                    // Убеждаемся, что IsPartRemoved установлен в true для пустого слота
                    var isPartRemovedField = typeof(BodyPartSlot).GetField("IsPartRemoved", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (isPartRemovedField != null) {
                        var currentValue = (bool)isPartRemovedField.GetValue(slot);
                        if (!currentValue) {
                            isPartRemovedField.SetValue(slot, true);
                        }
                    }
                    
                    // Убеждаемся, что State установлен в null для пустого слота
                    var stateField = typeof(BodyPartSlot).GetField("State", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (stateField != null && stateField.GetValue(slot) != null) {
                        stateField.SetValue(slot, null);
                    }
                }
            }
            
            // Сохраняем ссылки на созданные слоты
            if (!splitterSlots.ContainsKey(entity.Id)) {
                splitterSlots[entity.Id] = new List<BodyPartSlot>();
            }
            splitterSlots[entity.Id].AddRange(newSlots);
            
            // Создаем или получаем компонент ImplantSplitterComp
            var splitterComp = entity.GetComponent<ImplantSplitterComp>();
            if (splitterComp == null) {
                ComponentConfig compConfig = null;
                if (partData?.Obj?.Definition != null) {
                    var objDef = partData.Obj.Definition;
                    if (objDef.Components != null) {
                        foreach (var cfg in objDef.Components) {
                            if (cfg.Component == "ImplantSplitter" || cfg.Component == "ImplantSplitterComp") {
                                compConfig = cfg;
                                break;
                            }
                        }
                    }
                }
                
                if (compConfig == null) {
                    compConfig = new ComponentConfig {
                        Component = "ImplantSplitter",
                        Properties = new SerializableProperty[] {
                            new SerializableProperty {
                                Key = "MaxSlots",
                                Int = slotsToCreate
                            },
                            new SerializableProperty {
                                Key = "Level",
                                Int = level
                            }
                        }
                    };
                }
                
                var createdComp = The.Defs.CreateComponent(compConfig, entity);
                if (createdComp != null && createdComp is ImplantSplitterComp createdSplitterComp) {
                    var configField = typeof(BaseComponent<ImplantSplitterComp>).GetField("Config", 
                        BindingFlags.NonPublic | BindingFlags.Instance);
                    if (configField != null) {
                        configField.SetValue(createdSplitterComp, compConfig);
                    }
                    
                    var entityField = typeof(BaseComponent<ImplantSplitterComp>).GetField("entity", 
                        BindingFlags.NonPublic | BindingFlags.Instance);
                    var sField = typeof(BaseComponent<ImplantSplitterComp>).GetField("S", 
                        BindingFlags.NonPublic | BindingFlags.Instance);
                    if (entityField != null) {
                        entityField.SetValue(createdSplitterComp, entity);
                    }
                    if (sField != null && entity != null) {
                        sField.SetValue(createdSplitterComp, entity.S);
                    }
                    
                    try {
                        var onConfigMethod = typeof(ImplantSplitterComp).GetMethod("OnConfig", 
                            BindingFlags.NonPublic | BindingFlags.Instance);
                        if (onConfigMethod != null) {
                            onConfigMethod.Invoke(createdSplitterComp, null);
                        }
                    } catch (System.Exception e) {
                        // Продолжаем работу, даже если OnConfig не удалось вызвать
                        // Config уже установлен вручную
                        D.Warn("ExtendedImplants: Failed to invoke OnConfig for ImplantSplitterComp: {0}", e.Message);
                    }
                    
                    if (entity.AddComponent(createdSplitterComp)) {
                        splitterComp = createdSplitterComp;
                        
                        bool wasLoaded = false;
                        try {
                            var onReadyMethod = typeof(ImplantSplitterComp).GetMethod("OnReady", 
                                BindingFlags.Public | BindingFlags.Instance);
                            var onLateReadyMethod = typeof(ImplantSplitterComp).GetMethod("OnLateReady", 
                                BindingFlags.Public | BindingFlags.Instance);
                            
                            if (onReadyMethod != null) {
                                onReadyMethod.Invoke(createdSplitterComp, new object[] { wasLoaded });
                            }
                            if (onLateReadyMethod != null) {
                                onLateReadyMethod.Invoke(createdSplitterComp, new object[] { wasLoaded });
                            }
                        } catch (System.Exception e) {
                            D.Warn("ExtendedImplants: Failed to invoke OnReady/OnLateReady for ImplantSplitterComp: {0}", e.Message);
                        }
                    }
                }
            }
            
            // Сохраняем ссылки на слоты в компоненте
            if (splitterComp != null) {
                var setSlotsMethod = typeof(ImplantSplitterComp).GetMethod("SetSplitterSlots", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (setSlotsMethod != null) {
                    setSlotsMethod.Invoke(splitterComp, new object[] { newSlots });
                }
            }
        }
        
        // Получить слоты сплиттера для Entity
        public static List<BodyPartSlot> GetSplitterSlots(int entityId) {
            if (splitterSlots.TryGetValue(entityId, out var slots)) {
                return slots;
            }
            return new List<BodyPartSlot>();
        }
        
        // Удалить слоты сплиттера для Entity
        public static void RemoveSplitterSlots(int entityId) {
            splitterSlots.Remove(entityId);
        }
        
        // Восстанавливает ссылки на слоты сплиттера после загрузки (вызывается из BodyDataLoadPatch)
        public static void RestoreSplitterSlotsAfterLoad(int entityId, List<BodyPartSlot> slots) {
            if (slots != null && slots.Count > 0) {
                splitterSlots[entityId] = slots;
            }
        }
        
        // Восстанавливает слоты сплиттера при загрузке игры (DEPRECATED - теперь используется BodyDataLoadPatch)
        // Оставляем для обратной совместимости, но не используем
        public static void RestoreSplitterSlots(BodyPartSlot splitterSlot, GameState s) {
            if (splitterSlot?.InstalledDef == null) {
                return;
            }
            
            var implantDefId = splitterSlot.InstalledDef.Id;
            if (implantDefId != "Implant/SplitterImplant" && !implantDefId.Contains("SplitterImplant")) {
                return;
            }
            
            // Определяем уровень импланта сплиттера
            int level = ImplantLevelUtils.GetImplantLevel(implantDefId);
            int slotsToCreate = level;
            if (slotsToCreate < 1) slotsToCreate = 1;
            if (slotsToCreate > 4) slotsToCreate = 4;
            
            var body = splitterSlot.Body;
            if (body == null) {
                return;
            }
            
            var entity = body.Owner?.Being;
            if (entity == null) {
                return;
            }
            
            // Получаем компонент сплиттера один раз
            var splitterComp = entity.GetComponent<ImplantSplitterComp>();
            
            // Проверяем, есть ли уже слоты сплиттера в Body.Slots (даже если их нет в словаре)
            var foundSlots = new List<BodyPartSlot>();
            for (int i = 0; i < slotsToCreate; i++) {
                var slotId = $"SplitterImplantSlot{entity.Id}Slot{i}";
                foreach (var bodySlot in body.Slots) {
                    if (bodySlot != null && bodySlot.Id == slotId) {
                        foundSlots.Add(bodySlot);
                        break;
                    }
                }
            }
            
            // Если все слоты найдены в Body.Slots, просто обновляем словарь
            if (foundSlots.Count == slotsToCreate) {
                splitterSlots[entity.Id] = foundSlots;
                
                // Обновляем компонент, если он есть
                if (splitterComp != null) {
                    var setSlotsMethod = typeof(ImplantSplitterComp).GetMethod("SetSplitterSlots", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (setSlotsMethod != null) {
                        setSlotsMethod.Invoke(splitterComp, new object[] { foundSlots });
                    }
                }
                return;
            }
            
            // Получаем тип "Implant" для создания слотов
            var implantType = BodyPartType.Get("Implant");
            if (implantType == null) {
                return;
            }
            
            // Создаем недостающие слоты
            var slotConstructor = typeof(BodyPartSlot).GetConstructor(
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                new System.Type[] { typeof(string), typeof(Body), typeof(BodyPartType) },
                null);
            
            if (slotConstructor == null) {
                return;
            }
            
            var currentSlots = body.Slots;
            var newSlotsArray = new List<BodyPartSlot>(currentSlots);
            var allSlots = new List<BodyPartSlot>();
            
            for (int i = 0; i < slotsToCreate; i++) {
                var slotId = $"SplitterImplantSlot{entity.Id}Slot{i}";
                
                // Проверяем, есть ли уже такой слот в найденных или в текущих слотах
                BodyPartSlot existingSlot = null;
                foreach (var slot in foundSlots) {
                    if (slot != null && slot.Id == slotId) {
                        existingSlot = slot;
                        break;
                    }
                }
                
                if (existingSlot == null) {
                    foreach (var slot in currentSlots) {
                        if (slot != null && slot.Id == slotId) {
                            existingSlot = slot;
                            break;
                        }
                    }
                }
                
                BodyPartSlot newSlot;
                if (existingSlot != null) {
                    newSlot = existingSlot;
                    
                    // Убеждаемся, что слот в массиве
                    if (!newSlotsArray.Contains(newSlot)) {
                        newSlotsArray.Add(newSlot);
                    }
                } else {
                    newSlot = (BodyPartSlot)slotConstructor.Invoke(new object[] { slotId, body, implantType });
                    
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
                    
                    // Устанавливаем State и IsPartRemoved
                    var stateField = typeof(BodyPartSlot).GetField("State", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (stateField != null) {
                        stateField.SetValue(newSlot, null);
                    }
                    
                    var isPartRemovedField = typeof(BodyPartSlot).GetField("IsPartRemoved", 
                        BindingFlags.Public | BindingFlags.Instance);
                    if (isPartRemovedField != null) {
                        isPartRemovedField.SetValue(newSlot, true);
                    }
                    
                    // Добавляем новый слот в массив
                    newSlotsArray.Add(newSlot);
                }
                
                allSlots.Add(newSlot);
            }
            
            // Заменяем массив слотов через reflection
            var slotsField = typeof(Body).GetField("Slots", BindingFlags.Public | BindingFlags.Instance);
            if (slotsField != null) {
                slotsField.SetValue(body, newSlotsArray.ToArray());
            } else {
                return;
            }
            
            // Сохраняем ссылки на все слоты (включая найденные и созданные)
            splitterSlots[entity.Id] = allSlots;
            
            // Обновляем компонент, если он есть
            if (splitterComp != null) {
                var setSlotsMethod = typeof(ImplantSplitterComp).GetMethod("SetSplitterSlots", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (setSlotsMethod != null) {
                    setSlotsMethod.Invoke(splitterComp, new object[] { allSlots });
                }
            }
        }
    }
}
