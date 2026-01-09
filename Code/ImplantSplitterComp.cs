using System.Collections.Generic;
using System.Reflection;
using Game.Constants;
using Game.Data;
using Game.Systems.BodyParts;
using Game.Utils;
using Game.CodeGen;
using UnityEngine;
using KL.Utils;
using ExtendedImplants.Utils;

namespace Game.Components {
    public sealed class ImplantSplitterComp : BaseComponent<ImplantSplitterComp> {
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() {
            try {
                var prototype = new ImplantSplitterComp();
                AddComponentPrototype(prototype);
            } catch (System.Exception e) {
                D.Err("ExtendedImplants: Failed to register ImplantSplitterComp: {0}", e.Message);
            }
        }

        private int maxSlots = 1;
        private int level = 1;
        private float levelMultiplier = 1.0f;
        // installedImplantIds больше не используется для активного отслеживания,
        // так как Core уже отслеживает импланты через BodyPartSlot.InstalledDef
        // Оставляем только для обратной совместимости при загрузке старых сохранений
        private List<string> installedImplantIds = new List<string>();
        private List<BodyPartSlot> splitterSlots = new List<BodyPartSlot>();

        protected override void OnConfig() {
            // Получаем параметры из конфига
            maxSlots = Config.GetInt(Hashes.S("MaxSlots"), 0);
            level = Config.GetInt(Hashes.S("Level"), 1);
            levelMultiplier = Config.GetFloat(Hashes.S("LevelMultiplier"), 1.0f);
            
            // Если не указано в конфиге, пытаемся определить по уровню
            if (maxSlots == 0) {
                // Если уровень не указан, пытаемся определить из ID импланта
                // через entity и установленный имплант
                if (level == 1 && entity != null) {
                    level = DetermineLevelFromInstalledImplant();
                }
                
                // Количество слотов = уровень (для сплиттера множитель = 1)
                maxSlots = level;
            } else {
                // Если MaxSlots указан явно, вычисляем уровень из него
                level = maxSlots;
            }
            
            // Ограничиваем уровень от 1 до 4
            if (level < 1) level = 1;
            if (level > 4) level = 4;
            if (maxSlots < 1) maxSlots = 1;
            if (maxSlots > 4) maxSlots = 4;
        }
        
        /// <summary>
        /// Определяет уровень импланта из установленного импланта сплиттера
        /// </summary>
        private int DetermineLevelFromInstalledImplant() {
            if (entity == null) {
                return 1;
            }
            
            // Ищем установленный имплант сплиттера в слотах существа
            // Получаем BeingData через Query или другим способом
            // Для упрощения используем значение по умолчанию
            // Уровень будет определен из ID импланта при установке
            return 1;
        }

        public override void OnSave() {
            try {
                var data = GetOrCreateData();
                if (data == null) {
                    return;
                }
                
                data.SetInt("MaxSlots", maxSlots);
                data.SetInt("Level", level);
                
                // Сохраняем импланты из слотов (Core уже отслеживает их через InstalledDef)
                // Это нужно только для обратной совместимости при загрузке
                var implantIds = GetInstalledImplantIds();
                string[] implantArray = implantIds.ToArray();
                data.SetStringSet("InstalledImplantIds", implantArray);
            } catch (System.Exception e) {
                D.Err("ExtendedImplants: Error saving ImplantSplitterComp data: {0}", e.Message);
                throw;
            }
        }

        protected override void OnLoad(ComponentData data) {
            if (data == null) {
                maxSlots = 1;
                level = 1;
                installedImplantIds = new List<string>();
                return;
            }
            
            try {
                maxSlots = data.GetInt("MaxSlots", 0);
                level = data.GetInt("Level", 1);
                
                // Если MaxSlots не сохранен, вычисляем из уровня
                if (maxSlots == 0) {
                    maxSlots = level;
                }
                
                // Ограничиваем уровень от 1 до 4
                if (level < 1) level = 1;
                if (level > 4) level = 4;
                if (maxSlots < 1) maxSlots = 1;
                if (maxSlots > 4) maxSlots = 4;
                
                // Загружаем данные для обратной совместимости, но не используем их активно
                // Core уже восстановил импланты в слоты при загрузке игры
                var ids = data.GetStringSet("InstalledImplantIds", null);
                if (ids != null && ids.Length > 0) {
                    installedImplantIds = new List<string>(ids);
                } else {
                    installedImplantIds = new List<string>();
                }
            } catch (System.Exception e) {
                D.Err("ExtendedImplants: Error loading ImplantSplitterComp data: {0}", e.Message);
                maxSlots = 1;
                level = 1;
                installedImplantIds = new List<string>();
                throw;
            }
        }
        
        public override void OnLateReady(bool wasLoaded) {
            // При загрузке игры импланты и слоты сплиттера уже должны быть восстановлены 
            // через BodyDataLoadPatch. Слоты уже должны быть установлены в splitterSlots
            // через SetSplitterSlots, вызванный из BodyDataLoadPatch.
        }
        
        // Устанавливает слоты сплиттера (вызывается из BodyPartSlotInstallPatch)
        public void SetSplitterSlots(List<BodyPartSlot> slots) {
            splitterSlots = slots ?? new List<BodyPartSlot>();
        }
        
        // Получает слоты сплиттера
        public List<BodyPartSlot> GetSplitterSlots() {
            return new List<BodyPartSlot>(splitterSlots);
        }

        public int MaxSlots => maxSlots;
        public int Level => level;
        public int InstalledCount {
            get {
                if (splitterSlots == null) {
                    return 0;
                }
                
                // Считаем установленные импланты из слотов (используем Core's InstalledDef)
                int count = 0;
                foreach (var slot in splitterSlots) {
                    if (slot != null && slot.InstalledDef != null && !slot.IsPartRemoved) {
                        count++;
                    }
                }
                return count;
            }
        }
        
        // Получает список установленных имплантов из слотов (использует Core's InstalledDef)
        public List<string> GetInstalledImplantIds() {
            var result = new List<string>();
            if (splitterSlots == null) {
                return result;
            }
            
            // Читаем установленные импланты напрямую из слотов (Core уже отслеживает их через InstalledDef)
            foreach (var slot in splitterSlots) {
                if (slot != null && slot.InstalledDef != null && !slot.IsPartRemoved) {
                    result.Add(slot.InstalledDef.Id);
                } else {
                    result.Add(null);
                }
            }
            return result;
        }

        public bool HasImplant(string implantDefId) {
            if (splitterSlots == null) {
                return false;
            }
            
            // Проверяем наличие импланта в слотах (используем Core's InstalledDef)
            foreach (var slot in splitterSlots) {
                if (slot != null && slot.InstalledDef != null && !slot.IsPartRemoved) {
                    if (slot.InstalledDef.Id == implantDefId) {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
