using BepInEx.Configuration;

namespace NRN
{
    // NRN.cfg, next to the dll: the save slot of the run in progress. Saved as soon as it
    // changes, so closing the game at any moment keeps it.
    public static class RunLock
    {
        public const int None = -1;

        private static ConfigEntry<int> _slot;

        public static void Init(ConfigFile file)
        {
            _slot = file.Bind("Run", "LockedSlot", None,
                "Save slot of the run in progress (-1 = none). Set by the mod: the run is resumed on launch and can't be restarted or left until it ends.");
        }

        public static int Slot => _slot.Value;
        public static bool IsLocked => _slot.Value != None;

        public static void Lock(int slot)
        {
            if (_slot.Value == slot) return;
            _slot.Value = slot;
            NrnPlugin.Logger.LogInfo($"Run started in save slot {slot}: no restarting or leaving until it ends.");
        }

        public static void Clear(string reason)
        {
            if (_slot.Value == None) return;
            NrnPlugin.Logger.LogInfo($"Run in save slot {_slot.Value} unlocked: {reason}.");
            _slot.Value = None;
        }
    }
}
