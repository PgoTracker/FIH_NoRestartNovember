using EHS;
using EHS.SaveSystem;
using UnityEngine;

namespace NRN
{
    // On the main menu with a run locked: selects its save slot and starts it, the same way
    // clicking the slot and the start button does, so the menu is only passed through. A save
    // slot that is empty or already ended has no run left to resume, so the lock is dropped.
    //
    // StartGameManager.PostInit builds the slots (InitSaveSlots) when the menu loads, with its
    // panel still closed, so the slot can be selected without opening it. The start button
    // becomes interactable once the slot's map is resolved; starting before that would fail.
    public static class MenuResume
    {
        private const float ScanInterval = 0.25f;

        private static StartGameManager _menu;
        // Started from this menu already: if the game stays on it, it isn't started again
        // every frame.
        private static bool _started;
        private static float _nextScan;

        public static void Update()
        {
            if (!RunLock.IsLocked || Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + ScanInterval;

            if (_menu == null)
            {
                _menu = FindMenu();
                _started = false;
                if (_menu == null) return;
            }
            if (_started) return;

            var slot = FindSlot(_menu, RunLock.Slot);
            if (slot == null) return;
            if (slot.IsEmptySlot)
            {
                RunLock.Clear("its save slot is empty");
                return;
            }
            if (slot.IsGameEnded)
            {
                RunLock.Clear("its save has already ended");
                return;
            }

            var active = _menu.activeSlotData;
            if (active == null || active.SlotIndex != slot.SlotIndex)
            {
                _menu.TrySelectSlot(slot.SlotIndex);
                return;
            }

            var startButton = _menu.gameStartBtn;
            if (startButton == null || !startButton.interactable || _menu.isStartingGame) return;

            NrnPlugin.Logger.LogInfo($"Resuming the run in save slot {slot.SlotIndex} (active slot {Save.ActiveSaveSlot}).");
            _started = true;
            _menu.OnGameStartClicked();
        }

        private static StartGameManager FindMenu()
        {
            // Inactive too: the save slot panel stays closed.
            foreach (var menu in Resources.FindObjectsOfTypeAll<StartGameManager>())
            {
                if (menu.gameObject.scene.IsValid()) return menu;
            }
            return null;
        }

        // Null until the menu has built its local slots.
        private static SaveSlotMetaData FindSlot(StartGameManager menu, int slotIndex)
        {
            var slots = menu.localSlotData;
            if (slots == null) return null;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot != null && slot.SlotIndex == slotIndex) return slot;
            }
            return null;
        }
    }
}
