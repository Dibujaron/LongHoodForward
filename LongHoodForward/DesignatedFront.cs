using System.Linq;
using Game.Messages;
using Game.State;
using Model;
using Model.AI.Waypoints;
using Track.Search;

namespace LongHoodForward
{
    /// <summary>
    /// The per-locomotive "run reversed" flag and the designated-front helpers built on it.
    /// The flag is stored on the locomotive's KeyValueObject, so it saves with the game and syncs in multiplayer.
    /// </summary>
    public static class DesignatedFront
    {
        public const string Key = "longhoodforward.reversed";

        /// <summary>
        /// Diesel-only for now. Steam has an obvious front, and we haven't found a good label for running a
        /// steamer reversed. The steam labels below are kept so this is a one-line change to re-enable.
        /// Gating here (not just hiding the toggle) means a flag left on a steamer from testing has no effect.
        /// </summary>
        public static bool IsSupported(Car car) => car != null && car.CarType.IsLocomotiveDiesel;

        public static bool IsReversed(Car car)
        {
            if (!IsSupported(car)) return false;
            var kvo = car.KeyValueObject;
            if (kvo == null || !kvo.Keys.Contains(Key)) return false;
            return kvo[Key].BoolValue;
        }

        public static void SetReversed(Car car, bool reversed)
        {
            if (car == null) return;
            StateManager.ApplyLocal(new PropertyChange(car.id, Key, new BoolPropertyValue(reversed)));
        }

        /// <summary>Short field label, sized to match the inspector's other labels (Cut Out, MU, ...).</summary>
        public static string ToggleLabel(Car car)
        {
            if (car is SteamLocomotive steam)
            {
                // Tank engines (e.g. the K-28T) have no tender in their definition.
                return steam.hasTender ? "Tender First" : "Bunker First";
            }
            return "Long Hood Fwd";
        }

        /// <summary>Full wording, used as the tooltip title.</summary>
        public static string ToggleTitle(Car car)
        {
            if (car is SteamLocomotive steam)
            {
                return steam.hasTender ? "Run tender-first" : "Run bunker-first";
            }
            return "Run long-hood forward";
        }

        /// <summary>
        /// The game's <see cref="PosedWaypoint.FrontEnd"/>, adjusted for the designated front.
        /// Every call to PosedWaypoint.FrontEnd we can find is redirected here, so JIT inlining of that
        /// tiny method can't bypass the patch.
        /// </summary>
        public static ConsistEnd FrontEnd(BaseLocomotive locomotive)
        {
            ConsistEnd physical = locomotive.EndToLogical(Car.End.F) != Car.LogicalEnd.A ? ConsistEnd.B : ConsistEnd.A;
            if (!IsReversed(locomotive)) return physical;
            return physical == ConsistEnd.A ? ConsistEnd.B : ConsistEnd.A;
        }
    }
}
