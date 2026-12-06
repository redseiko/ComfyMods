namespace EggTimer;

using System;

using ComfyLib;

using TMPro;

using UnityEngine;

public sealed class TimerHeader {
  public GameObject Container { get; private set; }
  public RectTransform RectTransform { get; private set; }

  public TextMeshProUGUI TitleLabel { get; private set; }
  public TextMeshProUGUI StatusLabel { get; private set; }

  string _lastTitle;
  string _lastStatusText;

  public TimerHeader(Transform parentTransform) {
    Container = CreateContainer(parentTransform);
    RectTransform = Container.GetComponent<RectTransform>();

    TitleLabel = CreateLabel(RectTransform, "Title", TextAlignmentOptions.MidlineLeft, TimerPalette.TitleColor);
    StatusLabel = CreateLabel(RectTransform, "Status", TextAlignmentOptions.MidlineRight, Color.white);
  }

  public void ResetCache() {
    _lastTitle = null;
    _lastStatusText = null;
  }

  public float SetStyle(int fontSize, float horizontalPadding, float topOffset) {
    int statusFontSize = Mathf.Max(10, fontSize - 1);
    float height = fontSize + 6f;

    RectTransform
        .SetPosition(new(0f, -topOffset))
        .SetSizeDelta(new(-(horizontalPadding * 2f), height));

    TitleLabel.SetFontSize(fontSize);
    TitleLabel.rectTransform.SetSizeDelta(new(0f, height));

    StatusLabel.SetFontSize(statusFontSize);
    StatusLabel.rectTransform.SetSizeDelta(new(0f, height));

    return height;
  }

  public void Render(string title, string statusText, Color statusColor) {
    if (!string.Equals(title, _lastTitle, StringComparison.Ordinal)) {
      _lastTitle = title;
      TitleLabel.SetText(title);
    }

    StatusLabel.SetColor(statusColor);

    if (!string.Equals(statusText, _lastStatusText, StringComparison.Ordinal)) {
      _lastStatusText = statusText;
      StatusLabel.SetText(statusText);
    }
  }

  static GameObject CreateContainer(Transform parentTransform) {
    GameObject container = new("Header", typeof(RectTransform));
    container.transform.SetParent(parentTransform, worldPositionStays: false);

    container.GetComponent<RectTransform>()
        .SetAnchorMin(Vector2.up)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0.5f, 1f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(-20f, 20f));

    return container;
  }

  static TextMeshProUGUI CreateLabel(
      Transform parentTransform, string name, TextAlignmentOptions alignment, Color color) {
    TextMeshProUGUI label = UIBuilder.CreateTMPLabel(parentTransform);

    label
        .SetName(name)
        .SetAlignment(alignment)
        .SetColor(color)
        .SetRaycastTarget(false);

    label.rectTransform
        .SetAnchorMin(Vector2.up)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0.5f, 1f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(0f, 20f));

    return label;
  }
}
