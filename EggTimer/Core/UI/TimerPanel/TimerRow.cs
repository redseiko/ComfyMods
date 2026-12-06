namespace EggTimer;

using System;

using ComfyLib;

using TMPro;

using UnityEngine;

public sealed class TimerRow {
  public GameObject Container { get; private set; }
  public RectTransform RectTransform { get; private set; }

  public TextMeshProUGUI NameLabel { get; private set; }
  public TextMeshProUGUI ValueLabel { get; private set; }
  public TimerProgressBar ProgressBar { get; private set; }

  bool _hasRendered;
  string _lastLabel;
  TimerDisplayStyle _lastDisplayStyle;
  int _lastRemainingSeconds;
  int _lastPercentInt;

  public TimerRow(Transform parentTransform, int index) {
    Container = CreateContainer(parentTransform, index);
    RectTransform = Container.GetComponent<RectTransform>();

    NameLabel = CreateLabel(RectTransform, "Name", TextAlignmentOptions.MidlineLeft);
    ValueLabel = CreateLabel(RectTransform, "Value", TextAlignmentOptions.MidlineRight);
    ProgressBar = new TimerProgressBar(RectTransform);
  }

  public void SetVisible(bool visible) {
    if (Container.activeSelf != visible) {
      Container.SetActive(visible);
    }
  }

  public void ResetCache() {
    _hasRendered = false;
    _lastLabel = null;
  }

  public float SetStyle(int fontSize, bool showProgressBar, float horizontalPadding, float topOffset) {
    float labelHeight = fontSize + 4f;
    float rowHeight =
        showProgressBar
            ? (labelHeight + TimerProgressBar.BarTopGap + TimerProgressBar.BarHeight)
            : labelHeight;

    RectTransform
        .SetPosition(new(0f, -topOffset))
        .SetSizeDelta(new(-(horizontalPadding * 2f), rowHeight));

    NameLabel.SetFontSize(fontSize);
    NameLabel.rectTransform.SetSizeDelta(new(0f, labelHeight));

    ValueLabel.SetFontSize(fontSize);
    ValueLabel.rectTransform.SetSizeDelta(new(0f, labelHeight));

    ProgressBar.SetVisible(showProgressBar);
    return rowHeight;
  }

  public void Render(in TimerRowInfo rowInfo, Color barColor) {
    if (!_hasRendered || !string.Equals(rowInfo.Label, _lastLabel, StringComparison.Ordinal)) {
      _lastLabel = rowInfo.Label;
      NameLabel.SetText(rowInfo.Label);
    }

    if (!_hasRendered
        || rowInfo.DisplayStyle != _lastDisplayStyle
        || rowInfo.RemainingSeconds != _lastRemainingSeconds
        || rowInfo.PercentInt != _lastPercentInt) {
      _lastDisplayStyle = rowInfo.DisplayStyle;
      _lastRemainingSeconds = rowInfo.RemainingSeconds;
      _lastPercentInt = rowInfo.PercentInt;
      TimerTextFormatter.WriteValue(ValueLabel, in rowInfo);
    }

    _hasRendered = true;
    ProgressBar.SetProgress(rowInfo.NormalizedFill, barColor);
  }

  static GameObject CreateContainer(Transform parentTransform, int index) {
    GameObject container = new($"TimerRow.{index}", typeof(RectTransform));
    container.transform.SetParent(parentTransform, worldPositionStays: false);

    container.GetComponent<RectTransform>()
        .SetAnchorMin(Vector2.up)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0.5f, 1f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(-20f, 24f));

    return container;
  }

  static TextMeshProUGUI CreateLabel(
      Transform parentTransform, string name, TextAlignmentOptions alignment) {
    TextMeshProUGUI label = UIBuilder.CreateTMPLabel(parentTransform);

    label
        .SetName(name)
        .SetAlignment(alignment)
        .SetRaycastTarget(false);

    label.rectTransform
        .SetAnchorMin(Vector2.up)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0.5f, 1f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(0f, 18f));

    return label;
  }
}
