using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;

namespace Multiplayer.Client.Patches
{
    [HarmonyPatch(typeof(FishShadowComponent), nameof(FishShadowComponent.MapComponentTick))]
    public static class FishShadowComponent_MapComponentTick_Patch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo objectHash = AccessTools.Method(typeof(object), nameof(object.GetHashCode));
            MethodInfo waterBodyHash = AccessTools.Method(typeof(FishShadowComponent_MapComponentTick_Patch), nameof(FishShadowComponent_MapComponentTick_Patch.WaterBodyHash));

            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(objectHash))
                    yield return new CodeInstruction(OpCodes.Call, waterBodyHash);
                else
                    yield return instruction;
            }
        }

        public static int WaterBodyHash(WaterBody body)
        {
            if (Multiplayer.Client == null)
                return body.GetHashCode();

            return Gen.HashCombineInt(body.map?.uniqueID ?? 0, body.rootCell.x, body.rootCell.z, (int)body.waterBodyType);
        }
    }


    // Suppress auto-popup of Dialog_NamePlayerGravship in MP.
    // Manual rename via inspect tab (IRenameable) is already synced by SyncMethods.
    [HarmonyPatch(typeof(Building_GravEngine), nameof(Building_GravEngine.UpdateSubstructureIfNeeded))]
    public static class SuppressGravshipNamingDialog
    {
        static void Prefix(ref bool ___haveShownNameDialog)
        {
            if (Multiplayer.Client == null) return;

            ___haveShownNameDialog = true;
        }
    }

    [HarmonyPatch(typeof(CompStatue), nameof(CompStatue.InitFakePawn))]
    public static class PatchInitFakePawnToNotSyncPawnName
    {
        static void Prefix(ref bool __state)
        {
            if (Multiplayer.Client == null) return;

            if(!Multiplayer.dontSync)
            {
                Multiplayer.dontSync = true;
                __state = true;
            }
        }

        static void Finalizer(bool __state)
        {
            if (__state)
                Multiplayer.dontSync = false;
        }
    }

    // A recheck from the interface would change on one client only whether pawns fish in this zone.
    // The simulation rechecks the pause on its own.
    [HarmonyPatch(typeof(Zone_Fishing), nameof(Zone_Fishing.RecheckPausedDueToResourceCount))]
    static class DontRecheckFishingZonePauseInInterface
    {
        static bool Prefix() => !Multiplayer.InInterface;
    }

    // The blocked and outdoors checks of a thruster can change its link to the grav engine.
    // Only the simulation runs these checks. The inspect pane shows the result of the last one.
    [HarmonyPatch]
    static class DontRecalculateThrusterInInterface
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(CompGravshipThruster), nameof(CompGravshipThruster.RecalculateBlocked));
            yield return AccessTools.DeclaredMethod(typeof(CompGravshipThruster), nameof(CompGravshipThruster.RecalculateOutdoors));
        }

        static bool Prefix() => !Multiplayer.InInterface;
    }

    // The Vacuum getter writes the stored vacuum of rooms open to space and of doorways.
    // The simulation reads that stored value directly, without the getter.
    [HarmonyPatch(typeof(Room), nameof(Room.Vacuum), MethodType.Getter)]
    static class DontStoreRoomVacuumInInterface
    {
        static void Prefix(Room __instance, ref float? __state)
        {
            if (Multiplayer.InInterface)
                __state = __instance.vacuum;
        }

        static void Finalizer(Room __instance, float? __state)
        {
            if (__state.HasValue)
                __instance.vacuum = __state.Value;
        }
    }
}
