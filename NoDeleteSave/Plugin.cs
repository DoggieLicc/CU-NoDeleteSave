using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NoDeleteSave;

[BepInPlugin("doggielicc.nodeletesave", "NoDeleteSave", "1.0.0.0")]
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
        Logger.LogInfo("Plugin NoDeleteSave is loaded!");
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
        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), "doggielicc.nodeletesave");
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
        static void Prefix()
        {
            if (configSaveOnContinueRun.Value)
            {
                SaveSystem.SaveGame();
                Logger.LogInfo("Saved game on continue run");
            }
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
                    Logger.LogInfo("Deleted save.sv on death");
                }
                catch (Exception e)
                {
                    Logger.LogError($"Unable to delete save on death: {e}");
                }
                handledDeath = true;
            }
            if (!__instance.didDeathScreen && __instance.body.alive)
                handledDeath = false;
        }
    }
}
