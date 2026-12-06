namespace EggTimer;

using System;
using System.Collections.Generic;

using UnityEngine;

using static PluginConfig;

public static class CookingStationSampler {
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

  static readonly Dictionary<string, string> _itemLabelCache = new(StringComparer.Ordinal);

  public static bool TrySample(CookingStation station, string title, TimerCardSample sample) {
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

    int slotCapacity = Mathf.Min(station.m_slots.Length, TimerCardPanel.MaxRows);
    string overcookedName = station.m_overCookedItem ? station.m_overCookedItem.name : null;

    bool isHeating = CheckHeatingState(station, zdo, slotCapacity, out string pausedBadge);
    double subTickDelta =
        isHeating
            ? TimerMath.GetInterpolatedTickDelta(zdo.GetLong(ZDOVars.s_startTime, 0L), InterpolationCapSeconds)
            : 0.0;

    int rowCount = 0;
    bool anyDanger = false;
    float maxActiveFill = 0f;

    for (int i = 0; i < slotCapacity; i++) {
      if (!TrySampleSlot(
          station,
          zdo,
          i,
          overcookedName,
          isHeating,
          subTickDelta,
          style,
          out TimerRowSample rowSample)) {
        continue;
      }

      if (rowSample.BarState == TimerBarState.Danger) {
        anyDanger = true;
      } else if (rowSample.BarState == TimerBarState.Active && rowSample.NormalizedFill > maxActiveFill) {
        maxActiveFill = rowSample.NormalizedFill;
      }

      sample.Rows[rowCount++] = rowSample;
    }

    if (rowCount == 0) {
      return false;
    }

    sample.Title = title;
    sample.RowCount = rowCount;
    ApplyHeaderState(sample, isHeating, anyDanger, maxActiveFill, pausedBadge);

    return true;
  }

  static bool CheckHeatingState(CookingStation station, ZDO zdo, int slotCapacity, out string pausedBadge) {
    if (station.m_requireFire) {
      if (!station.IsFireLit()) {
        pausedBadge = "No Fire";
        return false;
      }

      pausedBadge = null;
      return true;
    }

    if (station.m_useFuel) {
      if (station.GetFuel() <= 0f) {
        pausedBadge = "No Fuel";
        return false;
      }

      if (station.m_useFueldWhileEmpty || HasUncookedSlot(station, zdo, slotCapacity)) {
        pausedBadge = null;
        return true;
      }

      pausedBadge = "Idle";
      return false;
    }

    pausedBadge = null;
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

  static bool TrySampleSlot(
      CookingStation station,
      ZDO zdo,
      int slotIndex,
      string overcookedName,
      bool isHeating,
      double subTickDelta,
      TimerDisplayStyle style,
      out TimerRowSample rowSample) {
    rowSample = default;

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

    string label = GetItemLabel(conversion, itemName);

    if (isOvercooking) {
      double clampedBurn = TimerMath.Clamp(cookedTime - cookDuration, 0.0, cookDuration);
      double burnRemaining = cookDuration - clampedBurn;
      float normalizedFill = (float) (burnRemaining / cookDuration);

      rowSample = new TimerRowSample {
        Label = label,
        NormalizedFill = normalizedFill,
        RemainingSeconds = burnRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) burnRemaining),
        PercentInt = Mathf.Clamp(Mathf.CeilToInt(normalizedFill * 100f), 0, 100),
        DisplayStyle = style,
        BarState = isHeating ? TimerBarState.Danger : TimerBarState.Paused,
      };
    } else {
      double clampedCook = TimerMath.Clamp(cookedTime, 0.0, cookDuration);
      double cookRemaining = cookDuration - clampedCook;
      float normalizedFill = (float) (clampedCook / cookDuration);
      int remainingSeconds = cookRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) cookRemaining);

      rowSample = new TimerRowSample {
        Label = label,
        NormalizedFill = normalizedFill,
        RemainingSeconds = remainingSeconds,
        PercentInt = remainingSeconds == 0 ? 100 : Mathf.Clamp(Mathf.FloorToInt(normalizedFill * 100f), 0, 99),
        DisplayStyle = style,
        BarState = isHeating ? TimerBarState.Active : TimerBarState.Paused,
      };
    }

    return true;
  }

  static void ApplyHeaderState(
      TimerCardSample sample, bool isHeating, bool anyDanger, float maxActiveFill, string pausedBadge) {
    if (!isHeating) {
      sample.HeaderState = TimerBarState.Paused;
      sample.HeaderFill = maxActiveFill;
      sample.StatusBadge = pausedBadge ?? "Paused";
    } else if (anyDanger) {
      sample.HeaderState = TimerBarState.Danger;
      sample.HeaderFill = 1f;
      sample.StatusBadge = "Overcooking!";
    } else {
      sample.HeaderState = TimerBarState.Active;
      sample.HeaderFill = maxActiveFill;
      sample.StatusBadge = "Cooking";
    }
  }

  static string GetItemLabel(CookingStation.ItemConversion conversion, string fallbackKey) {
    if (_itemLabelCache.TryGetValue(fallbackKey, out string cachedLabel)) {
      return cachedLabel;
    }

    string rawName = conversion.m_to ? conversion.m_to.m_itemData.m_shared.m_name : null;
    string localized = TimerMath.LocalizeOrFallback(rawName, fallbackKey);
    _itemLabelCache[fallbackKey] = localized;

    return localized;
  }
}
