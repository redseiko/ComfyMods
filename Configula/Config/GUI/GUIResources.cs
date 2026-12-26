namespace Configula;

using UnityEngine;

public static class GUIResources {
  static Texture2D _whiteTexture;

  public static Texture2D WhiteTexture {
    get {
      return _whiteTexture ??= GUIHelper.CreateColorTexture(1, 1, Color.white);
    }
  }

  static GUIStyle _wordWrapTextField;

  public static GUIStyle WordWrapTextField {
    get {
      return _wordWrapTextField ??=
          new GUIStyle(GUI.skin.textField) {
            wordWrap = true
          };
    }
  }

  static GUIStyle _tooltipBox;

  public static GUIStyle TooltipBox {
    get {
      return _tooltipBox ??=
          new GUIStyle(GUI.skin.box) {
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            normal = {
              background = GUIHelper.CreateColorTexture(1, 1, Color.black),
              textColor = Color.white,
            },
          };
    }
  }
}
