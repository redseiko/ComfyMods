namespace EggTimer;

public enum TimedTargetKind {
  None = 0,
  Plant = 1,
  Fermenter = 2,
  EggGrow = 3,
  CookingStation = 4,
  Beehive = 5,
  SapCollector = 6,
  Smelter = 7,
  Tameable = 8,
  Growup = 9,
}

public enum TimerBarState {
  Active = 0,
  Paused = 1,
  Danger = 2,
  Complete = 3,
}

public enum TimerDisplayStyle {
  Disabled = 0,
  Countdown = 1,
  Percentage = 2,
  CountdownAndPercentage = 3,
}

public struct TimerRowSample {
  public string Label;
  public float NormalizedFill;
  public int RemainingSeconds;
  public int PercentInt;
  public TimerDisplayStyle DisplayStyle;
  public TimerBarState BarState;
}

public sealed class TimerCardSample {
  public string Title = string.Empty;
  public string StatusBadge = string.Empty;
  public TimerBarState HeaderState;
  public float HeaderFill;
  public int RowCount;
  public readonly TimerRowSample[] Rows = new TimerRowSample[TimerCardPanel.MaxRows];
}
