using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using ValheimPasswordManager.Services;
using ValheimPasswordManager.UI;

namespace ValheimPasswordManager
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "JipZeonGit.Valheim.PasswordManager";
        public const string PluginName = "Valheim Password Manager";
        public const string PluginVersion = "1.0.1";

        private const string ScrollSpeedConfigFileName = "JipZeonGit.Valheim.PasswordManager.ScrollSpeed.cfg";
        private const float DefaultScrollSpeed = 160f;
        private const float MinScrollSpeed = 20f;
        private const float MaxScrollSpeed = 400f;

        internal static Plugin Instance { get; private set; }
        internal static ManualLogSource Log => Instance.Logger;
        internal static PasswordStorageService Storage { get; private set; }
        internal static ModLocalizationService ModLocalization { get; private set; }
        internal static PasswordDialogController DialogController { get; private set; }
        internal static ConfigEntry<float> ScrollSpeedConfig { get; private set; }

        private Harmony _harmony;
        private ConfigFile _scrollSpeedConfigFile;

        private void Awake()
        {
            Instance = this;

            _scrollSpeedConfigFile = new ConfigFile(Path.Combine(Paths.ConfigPath, ScrollSpeedConfigFileName), true);
            ScrollSpeedConfig = _scrollSpeedConfigFile.Bind(
                "UI",
                "PasswordListScrollSpeed",
                DefaultScrollSpeed,
                new ConfigDescription(
                    "Scroll wheel speed for the saved password drawer.",
                    new AcceptableValueRange<float>(MinScrollSpeed, MaxScrollSpeed)));

            Storage = new PasswordStorageService();
            ModLocalization = new ModLocalizationService();
            DialogController = new PasswordDialogController(Storage);

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();

            Logger.LogInfo($"{PluginName} {PluginVersion} loaded.");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            _scrollSpeedConfigFile?.Save();
        }

        internal static float GetPasswordListScrollSpeed()
        {
            if (ScrollSpeedConfig == null)
            {
                return DefaultScrollSpeed;
            }

            return UnityEngine.Mathf.Clamp(ScrollSpeedConfig.Value, MinScrollSpeed, MaxScrollSpeed);
        }
    }
}