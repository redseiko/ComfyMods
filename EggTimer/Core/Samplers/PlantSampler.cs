namespace EggTimer;

using static PluginConfig;

public static class PlantSampler {
  public static bool TrySample(Plant plant, string title, TimerCardSample sample) {
    TimerDisplayStyle style = PlantTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !plant
        || !plant.m_nview
        || !plant.m_nview.IsValid()
        || plant.m_status != Plant.Status.Healthy
        || !ZNet.m_instance) {
      return false;
    }

    double totalSeconds = plant.GetGrowTime();

    if (totalSeconds <= 0.0) {
      return false;
    }

    TimerMath.PopulateSingleRowProgress(
        sample,
        title,
        rowLabel: "Remaining",
        activeBadge: "Growing",
        completeBadge: "Ready",
        elapsedSeconds: plant.TimeSincePlanted(),
        totalSeconds,
        style);

    return true;
  }
}
