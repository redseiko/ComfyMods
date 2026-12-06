namespace EggTimer;

using static PluginConfig;

public static class PlantTimer {
  public static bool TryRead(Plant plant, string title, TimerInfo info) {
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

    info.SetSingleProgress(
        title,
        rowLabel: "Remaining",
        activeStatus: "Growing",
        completeStatus: "Ready",
        elapsedSeconds: plant.TimeSincePlanted(),
        totalSeconds,
        style);

    return true;
  }
}
