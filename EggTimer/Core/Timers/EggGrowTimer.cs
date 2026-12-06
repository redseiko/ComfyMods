namespace EggTimer;

using static PluginConfig;

public static class EggGrowTimer {
  public static bool TryRead(EggGrow eggGrow, string title, TimerInfo info) {
    TimerDisplayStyle style = EggGrowTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled || !eggGrow || !ZNet.m_instance) {
      return false;
    }

    ZNetView netView = eggGrow.m_nview ? eggGrow.m_nview : eggGrow.GetComponent<ZNetView>();
    ItemDrop itemDrop = eggGrow.m_item ? eggGrow.m_item : eggGrow.GetComponent<ItemDrop>();

    if (!netView || !netView.IsValid() || !itemDrop || itemDrop.m_itemData == null) {
      return false;
    }

    double totalSeconds = eggGrow.m_growTime;

    if (totalSeconds <= 0.0) {
      return false;
    }

    if (itemDrop.m_itemData.m_stack > 1) {
      info.SetSinglePaused(title, "Hatching", "Stacked", elapsedSeconds: 0.0, totalSeconds, style);
      return true;
    }

    ZDO zdo = netView.GetZDO();

    if (zdo == null) {
      return false;
    }

    float growStart = zdo.GetFloat(ZDOVars.s_growStart, 0f);

    if (growStart <= 0f) {
      if (TryGetBlockedStatus(eggGrow, out string pausedStatus)) {
        info.SetSinglePaused(title, "Hatching", pausedStatus, elapsedSeconds: 0.0, totalSeconds, style);
        return true;
      }

      info.SetSingleProgress(
          title,
          rowLabel: "Hatching",
          activeStatus: "Warming",
          completeStatus: "Hatching",
          elapsedSeconds: 0.0,
          totalSeconds,
          style);

      return true;
    }

    double elapsedSeconds = ZNet.m_instance.GetTimeSeconds() - (double) growStart;

    info.SetSingleProgress(
        title,
        rowLabel: "Hatching",
        activeStatus: "Warm",
        completeStatus: "Hatching",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }

  static bool TryGetBlockedStatus(EggGrow eggGrow, out string pausedStatus) {
    if (eggGrow.m_requireNearbyFire
        && !EffectArea.IsPointInsideArea(eggGrow.transform.position, EffectArea.Type.Heat, 0.5f)) {
      pausedStatus = "Too Cold";
      return true;
    }

    if (eggGrow.m_requireUnderRoof) {
      Cover.GetCoverForPoint(eggGrow.transform.position, out float coverPercentage, out bool underRoof, 0.1f);

      if (!underRoof) {
        pausedStatus = "No Roof";
        return true;
      }

      if (coverPercentage < eggGrow.m_requireCoverPercentige) {
        pausedStatus = "Exposed";
        return true;
      }
    }

    pausedStatus = null;
    return false;
  }
}
