using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Model;
using UI.Builder;
using UI.CarInspector;

namespace LongHoodForward.Patches
{
    /// <summary>
    /// Adds the "Run long-hood forward" / "Run tender-first" toggle to the inspector's Car tab,
    /// right after the loco-only Cut Out / MU fields.
    /// Just before the panel's first AddExpandingVerticalSpacer call we duplicate the builder reference
    /// already on the stack and pass it to our hook. That way the toggle lands above the Select/Follow buttons
    /// however the compiler loads `builder` (parameter or closure field). If the call isn't found,
    /// a postfix appends the toggle at the end instead.
    /// </summary>
    [HarmonyPatch(typeof(CarInspector), "PopulateCarPanel")]
    internal static class CarInspectorPatch
    {
        private static readonly AccessTools.FieldRef<CarInspector, Car> CarRef = AccessTools.FieldRefAccess<CarInspector, Car>("_car");
        private static readonly MethodInfo SpacerMethod = AccessTools.Method(typeof(UIPanelBuilder), nameof(UIPanelBuilder.AddExpandingVerticalSpacer));
        private static readonly MethodInfo HookMethod = AccessTools.Method(typeof(CarInspectorPatch), nameof(AddToggleHook));

        private static bool _inserted;

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            _inserted = false;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(SpacerMethod))
                {
                    // stack: [&builder] -> dup -> [builder, builder] -> ldarg.0 -> [builder, builder, this] -> call hook -> [builder]
                    codes.InsertRange(i, new[]
                    {
                        new CodeInstruction(OpCodes.Dup),
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Call, HookMethod),
                    });
                    _inserted = true;
                    break;
                }
            }
            if (!_inserted)
            {
                Loader.LogError("Could not find the spacer in CarInspector.PopulateCarPanel; appending the toggle at the end of the panel instead");
            }
            return codes;
        }

        private static void Postfix(CarInspector __instance, UIPanelBuilder builder)
        {
            if (!_inserted) AddToggle(__instance, builder);
        }

        // UIPanelBuilder is a struct, so the stack holds its address (ldarga/ldflda), hence `ref`.
        private static void AddToggleHook(ref UIPanelBuilder builder, CarInspector inspector) => AddToggle(inspector, builder);

        private static void AddToggle(CarInspector inspector, UIPanelBuilder builder)
        {
            Car car = CarRef(inspector);
            if (!DesignatedFront.IsSupported(car)) return;

            string label = DesignatedFront.ToggleLabel(car);
            builder.AddField(label, builder.AddToggle(() => DesignatedFront.IsReversed(car), reversed =>
            {
                if (reversed == DesignatedFront.IsReversed(car)) return;
                DesignatedFront.SetReversed(car, reversed);
                MapIconPatch.FlipNow(car);
            }))
            .Tooltip(DesignatedFront.ToggleTitle(car),
                "Treat the long hood as this locomotive's front. AE waypoint orientation (including Waypoint Queue routes) " +
                "and the map icon use the designated front. The reverser and AE direction controls are unchanged.");
        }
    }
}
