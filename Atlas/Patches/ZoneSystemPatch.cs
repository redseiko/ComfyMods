namespace Atlas;

using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using UnityEngine;

using static PluginConfig;

[HarmonyPatch(typeof(ZoneSystem))]
static class ZoneSystemPatch {
  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZoneSystem.GenerateLocationsIfNeeded))]
  static bool GenerateLocationsIfNeededPrefix() {
    if (IgnoreGenerateLocationsIfNeeded.Value) {
      return false;
    }

    return true;
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZoneSystem.Load))]
  static IEnumerable<CodeInstruction> LoadTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldloc_3),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZoneSystem), nameof(ZoneSystem.m_locationVersion))))
        .ThrowIfInvalid("Could not patch ZoneSystem.Load()! (location-version)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(ZoneSystemPatch), nameof(CheckLocationVersionDelegate))))
        .InstructionEnumeration();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZoneSystem.Load))]
  static void LoadPostfix(ZoneSystem __instance) {
    if (!__instance.m_locationsGenerated && IgnoreLocationVersion.Value) {
      __instance.m_locationsGenerated = true;
    }
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZoneSystem.LoadOld))]
  static IEnumerable<CodeInstruction> LoadOldTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldloc_1),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZoneSystem), nameof(ZoneSystem.m_locationVersion))))
        .ThrowIfInvalid("Could not patch ZoneSystem.LoadOld()! (location-version)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(ZoneSystemPatch), nameof(CheckLocationVersionDelegate))))
        .InstructionEnumeration();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZoneSystem.LoadOld))]
  static void LoadOldPostfix(ZoneSystem __instance) {
    if (!__instance.m_locationsGenerated && IgnoreLocationVersion.Value) {
      __instance.LocationsGenerated = true;
    }
  }

  static int CheckLocationVersionDelegate(int locationVersion, ZoneSystem zoneSystem) {
    if (IgnoreLocationVersion.Value) {
      PluginLogger.LogInfo(
          $"File locationVersion is: {locationVersion}, overriding to: {zoneSystem.m_locationVersion}");

      return zoneSystem.m_locationVersion;
    }

    return locationVersion;
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZoneSystem.GetZone))]
  static void GetZonePostfix(Vector3 point, ref Vector2s __result) {
    if (PackedSectorIndex.IsWorldCoordOutsideClamp(point)) {
      __result = PackedSectorIndex.GetClampedZone(point);
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZoneSystem.GetSectorIndex))]
  static void GetSectorIndexPostfix(Vector3 point, ref ZoneSystem.SectorIndex __result) {
    if (PackedSectorIndex.IsOutside(__result)) {
      __result = ZoneSystem.SectorToIndex(ZoneSystem.GetZone(point));
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZoneSystem.SectorToIndex), typeof(int), typeof(int))]
  static void SectorToIndexPostfix(int sectorX, int sectorY, ref ZoneSystem.SectorIndex __result) {
    if (__result.Sector == 0U && (sectorX != -256 || sectorY != -256)) {
      __result = PackedSectorIndex.PackOutside(sectorX, sectorY);
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZoneSystem.IndexToSector))]
  static void IndexToSectorPostfix(uint index, ref Vector2s __result) {
    if ((index & PackedSectorIndex.OutsideFlag) != 0U) {
      __result = PackedSectorIndex.UnpackOutside(index);
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZoneSystem.GetZonesChunk))]
  static void GetZonesChunkPostfix(ZoneSystem.SectorIndex sectorIndex, ref ZoneSystem.ChunkIndex __result) {
    if (PackedSectorIndex.IsOutsideOrInvalid(sectorIndex)) {
      __result = ZoneSystem.ChunkZero;
    }
  }
}
