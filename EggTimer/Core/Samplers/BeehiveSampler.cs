namespace EggTimer;

using static PluginConfig;

public static class BeehiveSampler {
  const double InterpolationCapSeconds = 10.5;

  public static bool TrySample(Beehive beehive, string title, string outputLabel, TimerCardSample sample) {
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

    double baseProduct = zdo.GetFloat(ZDOVars.s_product, 0f);

    if (!beehive.CheckBiome()) {
      TimerMath.PopulateSingleRowPaused(sample, title, outputLabel, "Wrong Biome", baseProduct, totalSeconds, style);
      return true;
    }

    if (!beehive.HaveFreeSpace()) {
      TimerMath.PopulateSingleRowPaused(sample, title, outputLabel, "Need Space", baseProduct, totalSeconds, style);
      return true;
    }

    double interpolatedElapsed =
        baseProduct + TimerMath.GetInterpolatedSubTickDelta(zdo, InterpolationCapSeconds);

    TimerMath.PopulateSingleRowProgress(
        sample,
        title,
        rowLabel: outputLabel,
        activeBadge: "Happy",
        completeBadge: "Ready",
        interpolatedElapsed,
        totalSeconds,
        style);

    return true;
  }
}
