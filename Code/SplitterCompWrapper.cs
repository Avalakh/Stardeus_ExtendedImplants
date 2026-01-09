using System.Collections.Generic;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Systems;
using Game.Systems.BodyParts;
using Game.UI;
using Game.Utils;
using KL.Utils;
using ExtendedImplants.UI;
using UnityEngine;

namespace ExtendedImplants {
    // Обертка для компонента ImplantSplitterComp, которая работает после уничтожения объекта
    public sealed class SplitterCompWrapper {
        private readonly BodyPartSlot slot;
        private readonly Entity entity;
        private readonly GameState S;
        private ImplantSplitterUI ui;
        private ImplantSplitterComp wrappedComp;
        
        public SplitterCompWrapper(BodyPartSlot slot, Entity entity, GameState s) {
            this.slot = slot;
            this.entity = entity;
            this.S = s;
        }
        
        public void OpenSplitterUI() {
            // Пробуем найти реальный компонент
            if (wrappedComp == null) {
                wrappedComp = entity.GetComponent<ImplantSplitterComp>();
            }
            
            // Создаем UI с компонентом
            if (ui == null && entity != null && S != null) {
                if (wrappedComp != null) {
                    ui = new ImplantSplitterUI(wrappedComp, entity, S);
                } else {
                    // Создаем временный компонент для UI
                    var tempComp = new ImplantSplitterComp();
                    // Используем reflection для установки entity
                    var entityField = typeof(BaseComponent<ImplantSplitterComp>).GetField("entity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (entityField != null) {
                        entityField.SetValue(tempComp, entity);
                    }
                    var sField = typeof(BaseComponent<ImplantSplitterComp>).GetField("S", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (sField != null) {
                        sField.SetValue(tempComp, S);
                    }
                    ui = new ImplantSplitterUI(tempComp, entity, S);
                }
            }
            ui?.ShowUI();
        }
        
        // Неявное преобразование в ImplantSplitterComp для использования в патче
        public static implicit operator ImplantSplitterComp(SplitterCompWrapper wrapper) {
            if (wrapper.wrappedComp != null) {
                return wrapper.wrappedComp;
            }
            // Создаем временный компонент
            var tempComp = new ImplantSplitterComp();
            var entityField = typeof(BaseComponent<ImplantSplitterComp>).GetField("entity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (entityField != null) {
                entityField.SetValue(tempComp, wrapper.entity);
            }
            var sField = typeof(BaseComponent<ImplantSplitterComp>).GetField("S", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (sField != null) {
                sField.SetValue(tempComp, wrapper.S);
            }
            return tempComp;
        }
    }
}
