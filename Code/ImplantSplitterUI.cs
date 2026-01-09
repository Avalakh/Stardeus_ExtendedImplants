using System.Collections.Generic;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Systems;
using Game.UI;
using Game.Utils;
using KL.Utils;
using UnityEngine;

namespace ExtendedImplants.UI {
    public sealed class ImplantSplitterUI : IUIDataProvider {
        private readonly ImplantSplitterComp splitterComp;
        private readonly Entity entity;
        private readonly GameState S;
        private UDB header;

        public ImplantSplitterUI(ImplantSplitterComp comp, Entity entity, GameState gameState) {
            this.splitterComp = comp;
            this.entity = entity;
            this.S = gameState;
        }

        public Entity Entity => entity;

        public string GetName() {
            return "implant.splitter.title".T();
        }

        public UDB GetUIBlock() {
            return null;
        }

        public void GetUIDetails(List<UDB> res) {
            header ??= UDB.Create(this, UDBT.DTextRBHeader, IconId.WList,
                "implant.splitter.title".T()).AsHeader().WithRBFunction(HideUI);
            res.Add(header);

            res.Add(UDB.Create(this, UDBT.DText, IconId.CInfo,
                "implant.splitter.info".T())
                .WithText("implant.splitter.slots".T(splitterComp.InstalledCount, splitterComp.MaxSlots)));

            var installedIds = splitterComp.GetInstalledImplantIds();
            for (int i = 0; i < splitterComp.MaxSlots; i++) {
                var slotIndex = i;
                var implantId = slotIndex < installedIds.Count ? installedIds[slotIndex] : null;

                if (implantId != null) {
                    res.Add(UDB.Create(this, UDBT.ITextBtn, IconId.CInfo,
                        $"Slot {slotIndex + 1}: {implantId}")
                        .WithText2("implant.splitter.remove".T())
                        .WithClickFunction(() => RemoveImplant(slotIndex)));
                } else {
                    res.Add(UDB.Create(this, UDBT.ITextBtn, IconId.CQuestion,
                        $"Slot {slotIndex + 1}: " + "implant.splitter.empty".T())
                        .WithText2("implant.splitter.add".T())
                        .WithClickFunction(() => AddImplant(slotIndex)));
                }
            }
        }

        private void AddImplant(int slotIndex) {
            // This would need to open a selection dialog for available implants
            // For now, this is a placeholder
            UIPopupWidget.Spawn(IconId.CInfo, "implant.splitter.add".T(),
                "implant.splitter.add.placeholder".T());
        }

        private void RemoveImplant(int slotIndex) {
            // Используем Core's TryRemovePart для удаления импланта из слота
            var slots = splitterComp.GetSplitterSlots();
            if (slotIndex >= 0 && slotIndex < slots.Count) {
                var slot = slots[slotIndex];
                if (slot != null && slot.InstalledDef != null) {
                    // Core уже обрабатывает удаление имплантов через TryRemovePart
                    if (slot.TryRemovePart(S, out var spawnedPart)) {
                        header.NeedsListRebuild = true;
                    }
                }
            }
        }

        public void ShowUI() {
            S.Sig.ShowCenterPanel.Send(this);
        }

        public void HideUI() {
            S.Sig.HideCenterPanel.Send(this);
        }
    }
}

