namespace EggTimer;

using static PluginConfig;

public static class GrowupTimer {
  public static bool TryRead(Growup growup, string title, TimerInfo info) {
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

    info.SetSingleProgress(
        title,
        rowLabel: "Growing",
        activeStatus: "Growing",
        completeStatus: "Ready",
        elapsedSeconds: baseAI.GetTimeSinceSpawned().TotalSeconds,
        totalSeconds,
        style);

    return true;
  }
}
