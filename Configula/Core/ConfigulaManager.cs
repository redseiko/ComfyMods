namespace Configula;

using System;
using System.Collections.Generic;

using ConfigurationManager;

using UnityEngine;

using static PluginConfig;

public static class ConfigulaManager {
  public static void BindSettingDrawHandlers() {
    Dictionary<Type, Action<SettingEntryBase>> settingDrawHandlers = SettingFieldDrawer.SettingDrawHandlers;

    settingDrawHandlers[typeof(Color)] = ColorSettingField.DrawColor;
    settingDrawHandlers[typeof(float)] = FloatSettingField.DrawFloat;
    settingDrawHandlers[typeof(Quaternion)] = QuaternionSettingField.DrawQuaternion;
    settingDrawHandlers[typeof(string)] = StringSettingField.DrawString;
    settingDrawHandlers[typeof(Vector2)] = Vector2SettingField.DrawVector2;
    settingDrawHandlers[typeof(Vector3)] = Vector3SettingField.DrawVector3;
    settingDrawHandlers[typeof(Vector4)] = Vector4SettingField.DrawVector4;
  }

  public static void ClearCaches() {
    ColorSettingField.ClearCache();
    FloatSettingField.ClearCache();
    QuaternionSettingField.ClearCache();
    Vector2SettingField.ClearCache();
    Vector3SettingField.ClearCache();
    Vector4SettingField.ClearCache();
  }

  static readonly GUIContent _tooltipContent = new();

  public static void DrawTooltip(Rect area) {
    string tooltip = GUI.tooltip;

    if (string.IsNullOrEmpty(tooltip)) {
      return;
    }

    _tooltipContent.text = tooltip;

    GUIStyle tooltipStyle = GUIResources.TooltipBox;
    float tooltipWidth = Mathf.Min(AlternateTooltipWidth.Value, area.width);
    float tooltipHeight = tooltipStyle.CalcHeight(_tooltipContent, tooltipWidth) + 10f;
    Vector2 mousePosition = Event.current.mousePosition;

    float x =
        mousePosition.x + tooltipWidth > area.width
            ? area.width - tooltipWidth
            : mousePosition.x;
    float y =
        mousePosition.y + 25f + tooltipHeight > area.height
            ? mousePosition.y - tooltipHeight
            : mousePosition.y + 25f;

    Rect boxRect = new(x, y, tooltipWidth, tooltipHeight);

    GUI.Box(boxRect, _tooltipContent, tooltipStyle);
  }
}
