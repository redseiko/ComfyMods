namespace EggTimer;

using static PluginConfig;

public static class BeehiveTimer {
  const double InterpolationCapSeconds = 10.5;

  public static bool TryRead(Beehive beehive, string title, TimerInfo info) {
    TimerDisplayStyle style = BeehiveTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !beehive
        || !beehive.m_nview
        || !beehive.m_nview.IsValid()
        || !ZNet.m_instance) {
      return false;
    }

    if (!PrivateArea.CheckAccess(beehive.transform.position, radius: 0f, flash: false)) {
      return false;
    }

    if (beehive.GetHoneyLevel() >= beehive.m_maxHoney) {
      return false;
    }

    double totalSeconds = beehive.m_secPerUnit;

    if (totalSeconds <= 0.0) {
      return false;
    }

    ZDO zdo = beehive.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    string outputLabel = LocalizationCache.GetItemName(beehive.m_honeyItem, "Honey");
    double baseProduct = zdo.GetFloat(ZDOVars.s_product, 0f);

    if (!beehive.CheckBiome()) {
      info.SetSinglePaused(title, outputLabel, "Wrong Biome", baseProduct, totalSeconds, style);
      return true;
    }

    if (!beehive.HaveFreeSpace()) {
      info.SetSinglePaused(title, outputLabel, "Need Space", baseProduct, totalSeconds, style);
      return true;
    }

    double elapsedSeconds = baseProduct + NetworkClock.GetSubTickDelta(zdo, InterpolationCapSeconds);

    info.SetSingleProgress(
        title,
        rowLabel: outputLabel,
        activeStatus: "Happy",
        completeStatus: "Ready",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }
}
