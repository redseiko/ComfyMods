namespace ExternalConsole;

using BepInEx.Configuration;
using BepInEx.Logging;

using ComfyLib;

public static class PluginConfig {
  public static ConfigEntry<bool> IsModEnabled { get; private set; }

  public static ConfigEntry<string> ExternalInputFilename { get; private set; }
  public static ConfigEntry<float> ExternalInputPollInterval { get; private set; }
  public static ConfigEntry<string> CommandLogFilename { get; private set; }

  public static ConfigEntry<string> ExternalOutputFilename { get; private set; }
  public static ConfigEntry<LogLevel> ExternalOutputLogLevel { get; private set; }
  public static ConfigEntry<bool> CopyCommentsToOutput { get; private set; }
  public static ConfigEntry<bool> EchoTerminalOutputToLog { get; private set; }
  public static ConfigEntry<bool> StripRichTextTags { get; private set; }

  public static void BindConfig(ConfigFile config) {
    IsModEnabled =
        config.BindInOrder(
            "_Global",
            "isModEnabled",
            true,
            "Globally enable or disable this mod (restart required).");

    ExternalInputFilename =
        config.BindInOrder(
            "ExternalInput",
            "externalInputFilename",
            "external-input.txt",
            "Filename for text-file to poll for external command input (restart required).");

    ExternalInputPollInterval =
        config.BindInOrder(
            "ExternalInput",
            "externalInputPollInterval",
            3f,
            "Interval in seconds between external input file checks (restart required).",
            new AcceptableValueRange<float>(0.5f, 60f));

    CommandLogFilename =
        config.BindInOrder(
            "ExternalInput",
            "commandLogFilename",
            "ec-command-log.txt",
            "Filename for text-file to log all processed commands from external-input (restart required).");

    ExternalOutputFilename =
        config.BindInOrder(
            "ExternalOutput",
            "externalOutputFilename",
            "external-output.txt",
            "Filename for text-file to log command output (restart required).");

    ExternalOutputLogLevel =
        config.BindInOrder(
            "ExternalOutput",
            "externalOutputLogLevel",
            LogLevel.All,
            "BepInEx LogLevels to log to external-output.");

    CopyCommentsToOutput =
        config.BindInOrder(
            "ExternalOutput",
            "copyCommentsToOutput",
            true,
            "Copies '//' comment lines from external-input to external-output.");

    EchoTerminalOutputToLog =
        config.BindInOrder(
            "ExternalOutput",
            "echoTerminalOutputToLog",
            true,
            "Echoes Terminal.AddString output to standard BepInEx logging during external commands.");

    StripRichTextTags =
        config.BindInOrder(
            "ExternalOutput",
            "stripRichTextTags",
            true,
            "Strips TMP rich-text tags from Terminal.AddString output.");
  }
}
