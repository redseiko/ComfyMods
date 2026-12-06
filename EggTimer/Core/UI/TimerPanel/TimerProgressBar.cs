namespace EggTimer;

using ComfyLib;

using UnityEngine;
using UnityEngine.UI;

public sealed class TimerProgressBar {
  public const float BarHeight = 4f;
  public const float BarTopGap = 3f;

  public GameObject Background { get; private set; }
  public Image BackgroundImage { get; private set; }

  public RectTransform FillRectTransform { get; private set; }
  public Image FillImage { get; private set; }

  public TimerProgressBar(Transform parentTransform) {
    Background = CreateBackground(parentTransform);
    BackgroundImage = Background.GetComponent<Image>();

    GameObject fill = CreateFill(Background.transform);
    FillRectTransform = fill.GetComponent<RectTransform>();
    FillImage = fill.GetComponent<Image>();
  }

  public void SetVisible(bool visible) {
    if (Background.activeSelf != visible) {
      Background.SetActive(visible);
    }
  }

  public void SetProgress(float normalizedFill, Color color) {
    float clampedFill = Mathf.Clamp01(normalizedFill);
    FillRectTransform.SetAnchorMax(new(clampedFill, 1f));
    FillImage.SetColor(color);
  }

  static GameObject CreateBackground(Transform parentTransform) {
    GameObject background = new("BarBackground", typeof(RectTransform));
    background.transform.SetParent(parentTransform, worldPositionStays: false);

    background.GetComponent<RectTransform>()
        .SetAnchorMin(Vector2.zero)
        .SetAnchorMax(Vector2.right)
        .SetPivot(new(0.5f, 0f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(0f, BarHeight));

    background.AddComponent<Image>()
        .SetColor(TimerPalette.BarTrackColor)
        .SetRaycastTarget(false);

    return background;
  }

  static GameObject CreateFill(Transform parentTransform) {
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
