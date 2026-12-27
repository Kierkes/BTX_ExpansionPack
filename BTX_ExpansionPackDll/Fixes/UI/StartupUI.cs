using BattleTech;
using BattleTech.UI;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace BTX_ExpansionPack.Fixes.UI
{
    internal static class StartupUI
    {
        /// <summary>
        /// Hides startup difficulty options that are not visible or enabled and sorts the rest by UIOrder.
        /// </summary>
        [HarmonyPatch(typeof(SimGameDifficultySettingsModule), "InitSettings")]
        public static class SimGameDifficultySettingsModule_InitSettings
        {
            [HarmonyPostfix]
            [HarmonyWrapSafe]
            public static void Postfix(SimGameDifficulty ___cachedDiff)
            {
                var container = GameObject.Find("OBJ_startOnly_settings");
                var settingsById = new Dictionary<string, SimGameDifficulty.DifficultySetting>();
                foreach (var setting in ___cachedDiff.GetSettings())
                    settingsById.Add(setting.ID, setting);

                var visibleOptions = new List<SGDifficultySettingObject>();
                foreach (var control in container.GetComponentsInChildren<SGDifficultySettingObject>(true))
                {
                    if (control.Setting == null || !settingsById.TryGetValue(control.Setting.ID, out var setting) || !setting.StartOnly)
                        continue;

                    // Hide settings that are not visible or enabled
                    bool isVisible = setting.Visible && setting.Enabled;
                    control.gameObject.SetActive(isVisible);
                    if (isVisible)
                        visibleOptions.Add(control);
                }

                // Sort visible options by UIOrder
                visibleOptions.Sort((a, b) =>
                {
                    var aSetting = settingsById[a.Setting.ID];
                    var bSetting = settingsById[b.Setting.ID];
                    return aSetting.UIOrder != bSetting.UIOrder
                        ? aSetting.UIOrder.CompareTo(bSetting.UIOrder)
                        : aSetting.Name.CompareTo(bSetting.Name);
                });

                foreach (var control in visibleOptions)
                    control.transform.SetAsLastSibling();
            }
        }

        /// <summary>
        /// Fixes the alignment error in the startup difficulty UI.
        /// </summary>
        [HarmonyPatch]
        public static class SimGameDifficultySettingsModule_InitSettings_Patch
        {
            [HarmonyTargetMethod]
            public static MethodBase TargetMethod()
            {
                var type = AccessTools.TypeByName("IRTweaks.Modules.Misc.SimGameDifficultySettingsModule_InitSettings_Patch");
                return type == null
                    ? throw new InvalidOperationException("Could not find the IR Tweaks startup difficulty settings patch.")
                    : (MethodBase)AccessTools.Method(type, "Prefix");
            }

            [HarmonyTranspiler]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var matcher = new CodeMatcher(instructions)
                    .MatchForward(true,
                        new CodeMatch(OpCodes.Ldloc_2),
                        new CodeMatch(OpCodes.Conv_R4),
                        new CodeMatch(OpCodes.Ldc_R4, 1f))
                    .ThrowIfInvalid("Failed to find the row calculation.");

                matcher.Advance(1)
                    .InsertAndAdvance(new CodeInstruction(OpCodes.Sub))
                    .MatchForward(true,
                        new CodeMatch(OpCodes.Mul),
                        new CodeMatch(OpCodes.Sub),
                        new CodeMatch(OpCodes.Sub))
                    .ThrowIfInvalid("Failed to find the scroll-height calculation.")
                    .RemoveInstructions(1);

                return matcher.InstructionEnumeration();
            }
        }
    }
}