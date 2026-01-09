using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using KL.Utils;
using Game;

namespace ExtendedImplants.Utils {
    /// <summary>
    /// Класс для загрузки конфигурации имплантов из JSON файлов
    /// </summary>
    public static class ImplantConfigLoader {
        private static Dictionary<string, ImplantConfig> configs = new Dictionary<string, ImplantConfig>();
        private static bool loaded = false;
        
        /// <summary>
        /// Загружает все конфигурации имплантов из JSON файлов
        /// </summary>
        public static void LoadConfigs() {
            if (loaded) {
                return;
            }
            
            configs.Clear();
            
            // Пытаемся найти путь к папке с конфигурациями
            // Моды могут быть в разных местах, пробуем несколько вариантов
            string configPath = null;
            
            // Вариант 1: Относительно DLL модуля (самый надежный способ)
            try {
                var assembly = Assembly.GetExecutingAssembly();
                if (assembly != null && !string.IsNullOrEmpty(assembly.Location)) {
                    string dllPath = Path.GetDirectoryName(assembly.Location);
                    if (!string.IsNullOrEmpty(dllPath)) {
                        // Ищем папку ExtendedImplants, поднимаясь вверх по дереву
                        string currentPath = dllPath;
                        for (int i = 0; i < 5; i++) {
                            string testPath = Path.Combine(currentPath, "ExtendedImplants", "Config", "ImplantSettings");
                            if (Directory.Exists(testPath)) {
                                configPath = testPath;
                                break;
                            }
                            string parentPath = Path.GetDirectoryName(currentPath);
                            if (string.IsNullOrEmpty(parentPath) || parentPath == currentPath) {
                                break;
                            }
                            currentPath = parentPath;
                        }
                    }
                }
            } catch (System.Exception e) {
                D.Warn("ExtendedImplants: Failed to find config path via assembly location: {0}", e.Message);
            }
            
            // Вариант 2: StreamingAssets/Mods (для модов в папке игры)
            if (configPath == null || !Directory.Exists(configPath)) {
                string path1 = Path.Combine(Application.streamingAssetsPath, "Mods", "ExtendedImplants", "Config", "ImplantSettings");
                if (Directory.Exists(path1)) {
                    configPath = path1;
                }
            }
            
            // Вариант 3: Рядом с сохранениями (для пользовательских модов)
            if (configPath == null || !Directory.Exists(configPath)) {
                string persistentPath = Path.Combine(Application.persistentDataPath, "..", "Mods", "ExtendedImplants", "Config", "ImplantSettings");
                persistentPath = Path.GetFullPath(persistentPath);
                if (Directory.Exists(persistentPath)) {
                    configPath = persistentPath;
                }
            }
            
            // Вариант 4: Относительно Application.dataPath
            if (configPath == null || !Directory.Exists(configPath)) {
                string dataPath = Path.Combine(Application.dataPath, "..", "Mods", "ExtendedImplants", "Config", "ImplantSettings");
                dataPath = Path.GetFullPath(dataPath);
                if (Directory.Exists(dataPath)) {
                    configPath = dataPath;
                }
            }
            
            if (configPath == null || !Directory.Exists(configPath)) {
                // Используем значения по умолчанию
                D.Warn("ExtendedImplants: Config path not found, using default configs. Searched paths: assembly location, StreamingAssets, persistentDataPath, dataPath");
                LoadDefaultConfigs();
                loaded = true;
                return;
            }
            
            D.Warn("ExtendedImplants: [CONFIG] Loading configs from path: {0}", configPath);
            
            // Загружаем конфигурации для каждого импланта
            LoadImplantConfig(configPath, "SplitterImplant");
            LoadImplantConfig(configPath, "HappinessChip");
            LoadImplantConfig(configPath, "BionicEnergyShield");
            LoadImplantConfig(configPath, "BloodFiltration");
            LoadImplantConfig(configPath, "Regenerator");
            LoadImplantConfig(configPath, "Immunomodulator");
            
            D.Warn("ExtendedImplants: [CONFIG] Loaded {0} configs. Keys: {1}", 
                configs.Count, string.Join(", ", configs.Keys));
            loaded = true;
        }
        
        /// <summary>
        /// Загружает конфигурацию конкретного импланта
        /// </summary>
        private static void LoadImplantConfig(string configPath, string implantName) {
            string filePath = Path.Combine(configPath, implantName + ".json");
            
            if (!File.Exists(filePath)) {
                D.Warn("ExtendedImplants: Config file not found: {0}", filePath);
                return;
            }
            
            try {
                string jsonContent = File.ReadAllText(filePath);
                var config = JsonUtility.FromJson<ImplantConfig>(jsonContent);
                
                if (config != null) {
                    configs[implantName] = config;
                    D.Warn("ExtendedImplants: [CONFIG] Loaded config for '{0}' - BaseValue={1}, LevelMultiplier={2}, stored with key='{0}'", 
                        implantName, config.BaseValue, config.LevelMultiplier);
                } else {
                    D.Err("ExtendedImplants: [CONFIG] Failed to parse config from {0}: config is null", filePath);
                }
            } catch (System.Exception e) {
                D.Err("ExtendedImplants: Failed to load implant config from {0}: {1}", filePath, e.Message);
            }
        }
        
        /// <summary>
        /// Загружает конфигурации по умолчанию, если файлы не найдены
        /// </summary>
        private static void LoadDefaultConfigs() {
            // SplitterImplant по умолчанию
            var splitterConfig = new ImplantConfig {
                ImplantId = "SplitterImplant",
                LevelMultiplier = 1.0f,
                Levels = new List<ImplantLevelConfig> {
                    new ImplantLevelConfig { Level = 1, MaxSlots = 1 },
                    new ImplantLevelConfig { Level = 2, MaxSlots = 2 },
                    new ImplantLevelConfig { Level = 3, MaxSlots = 3 },
                    new ImplantLevelConfig { Level = 4, MaxSlots = 4 }
                }
            };
            configs["SplitterImplant"] = splitterConfig;
            
            // HappinessChip по умолчанию
            var happinessConfig = new ImplantConfig {
                ImplantId = "HappinessChip",
                BaseValue = 1.0f,
                LevelMultiplier = 2.0f
            };
            configs["HappinessChip"] = happinessConfig;
            
            // BionicEnergyShield по умолчанию
            var shieldConfig = new ImplantConfig {
                ImplantId = "BionicEnergyShield",
                BaseValue = 2.0f,
                LevelMultiplier = 1.0f
            };
            configs["BionicEnergyShield"] = shieldConfig;
            
            // BloodFiltration по умолчанию
            var bloodFiltrationConfig = new ImplantConfig {
                ImplantId = "BloodFiltration",
                BaseValue = 0.033333f,
                LevelMultiplier = 1.0f
            };
            configs["BloodFiltration"] = bloodFiltrationConfig;
            
            // Regenerator по умолчанию
            var regeneratorConfig = new ImplantConfig {
                ImplantId = "Regenerator",
                BaseValue = 0.002f,
                LevelMultiplier = 1.0f
            };
            configs["Regenerator"] = regeneratorConfig;
            
            // Immunomodulator по умолчанию
            var immunomodulatorConfig = new ImplantConfig {
                ImplantId = "Immunomodulator",
                BaseValue = 1.0f,
                LevelMultiplier = 1.0f
            };
            configs["Immunomodulator"] = immunomodulatorConfig;
        }
        
        /// <summary>
        /// Получает конфигурацию импланта
        /// </summary>
        public static ImplantConfig GetConfig(string implantId) {
            if (!loaded) {
                D.Warn("ExtendedImplants: [CONFIG] Configs not loaded yet, loading now...");
                LoadConfigs();
            }
            
            // Пытаемся найти по полному ID или базовому имени
            string baseName = ImplantLevelUtils.GetBaseImplantName(implantId);
            
            // Убираем префикс "Implant/" если есть, так как в словаре ключи хранятся без него
            string configKey = baseName;
            if (configKey.StartsWith("Implant/")) {
                configKey = configKey.Substring("Implant/".Length);
            }
            
            D.Warn("ExtendedImplants: [CONFIG] GetConfig called - implantId='{0}', baseName='{1}', configKey='{2}', configs.Count={3}", 
                implantId, baseName, configKey, configs.Count);
            
            // Выводим все ключи в словаре для отладки
            if (configs.Count > 0) {
                var keys = string.Join(", ", configs.Keys);
                D.Warn("ExtendedImplants: [CONFIG] Available config keys: {0}", keys);
            }
            
            // Сначала пробуем найти по ключу без префикса
            if (configs.TryGetValue(configKey, out var config)) {
                D.Warn("ExtendedImplants: [CONFIG] Found config by configKey='{0}' - BaseValue={1}, LevelMultiplier={2}", 
                    configKey, config?.BaseValue ?? 0f, config?.LevelMultiplier ?? 0f);
                return config;
            }
            
            // Пробуем найти по полному имени с префиксом
            if (configs.TryGetValue(baseName, out config)) {
                D.Warn("ExtendedImplants: [CONFIG] Found config by baseName='{0}' - BaseValue={1}, LevelMultiplier={2}", 
                    baseName, config?.BaseValue ?? 0f, config?.LevelMultiplier ?? 0f);
                return config;
            }
            
            // Если не найдено, возвращаем конфигурацию по умолчанию
            var defaultConfig = GetDefaultConfig(configKey);
            D.Err("ExtendedImplants: [CONFIG] Config not found, using default for implantId='{0}', configKey='{1}' - BaseValue={2}, LevelMultiplier={3}", 
                implantId, configKey, defaultConfig?.BaseValue ?? 0f, defaultConfig?.LevelMultiplier ?? 0f);
            return defaultConfig;
        }
        
        /// <summary>
        /// Получает конфигурацию по умолчанию для импланта
        /// </summary>
        private static ImplantConfig GetDefaultConfig(string implantId) {
            if (implantId.Contains("SplitterImplant")) {
                return new ImplantConfig {
                    ImplantId = "SplitterImplant",
                    LevelMultiplier = 1.0f,
                    Levels = new List<ImplantLevelConfig> {
                        new ImplantLevelConfig { Level = 1, MaxSlots = 1 },
                        new ImplantLevelConfig { Level = 2, MaxSlots = 2 },
                        new ImplantLevelConfig { Level = 3, MaxSlots = 3 },
                        new ImplantLevelConfig { Level = 4, MaxSlots = 4 }
                    }
                };
            } else if (implantId.Contains("HappinessChip")) {
                return new ImplantConfig {
                    ImplantId = "HappinessChip",
                    BaseValue = 1.0f,
                    LevelMultiplier = 2.0f
                };
            } else if (implantId.Contains("BionicEnergyShield")) {
                return new ImplantConfig {
                    ImplantId = "BionicEnergyShield",
                    BaseValue = 2.0f,
                    LevelMultiplier = 1.0f
                };
            } else if (implantId.Contains("BloodFiltration")) {
                return new ImplantConfig {
                    ImplantId = "BloodFiltration",
                    BaseValue = 0.033333f,
                    LevelMultiplier = 1.0f
                };
            } else if (implantId.Contains("Regenerator")) {
                return new ImplantConfig {
                    ImplantId = "Regenerator",
                    BaseValue = 0.002f,
                    LevelMultiplier = 1.0f
                };
            } else if (implantId.Contains("Immunomodulator")) {
                return new ImplantConfig {
                    ImplantId = "Immunomodulator",
                    BaseValue = 0.001f,
                    LevelMultiplier = 1.0f
                };
            }
            
            return null;
        }
        
        /// <summary>
        /// Получает количество слотов для сплиттера по уровню
        /// </summary>
        public static int GetSplitterSlots(int level) {
            var config = GetConfig("SplitterImplant");
            if (config?.Levels != null) {
                foreach (var levelConfig in config.Levels) {
                    if (levelConfig.Level == level) {
                        return levelConfig.MaxSlots;
                    }
                }
            }
            
            // По умолчанию: количество слотов = уровень
            return level > 0 && level <= 4 ? level : 1;
        }
        
        /// <summary>
        /// Получает базовое значение для импланта
        /// </summary>
        public static float GetBaseValue(string implantId) {
            var config = GetConfig(implantId);
            float value = config?.BaseValue ?? 1.0f;
            D.Warn("ExtendedImplants: [CONFIG] GetBaseValue for implantId='{0}' = {1} (config found: {2}, config.BaseValue: {3})", 
                implantId, value, config != null, config?.BaseValue ?? 0f);
            return value;
        }
        
        /// <summary>
        /// Получает множитель уровня для импланта
        /// </summary>
        public static float GetLevelMultiplier(string implantId) {
            var config = GetConfig(implantId);
            float value = config?.LevelMultiplier ?? 1.0f;
            D.Warn("ExtendedImplants: [CONFIG] GetLevelMultiplier for implantId='{0}' = {1} (config found: {2}, config.LevelMultiplier: {3})", 
                implantId, value, config != null, config?.LevelMultiplier ?? 0f);
            return value;
        }
    }
    
    /// <summary>
    /// Конфигурация импланта
    /// </summary>
    [System.Serializable]
    public class ImplantConfig {
        public string ImplantId;
        public float BaseValue;
        public float LevelMultiplier;
        public List<ImplantLevelConfig> Levels;
    }
    
    /// <summary>
    /// Конфигурация уровня импланта (для сплиттеров)
    /// </summary>
    [System.Serializable]
    public class ImplantLevelConfig {
        public int Level;
        public int MaxSlots;
    }
}
