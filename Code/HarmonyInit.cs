using HarmonyLib;
using UnityEngine;
using Game.Utils;
using KL.Utils;
using System.Linq;
using System.Reflection;
using Game.Systems.BodyParts;
using Game.Data;
using Game.Components;
using ExtendedImplants.Patches;

namespace ExtendedImplants {
    public static class HarmonyInit {
        private static Harmony harmony;
        private static bool initialized = false;
        
        public static void InitializeHarmony() {
            if (initialized) {
                return;
            }
            
            try {
                harmony = new Harmony("ExtendedImplants");
                
                // Явно указываем сборку для патчей
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                
                // Применяем патчи по одному для лучшей диагностики
                var patchTypes = assembly.GetTypes()
                    .Where(t => t.IsClass && t.GetCustomAttributes(typeof(HarmonyPatch), true).Length > 0)
                    .ToList();
                
                foreach (var patchType in patchTypes) {
                    try {
                        var harmonyAttributes = patchType.GetCustomAttributes(typeof(HarmonyPatch), true);
                        
                        harmony.CreateClassProcessor(patchType).Patch();
                    } catch (System.Exception patchEx) {
                        // Продолжаем применять остальные патчи даже если один не удался
                        D.Warn("ExtendedImplants: Failed to apply Harmony patch {0}: {1}", patchType.Name, patchEx.Message);
                    }
                }
                
                // Специальная обработка для BodyPartSlotRemovePatch из-за проблем с out параметрами
                try {
                    var targetType = typeof(BodyPartSlot);
                    var prefixMethod = typeof(BodyPartSlotRemovePatch).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                    var postfixMethod = typeof(BodyPartSlotRemovePatch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                    
                    if (prefixMethod != null && postfixMethod != null) {
                        // Ищем метод TryRemovePart с сигнатурой (GameState, out Obj)
                        var targetMethod = targetType.GetMethod("TryRemovePart", 
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                            null,
                            new System.Type[] { typeof(GameState), typeof(Obj).MakeByRefType() },
                            null);
                        
                        if (targetMethod != null) {
                            harmony.Patch(targetMethod, 
                                prefix: new HarmonyMethod(prefixMethod),
                                postfix: new HarmonyMethod(postfixMethod));
                        }
                    }
                } catch (System.Exception ex) {
                    D.Warn("ExtendedImplants: Failed to apply BodyPartSlotRemovePatch: {0}", ex.Message);
                }
                
                var patchedMethods = harmony.GetPatchedMethods();
                var patchedCount = patchedMethods.Count();
                
                initialized = true;
            } catch (System.Exception e) {
                D.Err("ExtendedImplants: Failed to initialize Harmony: {0}", e.Message);
            }
        }
    }
}
