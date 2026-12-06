namespace EggTimer;

using static PluginConfig;

public static class SmelterTimer {
  const double InterpolationCapSeconds = 1.25;
  const float MinWindPowerOutput = 0.01f;
  const double FuelEpsilon = 0.001;

  public static bool TryRead(Smelter smelter, string title, TimerInfo info) {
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
    bool isRunning = CheckRunningState(smelter, fuel, powerOutput, out string pausedStatus);

    double secPerProduct = smelter.m_secPerProduct;
    double subTickDelta =
        isRunning
            ? NetworkClock.GetTickDelta(zdo.GetLong(ZDOVars.s_startTime, 0L), InterpolationCapSeconds) * powerOutput
            : 0.0;

    double bakeProgress = NetworkClock.Clamp(smelter.GetBakeTimer() + subTickDelta, 0.0, secPerProduct);
    double speedScale = isRunning ? powerOutput : 1.0;

    double nextBakeRemaining = secPerProduct - bakeProgress;
    double nextRealRemaining = nextBakeRemaining / speedScale;
    bool hasFuelCheck = isRunning && smelter.m_maxFuel > 0 && smelter.m_fuelPerProduct > 0;
    bool nextFuelShortfall = HasFuelShortfall(hasFuelCheck, fuel, nextBakeRemaining, secPerProduct, smelter.m_fuelPerProduct);

    TimerStatus nextStatus = GetNextStatus(isRunning, nextFuelShortfall, nextRealRemaining);
    string outputLabel = GetOutputLabel(smelter, smelter.GetQueuedOre());

    TimerRowInfo nextRow =
        TimerRowInfo.CreateProgress(outputLabel, bakeProgress, secPerProduct, nextRealRemaining, style, nextStatus);

    info.Rows[0] = nextRow;

    bool queueFuelShortfall = nextFuelShortfall;

    if (smelter.m_maxOre > 0 && queueSize > 1) {
      double totalBakeDuration = queueSize * secPerProduct;
      double totalBakeRemaining = totalBakeDuration - bakeProgress;
      double totalRealRemaining = totalBakeRemaining / speedScale;

      queueFuelShortfall = HasFuelShortfall(hasFuelCheck, fuel, totalBakeRemaining, secPerProduct, smelter.m_fuelPerProduct);
      TimerStatus queueStatus = GetQueueStatus(isRunning, queueFuelShortfall);

      info.Rows[1] =
          TimerRowInfo.CreateProgress("Total Queue", bakeProgress, totalBakeDuration, totalRealRemaining, style, queueStatus);

      info.RowCount = 2;
    } else {
      info.RowCount = 1;
    }

    ApplyHeaderStatus(info, title, isRunning, queueFuelShortfall, pausedStatus, in nextRow);
    return true;
  }

  static bool HasFuelShortfall(
      bool hasFuelCheck, float fuel, double bakeRemaining, double secPerProduct, int fuelPerProduct) {
    if (!hasFuelCheck) {
      return false;
    }

    double fuelNeeded = (bakeRemaining / secPerProduct) * fuelPerProduct;
    return (double) fuel + FuelEpsilon < fuelNeeded;
  }

  static TimerStatus GetNextStatus(bool isRunning, bool hasFuelShortfall, double realRemaining) {
    if (!isRunning) {
      return TimerStatus.Paused;
    }

    if (hasFuelShortfall) {
      return TimerStatus.Danger;
    }

    return realRemaining <= 0.0 ? TimerStatus.Complete : TimerStatus.Active;
  }

  static TimerStatus GetQueueStatus(bool isRunning, bool hasFuelShortfall) {
    if (!isRunning) {
      return TimerStatus.Paused;
    }

    return hasFuelShortfall ? TimerStatus.Danger : TimerStatus.Active;
  }

  static void ApplyHeaderStatus(
      TimerInfo info,
      string title,
      bool isRunning,
      bool queueFuelShortfall,
      string pausedStatus,
      in TimerRowInfo nextRow) {
    if (!isRunning) {
      info.SetHeader(title, pausedStatus ?? "Paused", TimerStatus.Paused, nextRow.NormalizedFill);
      return;
    }

    if (queueFuelShortfall) {
      info.SetHeader(title, "Low Fuel", TimerStatus.Danger, 1f);
      return;
    }

    string activeStatus = nextRow.RemainingSeconds == 0 ? "Ready" : "Active";
    info.SetHeader(title, activeStatus, nextRow.Status, nextRow.NormalizedFill);
  }

  static bool CheckRunningState(Smelter smelter, float fuel, float powerOutput, out string pausedStatus) {
    if (smelter.m_requiresRoof && !smelter.m_haveRoof) {
      pausedStatus = "No Roof";
      return false;
    }

    if (smelter.m_blockedSmoke) {
      pausedStatus = "Blocked";
      return false;
    }

    if (smelter.m_maxFuel > 0 && fuel <= 0f) {
      pausedStatus = "No Fuel";
      return false;
    }

    if (smelter.m_windmill && powerOutput <= MinWindPowerOutput) {
      pausedStatus = "No Wind";
      return false;
    }

    pausedStatus = null;
    return true;
  }

  static string GetOutputLabel(Smelter smelter, string queuedOre) {
    if (string.IsNullOrEmpty(queuedOre)) {
      return "Next Item";
    }

    Smelter.ItemConversion conversion = smelter.GetItemConversion(queuedOre);
    return LocalizationCache.GetItemName(conversion?.m_to, "Next Item");
  }
}
