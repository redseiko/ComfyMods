namespace EggTimer;

using static PluginConfig;

public static class GrowupSampler {
  public static bool TrySample(Growup growup, string title, TimerCardSample sample) {
    TimerDisplayStyle style = GrowupTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled || !growup || !ZNet.m_instance) {
      return false;
    }

    ZNetView netView = growup.m_nview ? growup.m_nview : growup.GetComponent<ZNetView>();
    BaseAI baseAI = growup.m_baseAI ? growup.m_baseAI : growup.GetComponent<BaseAI>();

    if (!netView || !netView.IsValid() || !baseAI) {
      return false;
    }

    double totalSeconds = growup.m_growTime;

    if (totalSeconds <= 0.0) {
      return false;
    }

    double elapsedSeconds = baseAI.GetTimeSinceSpawned().TotalSeconds;

    TimerMath.PopulateSingleRowProgress(
        sample,
        title,
        rowLabel: "Growing",
        activeBadge: "Growing",
        completeBadge: "Ready",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }
}

