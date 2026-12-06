namespace EggTimer;

using TMPro;

public static class TimerTextFormatter {
  static readonly char[] _buffer = new char[32];

  public static void WriteValue(TMP_Text textComponent, in TimerRowInfo row) {
    int length = 0;

    switch (row.DisplayStyle) {
      case TimerDisplayStyle.Percentage:
        AppendInt(ref length, row.PercentInt);

        _buffer[length++] = '%';
        break;

      case TimerDisplayStyle.Countdown:
        AppendDuration(ref length, row.RemainingSeconds);
        break;

      case TimerDisplayStyle.CountdownAndPercentage:
        AppendDuration(ref length, row.RemainingSeconds);

        _buffer[length++] = ' ';
        _buffer[length++] = '(';

        AppendInt(ref length, row.PercentInt);

        _buffer[length++] = '%';
        _buffer[length++] = ')';
        break;
    }

    textComponent.SetCharArray(_buffer, 0, length);
  }

  static void AppendDuration(ref int length, int remainingSeconds) {
    int total = remainingSeconds < 0 ? 0 : remainingSeconds;
    int hours = total / 3600;
    int minutes = (total % 3600) / 60;
    int seconds = total % 60;

    if (hours > 0) {
      AppendInt(ref length, hours);

      _buffer[length++] = 'h';
      _buffer[length++] = ' ';

      AppendTwoDigits(ref length, minutes);

      _buffer[length++] = 'm';
      _buffer[length++] = ' ';

      AppendTwoDigits(ref length, seconds);

      _buffer[length++] = 's';
    } else if (minutes > 0) {
      AppendInt(ref length, minutes);

      _buffer[length++] = 'm';
      _buffer[length++] = ' ';

      AppendTwoDigits(ref length, seconds);

      _buffer[length++] = 's';
    } else {
      AppendInt(ref length, seconds);

      _buffer[length++] = 's';
    }
  }

  static void AppendTwoDigits(ref int length, int value) {
    _buffer[length++] = (char) ('0' + (value / 10));
    _buffer[length++] = (char) ('0' + (value % 10));
  }

  static void AppendInt(ref int length, int value) {
    if (value <= 0) {
      _buffer[length++] = '0';
      return;
    }

    if (value < 10) {
      _buffer[length++] = (char) ('0' + value);
      return;
    }

    if (value < 100) {
      AppendTwoDigits(ref length, value);
      return;
    }

    int start = length;

    while (value > 0) {
      _buffer[length++] = (char) ('0' + (value % 10));
      value /= 10;
    }

    for (int left = start, right = length - 1; left < right; left++, right--) {
      (_buffer[right], _buffer[left]) = (_buffer[left], _buffer[right]);
    }
  }
}
