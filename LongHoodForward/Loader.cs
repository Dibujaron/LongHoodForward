using System;
using System.Reflection;
using HarmonyLib;
using LongHoodForward.Patches;
using Railroader.Modding;

namespace LongHoodForward
{
    public class Loader : IModEntryPoint
    {
        internal static IModContext Context { get; private set; }
        internal static Harmony Harmony { get; private set; }

        public void OnModLoad(IModContext modContext)
        {
            Context = modContext;
            Harmony = new Harmony(modContext.ModIdentifier);
            try
            {
                Harmony.PatchAll(Assembly.GetExecutingAssembly());
                FrontEndCallSitePatcher.Start(Harmony);
                Log("Loaded");
            }
            catch (Exception ex)
            {
                modContext.Log.Error(ex, $"Failed to load {modContext.ModIdentifier}");
            }
        }

        public void OnModUnload()
        {
            Harmony?.UnpatchAll(Context?.ModIdentifier);
        }

        internal static void Log(string message) => Context?.Log.Info($"[LongHoodForward] {message}");
        internal static void LogError(string message) => Context?.Log.Error($"[LongHoodForward] {message}");
    }
}
