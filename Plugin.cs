using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using System;
using System.IO;

namespace NRN
{
    [BepInPlugin(Guid, "No Restart November", "1.0.0")]
    public class NrnPlugin : BasePlugin
    {
        public const string Guid = "com.flippingishard.nrn";

        internal static ManualLogSource Logger { get; private set; }

        private UnityEngine.GameObject _host;

        public override bool Unload()
        {
            if (_host != null)
            {
                _host.SetActive(false);
                UnityEngine.Object.DestroyImmediate(_host);
                _host = null;
            }
            new HarmonyLib.Harmony(Guid).UnpatchSelf();
            RunGuard.Shutdown();
            return true;
        }

        public override void Load()
        {
            Logger = Log;
            try
            {
                // Next to the dll instead of BepInEx\config, so the locked run travels with the
                // mod's folder.
                string folder = Path.GetDirectoryName(typeof(NrnPlugin).Assembly.Location) ?? Paths.ConfigPath;
                RunLock.Init(new ConfigFile(Path.Combine(folder, "NRN.cfg"), true));

                RunGuard.Install(new Harmony(Guid));

                ClassInjector.RegisterTypeInIl2Cpp<NrnBehaviour>();

                var go = _host = new GameObject("NRN");
                GameObject.DontDestroyOnLoad(go);
                go.AddComponent<NrnBehaviour>();

                Logger.LogInfo(RunLock.IsLocked
                    ? $"No Restart November loaded. Run in progress in save slot {RunLock.Slot}: it will be resumed."
                    : "No Restart November loaded. No run in progress.");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error loading the mod: {ex}");
            }
        }
    }

    // Keeps the run's lock up to date in game and resumes the locked run from the main menu.
    // Must have the IntPtr constructor for IL2CPP interop.
    public class NrnBehaviour : MonoBehaviour
    {
        public NrnBehaviour(IntPtr ptr) : base(ptr) { }

        void Update()
        {
            try
            {
                RunGuard.Update();
            }
            catch (Exception ex)
            {
                NrnPlugin.Logger.LogError($"Error guarding the run: {ex}");
            }

            try
            {
                MenuResume.Update();
            }
            catch (Exception ex)
            {
                NrnPlugin.Logger.LogError($"Error resuming the run: {ex}");
            }
        }
    }
}
