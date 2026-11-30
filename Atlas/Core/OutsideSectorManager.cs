namespace Atlas;

using System.Collections.Generic;

using UnityEngine;

public static class OutsideSectorManager {
  public const int MaxEvictionsPerSendTick = 256;
  public const int MaxSendQueueForEvictBytes = 8192;

  public sealed class PeerOutsideState {
    public readonly HashSet<ZDOID> SyncedOutsideZdos = [];
    public readonly Queue<ZDOID> PendingEvictions = new();
    public readonly HashSet<ZDOID> PendingEvictionSet = [];
  }

  static readonly Dictionary<ZoneSystem.SectorIndex, List<ZDO>> _objectsByOutsideSector =
      new(SectorIndexComparer.Instance);

  static readonly Dictionary<long, PeerOutsideState> _peerStatesByUid = [];

  static readonly HashSet<ZDOID> _tempProtectedPortalTargets = [];
  static readonly List<ZDOID> _tempSweepRemoveIds = [];
  static readonly List<ZDOID> _tempBatchSendIds = new(capacity: MaxEvictionsPerSendTick);
  static readonly ZPackage _reusableEvictPackage = new();

  public static void Reset() {
    _objectsByOutsideSector.Clear();
    _peerStatesByUid.Clear();
    _tempProtectedPortalTargets.Clear();
    _tempSweepRemoveIds.Clear();
    _tempBatchSendIds.Clear();
  }

  public static PeerOutsideState GetOrCreatePeerState(long peerUid) {
    if (!_peerStatesByUid.TryGetValue(peerUid, out PeerOutsideState peerState)) {
      peerState = new PeerOutsideState();
      _peerStatesByUid.Add(peerUid, peerState);
    }

    return peerState;
  }

  public static void RemovePeerState(long peerUid) {
    _peerStatesByUid.Remove(peerUid);
  }

  public static void RemoveDestroyedZdoFromPeers(ZDOID uid) {
    foreach (PeerOutsideState peerState in _peerStatesByUid.Values) {
      peerState.SyncedOutsideZdos.Remove(uid);
    }
  }

  public static void TrackPeerSyncedZdo(ZDOMan.ZDOPeer zdoPeer, ZDO zdo) {
    if (!ZNet.m_isServer || zdoPeer?.m_peer == null || zdo == null) {
      return;
    }

    long peerUid = zdoPeer.m_peer.m_uid;

    if (PackedSectorIndex.IsOutside(zdo.GetSectorIndex())) {
      GetOrCreatePeerState(peerUid).SyncedOutsideZdos.Add(zdo.m_uid);
    } else if (_peerStatesByUid.TryGetValue(peerUid, out PeerOutsideState peerState)) {
      peerState.SyncedOutsideZdos.Remove(zdo.m_uid);
    }
  }

  public static int GetSectorZdoCount(Vector2s sector) {
    ZoneSystem.SectorIndex sectorIndex = ZoneSystem.SectorToIndex(sector);

    if (PackedSectorIndex.IsOutside(sectorIndex)) {
      return _objectsByOutsideSector.TryGetValue(sectorIndex, out List<ZDO> outsideList)
          ? outsideList.Count
          : 0;
    }

    if (PackedSectorIndex.IsInvalid(sectorIndex)) {
      return 0;
    }

    List<ZDO> gridList = ZDOMan.s_instance.m_objectsBySector[(int) sectorIndex.Sector];
    return gridList != null ? gridList.Count : 0;
  }

  public static void AddToOutsideSector(ZoneSystem.SectorIndex sectorIndex, ZDO zdo) {
    if (!PackedSectorIndex.IsOutside(sectorIndex)) {
      return;
    }

    if (!_objectsByOutsideSector.TryGetValue(sectorIndex, out List<ZDO> list)) {
      list = [];
      _objectsByOutsideSector.Add(sectorIndex, list);
    }

    list.Add(zdo);
  }

  public static bool RemoveFromOutsideSector(ZoneSystem.SectorIndex sectorIndex, ZDO zdo) {
    if (!PackedSectorIndex.IsOutside(sectorIndex)
        || !_objectsByOutsideSector.TryGetValue(sectorIndex, out List<ZDO> list)
        || !list.Remove(zdo)) {
      return false;
    }

    if (list.Count <= 0) {
      _objectsByOutsideSector.Remove(sectorIndex);
    }

    return true;
  }

  public static bool TryGetOutsideObjects(ZoneSystem.SectorIndex sectorIndex, out List<ZDO> list) {
    return _objectsByOutsideSector.TryGetValue(sectorIndex, out list);
  }

  public static void AppendOutsideZdosWithPrefab(List<ZDO> zdos, int prefabHash) {
    foreach (List<ZDO> list in _objectsByOutsideSector.Values) {
      for (int i = 0; i < list.Count; i++) {
        ZDO zdo = list[i];

        if (zdo.m_prefab == prefabHash) {
          zdos.Add(zdo);
        }
      }
    }
  }

  public static int CountPersistentNonPortalOutsideZdos() {
    List<int> portalHashes = Game.instance.PortalPrefabHash;
    int count = 0;

    foreach (List<ZDO> list in _objectsByOutsideSector.Values) {
      for (int i = 0; i < list.Count; i++) {
        ZDO zdo = list[i];

        if (zdo.Persistent && !portalHashes.Contains(zdo.m_prefab)) {
          count++;
        }
      }
    }

    return count;
  }

  public static void AppendPersistentNonPortalOutsideClones(List<ZDO> targetChunkList) {
    List<int> portalHashes = Game.instance.PortalPrefabHash;

    foreach (List<ZDO> list in _objectsByOutsideSector.Values) {
      for (int i = 0; i < list.Count; i++) {
        ZDO zdo = list[i];

        if (zdo.Persistent && !portalHashes.Contains(zdo.m_prefab)) {
          targetChunkList.Add(zdo.Clone());
        }
      }
    }
  }

  public static void FlushPeerEvictionsBeforeSend(ZDOMan zdoManager, ZDOMan.ZDOPeer zdoPeer, bool flush) {
    if (!ZNet.m_isServer || zdoPeer?.m_peer?.m_socket == null) {
      return;
    }

    int sendQueueSize = zdoPeer.m_peer.m_socket.GetSendQueueSize();

    if (!flush && sendQueueSize > MaxSendQueueForEvictBytes) {
      return;
    }

    PeerOutsideState peerState = GetOrCreatePeerState(zdoPeer.m_peer.m_uid);

    if (zdoPeer.m_invalidSector.Count > 0) {
      foreach (ZDOID invalidatedId in zdoPeer.m_invalidSector) {
        if (peerState.PendingEvictionSet.Add(invalidatedId)) {
          peerState.PendingEvictions.Enqueue(invalidatedId);
        }
      }

      zdoPeer.m_invalidSector.Clear();
    }

    if (peerState.PendingEvictions.Count <= 0) {
      return;
    }

    Vector2s peerZone = ZoneSystem.GetZone(zdoPeer.m_peer.GetRefPos());
    SimulationDistance simDist = zdoPeer.m_peer.m_simulationDistance;
    CollectProtectedPortalTargets(zdoManager, peerZone, simDist.NearSimulationDistance);

    _tempBatchSendIds.Clear();

    while (peerState.PendingEvictions.Count > 0 && _tempBatchSendIds.Count < MaxEvictionsPerSendTick) {
      ZDOID zdoId = peerState.PendingEvictions.Dequeue();
      peerState.PendingEvictionSet.Remove(zdoId);

      if (zdoId == zdoPeer.m_peer.m_characterID) {
        continue;
      }

      ZDO zdo = zdoManager.GetZDO(zdoId);

      if (zdo != null) {
        Vector2s zdoZone = zdo.GetSector();
        bool inRangeOrForced =
            IsZoneInPeerRange(peerZone, zdoZone, simDist, zdo.Distant)
            || zdoPeer.m_forceSend.Contains(zdoId)
            || _tempProtectedPortalTargets.Contains(zdoId);

        if (inRangeOrForced && (zdoPeer.m_zdos.ContainsKey(zdoId) || zdoPeer.ShouldSend(zdo))) {
          continue;
        }
      }

      zdoPeer.m_zdos.Remove(zdoId);
      zdoPeer.m_forceSend.Remove(zdoId);
      peerState.SyncedOutsideZdos.Remove(zdoId);
      _tempBatchSendIds.Add(zdoId);
    }

    if (_tempBatchSendIds.Count <= 0) {
      return;
    }

    _reusableEvictPackage.Clear();
    _reusableEvictPackage.Write(_tempBatchSendIds.Count);

    for (int i = 0; i < _tempBatchSendIds.Count; i++) {
      _reusableEvictPackage.Write(_tempBatchSendIds[i]);
    }

    ZRoutedRpc.s_instance.InvokeRoutedRPC(zdoPeer.m_peer.m_uid, "DestroyZDO", _reusableEvictPackage);
  }

  public static void SweepPeerOutsideZdos(ZDOMan zdoManager, ZDOMan.ZDOPeer zdoPeer) {
    if (zdoPeer?.m_peer == null) {
      return;
    }

    long peerUid = zdoPeer.m_peer.m_uid;

    if (!_peerStatesByUid.TryGetValue(peerUid, out PeerOutsideState peerState)
        || peerState.SyncedOutsideZdos.Count <= 0) {
      return;
    }

    Vector2s peerZone = ZoneSystem.GetZone(zdoPeer.m_peer.GetRefPos());
    SimulationDistance simDist = zdoPeer.m_peer.m_simulationDistance;
    ZDOID peerCharacterId = zdoPeer.m_peer.m_characterID;

    CollectProtectedPortalTargets(zdoManager, peerZone, simDist.NearSimulationDistance);
    _tempSweepRemoveIds.Clear();

    foreach (ZDOID zdoId in peerState.SyncedOutsideZdos) {
      if (zdoId == peerCharacterId || _tempProtectedPortalTargets.Contains(zdoId)) {
        continue;
      }

      ZDO zdo = zdoManager.GetZDO(zdoId);

      if (zdo == null) {
        _tempSweepRemoveIds.Add(zdoId);
        continue;
      }

      ZoneSystem.SectorIndex sectorIndex = zdo.GetSectorIndex();

      if (!PackedSectorIndex.IsOutside(sectorIndex)) {
        _tempSweepRemoveIds.Add(zdoId);
        continue;
      }

      Vector2s zdoZone = PackedSectorIndex.UnpackOutside(sectorIndex.Sector);

      if (IsZoneInPeerRange(peerZone, zdoZone, simDist, zdo.Distant)) {
        continue;
      }

      if (zdo.GetOwner() == peerUid) {
        if (zdo.Persistent) {
          zdo.SetOwner(0L);
        } else {
          zdo.SetOwner(zdoManager.m_sessionID);
          zdoManager.DestroyZDO(zdo);
          _tempSweepRemoveIds.Add(zdoId);
        }

        continue;
      }

      if (peerState.PendingEvictionSet.Add(zdoId)) {
        peerState.PendingEvictions.Enqueue(zdoId);
      }
    }

    for (int i = 0; i < _tempSweepRemoveIds.Count; i++) {
      peerState.SyncedOutsideZdos.Remove(_tempSweepRemoveIds[i]);
    }
  }

  static void CollectProtectedPortalTargets(ZDOMan zdoManager, Vector2s centerZone, int nearRadius) {
    _tempProtectedPortalTargets.Clear();

    for (int dy = -nearRadius; dy <= nearRadius; dy++) {
      for (int dx = -nearRadius; dx <= nearRadius; dx++) {
        ZoneSystem.SectorIndex sectorIndex = ZoneSystem.SectorToIndex(centerZone.x + dx, centerZone.y + dy);

        if (!zdoManager.m_portalObjects.TryGetValue(sectorIndex, out List<ZDO> portals)) {
          continue;
        }

        for (int i = 0; i < portals.Count; i++) {
          ZDOID targetId = portals[i].GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);

          if (!targetId.IsNone()) {
            _tempProtectedPortalTargets.Add(targetId);
          }
        }
      }
    }
  }

  static bool IsZoneInPeerRange(
      Vector2s peerZone, Vector2s zdoZone, SimulationDistance simDist, bool isDistant) {
    int maxRadius = isDistant ? simDist.TotalSimulationDistance : simDist.NearSimulationDistance;
    int chebyshev = Mathf.Max(Mathf.Abs(peerZone.x - zdoZone.x), Mathf.Abs(peerZone.y - zdoZone.y));

    if (chebyshev > maxRadius) {
      return false;
    }

    if (chebyshev == 0 || simDist.IsClassic || !ZoneSystem.s_instance) {
      return true;
    }

    return ZoneSystem.s_instance.ZonesWithinRadius(peerZone, zdoZone, maxRadius, isDistant);
  }
}
