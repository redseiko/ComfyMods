namespace EggTimer;

using static PluginConfig;

public static class SapCollectorTimer {
  const double InterpolationCapSeconds = 5.5;

  public static bool TryRead(SapCollector sapCollector, string title, TimerInfo info) {
    TimerDisplayStyle style = SapCollectorTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !sapCollector
        || !sapCollector.m_nview
        || !sapCollector.m_nview.IsValid()
        || !ZNet.m_instance) {
      return false;
    }

    if (sapCollector.GetLevel() >= sapCollector.m_maxLevel) {
      return false;
    }

    double totalSeconds = sapCollector.m_secPerUnit;

    if (totalSeconds <= 0.0) {
      return false;
    }

    ZDO zdo = sapCollector.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    string outputLabel = LocalizationCache.GetItemName(sapCollector.m_spawnItem, "Sap");
    double baseProduct = zdo.GetFloat(ZDOVars.s_product, 0f);

    if (!sapCollector.m_root) {
      info.SetSinglePaused(title, outputLabel, "Not Connected", baseProduct, totalSeconds, style);
      return true;
    }

    if (!sapCollector.m_root.CanDrain(1f)) {
      info.SetSinglePaused(title, outputLabel, "Root Empty", baseProduct, totalSeconds, style);
      return true;
    }

    double elapsedSeconds = baseProduct + NetworkClock.GetSubTickDelta(zdo, InterpolationCapSeconds);
    string activeStatus = sapCollector.m_root.IsLevelLow() ? "Draining Slow" : "Draining";

    info.SetSingleProgress(
        title,
        rowLabel: outputLabel,
        activeStatus,
        completeStatus: "Ready",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }
}
