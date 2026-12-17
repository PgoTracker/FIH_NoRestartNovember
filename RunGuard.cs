using EHS;
using EHS.Network;
using EHS.SaveSystem;
using HarmonyLib;
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NRN
{
    // In game: a local solo run that hasn't ended is locked, and while it is the game can't
    // restart it or go back to the main menu. Online sessions (joined lobbies and the online
    // world slot) are left alone.
    //
    // Restarting: the pause menu button, the quick restart button and RequestRestartGame all
    // ask GameEndManager.CanLocalPlayerRequestRestart, so refusing it there blocks every way
    // in; CanShowRestartButton is refused too so the pause menu hides the button. Leaving:
    // "Save and exit" is hidden and its click and action are skipped. All patched methods
    // have a body of their own (checked in fih-address-map.json: no folded twins) and take
    // no parameters, patched one by one so one a game update removed only costs that patch.
    public static class RunGuard
    {
        // StartGameManager.FIRST_LOCAL_SLOT_INDEX: 1 is the online world's slot.
        public const int FirstLocalSlot = 2;
        private const float ScanInterval = 1f;

        private static readonly (Type type, string method, string patch)[] Targets =
        {
            (typeof(GameEndManager), "CanLocalPlayerRequestRestart", nameof(RefuseBool)),
            (typeof(GamePauseMenuController), "CanShowRestartButton", nameof(RefuseBool)),
            (typeof(GamePauseMenuController), "OnSaveAndExitClicked", nameof(SkipWhileActive)),
            (typeof(GamePauseMenuController), "ExecuteSaveAndExitAction", nameof(SkipWhileActive)),
        };

        // A locked run is being played right now.
        public static bool Active { get; private set; }

        private static GamePauseMenuController[] _pauseMenus = Array.Empty<GamePauseMenuController>();
        private static readonly List<GameObject> _hiddenButtons = new List<GameObject>();
        private static float _nextScan;

        public static void Install(Harmony harmony)
        {
            foreach (var (type, name, patch) in Targets)
            {
                try
                {
                    var method = AccessTools.Method(type, name);
                    if (method == null)
                    {
                        NrnPlugin.Logger.LogWarning($"{type.Name}.{name} not found; not blocked.");
                        continue;
                    }
                    var hook = new HarmonyMethod(typeof(RunGuard), patch);
                    if (patch == nameof(RefuseBool))
                        harmony.Patch(method, postfix: hook);
                    else
                        harmony.Patch(method, prefix: hook);
                }
                catch (Exception ex)
                {
                    NrnPlugin.Logger.LogWarning($"Could not patch {type.Name}.{name}: {ex.Message}");
                }
            }
        }

        internal static void Shutdown()
        {
            RestoreSaveAndExit();
            _pauseMenus = Array.Empty<GamePauseMenuController>();
            Active = false; // Preserve the on-disk run lock.
        }

        public static void Update()
        {
            Active = UpdateLock();
            if (Active)
                HideSaveAndExit();
            else
                RestoreSaveAndExit();
        }

        // Locks the run being played, or unlocks it once it has ended. Returns whether a
        // locked run is being played.
        private static bool UpdateLock()
        {
            var player = PlayerRef.LocalPlayer;
            if (player == null) return false;
            var worldSave = player.GameRefs?.WorldSaveManager;
            if (worldSave == null) return false;
            var progress = worldSave.GetCurrentProgress();
            if (progress == null) return false;

            int slot = Save.ActiveSaveSlot;
            if (slot < FirstLocalSlot || PlayerConnections.IsMultiplayerClient()) return false;

            if (progress.IsGameEnded)
            {
                if (RunLock.Slot == slot) RunLock.Clear("the run ended");
                return false;
            }
            RunLock.Lock(slot);
            return true;
        }

        // Every frame, as the pause menu may show the button again when it opens.
        private static void HideSaveAndExit()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + ScanInterval;
                // Inactive too: the pause menu is closed most of the time.
                _pauseMenus = Resources.FindObjectsOfTypeAll<GamePauseMenuController>();
            }

            foreach (var menu in _pauseMenus)
            {
                if (menu == null || !menu.gameObject.scene.IsValid()) continue;
                var button = menu.saveAndExitButton;
                if (button == null || !button.gameObject.activeSelf) continue;
                button.gameObject.SetActive(false);
                _hiddenButtons.Add(button.gameObject);
            }
        }

        // Only the buttons this mod hid: the game hides it on its own in some sessions.
        private static void RestoreSaveAndExit()
        {
            if (_hiddenButtons.Count == 0) return;
            foreach (var button in _hiddenButtons)
            {
                if (button != null) button.SetActive(true);
            }
            _hiddenButtons.Clear();
        }

        private static void RefuseBool(ref bool __result)
        {
            if (Active) __result = false;
        }

        private static bool SkipWhileActive()
        {
            if (!Active) return true;
            NrnPlugin.Logger.LogInfo("Save and exit refused: the run must be finished first.");
            return false;
        }
    }
}
