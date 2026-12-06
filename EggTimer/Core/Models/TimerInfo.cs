namespace EggTimer;

public sealed class TimerInfo {
  public const int MaxRows = 6;

  public string Title = string.Empty;
  public string StatusText = string.Empty;
  public TimerStatus HeaderStatus;
  public float HeaderFill;
  public int RowCount;
  public readonly TimerRowInfo[] Rows = new TimerRowInfo[MaxRows];

  public void SetHeader(string title, string statusText, TimerStatus status, float fill) {
    Title = title;
    StatusText = statusText;
    HeaderStatus = status;
    HeaderFill = fill;
  }

  public void SetSingleRow(string title, string statusText, in TimerRowInfo row) {
    Title = title;
    StatusText = statusText;
    HeaderStatus = row.Status;
    HeaderFill = row.NormalizedFill;
    RowCount = 1;
    Rows[0] = row;
  }

  public void SetSingleProgress(
      string title,
      string rowLabel,
      string activeStatus,
      string completeStatus,
      double elapsedSeconds,
      double totalSeconds,
      TimerDisplayStyle style) {
    bool isComplete = elapsedSeconds >= totalSeconds;
    TimerStatus status = isComplete ? TimerStatus.Complete : TimerStatus.Active;
    string statusText = isComplete ? completeStatus : activeStatus;
    TimerRowInfo row = TimerRowInfo.CreateProgress(rowLabel, elapsedSeconds, totalSeconds, style, status);

    SetSingleRow(title, statusText, in row);
  }

  public void SetSinglePaused(
      string title,
      string rowLabel,
      string pausedStatus,
      double elapsedSeconds,
      double totalSeconds,
      TimerDisplayStyle style) {
    TimerRowInfo row = TimerRowInfo.CreateProgress(rowLabel, elapsedSeconds, totalSeconds, style, TimerStatus.Paused);
    SetSingleRow(title, pausedStatus, in row);
  }

  public static TimerInfo CreatePreview() {
    TimerInfo preview = new();

    TimerRowInfo previewRow = new() {
      Label = "Remaining",
      NormalizedFill = 0.64f,
      RemainingSeconds = 754,
      PercentInt = 64,
      DisplayStyle = TimerDisplayStyle.CountdownAndPercentage,
      Status = TimerStatus.Active,
    };

    preview.SetSingleRow("EggTimer", "Preview", in previewRow);
    return preview;
  }
}
