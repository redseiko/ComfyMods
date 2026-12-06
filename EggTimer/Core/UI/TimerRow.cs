namespace EggTimer;

using System;

using ComfyLib;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

public sealed class TimerRow {
  public const float BarHeight = 4f;
  public const float BarTopGap = 3f;

  public GameObject Container { get; private set; }
  public RectTransform RectTransform { get; private set; }

  public TextMeshProUGUI NameLabel { get; private set; }
  public TextMeshProUGUI ValueLabel { get; private set; }

  public GameObject BarBackground { get; private set; }
  public Image BarBackgroundImage { get; private set; }

  public RectTransform BarFillRectTransform { get; private set; }
  public Image BarFillImage { get; private set; }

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

    BarBackground = CreateBarBackground(RectTransform);
    BarBackgroundImage = BarBackground.GetComponent<Image>();

    GameObject barFill = CreateBarFill(BarBackground.transform);
    BarFillRectTransform = barFill.GetComponent<RectTransform>();
    BarFillImage = barFill.GetComponent<Image>();
  }

  public void ResetCache() {
    _hasRendered = false;
    _lastLabel = null;
  }

  public void SetStyle(int fontSize, bool showProgressBar, float horizontalInset, float topOffset) {
    float labelHeight = fontSize + 4f;
    float rowHeight = showProgressBar ? (labelHeight + BarTopGap + BarHeight) : labelHeight;

    RectTransform
        .SetPosition(new(0f, -topOffset))
        .SetSizeDelta(new(-(horizontalInset * 2f), rowHeight));

    NameLabel.SetFontSize(fontSize);
    NameLabel.rectTransform.SetSizeDelta(new(0f, labelHeight));

    ValueLabel.SetFontSize(fontSize);
    ValueLabel.rectTransform.SetSizeDelta(new(0f, labelHeight));

    if (BarBackground.activeSelf != showProgressBar) {
      BarBackground.SetActive(showProgressBar);
    }
  }

  public void Render(in TimerRowSample rowSample, Color barColor) {
    if (!_hasRendered || !string.Equals(rowSample.Label, _lastLabel, StringComparison.Ordinal)) {
      _lastLabel = rowSample.Label;
      NameLabel.SetText(rowSample.Label);
    }

    if (!_hasRendered
        || rowSample.DisplayStyle != _lastDisplayStyle
        || rowSample.RemainingSeconds != _lastRemainingSeconds
        || rowSample.PercentInt != _lastPercentInt) {
      _lastDisplayStyle = rowSample.DisplayStyle;
      _lastRemainingSeconds = rowSample.RemainingSeconds;
      _lastPercentInt = rowSample.PercentInt;
      TimerTextFormatter.WriteValue(ValueLabel, in rowSample);
    }

    _hasRendered = true;

    float clampedFill = Mathf.Clamp01(rowSample.NormalizedFill);
    BarFillRectTransform.SetAnchorMax(new(clampedFill, 1f));
    BarFillImage.SetColor(barColor);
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

  static GameObject CreateBarBackground(Transform parentTransform) {
    GameObject background = new("BarBackground", typeof(RectTransform));
    background.transform.SetParent(parentTransform, worldPositionStays: false);

    background.GetComponent<RectTransform>()
        .SetAnchorMin(Vector2.zero)
        .SetAnchorMax(Vector2.right)
        .SetPivot(new(0.5f, 0f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(0f, BarHeight));

    background.AddComponent<Image>()
        .SetColor(new(1f, 1f, 1f, 0.14f))
        .SetRaycastTarget(false);

    return background;
  }

  static GameObject CreateBarFill(Transform parentTransform) {
    GameObject fill = new("BarFill", typeof(RectTransform));
    fill.transform.SetParent(parentTransform, worldPositionStays: false);

    fill.GetComponent<RectTransform>()
        .SetAnchorMin(Vector2.zero)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0f, 0.5f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(Vector2.zero);

    fill.AddComponent<Image>()
        .SetColor(Color.white)
        .SetRaycastTarget(false);

    return fill;
  }
}
