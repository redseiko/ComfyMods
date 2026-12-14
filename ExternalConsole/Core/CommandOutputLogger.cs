namespace ExternalConsole;

using System;
using System.IO;
using System.Text.RegularExpressions;

using BepInEx.Logging;

using static PluginConfig;

public static class CommandOutputLogger {
  public const string TerminalLogSourceName = "Terminal";

  static CommandLogListener _logListener;
  static ManualLogSource _terminalLogSource;
  static string _outputFilePath = string.Empty;

  public static bool IsExecutingCommand { get; private set; }

  public static void Initialize(string outputFilePath) {
    _outputFilePath = outputFilePath;

    if (_logListener == null) {
      _logListener = new CommandLogListener();
      Logger.Listeners.Add(_logListener);
    }

    _terminalLogSource ??= Logger.CreateLogSource(TerminalLogSourceName);
  }

  public static LoggingScope StartLogging() {
    StreamWriter outputWriter = ConsoleManager.OpenAppendLogWriter(_outputFilePath);

    if (outputWriter != null) {
      _logListener.StartListening(ExternalOutputLogLevel.Value);
    }

    IsExecutingCommand = true;
    return new LoggingScope(outputWriter);
  }

  static void StopLogging(StreamWriter outputWriter) {
    IsExecutingCommand = false;
    _logListener.StopListening();

    if (outputWriter == null) {
      return;
    }

    using (outputWriter) {
      foreach (string logLine in _logListener.LogLines) {
        outputWriter.WriteLine(logLine);
      }
    }
  }

  public static void OnTerminalAddString(string text) {
    if (!IsExecutingCommand) {
      return;
    }

    string processedText = StripRichTextTags.Value ? RemoveRichTextTags(text) : text;

    if (EchoTerminalOutputToLog.Value) {
      _terminalLogSource.LogInfo(processedText);
    } else {
      _logListener.LogEvent(_terminalLogSource, new LogEventArgs(processedText, LogLevel.Info, _terminalLogSource));
    }
  }

  static readonly Regex _richTextTagRegex =
      new(
          @"</?(?:color(?:=[^>\r\n]+)?|size(?:=[^>\r\n]+)?|b|i)>",
          RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

  public static string RemoveRichTextTags(string text) {
    if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0) {
      return text;
    }

    return _richTextTagRegex.Replace(text, string.Empty);
  }

  public readonly struct LoggingScope : IDisposable {
    readonly StreamWriter _outputWriter;

    public LoggingScope(StreamWriter outputWriter) {
      _outputWriter = outputWriter;
    }

    public void Dispose() {
      StopLogging(_outputWriter);
    }
  }
}
