using Game.Data;
using Game.Constants;
using Game.Systems.BodyParts;
using Game.CodeGen;
using Game;
using KL.Utils;
using UnityEngine;

namespace ExtendedImplants.Utils {
    /// <summary>
    /// Утилита для работы с уровнями и множителями имплантов
    /// </summary>
    public static class ImplantLevelUtils {
        /// <summary>
        /// Получает уровень импланта из его ID
        /// Формат ID: "Implant/Name" или "Implant/NameLevel1", "Implant/NameLevel2" и т.д.
        /// </summary>
        public static int GetImplantLevel(string implantDefId) {
            if (string.IsNullOrEmpty(implantDefId)) {
                return 1; // По умолчанию уровень 1
            }
            
            // Проверяем, есть ли в ID указание уровня (например, "Level1", "Level2")
            if (implantDefId.Contains("Level")) {
                var parts = implantDefId.Split(new[] { "Level" }, System.StringSplitOptions.None);
                if (parts.Length > 1) {
                    var levelStr = parts[1].Split('/')[0].Split('_')[0]; // Берем только число до следующего разделителя
                    if (int.TryParse(levelStr, out int level)) {
                        return level;
                    }
                }
            }
            
            // Если уровень не указан явно, возвращаем 1
            return 1;
        }
        
        /// <summary>
        /// Получает множитель уровня из BodyPartDef или из конфигурации JSON
        /// </summary>
        public static float GetLevelMultiplierFromDef(BodyPartDef def) {
            if (def == null) {
                return 1.0f;
            }
            
            // Получаем множитель из конфигурации JSON
            string implantId = def.Id;
            if (!string.IsNullOrEmpty(implantId)) {
                return ImplantConfigLoader.GetLevelMultiplier(implantId);
            }
            
            return 1.0f;
        }
        
        /// <summary>
        /// Получает базовое значение импланта из конфигурации JSON
        /// </summary>
        public static float GetBaseValue(string implantId) {
            return ImplantConfigLoader.GetBaseValue(implantId);
        }
        
        /// <summary>
        /// Получает множитель уровня импланта из конфигурации JSON
        /// </summary>
        public static float GetLevelMultiplierFromConfig(string implantId) {
            return ImplantConfigLoader.GetLevelMultiplier(implantId);
        }
        
        /// <summary>
        /// Вычисляет значение эффекта с учетом уровня, множителя и качества предмета
        /// Формула: (baseValue * level * multiplier) * quality, округление вверх
        /// quality уже в диапазоне 0-1 (не 0-100)
        /// </summary>
        public static float CalculateEffectValue(float baseValue, int level, float multiplier, float quality = 1.0f) {
            float result = baseValue * level * multiplier;
            result = result * quality; // quality уже в диапазоне 0-1
            return Mathf.Ceil(result);
        }
        
        /// <summary>
        /// Получает базовое имя импланта без указания уровня
        /// Например: "Implant/HappinessChipLevel2" -> "Implant/HappinessChip"
        /// </summary>
        public static string GetBaseImplantName(string implantDefId) {
            if (string.IsNullOrEmpty(implantDefId)) {
                return implantDefId;
            }
            
            if (implantDefId.Contains("Level")) {
                var parts = implantDefId.Split(new[] { "Level" }, System.StringSplitOptions.None);
                return parts[0];
            }
            
            return implantDefId;
        }
    }
}
