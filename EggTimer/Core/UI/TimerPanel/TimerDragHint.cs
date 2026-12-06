namespace EggTimer;

using ComfyLib;

using TMPro;

using UnityEngine;

public sealed class TimerDragHint {
  public TextMeshProUGUI Label { get; private set; }
  public bool IsVisible { get; private set; }

  public TimerDragHint(Transform parentTransform) {
    Label = CreateLabel(parentTransform);
  }

  public void SetVisible(bool visible) {
    IsVisible = visible;

    if (Label.gameObject.activeSelf != visible) {
      Label.gameObject.SetActive(visible);
    }
  }

  public float SetStyle(int baseFontSize, float horizontalPadding, float topOffset) {
    int hintFontSize = Mathf.Max(10, baseFontSize - 2);
    float height = hintFontSize + 4f;

    Label.SetFontSize(hintFontSize);
    Label.rectTransform
        .SetPosition(new(0f, -topOffset))
        .SetSizeDelta(new(-(horizontalPadding * 2f), height));

    return height;
  }

  static TextMeshProUGUI CreateLabel(Transform parentTransform) {
    TextMeshProUGUI label = UIBuilder.CreateTMPLabel(parentTransform);

    label
        .SetName("DragHint")
        .SetAlignment(TextAlignmentOptions.Midline)
        .SetColor(TimerPalette.DragHintColor)
        .SetRaycastTarget(false)
        .SetText("Drag to move");

    label.rectTransform
        .SetAnchorMin(Vector2.up)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0.5f, 1f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(-20f, 16f));

    label.gameObject.SetActive(false);

    return label;
  }
}
