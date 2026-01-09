using HarmonyLib;
using Game.Systems.Mental;
using Game.Systems.Creatures;
using Game.Systems.BodyParts;
using Game.Data;
using Game.Constants;
using Game.Utils;
using KL.Utils;
using Game.Components;
using System.Linq;
using Game;
using KL.Clock;
using ExtendedImplants.Systems;
using ExtendedImplants.Utils;

namespace ExtendedImplants.Patches {
    [HarmonyPatch(typeof(MentalHealth), nameof(MentalHealth.AddEffect))]
    public static class HappinessChipMentalHealthPatch {
        static void Prefix(MentalHealth __instance, MentalEffect effect, out int __state) {
            // Сохраняем количество эффектов с такой же Reason до обработки
            // Используем HasCurrentEffect для проверки существования эффекта
            __state = __instance.HasCurrentEffect(effect.Reason) ? 1 : 0;
        }
        
        static void Postfix(MentalHealth __instance, GameState S, MentalEffect effect, float autLogThreshold, bool autoLog, int __state) {
            // Если __state == 1, значит эффект с такой Reason уже был (это обновление, а не новый)
            if (__state == 1) {
                return;
            }
            
            // Пропускаем отрицательные или нулевые эффекты
            if (effect.Effect <= 0) {
                return;
            }
            
            // Пропускаем сами эффекты выброса эндорфинов, чтобы избежать рекурсии
            var endorphinReason = "implant.happiness.chip.endorphin".T();
            if (endorphinReason == "implant.happiness.chip.endorphin") {
                endorphinReason = "Endorphin Release (Happiness Chip)";
            }
            if (effect.Reason.StartsWith(endorphinReason)) {
                return;
            }
            
            // Получаем BeingData
            var beingData = __instance.Owner?.Owner;
            if (beingData == null) {
                return;
            }
            
            // Проверяем, установлен ли имплант HappinessChip
            bool hasChip = HasHappinessChipInstalled(beingData);
            
            if (!hasChip) {
                return;
            }
            
            // Получаем Entity
            var entity = beingData.Being;
            if (entity == null) {
                return;
            }
            
            // Определяем уровень и множитель импланта HappinessChip
            int level = 1;
            float multiplier = 1.0f;
            float baseValue = 1.0f;
            float quality = 1.0f; // quality в диапазоне 0-1, не 0-100
            var happinessChipSlot = GetHappinessChipSlot(beingData);
            if (happinessChipSlot?.InstalledDef != null) {
                string implantId = happinessChipSlot.InstalledDef.Id;
                D.Warn("ExtendedImplants: [ENDPORPHIN] Processing implantId='{0}'", implantId);
                
                level = ImplantLevelUtils.GetImplantLevel(implantId);
                D.Warn("ExtendedImplants: [ENDPORPHIN] Level={0}", level);
                
                multiplier = ImplantLevelUtils.GetLevelMultiplierFromDef(happinessChipSlot.InstalledDef);
                D.Warn("ExtendedImplants: [ENDPORPHIN] Multiplier={0}", multiplier);
                
                // Получаем базовое значение из конфигурации JSON
                baseValue = ImplantLevelUtils.GetBaseValue(implantId);
                D.Warn("ExtendedImplants: [ENDPORPHIN] BaseValue={0}", baseValue);
                
                // Получаем качество предмета
                quality = happinessChipSlot.Quality;
                D.Warn("ExtendedImplants: [ENDPORPHIN] Quality={0}", quality);
            } else {
                D.Warn("ExtendedImplants: [ENDPORPHIN] happinessChipSlot or InstalledDef is null!");
            }
            
            // Вычисляем эффект: базовое значение * уровень * множитель * качество, округление вверх
            // Формула: (baseValue * level * multiplier) * quality, округление вверх
            // quality уже в диапазоне 0-1 (не 0-100)
            // Проверка расчета: при BaseValue=6.0, LevelMultiplier=0.5, level=1, quality=0.86:
            // result = (6.0 * 1 * 0.5) * 0.86 = 3.0 * 0.86 = 2.58 -> Mathf.Ceil(2.58) = 3
            float effectValue = ImplantLevelUtils.CalculateEffectValue(baseValue, level, multiplier, quality);
            
            // Логирование для диагностики
            D.Warn("ExtendedImplants: [ENDPORPHIN] Final calculation - implantId='{0}', level={1}, baseValue={2}, multiplier={3}, quality={4}, effectValue={5}", 
                happinessChipSlot?.InstalledDef?.Id ?? "null", level, baseValue, multiplier, quality, effectValue);
            
            // Создаем эффект выброса эндорфинов с длительностью, синхронизированной с оригинальным мудлетом
            var posIdx = entity.PosIdx;
            long effectDuration = effect.EndTick - effect.StartTick; // Длительность оригинального эффекта
            var endorphinEffect = MentalEffect.CreateWithIcon(
                posIdx,
                IconId.CMoodGood,
                effect.StartTick,
                effectDuration, // Длительность синхронизирована с оригинальным мудлетом
                $"{endorphinReason} - {effect.Reason}",
                (int)effectValue // Эффект с учетом уровня и множителя (приводим к int)
            );
            
            // Добавляем эффект выброса эндорфинов
            __instance.AddEffect(S, endorphinEffect, autLogThreshold: 999f, autoLog: false);
        }
        
        // Получает слот с установленным имплантом HappinessChip
        private static BodyPartSlot GetHappinessChipSlot(BeingData beingData) {
            if (beingData?.Body == null) {
                return null;
            }
            
            // Ищем слот с имплантом HappinessChip в стандартных слотах
            for (int i = 0; i < beingData.Body.Slots.Length; i++) {
                var slot = beingData.Body.Slots[i];
                if (slot?.InstalledDef != null) {
                    var implantDefId = slot.InstalledDef.Id;
                    
                    // Пропускаем слоты, которые не содержат импланты
                    if (!implantDefId.StartsWith("Implant/")) {
                        continue;
                    }
                    
                    // Проверяем стандартный слот
                    if (implantDefId == "Implant/HappinessChip" || implantDefId.Contains("HappinessChip")) {
                        return slot;
                    }
                    
                    // Проверяем, установлен ли в сплиттере
                    if (implantDefId == "Implant/SplitterImplant" || implantDefId.Contains("SplitterImplant")) {
                        // Проверяем импланты внутри сплиттера через Entity
                        var entity = beingData.Being;
                        if (entity != null) {
                            var splitterComp = entity.GetComponent<ImplantSplitterComp>();
                            if (splitterComp != null) {
                                var splitterSlots = splitterComp.GetSplitterSlots();
                                foreach (var splitterSlot in splitterSlots) {
                                    if (splitterSlot?.InstalledDef != null) {
                                        var splitterImplantDefId = splitterSlot.InstalledDef.Id;
                                        if (splitterImplantDefId == "Implant/HappinessChip" || splitterImplantDefId.Contains("HappinessChip")) {
                                            return splitterSlot;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            
            return null;
        }
        
        // Проверяет, установлен ли имплант HappinessChip (в любом слоте или в сплиттере)
        public static bool HasHappinessChipInstalled(BeingData beingData) {
            return GetHappinessChipSlot(beingData) != null;
        }
    }
}
