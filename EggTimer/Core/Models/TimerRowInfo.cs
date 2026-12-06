namespace EggTimer;

using UnityEngine;

public struct TimerRowInfo {
  public string Label;
  public float NormalizedFill;
  public int RemainingSeconds;
  public int PercentInt;
  public TimerDisplayStyle DisplayStyle;
  public TimerStatus Status;

  public static TimerRowInfo CreateProgress(
      string label,
      double elapsedSeconds,
      double totalSeconds,
      TimerDisplayStyle style,
      TimerStatus status) {
    double clampedElapsed = NetworkClock.Clamp(elapsedSeconds, 0.0, totalSeconds);
    return CreateProgress(label, clampedElapsed, totalSeconds, totalSeconds - clampedElapsed, style, status);
  }

  public static TimerRowInfo CreateProgress(
      string label,
      double elapsedSeconds,
      double totalSeconds,
      double realRemainingSeconds,
      TimerDisplayStyle style,
      TimerStatus status) {
    double clampedElapsed = NetworkClock.Clamp(elapsedSeconds, 0.0, totalSeconds);
    float normalizedFill = totalSeconds > 0.0 ? (float) (clampedElapsed / totalSeconds) : 0f;
    int remainingSeconds = realRemainingSeconds <= 0.0 ? 0 : Mathf.CeilToInt((float) realRemainingSeconds);

    int percentInt =
        status != TimerStatus.Paused && remainingSeconds == 0
            ? 100
            : Mathf.Clamp(Mathf.FloorToInt(normalizedFill * 100f), 0, 99);

    return new TimerRowInfo {
      Label = label,
      NormalizedFill = normalizedFill,
      RemainingSeconds = remainingSeconds,
      PercentInt = percentInt,
      DisplayStyle = style,
      Status = status,
    };
  }

  public static TimerRowInfo CreateDrain(
      string label,
      double remainingSecondsRaw,
      double capacitySeconds,
      TimerDisplayStyle style,
      TimerStatus status) {
    double clampedRemaining = NetworkClock.Clamp(remainingSecondsRaw, 0.0, capacitySeconds);
    float normalizedFill = capacitySeconds > 0.0 ? (float) (clampedRemaining / capacitySeconds) : 0f;
    int remainingSeconds = clampedRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) clampedRemaining);
    int percentInt = remainingSeconds == 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(normalizedFill * 100f), 1, 100);

    return new TimerRowInfo {
      Label = label,
      NormalizedFill = normalizedFill,
      RemainingSeconds = remainingSeconds,
      PercentInt = percentInt,
      DisplayStyle = style,
      Status = status,
    };
  }
}
