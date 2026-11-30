namespace Atlas;

using System;
using System.Collections.Generic;
using System.Reflection.Emit;

using ComfyLib;

using HarmonyLib;

using UnityEngine;

[HarmonyPatch(typeof(ZDOMan))]
static class ZDOManPatch {
  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDOMan.Load))]
  static IEnumerable<CodeInstruction> LoadTranspiler(
      IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchEndForward(
            new CodeMatch(OpCodes.Ldstr, "Adding to Dictionary"))
        .ThrowIfInvalid($"Could not patch ZDOMan.Load()! (adding-to-dictionary)")
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDOMan), nameof(ZDOMan.m_objectsByID))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDO), nameof(ZDO.m_uid))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(
                OpCodes.Callvirt,
                AccessTools.Method(typeof(Dictionary<ZDOID, ZDO>), nameof(Dictionary<ZDOID, ZDO>.Add))))
        .ThrowIfInvalid("Could not patch ZDOMan.Load()! (add-objects-by-id)")
        .Advance(offset: 5)
        .SetInstructionAndAdvance(
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ZDOManPatch), nameof(AddObjectsByIdDelegate))))
        .InstructionEnumeration();
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDOMan.LoadChunks))]
  static IEnumerable<CodeInstruction> LoadChunksTranspiler(
      IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        // Add exception handling for duplicate ZDOs saved.
        .Start()
        .MatchEndForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDOMan), nameof(ZDOMan.m_objectsByID))),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDOMan), nameof(ZDOMan.m_objectsByID))),
            new CodeMatch(OpCodes.Callvirt))
        .ThrowIfInvalid($"Could not patch ZDOMan.LoadChunks()! (ensure-capacity)")
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDOMan), nameof(ZDOMan.m_objectsByID))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDO), nameof(ZDO.m_uid))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(
                OpCodes.Callvirt,
                AccessTools.Method(typeof(Dictionary<ZDOID, ZDO>), nameof(Dictionary<ZDOID, ZDO>.Add))))
        .ThrowIfInvalid("Could not patch ZDOMan.LoadChunks()! (add-objects-by-id)")
        .Advance(offset: 5)
        .SetInstructionAndAdvance(
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ZDOManPatch), nameof(AddObjectsByIdDelegate))))
        .InstructionEnumeration();
  }

  static void AddObjectsByIdDelegate(Dictionary<ZDOID, ZDO> objectsById, ZDOID uid, ZDO zdo) {
    if (objectsById.ContainsKey(uid)) {
      PluginLogger.LogWarning($"Duplicate ZDO ({uid}) detected, overwriting.");
    }

    objectsById[uid] = zdo;

    ZDOManUtils.SetTimeCreatedFields(zdo);
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZDOMan.LoadChunks))]
  static void LoadChunksPostfix(ZDOMan __instance) {
    ZDOManUtils.ValidatePortalObjects(__instance);
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDOMan.RPC_ZDOData))]
  static IEnumerable<CodeInstruction> RPC_ZDODataTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchEndForward(
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(ZNet), nameof(ZNet.IsServer))),
            new CodeMatch(OpCodes.Brfalse),
            new CodeMatch(OpCodes.Ldloc_S))
        .ThrowIfInvalid("Could not patch ZDOMan.RPC_ZDOData()! (is-server)")
        .CopyInstruction(out CodeInstruction ldLocS13)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Ldloc_3),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(ZDO), nameof(ZDO.Deserialize))))
        .ThrowIfInvalid("Could not patch ZDOMan.RPC_ZDOData()! (deserialize)")
        .CopyInstruction(out CodeInstruction ldLocS12)
        .Advance(offset: 3)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldloc_0),
            ldLocS12,
            ldLocS13,
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(ZDOManUtils), nameof(ZDOManUtils.PostDeserializeZDODelegate))))
        .InstructionEnumeration();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZDOMan.CreateNewZDO), typeof(Vector3), typeof(int))]
  static void CreateNewZDOPostfix(ZDO __result) {
    ZDOManUtils.SetTimeCreatedNewZDO(__result.m_uid);
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDOMan.ConnectSpawners))]
  static bool ConnectSpawnersPrefix(ZDOMan __instance) {
    ZDOManUtils.ConnectSpawners(__instance);
    return false;
  }

  [HarmonyTranspiler]
  [HarmonyPatch(MethodType.Constructor, typeof(int))]
  static IEnumerable<CodeInstruction> ConstructorTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(
                OpCodes.Newobj,
                AccessTools.Constructor(typeof(Dictionary<ZoneSystem.SectorIndex, List<ZDO>>))),
            new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(ZDOMan), nameof(ZDOMan.m_portalObjects))))
        .ThrowIfInvalid("Could not patch ZDOMan..ctor()! (portal-objects)")
        .InsertAndAdvance(
            new CodeInstruction(
                OpCodes.Ldsfld,
                AccessTools.Field(typeof(SectorIndexComparer), nameof(SectorIndexComparer.Instance))))
        .SetInstruction(
            new CodeInstruction(
                OpCodes.Newobj,
                AccessTools.Constructor(
                    typeof(Dictionary<ZoneSystem.SectorIndex, List<ZDO>>),
                    [typeof(IEqualityComparer<ZoneSystem.SectorIndex>)])))
        .MatchStartForward(
            new CodeMatch(OpCodes.Newobj, AccessTools.Constructor(typeof(HashSet<ZoneSystem.SectorIndex>))),
            new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(ZDOMan), nameof(ZDOMan.m_visitedSectorIndices))))
        .ThrowIfInvalid("Could not patch ZDOMan..ctor()! (visited-sector-indices)")
        .InsertAndAdvance(
            new CodeInstruction(
                OpCodes.Ldsfld,
                AccessTools.Field(typeof(SectorIndexComparer), nameof(SectorIndexComparer.Instance))))
        .SetInstruction(
            new CodeInstruction(
                OpCodes.Newobj,
                AccessTools.Constructor(
                    typeof(HashSet<ZoneSystem.SectorIndex>),
                    [typeof(IEqualityComparer<ZoneSystem.SectorIndex>)])))
        .InstructionEnumeration();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZDOMan.ResetSectorArray))]
  static void ResetSectorArrayPostfix() {
    OutsideSectorManager.Reset();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZDOMan.SetDirtySector))]
  static void SetDirtySectorPostfix(ZDOMan __instance, ZDO zdo) {
    if (zdo.Persistent && Game.instance.PortalPrefabHash.Contains(zdo.m_prefab)) {
      __instance.DirtyPortalObjects = true;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDOMan.AddToSector))]
  static bool AddToSectorPrefix(ZDOMan __instance, ZDO zdo, ZoneSystem.SectorIndex sectorIndex) {
    if (!PackedSectorIndex.IsOutsideOrInvalid(sectorIndex)) {
      return true;
    }

    if (PackedSectorIndex.IsOutside(sectorIndex)) {
      if (zdo.Persistent && !Game.instance.PortalPrefabHash.Contains(zdo.m_prefab)) {
        __instance.SetDirtyChunks(ZoneSystem.SectorZero);
      }

      OutsideSectorManager.AddToOutsideSector(sectorIndex, zdo);
    }

    return false;
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDOMan.InitialAddToSector))]
  static bool InitialAddToSectorPrefix(ZDO zdo, ZoneSystem.SectorIndex sectorIndex) {
    if (!PackedSectorIndex.IsOutsideOrInvalid(sectorIndex)) {
      return true;
    }

    if (PackedSectorIndex.IsOutside(sectorIndex)) {
      OutsideSectorManager.AddToOutsideSector(sectorIndex, zdo);
    }

    return false;
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDOMan.RemoveFromSector))]
  static bool RemoveFromSectorPrefix(ZDOMan __instance, ZDO zdo, ZoneSystem.SectorIndex sectorIndex) {
    if (!PackedSectorIndex.IsOutsideOrInvalid(sectorIndex)) {
      return true;
    }

    if (OutsideSectorManager.RemoveFromOutsideSector(sectorIndex, zdo)
        && zdo.Persistent
        && !Game.instance.PortalPrefabHash.Contains(zdo.m_prefab)) {
      __instance.SetDirtyChunks(ZoneSystem.SectorZero);
    }

    return false;
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDOMan.FindObjects))]
  static bool FindObjectsPrefix(
      ZDOMan __instance,
      Vector2s sector,
      List<ZDO> objects,
      HashSet<ZoneSystem.SectorIndex> visitedSectorIndices) {
    ZoneSystem.SectorIndex sectorIndex = ZoneSystem.SectorToIndex(sector);

    if (!PackedSectorIndex.IsOutsideOrInvalid(sectorIndex)) {
      return true;
    }

    if (PackedSectorIndex.IsOutside(sectorIndex) && visitedSectorIndices.Add(sectorIndex)) {
      if (OutsideSectorManager.TryGetOutsideObjects(sectorIndex, out List<ZDO> outsideObjects)) {
        objects.AddRange(outsideObjects);
      }

      if (__instance.m_portalObjects.TryGetValue(sectorIndex, out List<ZDO> portalObjects)) {
        objects.AddRange(portalObjects);
      }
    }

    return false;
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDOMan.FindDistantObjects))]
  static bool FindDistantObjectsPrefix(
      Vector2s sector,
      List<ZDO> objects,
      HashSet<ZoneSystem.SectorIndex> visitedSectorIndices) {
    ZoneSystem.SectorIndex sectorIndex = ZoneSystem.SectorToIndex(sector);

    if (!PackedSectorIndex.IsOutsideOrInvalid(sectorIndex)) {
      return true;
    }

    if (PackedSectorIndex.IsOutside(sectorIndex)
        && visitedSectorIndices.Add(sectorIndex)
        && OutsideSectorManager.TryGetOutsideObjects(sectorIndex, out List<ZDO> outsideObjects)) {
      for (int i = 0; i < outsideObjects.Count; i++) {
        ZDO zdo = outsideObjects[i];

        if (zdo.Distant) {
          objects.Add(zdo);
        }
      }
    }

    return false;
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDOMan.GetAllZDOsWithPrefabIterative))]
  static IEnumerable<CodeInstruction> GetAllZDOsWithPrefabIterativeTranspiler(
      IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDOMan), nameof(ZDOMan.m_objectsBySector))),
            new CodeMatch(OpCodes.Ldc_I4_0),
            new CodeMatch(OpCodes.Ldelem_Ref),
            new CodeMatch(instruction => instruction.Branches(out _)))
        .ThrowIfInvalid("Could not patch ZDOMan.GetAllZDOsWithPrefabIterative()! (sector-zero-loop)")
        .SetOpcodeAndAdvance(OpCodes.Ldarg_2)
        .SetInstructionAndAdvance(new CodeInstruction(OpCodes.Ldloc_0))
        .SetInstructionAndAdvance(
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(
                    typeof(OutsideSectorManager), nameof(OutsideSectorManager.AppendOutsideZdosWithPrefab))))
        .SetInstructionAndAdvance(new CodeInstruction(OpCodes.Nop))
        .SetOpcodeAndAdvance(OpCodes.Br)
        .InstructionEnumeration();
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDOMan.GetSaveClonePerChunk))]
  static IEnumerable<CodeInstruction> GetSaveClonePerChunkTranspiler(
      IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldc_I4_S, (sbyte) 64),
            new CodeMatch(OpCodes.Ldc_I4_1),
            new CodeMatch(OpCodes.Ldloca_S),
            new CodeMatch(OpCodes.Ldloca_S),
            new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(ZDOMan), nameof(ZDOMan.DecideChunkSize))))
        .ThrowIfInvalid("Could not patch ZDOMan.GetSaveClonePerChunk()! (decide-chunk-size)")
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldloc_1),
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(ZDOManPatch), nameof(AddOutsideCountToChunkZeroDelegate))))
        .InstructionEnumeration();
  }

  static void AddOutsideCountToChunkZeroDelegate(int[] numZdoPerChunk) {
    numZdoPerChunk[0] += OutsideSectorManager.CountPersistentNonPortalOutsideZdos();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZDOMan.GetSaveClonePerChunk))]
  static void GetSaveClonePerChunkPostfix(
      ZDOMan __instance, List<Tuple<ZoneSystem.ChunkIndex, List<ZDO>>> __result) {
    if (__result.Count > 0 && __result[0].Item1.Equals(ZoneSystem.ChunkZero)) {
      OutsideSectorManager.AppendPersistentNonPortalOutsideClones(__result[0].Item2);
      return;
    }

    ChunkSaveMapping.ChunkInfo existingChunkZero =
        __instance.m_chunkSaveMapping?.Get(ZoneSystem.ChunkZero);

    if (existingChunkZero != null
        && existingChunkZero.m_numZDOs > 0
        && __instance.m_dirtyChunks[0].Contains(ZoneSystem.ChunkZero)) {
      __result.Insert(
          0, new Tuple<ZoneSystem.ChunkIndex, List<ZDO>>(ZoneSystem.ChunkZero, []));
      __instance.m_saveData.m_numFiles++;
      __instance.m_saveData.m_dirtyFiles++;
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZDOMan.RemovePeer))]
  static void RemovePeerPostfix(ZNetPeer netPeer) {
    if (netPeer != null) {
      OutsideSectorManager.RemovePeerState(netPeer.m_uid);
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ZDOMan.HandleDestroyedZDO))]
  static void HandleDestroyedZDOPostfix(ZDOID uid) {
    OutsideSectorManager.RemoveDestroyedZdoFromPeers(uid);
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(ZDOMan.SendZDOs))]
  static void SendZDOsPrefix(ZDOMan __instance, ZDOMan.ZDOPeer peer, bool flush) {
    OutsideSectorManager.FlushPeerEvictionsBeforeSend(__instance, peer, flush);
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDOMan.SendZDOs))]
  static IEnumerable<CodeInstruction> SendZDOsTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDO), nameof(ZDO.m_uid))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(ZDO), nameof(ZDO.DataRevision))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(ZDO), nameof(ZDO.OwnerRevision))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Newobj),
            new CodeMatch(
                OpCodes.Callvirt,
                AccessTools.PropertySetter(typeof(Dictionary<ZDOID, ZDOMan.ZDOPeer.PeerZDOInfo>), "Item")))
        .ThrowIfInvalid("Could not patch ZDOMan.SendZDOs()! (set-peer-zdo-info)")
        .CopyInstruction(out CodeInstruction ldLocZdo)
        .Advance(offset: 9)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_1),
            ldLocZdo,
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(OutsideSectorManager), nameof(OutsideSectorManager.TrackPeerSyncedZdo))))
        .InstructionEnumeration();
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ZDOMan.ReleaseZDOS))]
  static IEnumerable<CodeInstruction> ReleaseZDOSTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchEndForward(
            new CodeMatch(OpCodes.Ldloc_1),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZDOMan.ZDOPeer), nameof(ZDOMan.ZDOPeer.m_peer))),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ZNetPeer), nameof(ZNetPeer.m_uid))),
            new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(ZDOMan), nameof(ZDOMan.ReleaseNearbyZDOS))))
        .ThrowIfInvalid("Could not patch ZDOMan.ReleaseZDOS()! (release-nearby-zdos)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldloc_1),
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(OutsideSectorManager), nameof(OutsideSectorManager.SweepPeerOutsideZdos))))
        .InstructionEnumeration();
  }
}
