# ExternalConsole

*Enables external input for console commands.*

## Configuration

`[_Global]`

  * `isModEnabled`
    * Globally enable or disable this mod (restart required).
    * Default: `true`

`[ExternalInput]`

  * `externalInputFilename`
    * Filename for text-file to poll for external command input (restart required).
    * Default: `external-input.txt`
  * `externalInputPollInterval`
    * Interval in seconds between external input file checks (restart required).
    * Default: `3`
  * `commandLogFilename`
    * Filename for text-file to log all processed commands from external-input (restart required).
    * Default: `ec-command-log.txt`

`[ExternalOutput]`

  * `externalOutputFilename`
    * Filename for text-file to log command output (restart required).
    * Default: `external-output.txt`
  * `externalOutputLogLevel`
    * BepInEx `LogLevels` to log to external-output.
    * Default: `All`
  * `copyCommentsToOutput`
    * Copies `//` comment lines from external-input to external-output.
    * Default: `true`
  * `echoTerminalOutputToLog`
    * Echoes `Terminal.AddString` output to standard BepInEx logging during external commands.
    * Default: `true`
  * `stripRichTextTags`
    * Strips TMP rich-text tags from `Terminal.AddString` output.
    * Default: `true`
