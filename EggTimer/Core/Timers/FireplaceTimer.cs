namespace EggTimer;

using static PluginConfig;

public static class FireplaceTimer {
  const double InterpolationCapSeconds = 2.25;

  public static bool TryRead(Fireplace fireplace, string title, TimerInfo info) {
    TimerDisplayStyle style = FireplaceTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !fireplace
        || !fireplace.m_nview
        || !fireplace.m_nview.IsValid()
        || fireplace.m_infiniteFuel
        || fireplace.m_secPerFuel <= 0f
        || fireplace.m_maxFuel <= 0f
        || !ZNet.m_instance) {
      return false;
    }

    ZDO zdo = fireplace.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    float fuel = zdo.GetFloat(ZDOVars.s_fuel, 0f);

    if (fuel <= 0f) {
      return false;
    }

    bool isToggledOn = zdo.GetInt(ZDOVars.s_state, 1) == 1;
    bool isBurning = fireplace.IsBurning();
    bool isConsumingFuel = isBurning && isToggledOn;

    double subTickDelta = isConsumingFuel ? NetworkClock.GetSubTickDelta(zdo, InterpolationCapSeconds) : 0.0;
    double capacitySeconds = (double) fireplace.m_maxFuel * (double) fireplace.m_secPerFuel;
    double remainingRaw = ((double) fuel * (double) fireplace.m_secPerFuel) - subTickDelta;

    TimerStatus status = isConsumingFuel ? TimerStatus.Active : TimerStatus.Paused;
    string fuelLabel = LocalizationCache.GetItemName(fireplace.m_fuelItem, "Fuel");
    string statusText = GetStatusText(fireplace, isConsumingFuel, isToggledOn);

    TimerRowInfo row = TimerRowInfo.CreateDrain(fuelLabel, remainingRaw, capacitySeconds, style, status);
    info.SetSingleRow(title, statusText, in row);

    return true;
  }

  static string GetStatusText(Fireplace fireplace, bool isConsumingFuel, bool isToggledOn) {
    if (isConsumingFuel) {
      return "Burning";
    }

    if (!isToggledOn) {
      return "Off";
    }

    return fireplace.m_blocked ? "Blocked" : "Extinguished";
  }
}
