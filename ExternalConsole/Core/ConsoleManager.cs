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
    console.StartCoroutine(ProcessCommandsFromFileCoroutine(console, inputFilePath));
  }

  public static void ConfigureLogPaths(string saveDataPath) {
    TryResolveSaveDataFilePath(saveDataPath, CommandLogFilename.Value, out _commandLogFilePath);
    TryResolveSaveDataFilePath(saveDataPath, ExternalOutputFilename.Value, out string outputFilePath);
    CommandOutputLogger.Initialize(outputFilePath);
  }

  public static bool TryResolveSaveDataFilePath(string saveDataPath, string configuredFilename, out string fullPath) {
    string safeFilename = Path.GetFileName(configuredFilename.Trim());

    if (safeFilename == string.Empty || safeFilename == "." || safeFilename == "..") {
      fullPath = string.Empty;
      return false;
    }

    fullPath = Path.Combine(saveDataPath, safeFilename);
    return true;
  }

  static IEnumerator ProcessCommandsFromFileCoroutine(Console console, string inputFilePath) {
    ExternalConsole.LogInfo($"Processing commands from file: {inputFilePath}");

    WaitForSeconds waitInterval = new(seconds: ExternalInputPollInterval.Value);
    CommandInputFile inputFile = new(inputFilePath, $"ExternalConsole: {Path.GetFileName(inputFilePath)}");

    while (console) {
      if (inputFile.TryDequeueCommands(out IReadOnlyList<string> commands)) {
        ProcessCommands(console, commands);
      }

      yield return waitInterval;
    }
  }

  public static void ProcessCommands(Console console, IReadOnlyList<string> commands) {
    if (commands.Count <= 0) {
      return;
    }

    using (StreamWriter commandLogWriter = OpenAppendLogWriter(_commandLogFilePath))
    using (CommandOutputLogger.StartLogging()) {
      foreach (string line in commands) {
        ExecuteCommandLine(console, line, commandLogWriter);
      }
    }
  }

  static void ExecuteCommandLine(Console console, string line, StreamWriter commandLogWriter) {
    string timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    try {
      ExternalConsole.LogInfo($"Processing command line: {line}");
      console.TryRunCommand(line, silentFail: false, skipAllowedCheck: true);
    } catch (Exception exception) {
      ExternalConsole.LogError($"Failed processing command line due to exception: {exception}");
    }

    commandLogWriter?.WriteLine($"[{timestamp}] {line}");
  }

  public static StreamWriter OpenAppendLogWriter(string filePath) {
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
