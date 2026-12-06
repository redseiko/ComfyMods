namespace EggTimer;

using static PluginConfig;

public static class SapCollectorSampler {
  const double InterpolationCapSeconds = 5.5;

  public static bool TrySample(SapCollector sapCollector, string title, string outputLabel, TimerCardSample sample) {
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

    double baseProduct = zdo.GetFloat(ZDOVars.s_product, 0f);

    if (!sapCollector.m_root) {
      TimerMath.PopulateSingleRowPaused(sample, title, outputLabel, "Not Connected", baseProduct, totalSeconds, style);
      return true;
    }

    if (!sapCollector.m_root.CanDrain(1f)) {
      TimerMath.PopulateSingleRowPaused(sample, title, outputLabel, "Root Empty", baseProduct, totalSeconds, style);
      return true;
    }

    double interpolatedElapsed =
        baseProduct + TimerMath.GetInterpolatedSubTickDelta(zdo, InterpolationCapSeconds);

    string activeBadge = sapCollector.m_root.IsLevelLow() ? "Draining Slow" : "Draining";

    TimerMath.PopulateSingleRowProgress(
        sample,
        title,
        rowLabel: outputLabel,
        activeBadge,
        completeBadge: "Ready",
        interpolatedElapsed,
        totalSeconds,
        style);

    return true;
  }
}
