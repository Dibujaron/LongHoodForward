using HarmonyLib;
using Model;
using Model.AI;
using TMPro;
using UI;
using UI.EngineControls;

namespace LongHoodForward.Patches
{
    /// <summary>
    /// Flips the AE Road/Yard direction control for a reversed loco, so "F" means the designated front.
    /// Only the UI is changed. The AE's internal Orders.Forward still means the physical F end,
    /// so headlights, the planner, scripting and other mods are unaffected.
    /// </summary>
    internal static class AutoEngineerDirectionPatches
    {
        private static readonly AccessTools.FieldRef<EngineControlSetBase, BaseLocomotive> LocomotiveRef =
            AccessTools.FieldRefAccess<EngineControlSetBase, BaseLocomotive>("<Locomotive>k__BackingField");

        internal static bool IsReversed(EngineControlSetBase controls) => DesignatedFront.IsReversed(LocomotiveRef(controls));

        internal static string Label(bool physicalForward, bool reversed) => (physicalForward != reversed) ? "F" : "R";

        internal static float SliderValue(bool physicalForward, bool reversed) => (physicalForward != reversed) ? 1f : 0f;

        internal static Orders CurrentOrders(EngineControlSetBase controls)
        {
            BaseLocomotive loco = LocomotiveRef(controls);
            return loco == null ? Orders.Disabled : new AutoEngineerPersistence(loco.KeyValueObject).Orders;
        }
    }

    [HarmonyPatch(typeof(AutoEngineerRoadControls))]
    internal static class PatchAutoEngineerRoadControls
    {
        [HarmonyPostfix]
        [HarmonyPatch("UpdateControls")]
        private static void UpdateControlsPostfix(AutoEngineerRoadControls __instance, TMP_Text ___directionLabel)
        {
            if (!AutoEngineerDirectionPatches.IsReversed(__instance)) return;
            Orders orders = AutoEngineerDirectionPatches.CurrentOrders(__instance);
            ___directionLabel.text = AutoEngineerDirectionPatches.Label(orders.Forward, true);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(AutoEngineerRoadControls.OnOrdersDidChange))]
        private static void OnOrdersDidChangePostfix(AutoEngineerRoadControls __instance, Orders orders, CarControlSlider ___directionSlider)
        {
            if (!AutoEngineerDirectionPatches.IsReversed(__instance)) return;
            ___directionSlider.SetValueWithoutNotify(AutoEngineerDirectionPatches.SliderValue(orders.Forward, true));
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AutoEngineerRoadControls.HandleDirectionDidChange))]
        private static void HandleDirectionDidChangePrefix(AutoEngineerRoadControls __instance, ref float value)
        {
            if (!AutoEngineerDirectionPatches.IsReversed(__instance)) return;
            value = value > 0f ? 0f : 1f;
        }
    }

    [HarmonyPatch(typeof(AutoEngineerYardControls))]
    internal static class PatchAutoEngineerYardControls
    {
        [HarmonyPostfix]
        [HarmonyPatch("UpdateControls")]
        private static void UpdateControlsPostfix(AutoEngineerYardControls __instance, TMP_Text ___directionLabel)
        {
            if (!AutoEngineerDirectionPatches.IsReversed(__instance)) return;
            Orders orders = AutoEngineerDirectionPatches.CurrentOrders(__instance);
            ___directionLabel.text = AutoEngineerDirectionPatches.Label(orders.Forward, true);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(AutoEngineerYardControls.OnOrdersDidChange))]
        private static void OnOrdersDidChangePostfix(AutoEngineerYardControls __instance, Orders orders, CarControlSlider ___directionSlider)
        {
            if (!AutoEngineerDirectionPatches.IsReversed(__instance)) return;
            ___directionSlider.SetValueWithoutNotify(AutoEngineerDirectionPatches.SliderValue(orders.Forward, true));
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AutoEngineerYardControls.HandleDirectionDidChange))]
        private static void HandleDirectionDidChangePrefix(AutoEngineerYardControls __instance, ref float value)
        {
            if (!AutoEngineerDirectionPatches.IsReversed(__instance)) return;
            value = value > 0f ? 0f : 1f;
        }
    }
}
