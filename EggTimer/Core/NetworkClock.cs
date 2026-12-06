namespace EggTimer;

using System;

public static class NetworkClock {
  public static double Clamp(double value, double min, double max) {
    if (value < min) {
      return min;
    }

    return value > max ? max : value;
  }

  public static double GetElapsedSeconds(long startTicks) {
    if (startTicks <= 0L) {
      return 0.0;
    }

    double elapsed = (ZNet.m_instance.GetTime() - new DateTime(startTicks)).TotalSeconds;
    return elapsed < 0.0 ? 0.0 : elapsed;
  }

  public static double GetTickDelta(long lastTicks, double maxDeltaSeconds) {
    return Clamp(GetElapsedSeconds(lastTicks), 0.0, maxDeltaSeconds);
  }

  public static double GetSubTickDelta(ZDO zdo, double maxDeltaSeconds) {
    return GetTickDelta(zdo.GetLong(ZDOVars.s_lastTime, 0L), maxDeltaSeconds);
  }
}
