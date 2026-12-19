## Changelog

### 1.6.0

  * Removed header-comment line when resetting `external-input`.
  * Added copying of `//` comment lines from `external-input` to `external-output`.
  * Excluded `Processing command line:` from writing to `external-output`.
  * Added new config-option `[ExternalOutput] copyCommentsToOutput`.

### 1.5.0

  * Updated for the `v1.0.32` patch.
  * Migrated to SDK-style project.
  * Replaced `SyncedList` for command-input with new `CommandInputFile`.
  * Added new command-output logging using `CommandOutputLogger`.
  * Added new config-options for `[ExternalInput]` and new `[ExternalOutput]`.

### 1.4.0

  * Updated for the `v0.221.4` patch.
  * Added logic to log processed commands to a different file, instead of commenting out existing line in input file.
  * Added new config-option `[ExternalInput] commandLogFilename` for the new log file.
  * Updated mod icon.

### 1.3.0

  * Fixed for the `v0.220.3` patch.
  * Code clean-up and refactoring.

### 1.2.0
 
  * Updated for the `v0.218.21` patch.
  * Moved changelog into `CHANGELOG.md`.
  * Bumped up `LangVersion` to C# 12.

### 1.1.0

  * Moved to public ComfyMods repo.
  * Updated for `v0.217.28` PTB patch.
  * Updated project references from `unstripped_corlib` to `valheim_server_Data\Managed`.

### 1.0.0

  * Initial release.
