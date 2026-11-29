using HarmonyLib;
using Model;
using UI.Map;
using UnityEngine;

namespace LongHoodForward.Patches
{
    /// <summary>
    /// The map icon is rotated to match the car's yaw, so it points toward the physical F end.
    /// For a reversed loco, turn it 180 degrees about world up.
    /// </summary>
    [HarmonyPatch(typeof(Car), "UpdateMapIconPosition")]
    internal static class MapIconPatch
    {
        private static readonly AccessTools.FieldRef<Car, MapIcon> MapIconRef = AccessTools.FieldRefAccess<Car, MapIcon>("MapIcon");

        private static void Postfix(Car __instance, MapIcon ___MapIcon)
        {
            if (___MapIcon == null || !DesignatedFront.IsReversed(__instance)) return;
            Flip(___MapIcon);
        }

        /// <summary>Rotates the icon immediately after a toggle, without waiting for the car to move.</summary>
        internal static void FlipNow(Car car)
        {
            MapIcon icon = MapIconRef(car);
            if (icon != null) Flip(icon);
        }

        private static void Flip(MapIcon icon)
        {
            Transform t = icon.transform;
            t.rotation = Quaternion.AngleAxis(180f, Vector3.up) * t.rotation;
        }
    }
}
