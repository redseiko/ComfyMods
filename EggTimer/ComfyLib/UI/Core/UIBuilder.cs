namespace ComfyLib;

using TMPro;

using UnityEngine;

public static class UIBuilder {
  public static TextMeshProUGUI CreateTMPLabel(Transform parentTransform) {
    TextMeshProUGUI label =
        Object.Instantiate(UnifiedPopup.instance.bodyText, parentTransform, worldPositionStays: false);

    label
        .SetName("Label")
        .SetRichText(true)
        .SetEnableAutoSizing(false)
        .SetTextWrappingMode(TextWrappingModes.NoWrap)
        .SetOverflowMode(TextOverflowModes.Overflow)
        .SetColor(Color.white)
        .SetFontSize(16f)
        .SetText(string.Empty);

    return label;
  }

  public static TextMeshProUGUI CreateTMPHeaderLabel(Transform parentTransform) {
    TextMeshProUGUI label =
        Object.Instantiate(UnifiedPopup.instance.headerText, parentTransform, worldPositionStays: false);

    label
        .SetName("Label")
        .SetRichText(true)
        .SetEnableAutoSizing(false)
        .SetTextWrappingMode(TextWrappingModes.NoWrap)
        .SetOverflowMode(TextOverflowModes.Overflow)
        .SetFontSize(32f)
        .SetText(string.Empty);

    return label;
  }
}
