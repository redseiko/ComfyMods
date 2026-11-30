namespace Atlas;

using System.Collections.Generic;
using System.Runtime.CompilerServices;

using UnityEngine;

public sealed class SectorIndexComparer : IEqualityComparer<ZoneSystem.SectorIndex> {
  public static readonly SectorIndexComparer Instance = new();

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public bool Equals(ZoneSystem.SectorIndex left, ZoneSystem.SectorIndex right) {
    return left.Sector == right.Sector;
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public int GetHashCode(ZoneSystem.SectorIndex value) {
    return (int) value.Sector;
  }
}

public static class PackedSectorIndex {
  public const uint OutsideFlag = 0x80000000U;
  public const uint InvalidSentinel = 0xFFFFFFFFU;

  public const int OutsideMin = -16384;
  public const int OutsideMax = 16383;
  public const int OutsideOffset = 16384;
  public const uint OutsideAxisMask = 0x7FFFU;

  public const float MinWorldCoord = -1048608f;
  public const float MaxWorldCoord = 1048543f;

  public static readonly ZoneSystem.SectorIndex SectorInvalid = new(InvalidSentinel);

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool IsOutsideOrInvalid(ZoneSystem.SectorIndex sectorIndex) {
    return (sectorIndex.Sector & OutsideFlag) != 0U;
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool IsOutside(ZoneSystem.SectorIndex sectorIndex) {
    return (sectorIndex.Sector & OutsideFlag) != 0U && sectorIndex.Sector != InvalidSentinel;
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool IsInvalid(ZoneSystem.SectorIndex sectorIndex) {
    return sectorIndex.Sector == InvalidSentinel;
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool IsWorldCoordOutsideClamp(Vector3 point) {
    return point.x < MinWorldCoord
        || point.x > MaxWorldCoord
        || point.z < MinWorldCoord
        || point.z > MaxWorldCoord;
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static Vector2s GetClampedZone(Vector3 point) {
    float clampedWorldX = Mathf.Clamp(point.x, MinWorldCoord, MaxWorldCoord);
    float clampedWorldZ = Mathf.Clamp(point.z, MinWorldCoord, MaxWorldCoord);

    int x = Utils.FloorToInt((float) (((double) clampedWorldX + 32.0) / 64.0));
    int y = Utils.FloorToInt((float) (((double) clampedWorldZ + 32.0) / 64.0));

    return new Vector2s(
        (short) Mathf.Clamp(x, OutsideMin, OutsideMax),
        (short) Mathf.Clamp(y, OutsideMin, OutsideMax));
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static ZoneSystem.SectorIndex PackOutside(int sectorX, int sectorY) {
    int clampedX = Mathf.Clamp(sectorX, OutsideMin, OutsideMax);
    int clampedY = Mathf.Clamp(sectorY, OutsideMin, OutsideMax);

    uint packedX = (uint) (clampedX + OutsideOffset) & OutsideAxisMask;
    uint packedY = (uint) (clampedY + OutsideOffset) & OutsideAxisMask;

    return new ZoneSystem.SectorIndex(OutsideFlag | (packedY << 15) | packedX);
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static Vector2s UnpackOutside(uint index) {
    if (index == InvalidSentinel) {
      return new Vector2s(short.MinValue, short.MinValue);
    }

    int sectorX = (int) (index & OutsideAxisMask) - OutsideOffset;
    int sectorY = (int) ((index >> 15) & OutsideAxisMask) - OutsideOffset;
    return new Vector2s(sectorX, sectorY);
  }
}

