namespace Atlas;

using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using UnityEngine;

[HarmonyPatch(typeof(ZDO))]
static class ZDOPatch {
  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDO.InvalidateSector))]
  static IEnumerable<CodeInstruction> InvalidateSectorTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldsfld, AccessTools.Field(typeof(ZoneSystem), nameof(ZoneSystem.SectorZero))))
        .ThrowIfInvalid("Could not patch ZDO.InvalidateSector()! (sector-zero)")
        .SetInstruction(
            new CodeInstruction(
                OpCodes.Ldsfld,
                AccessTools.Field(typeof(PackedSectorIndex), nameof(PackedSectorIndex.SectorInvalid))))
        .InstructionEnumeration();
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDO.InternalSetPosition))]
  static void InternalSetPositionPrefix(ZDO __instance, Vector3 pos) {
    if (__instance.OutsideZones && __instance.m_position == pos) {
      __instance.SetSector(__instance.GetSectorIndex(), PackedSectorIndex.SectorInvalid);
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDO.SetSector))]
  static bool SetSectorPrefix(
      ZDO __instance, ZoneSystem.SectorIndex sectorIndex, ZoneSystem.SectorIndex oldSector) {
    ZoneSystem.SectorIndex previousSector =
        __instance.OutsideZones ? PackedSectorIndex.SectorInvalid : oldSector;

    if (previousSector == sectorIndex) {
      return false;
    }

    ZDOMan zdoManager = ZDOMan.s_instance;

    if (Game.instance.PortalPrefabHash.Contains(__instance.m_prefab)) {
      if (!PackedSectorIndex.IsInvalid(previousSector)
          && zdoManager.m_portalObjects.TryGetValue(previousSector, out List<ZDO> oldPortals)
          && oldPortals.Remove(__instance)
          && oldPortals.Count <= 0) {
        zdoManager.m_portalObjects.Remove(previousSector);
      }

      __instance.OutsideZones = PackedSectorIndex.IsInvalid(sectorIndex);

      if (!PackedSectorIndex.IsInvalid(sectorIndex)) {
        zdoManager.m_portalObjects.AddItemToList(sectorIndex, __instance);
      }

      zdoManager.DirtyPortalObjects = true;
    } else {
      zdoManager.RemoveFromSector(__instance, previousSector);
      __instance.OutsideZones = PackedSectorIndex.IsInvalid(sectorIndex);
      zdoManager.AddToSector(__instance, sectorIndex);
    }

    if (ZNet.m_isServer) {
      zdoManager.ZDOSectorInvalidated(__instance);
    }

    return false;
  }
}

