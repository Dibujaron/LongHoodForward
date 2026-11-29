using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Model;
using Model.AI.Waypoints;
using Track.Search;

namespace LongHoodForward.Patches
{
    /// <summary>
    /// Makes <see cref="PosedWaypoint.FrontEnd"/> return the designated front instead of the physical one.
    ///
    /// FrontEnd is so small that Mono may inline it into callers, which would skip a plain Harmony prefix.
    /// So in addition to the prefix, every method that calls FrontEnd (in the game and in other loaded mods,
    /// such as Waypoint Queue) gets a transpiler that redirects the call to <see cref="DesignatedFront.FrontEnd"/>.
    /// </summary>
    internal static class FrontEndCallSitePatcher
    {
        private static readonly MethodInfo OriginalFrontEnd = AccessTools.Method(typeof(PosedWaypoint), nameof(PosedWaypoint.FrontEnd));
        private static readonly MethodInfo DesignatedFrontEnd = AccessTools.Method(typeof(DesignatedFront), nameof(DesignatedFront.FrontEnd));

        private static Harmony _harmony;
        private static readonly HashSet<MethodBase> Patched = new HashSet<MethodBase>();
        private static readonly HashSet<string> ScannedAssemblies = new HashSet<string>();

        public static void Start(Harmony harmony)
        {
            _harmony = harmony;

            _harmony.Patch(OriginalFrontEnd, prefix: new HarmonyMethod(typeof(FrontEndCallSitePatcher), nameof(FrontEndPrefix)));

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                TryScan(assembly);
            }
            AppDomain.CurrentDomain.AssemblyLoad += (_, args) => TryScan(args.LoadedAssembly);
        }

        private static bool FrontEndPrefix(BaseLocomotive locomotive, ref ConsistEnd __result)
        {
            __result = DesignatedFront.FrontEnd(locomotive);
            return false;
        }

        private static void TryScan(Assembly assembly)
        {
            try
            {
                if (!ShouldScan(assembly)) return;
                if (!ScannedAssemblies.Add(assembly.FullName)) return;
                Scan(assembly);
            }
            catch (Exception ex)
            {
                Loader.LogError($"Failed scanning {assembly.GetName().Name} for FrontEnd call sites: {ex}");
            }
        }

        private static bool ShouldScan(Assembly assembly)
        {
            if (assembly.IsDynamic) return false;
            if (assembly == typeof(FrontEndCallSitePatcher).Assembly) return false;
            string name = assembly.GetName().Name;
            if (name == "Railroader") return true;
            // Mods that reference the game assembly (Waypoint Queue, etc.).
            return assembly.GetReferencedAssemblies().Any(r => r.Name == "Railroader");
        }

        private static void Scan(Assembly assembly)
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t != null).ToArray();
            }

            foreach (Type type in types)
            {
                if (type.IsGenericTypeDefinition) continue;
                foreach (MethodBase method in DeclaredMethods(type))
                {
                    if (method.IsAbstract || method.ContainsGenericParameters) continue;
                    if (Patched.Contains(method)) continue;
                    if (!CallsFrontEnd(method)) continue;

                    try
                    {
                        _harmony.Patch(method, transpiler: new HarmonyMethod(typeof(FrontEndCallSitePatcher), nameof(Transpiler)));
                        Patched.Add(method);
                        Loader.Log($"Redirected FrontEnd call in {type.FullName}.{method.Name}");
                    }
                    catch (Exception ex)
                    {
                        Loader.LogError($"Failed to patch {type.FullName}.{method.Name}: {ex.Message}");
                    }
                }
            }
        }

        private static IEnumerable<MethodBase> DeclaredMethods(Type type)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (MethodInfo m in type.GetMethods(flags)) yield return m;
            foreach (ConstructorInfo c in type.GetConstructors(flags)) yield return c;
        }

        internal static bool CallsFrontEnd(MethodBase method)
        {
            MethodBody body;
            try { body = method.GetMethodBody(); } catch { return false; }
            if (body == null) return false;
            try
            {
                if (method.Module == OriginalFrontEnd.Module)
                {
                    // Fast path inside the game assembly: look for `call <FrontEnd token>` in the raw IL
                    // instead of decoding thousands of method bodies.
                    return ContainsCall(body.GetILAsByteArray(), OriginalFrontEnd.MetadataToken);
                }
                return PatchProcessor.ReadMethodBody(method).Any(pair => pair.Value is MethodInfo mi && mi == OriginalFrontEnd);
            }
            catch
            {
                return false;
            }
        }

        private static bool ContainsCall(byte[] il, int token)
        {
            if (il == null) return false;
            byte b0 = (byte)token, b1 = (byte)(token >> 8), b2 = (byte)(token >> 16), b3 = (byte)(token >> 24);
            for (int i = 0; i + 4 < il.Length; i++)
            {
                // 0x28 = call. A false positive only costs one accurate check by Harmony's transpiler (no-op if absent).
                if (il[i] == 0x28 && il[i + 1] == b0 && il[i + 2] == b1 && il[i + 3] == b2 && il[i + 4] == b3) return true;
            }
            return false;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(OriginalFrontEnd))
                {
                    instruction.operand = DesignatedFrontEnd;
                }
                yield return instruction;
            }
        }
    }
}
