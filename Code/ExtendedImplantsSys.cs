using System.Collections.Generic;
using System.Reflection;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Systems;
using Game.Systems.Creatures;
using Game.Systems.BodyParts;
using Game.Utils;
using KL.Utils;
using UnityEngine;
using Game;
using ExtendedImplants.Patches;

namespace ExtendedImplants.Systems {
    public sealed class ExtendedImplantsSys : GameSystem, ISaveable {
        public const string SysId = "ExtendedImplantsSys";
        public override string Id => SysId;
        public override bool SkipInSandbox => false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() {
            GameSystems.Register(SysId, () => new ExtendedImplantsSys());
        }

        private bool happinessChipChecked = false;

        protected override void OnInitialize() {
            // Загружаем конфигурации имплантов из JSON файлов
            ExtendedImplants.Utils.ImplantConfigLoader.LoadConfigs();
            
            // Инициализируем Harmony после инициализации системы
            ExtendedImplants.HarmonyInit.InitializeHarmony();
            
            // Подписываемся на сигнал загрузки игры
            if (S?.Sig != null) {
                S.Sig.AfterLoadState.AddListener(OnAfterLoadState);
            }
        }

        private void OnAfterLoadState(GameState state) {
            // Сбрасываем флаг проверки чипа счастья для новой загрузки
            happinessChipChecked = false;
            
            // Получаем все существа через Query
            var allBeingsDict = S?.Query?.AllBeingData?.Ask();
            
            // Проверяем на наличие существ
            if (allBeingsDict == null || allBeingsDict.Count == 0) {
                // Откладываем проверку чипов счастья, если существа еще не загружены
                if (state != null && state.Clock != null) {
                    state.Clock.OnTick.AddListener(OnDelayedHappinessChipCheck);
                }
                return;
            }
            
            // Проверяем чипы счастья после завершения загрузки всех данных
            // Слоты сплиттера и импланты уже восстановлены через BodyDataLoadPatch
            CheckHappinessChipsForAllBeings(allBeingsDict);
        }
        
        // Отложенная проверка чипа счастья (используется когда существа еще не загружены в OnAfterLoadState)
        private void OnDelayedHappinessChipCheck(long ticks) {
            // Проверяем через несколько тиков после загрузки, чтобы все существа успели загрузиться
            if (happinessChipChecked || ticks < 10) {
                return;
            }
            
            // Получаем все существа через Query
            var allBeingsDict = S?.Query?.AllBeingData?.Ask();
            
            // Если существа все еще не загружены, ждем еще
            if (allBeingsDict == null || allBeingsDict.Count == 0) {
                return;
            }
            
            // Отписываемся от события после успешной проверки
            if (S?.Clock != null) {
                S.Clock.OnTick.RemoveListener(OnDelayedHappinessChipCheck);
            }
            
            // Вызываем проверку
            CheckHappinessChipsForAllBeings(allBeingsDict);
        }
        
        // Проверяет чипы счастья для всех существ после завершения загрузки данных
        private void CheckHappinessChipsForAllBeings(Dictionary<uint, BeingData> allBeingsDict) {
            if (happinessChipChecked) {
                return;
            }
            
            happinessChipChecked = true;
            
            // Проверяем на наличие существ
            if (allBeingsDict == null || allBeingsDict.Count == 0) {
                return;
            }
            
            foreach (var kvp in allBeingsDict) {
                var beingData = kvp.Value;
                if (beingData?.Body == null || beingData.Being == null) {
                    continue;
                }
                
                var entity = beingData.Being;
                
                // Проверяем наличие импланта HappinessChip (в стандартных слотах или в сплиттере)
                bool hasImplant = HappinessChipMentalHealthPatch.HasHappinessChipInstalled(beingData);
                
                if (hasImplant) {
                    var happinessComp = entity.GetComponent<HappinessChipComp>();
                    
                    // Если компонент не найден, создаем его
                    if (happinessComp == null) {
                        CreateHappinessChipComponent(entity);
                    }
                }
            }
        }
        
        // Создает компонент HappinessChipComp для существа
        private void CreateHappinessChipComponent(Entity entity) {
            if (entity == null) {
                return;
            }
            
            var compConfig = new ComponentConfig {
                Component = "HappinessChip",
                Properties = new SerializableProperty[0]
            };
            
            var createdComp = The.Defs.CreateComponent(compConfig, entity);
            if (createdComp != null && createdComp is HappinessChipComp createdHappinessComp) {
                // Устанавливаем поля через reflection
                var configField = typeof(BaseComponent<HappinessChipComp>).GetField("Config", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                var entityField = typeof(BaseComponent<HappinessChipComp>).GetField("entity", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                var sField = typeof(BaseComponent<HappinessChipComp>).GetField("S", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                
                if (configField != null) {
                    configField.SetValue(createdHappinessComp, compConfig);
                }
                if (entityField != null) {
                    entityField.SetValue(createdHappinessComp, entity);
                }
                if (sField != null) {
                    sField.SetValue(createdHappinessComp, entity.S);
                }
                
                // Вызываем методы инициализации
                var onConfigMethod = typeof(HappinessChipComp).GetMethod("OnConfig", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (onConfigMethod != null) {
                    onConfigMethod.Invoke(createdHappinessComp, null);
                }
                
                // Добавляем компонент
                if (entity.AddComponent(createdHappinessComp)) {
                    createdHappinessComp.lastCheckTick = G.Ticks;
                    
                    var onReadyMethod = typeof(HappinessChipComp).GetMethod("OnReady", 
                        BindingFlags.Public | BindingFlags.Instance);
                    var onLateReadyMethod = typeof(HappinessChipComp).GetMethod("OnLateReady", 
                        BindingFlags.Public | BindingFlags.Instance);
                    
                    if (onReadyMethod != null) {
                        onReadyMethod.Invoke(createdHappinessComp, new object[] { true });
                    }
                    if (onLateReadyMethod != null) {
                        onLateReadyMethod.Invoke(createdHappinessComp, new object[] { true });
                    }
                }
            }
        }
        
        // Метод больше не нужен - эффекты применяются автоматически через стандартную систему

        public override void Unload() {
            // Отписываемся от сигнала при выгрузке
            if (S != null) {
                S.Sig.AfterLoadState.RemoveListener(OnAfterLoadState);
                if (S.Clock != null) {
                    S.Clock.OnTick.RemoveListener(OnDelayedHappinessChipCheck);
                }
            }
        }

        private ComponentData data;

        public ComponentData Save() {
            data ??= new ComponentData(0, SysId);
            // Слоты сплиттера сохраняются через стандартный механизм Core (BodyData)
            return data;
        }

        public void Load(ComponentData data) {
            this.data = data;
            // Слоты сплиттера восстанавливаются через BodyDataLoadPatch
        }
    }
}

