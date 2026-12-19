namespace ExternalConsole;

using System;
using System.Collections.Generic;

using BepInEx.Logging;

public sealed class CommandLogListener : ILogListener {
  readonly List<string> _logLines = [];

  bool _isListening;
  int _listeningThreadId;
  LogLevel _logLevelFilter = LogLevel.All;

  public IReadOnlyList<string> LogLines => _logLines;

  public void StartListening(LogLevel logLevelFilter) {
    _logLines.Clear();
    _logLevelFilter = logLevelFilter;
    _listeningThreadId = Environment.CurrentManagedThreadId;
    _isListening = true;
  }

  public void StopListening() {
    _isListening = false;
  }

  public void Clear() {
    _logLines.Clear();
  }

  public void LogEvent(object sender, LogEventArgs eventArgs) {
    if (!IsListeningFor(eventArgs.Level)) {
      return;
    }

    string data = eventArgs.Data?.ToString()?.TrimEnd();
    _logLines.Add($"[{eventArgs.Level,-7}:{eventArgs.Source.SourceName,10}] {data}");
  }

  bool IsListeningFor(LogLevel level) {
    return _isListening
        && (level & _logLevelFilter) != LogLevel.None
        && Environment.CurrentManagedThreadId == _listeningThreadId;
  }

  public void Dispose() {
    _isListening = false;
    _logLines.Clear();
  }
}
