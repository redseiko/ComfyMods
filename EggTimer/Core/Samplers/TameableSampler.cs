namespace EggTimer;

using System;
using System.Collections.Generic;

using UnityEngine;

using static PluginConfig;

public static class TameableSampler {
  static readonly List<Player> _nearbyPlayers = [];

  public static bool TrySample(Tameable tameable, string title, TimerCardSample sample) {
    TimerDisplayStyle style = TameableTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !tameable
        || !tameable.m_nview
        || !tameable.m_nview.IsValid()
        || tameable.IsTamed()
        || !ZNet.m_instance) {
      return false;
    }

    double totalSeconds = tameable.m_tamingTime;

    if (totalSeconds <= 0.0) {
      return false;
    }

    ZDO zdo = tameable.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    double rawRemaining = TimerMath.Clamp(tameable.GetRemainingTime(), 0.0, totalSeconds);
    bool isHungry = tameable.IsHungry();

    if (rawRemaining >= totalSeconds && isHungry) {
      return false;
    }

    bool isAlerted = tameable.m_monsterAI && tameable.m_monsterAI.IsAlerted();
    bool isPaused = isAlerted || isHungry;

    double speedMultiplier = isPaused ? 1.0 : GetTamingSpeedMultiplier(tameable);
    double realRemaining = rawRemaining / speedMultiplier;
    double elapsed = totalSeconds - rawRemaining;

    float tamingFill = (float) (elapsed / totalSeconds);
    int remainingSeconds = realRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) realRemaining);
    int percentInt =
        !isPaused && remainingSeconds == 0
            ? 100
            : Mathf.Clamp(Mathf.FloorToInt(tamingFill * 100f), 0, 99);

    TimerBarState tamingState =
        isPaused
            ? TimerBarState.Paused
            : (remainingSeconds == 0 ? TimerBarState.Complete : TimerBarState.Active);

    sample.Title = title;
    sample.HeaderState = tamingState;
    sample.HeaderFill = tamingFill;
    sample.StatusBadge =
        isAlerted
            ? "Frightened"
            : (isHungry
                ? "Hungry"
                : (remainingSeconds == 0
                    ? "Tamed"
                    : (speedMultiplier > 1.01 ? "Boosted" : "Taming")));

    sample.Rows[0] = new TimerRowSample {
      Label = "Taming",
      NormalizedFill = tamingFill,
      RemainingSeconds = remainingSeconds,
      PercentInt = percentInt,
      DisplayStyle = style,
      BarState = tamingState,
    };

    if (!isHungry && tameable.m_fedDuration > 0f && TryBuildFedRow(zdo, tameable.m_fedDuration, style, out TimerRowSample fedRow)) {
      sample.Rows[1] = fedRow;
      sample.RowCount = 2;
    } else {
      sample.RowCount = 1;
    }

    return true;
  }

  static bool TryBuildFedRow(ZDO zdo, float fedDuration, TimerDisplayStyle style, out TimerRowSample fedRow) {
    fedRow = default;
    long lastFeedingTicks = zdo.GetLong(ZDOVars.s_tameLastFeeding, 0L);

    if (lastFeedingTicks <= 0L) {
      return false;
    }

    double fedElapsed = (ZNet.m_instance.GetTime() - new DateTime(lastFeedingTicks)).TotalSeconds;
    double fedRemaining = TimerMath.Clamp(fedDuration - fedElapsed, 0.0, fedDuration);

    if (fedRemaining <= 0.0) {
      return false;
    }

    float fedFill = (float) (fedRemaining / fedDuration);

    fedRow = new TimerRowSample {
      Label = "Fed",
      NormalizedFill = fedFill,
      RemainingSeconds = Mathf.CeilToInt((float) fedRemaining),
      PercentInt = Mathf.Clamp(Mathf.CeilToInt(fedFill * 100f), 0, 100),
      DisplayStyle = style,
      BarState = TimerBarState.Active,
    };

    return true;
  }

  static double GetTamingSpeedMultiplier(Tameable tameable) {
    double multiplier = 1.0;

    if (tameable.m_tamingBoostMultiplier <= 0f || tameable.m_tamingSpeedMultiplierRange <= 0f) {
      return multiplier;
    }

    _nearbyPlayers.Clear();
    Player.GetPlayersInRange(tameable.transform.position, tameable.m_tamingSpeedMultiplierRange, _nearbyPlayers);

    for (int i = 0; i < _nearbyPlayers.Count; i++) {
      Player player = _nearbyPlayers[i];

      if (player && player.GetSEMan().HaveStatusAttribute(StatusEffect.StatusAttribute.TamingBoost)) {
        multiplier *= tameable.m_tamingBoostMultiplier;
      }
    }

    return multiplier;
  }
}

