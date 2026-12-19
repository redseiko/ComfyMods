namespace ExternalConsole;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

using UnityEngine;

using static PluginConfig;

using Console = global::Console;

public static class ConsoleManager {
  static string _commandLogFilePath = string.Empty;

  public static void SetupExternalInput(Console console) {
    string saveDataPath = Utils.GetSaveDataPath(FileHelpers.FileSource.Local);

    if (!TryResolveSaveDataFilePath(saveDataPath, ExternalInputFilename.Value, out string inputFilePath)) {
      ExternalConsole.LogError($"Empty or invalid externalInputFilename '{ExternalInputFilename.Value}'.");
      return;
    }

    ConfigureLogPaths(saveDataPath);
    console.StartCoroutine(ProcessInputFileCoroutine(console, inputFilePath));
  }

  static void ConfigureLogPaths(string saveDataPath) {
    TryResolveSaveDataFilePath(saveDataPath, CommandLogFilename.Value, out _commandLogFilePath);
    TryResolveSaveDataFilePath(saveDataPath, ExternalOutputFilename.Value, out string outputFilePath);
    CommandOutputLogger.Initialize(outputFilePath);
  }

  static bool TryResolveSaveDataFilePath(string saveDataPath, string configuredFilename, out string fullPath) {
    string safeFilename = Path.GetFileName(configuredFilename.Trim());

    if (safeFilename == string.Empty || safeFilename == "." || safeFilename == "..") {
      fullPath = string.Empty;
      return false;
    }

    fullPath = Path.Combine(saveDataPath, safeFilename);
    return true;
  }

  static IEnumerator ProcessInputFileCoroutine(Console console, string inputFilePath) {
    ExternalConsole.LogInfo($"Processing external input from file: {inputFilePath}");

    WaitForSeconds waitInterval = new(seconds: ExternalInputPollInterval.Value);
    CommandInputFile inputFile = new(inputFilePath);

    while (console) {
      if (inputFile.TryDequeueLines(out IReadOnlyList<string> lines)) {
        ProcessInputLines(console, lines);
      }

      yield return waitInterval;
    }
  }

  static void ProcessInputLines(Console console, IReadOnlyList<string> lines) {
    if (lines.Count <= 0) {
      return;
    }

    CommandOutputLogger.ClearOutputBuffer();

    using StreamWriter commandLogWriter = OpenAppendLogWriter(_commandLogFilePath);

    try {
      foreach (string line in lines) {
        if (IsCommentLine(line)) {
          CommandOutputLogger.RecordCommentLine(line);
        } else {
          ExecuteCommandLine(console, line, commandLogWriter);
        }
      }
    } finally {
      CommandOutputLogger.FlushOutputBuffer();
    }
  }

  static bool IsCommentLine(string line) {
    return line.StartsWith("//", StringComparison.Ordinal);
  }

  static void ExecuteCommandLine(Console console, string commandLine, StreamWriter commandLogWriter) {
    string timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
    ExternalConsole.LogInfo($"Processing command line: {commandLine}");

    CommandOutputLogger.StartCapturing();

    try {
      console.TryRunCommand(commandLine, silentFail: false, skipAllowedCheck: true);
    } catch (Exception exception) {
      ExternalConsole.LogError($"Failed processing command line due to exception: {exception}");
    } finally {
      CommandOutputLogger.StopCapturing();
    }

    commandLogWriter?.WriteLine($"[{timestamp}] {commandLine}");
  }

  static StreamWriter OpenAppendLogWriter(string filePath) {
    if (string.IsNullOrEmpty(filePath)) {
      return null;
    }

    try {
      FileStream stream = new(filePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);

      return new StreamWriter(stream) {
        AutoFlush = true,
      };
    } catch (Exception exception) {
      ExternalConsole.LogError($"Failed opening log file '{filePath}': {exception}");
      return null;
    }
  }
}
