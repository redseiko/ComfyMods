namespace ExternalConsole;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public sealed class CommandInputFile {
  readonly FileInfo _fileInfo;
  readonly byte[] _headerBytes;
  readonly List<string> _commands = [];

  DateTime _lastWriteTimeUtc = DateTime.MinValue;
  long _lastFileLength = -1L;

  public CommandInputFile(string filePath, string headerComment) {
    _fileInfo = new FileInfo(filePath);
    _headerBytes = Encoding.UTF8.GetBytes($"// {headerComment}{Environment.NewLine}");

    Initialize();
  }

  void Initialize() {
    _fileInfo.Refresh();

    if (!_fileInfo.Exists) {
      CreateDefaultFile();
      UpdateFileState();
    }
  }

  public bool TryDequeueCommands(out IReadOnlyList<string> commands) {
    _commands.Clear();
    commands = _commands;

    try {
      _fileInfo.Refresh();

      if (!_fileInfo.Exists) {
        CreateDefaultFile();
        UpdateFileState();
        return false;
      }

      if (!HasFileChanged()) {
        return false;
      }

      ReadAndResetFile();
      UpdateFileState();
    } catch (Exception exception) {
      ExternalConsole.LogError($"Failed reading external input file '{_fileInfo.FullName}': {exception}");
    }

    return _commands.Count > 0;
  }

  bool HasFileChanged() {
    return _fileInfo.LastWriteTimeUtc != _lastWriteTimeUtc || _fileInfo.Length != _lastFileLength;
  }

  void UpdateFileState() {
    _fileInfo.Refresh();
    _lastWriteTimeUtc = _fileInfo.LastWriteTimeUtc;
    _lastFileLength = _fileInfo.Length;
  }

  void CreateDefaultFile() {
    _fileInfo.Directory?.Create();
    File.WriteAllBytes(_fileInfo.FullName, _headerBytes);
  }

  void ReadAndResetFile() {
    using (FileStream stream = new(_fileInfo.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.Read)) {
      ReadCommands(stream);

      if (_commands.Count > 0) {
        ResetFile(stream);
      }
    }
  }

  void ReadCommands(FileStream stream) {
    using (
        StreamReader reader =
            new(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true)) {
      string line;

      while ((line = reader.ReadLine()) != null) {
        if (TryParseCommand(line, out string command)) {
          _commands.Add(command);
        }
      }
    }
  }

  static bool TryParseCommand(string line, out string command) {
    ReadOnlySpan<char> trimmed = line.AsSpan().Trim();

    if (trimmed.IsEmpty || trimmed.StartsWith("//".AsSpan())) {
      command = string.Empty;
      return false;
    }

    command = trimmed.ToString();
    return true;
  }

  void ResetFile(FileStream stream) {
    stream.Seek(0L, SeekOrigin.Begin);
    stream.Write(_headerBytes, 0, _headerBytes.Length);
    stream.SetLength(_headerBytes.Length);
  }
}
