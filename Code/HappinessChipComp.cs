using Game.CodeGen;
using Game.Components;
using Game.Data;
using Game.Systems.BodyParts;
using Game.Systems.Creatures;
using Game.Utils;
using KL.Utils;
using UnityEngine;
using KL.Clock;

namespace Game.Components {
    public sealed class HappinessChipComp : BaseComponent<HappinessChipComp>, ITickListener {
        
        internal long lastCheckTick = 0;
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() {
            try {
                var prototype = new HappinessChipComp();
                AddComponentPrototype(prototype);
            } catch (System.Exception e) {
                D.Err("ExtendedImplants: Failed to register HappinessChipComp: {0}", e.Message);
            }
        }

        protected override void OnConfig() {
            // Инициализация (оставлено для совместимости)
        }
        
        public override void OnLateReady(bool wasLoaded) {
            // Компонент нужен только для регистрации и проверки установки импланта
            // Вся логика обработки новых мудлетов теперь в HappinessChipMentalHealthPatch
        }

        public void Tick(long ticks) {
            // Логика обработки мудлетов перенесена в HappinessChipMentalHealthPatch
            // Компонент остается для обратной совместимости и будущих расширений
        }
        
        // Проверяет, установлен ли имплант HappinessChip (в любом слоте или в сплиттере)
        // Используется в других местах кода
        internal static bool HasHappinessChipInstalled(BeingData beingData) {
            if (beingData?.Body == null) {
                return false;
            }
            
            // Ищем слот с имплантом HappinessChip в стандартных слотах
            for (int i = 0; i < beingData.Body.Slots.Length; i++) {
                var slot = beingData.Body.Slots[i];
                if (slot?.InstalledDef != null) {
                    var implantDefId = slot.InstalledDef.Id;
                    
                    // Пропускаем слоты, которые не содержат импланты (только проверяем слоты с имплантами)
                    if (!implantDefId.StartsWith("Implant/")) {
                        continue;
                    }
                    
                    // Проверяем стандартный слот (включая все уровни)
                    if (implantDefId == "Implant/HappinessChip" || implantDefId.Contains("HappinessChip")) {
                        return true;
                    }
                    
                    // Проверяем, установлен ли в сплиттере
                    if (implantDefId == "Implant/SplitterImplant" || implantDefId.Contains("SplitterImplant")) {
                        // Проверяем импланты внутри сплиттера через Entity
                        var entity = slot.Body?.Owner?.Being;
                        if (entity != null) {
                            var splitterComp = entity.GetComponent<Game.Components.ImplantSplitterComp>();
                            if (splitterComp != null) {
                                var installedIds = splitterComp.GetInstalledImplantIds();
                                if (installedIds != null) {
                                    foreach (var id in installedIds) {
                                        if (id != null && (id == "Implant/HappinessChip" || id.Contains("HappinessChip"))) {
                                            return true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            
            return false;
        }
        
        private GameState S {
            get {
                if (entity != null) {
                    return entity.S;
                }
                return null;
            }
        }
    }
}
