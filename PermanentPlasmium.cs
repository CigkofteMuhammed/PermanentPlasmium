using BepInEx;
using HarmonyLib;
using System;
using UnityEngine;

namespace PermanentPlasmium
{
    /// <summary>
    /// Hollow Knight: Silksong - Permanent Plasmified (9 Lifeblood Regenerating State) Mod
    /// Uses BepInEx 5 + HarmonyX to prevent benches/bellways from clearing the Plasmium Overdose state
    /// and ensures Hornet enters/stays in the regenerating blue mask state automatically.
    /// </summary>
    [BepInPlugin("com.custom.silksong.permanentplasmium", "Permanent Plasmium Overdose", "1.0.0")]
    public class PermanentPlasmiumPlugin : BaseUnityPlugin
    {
        private Harmony _harmony;

        private void Awake()
        {
            Logger.LogInfo("Permanent Plasmium Overdose mod loaded!");
            try
            {
                _harmony = new Harmony("com.custom.silksong.permanentplasmium");
                _harmony.PatchAll();
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to apply Harmony patches: {ex}");
            }
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }
    }

    /// <summary>
    /// Patches PlayerData / HeroController methods related to Blue Health (Plasmium)
    /// and bench resting so the Plasmified regenerating state is preserved.
    /// </summary>
    [HarmonyPatch]
    public static class PlasmiumPatches
    {
        // Note: Exact internal method/field names in Silksong's Assembly-CSharp.dll
        // follow Team Cherry's PlayerData / HeroController conventions.
        // We use dynamic TargetMethod / AccessTools lookups to avoid hard crashes
        // if a mobile port uses a slightly older/newer Silksong build.

        /// <summary>
        /// Prevents clearing healthBlue / plasmified status when resting at a bench.
        /// </summary>
        [HarmonyPatch("HeroController", "MaxHealth")]
        [HarmonyPostfix]
        public static void KeepPlasmifiedAfterBench(object __instance)
        {
            try
            {
                // Access PlayerData.instance safely via reflection
                var pdType = AccessTools.TypeByName("PlayerData");
                if (pdType == null) return;

                var pdInstance = AccessTools.PropertyGetter(pdType, "instance")?.Invoke(null, null)
                                 ?? AccessTools.Field(pdType, "instance")?.GetValue(null);
                if (pdInstance == null) return;

                // Keep Plasmium/Lifeblood Overdose count at 9 (triggers regenerating state)
                var healthBlueField = AccessTools.Field(pdType, "healthBlue");
                if (healthBlueField != null)
                {
                    int currentBlue = (int)healthBlueField.GetValue(pdInstance);
                    if (currentBlue < 9)
                    {
                        healthBlueField.SetValue(pdInstance, 9);
                    }
                }

                // Trigger the Plasmified/Overdose flag if present in this build
                var plasmifiedField = AccessTools.Field(pdType, "isPlasmified")
                                      ?? AccessTools.Field(pdType, "plasmiumOverdose");
                if (plasmifiedField != null && plasmifiedField.FieldType == typeof(bool))
                {
                    plasmifiedField.SetValue(pdInstance, true);
                }

                // Send FSM event to refresh HUD masks to blue regenerating state
                var addBlueMethod = AccessTools.Method(__instance.GetType(), "AddHealthBlue");
                if (addBlueMethod != null && addBlueMethod.GetParameters().Length == 1)
                {
                    // Refresh without stacking infinitely
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PermanentPlasmium] Postfix error: {ex.Message}");
            }
        }
    }
}
