namespace EggTimer;

using System;
using System.Collections.Generic;

using UnityEngine;

using static PluginConfig;

public static class SmelterSampler {
  const double InterpolationCapSeconds = 1.25;
  const float MinWindPowerOutput = 0.01f;
  const double FuelEpsilon = 0.001;

  static readonly Dictionary<string, string> _outputLabelCache = new(StringComparer.Ordinal);

  public static bool TrySample(Smelter smelter, string title, TimerCardSample sample) {
    TimerDisplayStyle style = SmelterTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !smelter
        || !smelter.m_nview
        || !smelter.m_nview.IsValid()
        || smelter.m_secPerProduct <= 0f
        || !ZNet.m_instance) {
      return false;
    }

    ZDO zdo = smelter.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    int queueSize = smelter.GetQueueSize();
    float fuel = smelter.m_maxFuel > 0 ? smelter.GetFuel() : 0f;

    if (smelter.m_maxOre > 0 && queueSize <= 0) {
      return false;
    }

    if (smelter.m_maxOre == 0 && smelter.m_maxFuel > 0 && fuel <= 0f) {
      return false;
    }

    float powerOutput = smelter.m_windmill ? smelter.m_windmill.GetPowerOutput() : 1f;
    bool isRunning = CheckRunningState(smelter, fuel, powerOutput, out string pausedBadge);

    double secPerProduct = smelter.m_secPerProduct;
    double subTickDelta =
        isRunning
            ? TimerMath.GetInterpolatedTickDelta(zdo.GetLong(ZDOVars.s_startTime, 0L), InterpolationCapSeconds)
                * powerOutput
            : 0.0;

    double bakeProgress = TimerMath.Clamp(smelter.GetBakeTimer() + subTickDelta, 0.0, secPerProduct);
    double speedScale = isRunning ? powerOutput : 1.0;

    double nextBakeRemaining = secPerProduct - bakeProgress;
    double nextRealRemaining = nextBakeRemaining / speedScale;
    float nextFill = (float) (bakeProgress / secPerProduct);
    int nextRemainingSeconds = nextRealRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) nextRealRemaining);
    int nextPercent =
        isRunning && nextRemainingSeconds == 0
            ? 100
            : Mathf.Clamp(Mathf.FloorToInt(nextFill * 100f), 0, 99);

    bool hasFuelCheck = isRunning && smelter.m_maxFuel > 0 && smelter.m_fuelPerProduct > 0;
    double nextFuelNeeded = (nextBakeRemaining / secPerProduct) * smelter.m_fuelPerProduct;
    bool nextFuelShortfall = hasFuelCheck && ((double) fuel + FuelEpsilon < nextFuelNeeded);

    TimerBarState nextBarState =
        !isRunning
            ? TimerBarState.Paused
            : (nextFuelShortfall
                ? TimerBarState.Danger
                : (nextRemainingSeconds == 0 ? TimerBarState.Complete : TimerBarState.Active));

    string outputLabel = GetOutputLabel(smelter, smelter.GetQueuedOre());

    sample.Title = title;
    sample.Rows[0] = new TimerRowSample {
      Label = outputLabel,
      NormalizedFill = nextFill,
      RemainingSeconds = nextRemainingSeconds,
      PercentInt = nextPercent,
      DisplayStyle = style,
      BarState = nextBarState,
    };

    bool queueFuelShortfall = nextFuelShortfall;

    if (smelter.m_maxOre > 0 && queueSize > 1) {
      double totalBakeDuration = queueSize * secPerProduct;
      double totalBakeRemaining = totalBakeDuration - bakeProgress;
      double totalRealRemaining = totalBakeRemaining / speedScale;
      float queueFill = (float) (bakeProgress / totalBakeDuration);
      int totalRemainingSeconds = totalRealRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) totalRealRemaining);
      int totalPercent = Mathf.Clamp(Mathf.FloorToInt(queueFill * 100f), 0, 99);

      double totalFuelNeeded = (totalBakeRemaining / secPerProduct) * smelter.m_fuelPerProduct;
      queueFuelShortfall = hasFuelCheck && ((double) fuel + FuelEpsilon < totalFuelNeeded);

      TimerBarState queueBarState =
          !isRunning
              ? TimerBarState.Paused
              : (queueFuelShortfall ? TimerBarState.Danger : TimerBarState.Active);

      sample.Rows[1] = new TimerRowSample {
        Label = "Total Queue",
        NormalizedFill = queueFill,
        RemainingSeconds = totalRemainingSeconds,
        PercentInt = totalPercent,
        DisplayStyle = style,
        BarState = queueBarState,
      };

      sample.RowCount = 2;
    } else {
      sample.RowCount = 1;
    }

    if (!isRunning) {
      sample.HeaderState = TimerBarState.Paused;
      sample.HeaderFill = nextFill;
      sample.StatusBadge = pausedBadge ?? "Paused";
    } else if (queueFuelShortfall) {
      sample.HeaderState = TimerBarState.Danger;
      sample.HeaderFill = 1f;
      sample.StatusBadge = "Low Fuel";
    } else {
      sample.HeaderState = nextBarState;
      sample.HeaderFill = nextFill;
      sample.StatusBadge = nextRemainingSeconds == 0 ? "Ready" : "Active";
    }

    return true;
  }

  static bool CheckRunningState(Smelter smelter, float fuel, float powerOutput, out string pausedBadge) {
    if (smelter.m_requiresRoof && !smelter.m_haveRoof) {
      pausedBadge = "No Roof";
      return false;
    }

    if (smelter.m_blockedSmoke) {
      pausedBadge = "Blocked";
      return false;
    }

    if (smelter.m_maxFuel > 0 && fuel <= 0f) {
      pausedBadge = "No Fuel";
      return false;
    }

    if (smelter.m_windmill && powerOutput <= MinWindPowerOutput) {
      pausedBadge = "No Wind";
      return false;
    }

    pausedBadge = null;
    return true;
  }

  static string GetOutputLabel(Smelter smelter, string queuedOre) {
    if (string.IsNullOrEmpty(queuedOre)) {
      return "Next Item";
    }

    if (_outputLabelCache.TryGetValue(queuedOre, out string cachedLabel)) {
      return cachedLabel;
    }

    Smelter.ItemConversion conversion = smelter.GetItemConversion(queuedOre);
    string rawName = conversion?.m_to ? conversion.m_to.m_itemData.m_shared.m_name : null;
    string localized = TimerMath.LocalizeOrFallback(rawName, "Next Item");
    _outputLabelCache[queuedOre] = localized;

    return localized;
  }
}
