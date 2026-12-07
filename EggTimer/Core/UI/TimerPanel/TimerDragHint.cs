namespace EggTimer;

using ComfyLib;

using TMPro;

using UnityEngine;

public sealed class TimerDragHint {
  public const float OuterOffset = 4f;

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

  public void SetStyle(int baseFontSize, PanelGrowDirection growDirection) {
    int hintFontSize = Mathf.Max(10, baseFontSize - 2);
    float height = hintFontSize + 4f;

    Label.SetFontSize(hintFontSize);

    if (growDirection == PanelGrowDirection.BottomUp) {
      Label.rectTransform
          .SetAnchorMin(Vector2.up)
          .SetAnchorMax(Vector2.one)
          .SetPivot(new(0.5f, 0f))
          .SetPosition(new(0f, OuterOffset))
          .SetSizeDelta(new(0f, height));
    } else {
      Label.rectTransform
          .SetAnchorMin(Vector2.zero)
          .SetAnchorMax(Vector2.right)
          .SetPivot(new(0.5f, 1f))
          .SetPosition(new(0f, -OuterOffset))
          .SetSizeDelta(new(0f, height));
    }
  }

  static TextMeshProUGUI CreateLabel(Transform parentTransform) {
    TextMeshProUGUI label = UIBuilder.CreateTMPLabel(parentTransform);

    label
        .SetName("DragHint")
        .SetAlignment(TextAlignmentOptions.Midline)
        .SetColor(TimerPalette.DragHintColor)
        .SetRaycastTarget(false)
        .SetText("Drag to move");

    label.gameObject.SetActive(false);

    return label;
  }
}
