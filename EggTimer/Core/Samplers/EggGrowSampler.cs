namespace EggTimer;

using static PluginConfig;

public static class EggGrowSampler {
  public static bool TrySample(EggGrow eggGrow, string title, TimerCardSample sample) {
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
      TimerMath.PopulateSingleRowPaused(sample, title, "Hatching", "Stacked", elapsedSeconds: 0.0, totalSeconds, style);
      return true;
    }

    ZDO zdo = netView.GetZDO();

    if (zdo == null) {
      return false;
    }

    float growStart = zdo.GetFloat(ZDOVars.s_growStart, 0f);

    if (growStart <= 0f) {
      if (TryGetBlockedReason(eggGrow, out string pausedBadge)) {
        TimerMath.PopulateSingleRowPaused(sample, title, "Hatching", pausedBadge, elapsedSeconds: 0.0, totalSeconds, style);
        return true;
      }

      TimerMath.PopulateSingleRowProgress(
          sample,
          title,
          rowLabel: "Hatching",
          activeBadge: "Warming",
          completeBadge: "Hatching",
          elapsedSeconds: 0.0,
          totalSeconds,
          style);

      return true;
    }

    double elapsedSeconds = ZNet.m_instance.GetTimeSeconds() - (double) growStart;

    TimerMath.PopulateSingleRowProgress(
        sample,
        title,
        rowLabel: "Hatching",
        activeBadge: "Warm",
        completeBadge: "Hatching",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }

  static bool TryGetBlockedReason(EggGrow eggGrow, out string pausedBadge) {
    if (eggGrow.m_requireNearbyFire
        && !EffectArea.IsPointInsideArea(eggGrow.transform.position, EffectArea.Type.Heat, 0.5f)) {
      pausedBadge = "Too Cold";
      return true;
    }

    if (eggGrow.m_requireUnderRoof) {
      Cover.GetCoverForPoint(eggGrow.transform.position, out float coverPercentage, out bool underRoof, 0.1f);

      if (!underRoof) {
        pausedBadge = "No Roof";
        return true;
      }

      if (coverPercentage < eggGrow.m_requireCoverPercentige) {
        pausedBadge = "Exposed";
        return true;
      }
    }

    pausedBadge = null;
    return false;
  }
}
