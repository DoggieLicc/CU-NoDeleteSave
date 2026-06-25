using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NoDeleteSave;

[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInProcess("CasualtiesUnknown.exe")]
public class NDSPlugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    internal static ConfigEntry<bool> configDeleteOnDeath;
    internal static ConfigEntry<bool> configSaveOnContinueRun;
    private static bool handledDeath = false;

    private void Awake()
    {
        Logger = base.Logger;
        LogAndConsoleAlert("Plugin NoDeleteSave is loaded!");
        configDeleteOnDeath = Config.Bind(
            "General",
            "DeleteOnDeath",
            false,
            "Whether or not to delete the save file on death-screen trigger"
        );
        configSaveOnContinueRun = Config.Bind(
            "General",
            "SaveOnContinueRun",
            true,
            "Whether or not to automatically save the game when choosing to continue your run"
        );
        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), PluginInfo.PLUGIN_GUID);
    }

    public static void LogAndConsoleAlert(string message)
    {
        Logger.LogInfo(message);
        if (ConsoleScript.instance != null)
            ConsoleScript.instance.ExecuteCommand("log [NoDeleteSave] " + message);
    }

    [HarmonyReversePatch]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void BaseStartCoroutine(MonoBehaviour instance, IEnumerator coroutine)
    {
        Logger.LogInfo("called base.StartCoroutine...");
        instance.StartCoroutine(coroutine);
    }

    [HarmonyPatch(typeof(SaveSystem), nameof(SaveSystem.TryLoadGame))]
    public static class TryLoadGame_Patch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            return new CodeMatcher(instructions)
                .MatchForward(false, new CodeMatch(i => i.Calls(typeof(File).GetMethod("Delete"))))
                .ThrowIfInvalid("Could not find call to File.Delete")
                .Advance(-3)
                .SetInstructionAndAdvance(new CodeInstruction(OpCodes.Nop))
                .SetInstructionAndAdvance(new CodeInstruction(OpCodes.Nop))
                .SetInstructionAndAdvance(new CodeInstruction(OpCodes.Nop))
                .SetInstructionAndAdvance(new CodeInstruction(OpCodes.Nop))
                .InstructionEnumeration();
        }
    }

    [HarmonyPatch(typeof(WorldGeneration), nameof(WorldGeneration.ContinueRun))]
    public static class ContinueRun_Patch
    {
        static bool Prefix(WorldGeneration __instance)
        {
            if (
                configSaveOnContinueRun.Value
                && !__instance.doingRegen
                && !__instance.generatingWorld
                && __instance.worldExists
                && PlayerCamera.main.body.transform.position.y
                    < (float)(-(float)((ulong)__instance.halfHeight)) + 3.1f
            )
            {
                __instance.body.forceWalk = false;
                __instance.savePanel.SetActive(false);
                PlayerPrefs.SetInt(
                    "deepestlayer",
                    Math.Max(__instance.biomeDepth + 1, PlayerPrefs.GetInt("deepestlayer"))
                );
                __instance.IncreaseDepthByLayer();
                SaveSystem.SaveGame();
                LogAndConsoleAlert("Saved game on continue run");
                BaseStartCoroutine(__instance, __instance.RegenerateWorld(false));
                return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.HandleDeathScreen))]
    public static class HandleDeathScreen_Patch
    {
        static void Postfix(ref PlayerCamera __instance)
        {
            if (
                configDeleteOnDeath.Value
                && __instance.didDeathScreen
                && !__instance.body.alive
                && !handledDeath
            )
            {
                try
                {
                    File.Delete(Application.persistentDataPath + "\\save.sv");
                    LogAndConsoleAlert("Deleted save.sv on death");
                }
                catch (Exception e)
                {
                    LogAndConsoleAlert($"Unable to delete save on death: {e}");
                }
                handledDeath = true;
            }
            if (!__instance.didDeathScreen && __instance.body.alive)
                handledDeath = false;
        }
    }
}
