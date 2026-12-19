namespace ExternalConsole;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

using BepInEx.Logging;

using static PluginConfig;

public static class CommandOutputLogger {
  static readonly StringBuilder _outputBuffer = new();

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

    _terminalLogSource ??= Logger.CreateLogSource("Terminal");
  }

  public static void ClearOutputBuffer() {
    _outputBuffer.Clear();
  }

  public static void RecordCommentLine(string commentLine) {
    if (!CopyCommentsToOutput.Value || string.IsNullOrEmpty(_outputFilePath)) {
      return;
    }

    _outputBuffer.AppendLine(commentLine);
  }

  public static void StartCapturing() {
    if (!string.IsNullOrEmpty(_outputFilePath)) {
      _logListener?.StartListening(ExternalOutputLogLevel.Value);
    }

    IsExecutingCommand = true;
  }

  public static void StopCapturing() {
    IsExecutingCommand = false;

    if (_logListener == null) {
      return;
    }

    _logListener.StopListening();
    IReadOnlyList<string> logLines = _logListener.LogLines;

    for (int i = 0; i < logLines.Count; i++) {
      _outputBuffer.AppendLine(logLines[i]);
    }

    _logListener.Clear();
  }

  public static void FlushOutputBuffer() {
    if (_outputBuffer.Length <= 0 || string.IsNullOrEmpty(_outputFilePath)) {
      _outputBuffer.Clear();
      return;
    }

    byte[] payload = Encoding.UTF8.GetBytes(_outputBuffer.ToString());
    _outputBuffer.Clear();

    try {
      using FileStream stream = new(_outputFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
      stream.Write(payload, 0, payload.Length);
    } catch (Exception exception) {
      ExternalConsole.LogError($"Failed writing external output file '{_outputFilePath}': {exception}");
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
      _logListener?.LogEvent(_terminalLogSource, new LogEventArgs(processedText, LogLevel.Info, _terminalLogSource));
    }
  }

  static readonly Regex _richTextTagRegex =
      new(
          @"</?(?:color(?:=[^>\r\n]+)?|size(?:=[^>\r\n]+)?|b|i)>",
          RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

  static string RemoveRichTextTags(string text) {
    if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0) {
      return text;
    }

    return _richTextTagRegex.Replace(text, string.Empty);
  }
}
