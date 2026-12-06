namespace EggTimer;

using UnityEngine;

using static PluginConfig;

public static class TimerPalette {
  public static readonly Color TitleColor = new(1f, 0.855f, 0.42f, 1f);
  public static readonly Color DragHintColor = new(0.8f, 0.8f, 0.8f, 0.65f);
  public static readonly Color BarTrackColor = new(1f, 1f, 1f, 0.14f);

  public static Color GetStatusColor(TimerStatus status, float normalizedFill) {
    return status switch {
      TimerStatus.Active => Color.Lerp(ActiveStartColor.Value, ActiveEndColor.Value, Mathf.Clamp01(normalizedFill)),
      TimerStatus.Complete => ActiveEndColor.Value,
      TimerStatus.Danger => DangerColor.Value,
      TimerStatus.Paused => PausedColor.Value,
      _ => ActiveStartColor.Value,
    };
  }
}
