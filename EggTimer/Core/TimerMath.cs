namespace EggTimer;

using System;

using UnityEngine;

public static class TimerMath {
  public static double Clamp(double value, double min, double max) {
    if (value < min) {
      return min;
    }

    return value > max ? max : value;
  }

  public static double GetInterpolatedSubTickDelta(ZDO zdo, double maxDeltaSeconds) {
    return GetInterpolatedTickDelta(zdo.GetLong(ZDOVars.s_lastTime, 0L), maxDeltaSeconds);
  }

  public static double GetInterpolatedTickDelta(long lastTicks, double maxDeltaSeconds) {
    if (lastTicks <= 0L) {
      return 0.0;
    }

    double deltaSeconds = (ZNet.m_instance.GetTime() - new DateTime(lastTicks)).TotalSeconds;
    return Clamp(deltaSeconds, 0.0, maxDeltaSeconds);
  }

  public static string LocalizeOrFallback(string rawText, string fallback) {
    if (string.IsNullOrEmpty(rawText)) {
      return fallback;
    }

    return Localization.m_instance != null ? Localization.m_instance.Localize(rawText) : rawText;
  }

  public static void PopulateSingleRowProgress(
      TimerCardSample sample,
      string title,
      string rowLabel,
      string activeBadge,
      string completeBadge,
      double elapsedSeconds,
      double totalSeconds,
      TimerDisplayStyle style) {
    double clampedElapsed = Clamp(elapsedSeconds, 0.0, totalSeconds);
    double remaining = totalSeconds - clampedElapsed;
    float normalizedFill = (float) (clampedElapsed / totalSeconds);
    int remainingSeconds = remaining <= 0.0 ? 0 : Mathf.CeilToInt((float) remaining);
    int percentInt = remainingSeconds == 0 ? 100 : Mathf.Clamp(Mathf.FloorToInt(normalizedFill * 100f), 0, 99);
    TimerBarState barState = remainingSeconds == 0 ? TimerBarState.Complete : TimerBarState.Active;
    string badge = remainingSeconds == 0 ? completeBadge : activeBadge;

    WriteSingleRow(sample, title, rowLabel, badge, barState, normalizedFill, remainingSeconds, percentInt, style);
  }

  public static void PopulateSingleRowPaused(
      TimerCardSample sample,
      string title,
      string rowLabel,
      string pausedBadge,
      double elapsedSeconds,
      double totalSeconds,
      TimerDisplayStyle style) {
    double clampedElapsed = Clamp(elapsedSeconds, 0.0, totalSeconds);
    double remaining = totalSeconds - clampedElapsed;
    float normalizedFill = totalSeconds > 0.0 ? (float) (clampedElapsed / totalSeconds) : 0f;
    int remainingSeconds = remaining <= 0.0 ? 0 : Mathf.CeilToInt((float) remaining);
    int percentInt = Mathf.Clamp(Mathf.FloorToInt(normalizedFill * 100f), 0, 99);

    WriteSingleRow(
        sample,
        title,
        rowLabel,
        pausedBadge,
        TimerBarState.Paused,
        normalizedFill,
        remainingSeconds,
        percentInt,
        style);
  }

  static void WriteSingleRow(
      TimerCardSample sample,
      string title,
      string rowLabel,
      string statusBadge,
      TimerBarState barState,
      float normalizedFill,
      int remainingSeconds,
      int percentInt,
      TimerDisplayStyle style) {
    sample.Title = title;
    sample.StatusBadge = statusBadge;
    sample.HeaderState = barState;
    sample.HeaderFill = normalizedFill;
    sample.RowCount = 1;

    sample.Rows[0] = new TimerRowSample {
      Label = rowLabel,
      NormalizedFill = normalizedFill,
      RemainingSeconds = remainingSeconds,
      PercentInt = percentInt,
      DisplayStyle = style,
      BarState = barState,
    };
  }
}

