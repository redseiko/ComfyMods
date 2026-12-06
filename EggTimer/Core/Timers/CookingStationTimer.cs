namespace EggTimer;

using System;

using UnityEngine;

using static PluginConfig;

public static class CookingStationTimer {
  const double InterpolationCapSeconds = 1.25;

  static readonly int[] _slotKeyHashes = [
    "slot0".GetStableHashCode(),
    "slot1".GetStableHashCode(),
    "slot2".GetStableHashCode(),
    "slot3".GetStableHashCode(),
    "slot4".GetStableHashCode(),
    "slot5".GetStableHashCode(),
  ];

  static readonly int[] _slotStatusKeyHashes = [
    "slotstatus0".GetStableHashCode(),
    "slotstatus1".GetStableHashCode(),
    "slotstatus2".GetStableHashCode(),
    "slotstatus3".GetStableHashCode(),
    "slotstatus4".GetStableHashCode(),
    "slotstatus5".GetStableHashCode(),
  ];

  public static bool TryRead(CookingStation station, string title, TimerInfo info) {
    TimerDisplayStyle style = CookingStationTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !station
        || !station.m_nview
        || !station.m_nview.IsValid()
        || station.m_slots == null
        || !ZNet.m_instance) {
      return false;
    }

    ZDO zdo = station.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    int slotCapacity = Mathf.Min(station.m_slots.Length, TimerInfo.MaxRows);
    string overcookedName = station.m_overCookedItem ? station.m_overCookedItem.name : null;

    bool isHeating = CheckHeatingState(station, zdo, slotCapacity, out string pausedStatus);
    double subTickDelta =
        isHeating
            ? NetworkClock.GetTickDelta(zdo.GetLong(ZDOVars.s_startTime, 0L), InterpolationCapSeconds)
            : 0.0;

    int rowCount = 0;
    bool anyDanger = false;
    float maxActiveFill = 0f;

    for (int i = 0; i < slotCapacity; i++) {
      if (!TryReadSlot(
          station,
          zdo,
          i,
          overcookedName,
          isHeating,
          subTickDelta,
          style,
          out TimerRowInfo rowInfo)) {
        continue;
      }

      if (rowInfo.Status == TimerStatus.Danger) {
        anyDanger = true;
      } else if (rowInfo.Status == TimerStatus.Active && rowInfo.NormalizedFill > maxActiveFill) {
        maxActiveFill = rowInfo.NormalizedFill;
      }

      info.Rows[rowCount++] = rowInfo;
    }

    if (rowCount == 0) {
      return false;
    }

    info.RowCount = rowCount;
    ApplyHeaderStatus(info, title, isHeating, anyDanger, maxActiveFill, pausedStatus);

    return true;
  }

  static bool CheckHeatingState(CookingStation station, ZDO zdo, int slotCapacity, out string pausedStatus) {
    if (station.m_requireFire) {
      if (!station.IsFireLit()) {
        pausedStatus = "No Fire";
        return false;
      }

      pausedStatus = null;
      return true;
    }

    if (station.m_useFuel) {
      if (station.GetFuel() <= 0f) {
        pausedStatus = "No Fuel";
        return false;
      }

      if (station.m_useFueldWhileEmpty || HasUncookedSlot(station, zdo, slotCapacity)) {
        pausedStatus = null;
        return true;
      }

      pausedStatus = "Idle";
      return false;
    }

    pausedStatus = null;
    return true;
  }

  static bool HasUncookedSlot(CookingStation station, ZDO zdo, int slotCapacity) {
    for (int i = 0; i < slotCapacity; i++) {
      string slotItem = zdo.GetString(_slotKeyHashes[i], string.Empty);

      if (slotItem.Length > 0 && !station.IsItemDone(slotItem)) {
        return true;
      }
    }

    return false;
  }

  static bool TryReadSlot(
      CookingStation station,
      ZDO zdo,
      int slotIndex,
      string overcookedName,
      bool isHeating,
      double subTickDelta,
      TimerDisplayStyle style,
      out TimerRowInfo rowInfo) {
    rowInfo = default;

    string itemName = zdo.GetString(_slotKeyHashes[slotIndex], string.Empty);

    if (itemName.Length == 0) {
      return false;
    }

    CookingStation.Status slotStatus = (CookingStation.Status) zdo.GetInt(_slotStatusKeyHashes[slotIndex], 0);

    if (slotStatus == CookingStation.Status.Burnt
        || (overcookedName != null && string.Equals(itemName, overcookedName, StringComparison.Ordinal))) {
      return false;
    }

    CookingStation.ItemConversion conversion = station.GetItemConversion(itemName);

    if (conversion == null || conversion.m_cookTime <= 0f) {
      return false;
    }

    double cookDuration = conversion.m_cookTime;
    double cookedTime = zdo.GetFloat(_slotKeyHashes[slotIndex], 0f) + subTickDelta;
    bool isOvercooking = slotStatus == CookingStation.Status.Done || cookedTime > cookDuration;

    if (isOvercooking && !station.m_canOvercookItems) {
      return false;
    }

    string label = LocalizationCache.GetItemName(conversion.m_to, itemName);

    if (isOvercooking) {
      double burnRemaining = cookDuration - NetworkClock.Clamp(cookedTime - cookDuration, 0.0, cookDuration);
      TimerStatus status = isHeating ? TimerStatus.Danger : TimerStatus.Paused;
      rowInfo = TimerRowInfo.CreateDrain(label, burnRemaining, cookDuration, style, status);
    } else {
      TimerStatus status = isHeating ? TimerStatus.Active : TimerStatus.Paused;
      rowInfo = TimerRowInfo.CreateProgress(label, cookedTime, cookDuration, style, status);
    }

    return true;
  }

  static void ApplyHeaderStatus(
      TimerInfo info, string title, bool isHeating, bool anyDanger, float maxActiveFill, string pausedStatus) {
    if (!isHeating) {
      info.SetHeader(title, pausedStatus ?? "Paused", TimerStatus.Paused, maxActiveFill);
      return;
    }

    if (anyDanger) {
      info.SetHeader(title, "Overcooking!", TimerStatus.Danger, 1f);
      return;
    }

    info.SetHeader(title, "Cooking", TimerStatus.Active, maxActiveFill);
  }
}
