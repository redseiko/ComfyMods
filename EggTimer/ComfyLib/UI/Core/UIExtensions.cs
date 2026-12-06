namespace ComfyLib;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

public static class CanvasGroupExtensions {
  public static CanvasGroup SetAlpha(this CanvasGroup canvasGroup, float alpha) {
    canvasGroup.alpha = alpha;
    return canvasGroup;
  }

  public static CanvasGroup SetBlocksRaycasts(this CanvasGroup canvasGroup, bool blocksRaycasts) {
    canvasGroup.blocksRaycasts = blocksRaycasts;
    return canvasGroup;
  }
}

public static class ColorExtensions {
  public static Color SetAlpha(this Color color, float alpha) {
    color.a = alpha;
    return color;
  }
}

public static class GraphicExtensions {
  public static T SetRaycastTarget<T>(this T graphic, bool raycastTarget) where T : Graphic {
    graphic.raycastTarget = raycastTarget;
    return graphic;
  }
}

public static class ImageExtensions {
  public static Image SetColor(this Image image, Color color) {
    image.color = color;
    return image;
  }

  public static Image SetFillAmount(this Image image, float amount) {
    image.fillAmount = amount;
    return image;
  }

  public static Image SetFillCenter(this Image image, bool fillCenter) {
    image.fillCenter = fillCenter;
    return image;
  }

  public static Image SetFillMethod(this Image image, Image.FillMethod fillMethod) {
    image.fillMethod = fillMethod;
    return image;
  }

  public static Image SetFillOrigin(this Image image, Image.OriginHorizontal origin) {
    image.fillOrigin = (int) origin;
    return image;
  }

  public static Image SetFillOrigin(this Image image, Image.OriginVertical origin) {
    image.fillOrigin = (int) origin;
    return image;
  }

  public static Image SetMaskable(this Image image, bool maskable) {
    image.maskable = maskable;
    return image;
  }

  public static Image SetMaterial(this Image image, Material material) {
    image.material = material;
    return image;
  }

  public static Image SetPixelsPerUnitMultiplier(this Image image, float pixelsPerUnitMultiplier) {
    image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
    return image;
  }

  public static Image SetPreserveAspect(this Image image, bool preserveAspect) {
    image.preserveAspect = preserveAspect;
    return image;
  }

  public static Image SetSprite(this Image image, Sprite sprite) {
    image.sprite = sprite;
    return image;
  }

  public static Image SetType(this Image image, Image.Type type) {
    image.type = type;
    return image;
  }
}

public static class RectTransformExtensions {
  public static RectTransform OffsetPosition(this RectTransform rectTransform, Vector2 offset) {
    rectTransform.anchoredPosition += offset;
    return rectTransform;
  }

  public static RectTransform OffsetSizeDelta(this RectTransform rectTransform, Vector2 offset) {
    rectTransform.sizeDelta += offset;
    return rectTransform;
  }

  public static RectTransform SetAnchorMin(this RectTransform rectTransform, Vector2 anchorMin) {
    rectTransform.anchorMin = anchorMin;
    return rectTransform;
  }

  public static RectTransform SetAnchorMax(this RectTransform rectTransform, Vector2 anchorMax) {
    rectTransform.anchorMax = anchorMax;
    return rectTransform;
  }

  public static RectTransform SetPivot(this RectTransform rectTransform, Vector2 pivot) {
    rectTransform.pivot = pivot;
    return rectTransform;
  }

  public static RectTransform SetPosition(this RectTransform rectTransform, Vector2 position) {
    rectTransform.anchoredPosition = position;
    return rectTransform;
  }

  public static RectTransform SetSizeDelta(this RectTransform rectTransform, Vector2 sizeDelta) {
    rectTransform.sizeDelta = sizeDelta;
    return rectTransform;
  }
}

public static class TextMeshProExtensions {
  public static T SetAlignment<T>(this T tmpText, TextAlignmentOptions alignment) where T : TMP_Text {
    tmpText.alignment = alignment;
    return tmpText;
  }

  public static T SetColor<T>(this T tmpText, Color color) where T : TMP_Text {
    tmpText.color = color;
    return tmpText;
  }

  public static T SetEnableAutoSizing<T>(this T tmpText, bool enableAutoSizing) where T : TMP_Text {
    tmpText.enableAutoSizing = enableAutoSizing;
    return tmpText;
  }

  public static T SetFont<T>(this T tmpText, TMP_FontAsset font) where T : TMP_Text {
    tmpText.font = font;
    return tmpText;
  }

  public static T SetFontSize<T>(this T tmpText, float fontSize) where T : TMP_Text {
    tmpText.fontSize = fontSize;
    return tmpText;
  }

  public static T SetFontMaterial<T>(this T tmpText, Material fontMaterial) where T : TMP_Text {
    tmpText.fontMaterial = fontMaterial;
    return tmpText;
  }

  public static T SetMargin<T>(this T tmpText, Vector4 margin) where T : TMP_Text {
    tmpText.margin = margin;
    return tmpText;
  }

  public static T SetOverflowMode<T>(this T tmpText, TextOverflowModes overflowMode) where T : TMP_Text {
    tmpText.overflowMode = overflowMode;
    return tmpText;
  }

  public static T SetRichText<T>(this T tmpText, bool richText) where T : TMP_Text {
    tmpText.richText = richText;
    return tmpText;
  }

  public static T SetTextWrappingMode<T>(this T tmpText, TextWrappingModes textWrappingMode) where T : TMP_Text {
    tmpText.textWrappingMode = textWrappingMode;
    return tmpText;
  }
}
