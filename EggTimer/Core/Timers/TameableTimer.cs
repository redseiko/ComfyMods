namespace EggTimer;

using System.Collections.Generic;

using static PluginConfig;

public static class TameableTimer {
  static readonly List<Player> _nearbyPlayers = [];

  public static bool TryRead(Tameable tameable, string title, TimerInfo info) {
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

    double rawRemaining = NetworkClock.Clamp(tameable.GetRemainingTime(), 0.0, totalSeconds);
    bool isHungry = tameable.IsHungry();

    if (rawRemaining >= totalSeconds && isHungry) {
      return false;
    }

    bool isAlerted = tameable.m_monsterAI && tameable.m_monsterAI.IsAlerted();
    bool isPaused = isAlerted || isHungry;

    double speedMultiplier = isPaused ? 1.0 : GetTamingSpeedMultiplier(tameable);
    double realRemaining = rawRemaining / speedMultiplier;
    double elapsedSeconds = totalSeconds - rawRemaining;

    TimerStatus tamingStatus = GetTamingStatus(isPaused, realRemaining);
    TimerRowInfo tamingRow =
        TimerRowInfo.CreateProgress("Taming", elapsedSeconds, totalSeconds, realRemaining, style, tamingStatus);

    string statusText = GetStatusText(isAlerted, isHungry, tamingRow.RemainingSeconds, speedMultiplier);
    info.SetHeader(title, statusText, tamingStatus, tamingRow.NormalizedFill);
    info.Rows[0] = tamingRow;

    if (!isHungry
        && tameable.m_fedDuration > 0f
        && TryReadFedRow(zdo, tameable.m_fedDuration, style, out TimerRowInfo fedRow)) {
      info.Rows[1] = fedRow;
      info.RowCount = 2;
    } else {
      info.RowCount = 1;
    }

    return true;
  }

  static TimerStatus GetTamingStatus(bool isPaused, double realRemaining) {
    if (isPaused) {
      return TimerStatus.Paused;
    }

    return realRemaining <= 0.0 ? TimerStatus.Complete : TimerStatus.Active;
  }

  static string GetStatusText(bool isAlerted, bool isHungry, int remainingSeconds, double speedMultiplier) {
    if (isAlerted) {
      return "Frightened";
    }

    if (isHungry) {
      return "Hungry";
    }

    if (remainingSeconds == 0) {
      return "Tamed";
    }

    return speedMultiplier > 1.01 ? "Boosted" : "Taming";
  }

  static bool TryReadFedRow(ZDO zdo, float fedDuration, TimerDisplayStyle style, out TimerRowInfo fedRow) {
    fedRow = default;
    long lastFeedingTicks = zdo.GetLong(ZDOVars.s_tameLastFeeding, 0L);

    if (lastFeedingTicks <= 0L) {
      return false;
    }

    double fedRemaining = fedDuration - NetworkClock.GetElapsedSeconds(lastFeedingTicks);

    if (fedRemaining <= 0.0) {
      return false;
    }

    fedRow = TimerRowInfo.CreateDrain("Fed", fedRemaining, fedDuration, style, TimerStatus.Active);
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
