namespace ExternalConsole;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public sealed class CommandInputFile {
  readonly FileInfo _fileInfo;
  readonly List<string> _lines = [];

  public CommandInputFile(string filePath) {
    _fileInfo = new FileInfo(filePath);

    Initialize();
  }

  void Initialize() {
    _fileInfo.Refresh();

    if (!_fileInfo.Exists) {
      CreateDefaultFile();
    }
  }

  public bool TryDequeueLines(out IReadOnlyList<string> lines) {
    _lines.Clear();
    lines = _lines;

    try {
      _fileInfo.Refresh();

      if (!_fileInfo.Exists) {
        CreateDefaultFile();
        return false;
      }

      if (_fileInfo.Length <= 0L) {
        return false;
      }

      ReadAndResetFile();
    } catch (Exception exception) {
      ExternalConsole.LogError($"Failed reading external input file '{_fileInfo.FullName}': {exception}");
    }

    return _lines.Count > 0;
  }

  void CreateDefaultFile() {
    _fileInfo.Directory?.Create();
    File.WriteAllBytes(_fileInfo.FullName, []);
  }

  void ReadAndResetFile() {
    using FileStream stream = new(_fileInfo.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
    ReadLines(stream);
    ResetFile(stream);
  }

  void ReadLines(FileStream stream) {
    using StreamReader reader = new(stream, Encoding.UTF8, true, 1024, true);
    string line;

    while ((line = reader.ReadLine()) != null) {
      if (TryParseLine(line, out string parsedLine)) {
        _lines.Add(parsedLine);
      }
    }
  }

  static bool TryParseLine(string line, out string parsedLine) {
    if (string.IsNullOrWhiteSpace(line)) {
      parsedLine = string.Empty;
      return false;
    }

    parsedLine = line.Trim();
    return true;
  }

  static void ResetFile(FileStream stream) {
    stream.SetLength(0L);
  }
}
