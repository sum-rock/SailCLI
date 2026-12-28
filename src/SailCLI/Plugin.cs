// Registers SailCLI and manages gameplay effects and scene transitions.
using BepInEx;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.Util;
using SailCLI.World;
using SailConsole;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailCLI
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [BepInDependency("august.sailconsole", PluginInfo.Version)]
    // Finish pending movement before the console submits this frame's input.
    [DefaultExecutionOrder(-10001)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private SailCliShell shell;
        private ShellRegistration registration;

        private void OnEnable()
        {
            shell = new SailCliShell(new SailwindWorld(), PluginInfo.Name, Debug.LogException);
            registration = shell.Register(id: PluginInfo.Guid);
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                ResetOverrides();
            ShipyardIndex.SceneLoaded(scene, mode);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            ResetOverrides();
            registration?.Dispose();
            shell?.CancelMove();
        }

        private static void ResetOverrides()
        {
            PlayerOverrides.Reset();
            WorldRates.Reset();
            WeatherOverride.Reset();
            DamageOverride.Reset();
            BoatDrive.Set(0);
        }

        private void FixedUpdate()
        {
            if (!ShellRegistry.IsOpen)
                BoatDrive.Step();
        }

        private void LateUpdate() => WorldRates.UpdateWind();

        private void Update() => shell.UpdateMove(registration.Console);
    }
}
