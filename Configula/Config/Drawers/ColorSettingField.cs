namespace Configula;

using System.Collections.Generic;

using ConfigurationManager;

using UnityEngine;

public sealed class ColorSettingField {
  static readonly GUILayoutOption[] _colorLabelOptions = [GUILayout.ExpandWidth(true)];
  static readonly GUILayoutOption[] _sliderButtonOptions = [GUILayout.MinWidth(45f), GUILayout.ExpandWidth(false)];

  public readonly ColorFloatInputField RedInput = new("R");
  public readonly ColorFloatInputField GreenInput = new("G");
  public readonly ColorFloatInputField BlueInput = new("B");
  public readonly ColorFloatInputField AlphaInput = new("A");
  public readonly HexColorInputField HexInput = new();

  Color _value;
  bool _showSliders = false;

  public void SetValue(Color value) {
    SetRGBAInputs(value);
    SetHexInput(value);
  }

  void SetHexInput(Color value) {
    _value = value;
    HexInput.SetValue(value);
  }

  void SetRGBAInputs(Color value) {
    _value = value;

    RedInput.SetValue(value.r);
    GreenInput.SetValue(value.g);
    BlueInput.SetValue(value.b);
    AlphaInput.SetValue(value.a);
  }

  public Color GetValue() {
    return new(RedInput.CurrentValue, GreenInput.CurrentValue, BlueInput.CurrentValue, AlphaInput.CurrentValue);
  }

  public void DrawField() {
    GUILayout.BeginVertical();
    GUILayout.BeginHorizontal();

    HexInput.DrawField();

    GUILayout.Space(3f);
    GUIHelper.BeginColor(_value);
    GUILayout.Label(string.Empty, _colorLabelOptions);

    if (Event.current.type == EventType.Repaint) {
      GUI.DrawTexture(GUILayoutUtility.GetLastRect(), GUIResources.WhiteTexture);
    }

    GUIHelper.EndColor();
    GUILayout.Space(3f);

    if (GUILayout.Button(_showSliders ? "\u2207" : "\u2261", _sliderButtonOptions)) {
      _showSliders = !_showSliders;
    }

    GUILayout.EndHorizontal();

    if (_showSliders) {
      GUILayout.Space(4f);
      GUILayout.BeginHorizontal(GUI.skin.box);

      RedInput.DrawField();
      GUILayout.Space(3f);
      GreenInput.DrawField();
      GUILayout.Space(3f);
      BlueInput.DrawField();
      GUILayout.Space(3f);
      AlphaInput.DrawField();

      GUILayout.EndHorizontal();
    }

    GUILayout.EndVertical();
  }

  static readonly Dictionary<SettingEntryBase, ColorSettingField> _colorSettingFieldCache = [];

  public static void ClearCache() {
    _colorSettingFieldCache.Clear();
  }

  public static void DrawColor(SettingEntryBase configEntry) {
    Color configValue = (Color) configEntry.Get();

    if (!_colorSettingFieldCache.TryGetValue(configEntry, out ColorSettingField colorField)) {
      colorField = new();
      colorField.SetValue(configValue);

      _colorSettingFieldCache[configEntry] = colorField;
    } else if (GUIFocus.HasChanged() || GUIHelper.IsEnterPressed() || !colorField._value.Equals(configValue)) {
      colorField.SetValue(configValue);
    }

    colorField.DrawField();

    Color rgbaValue = colorField.GetValue();

    if (!rgbaValue.Equals(colorField._value)) {
      configEntry.Set(rgbaValue);
      colorField.SetHexInput(rgbaValue);
      return;
    }

    Color hexValue = colorField.HexInput.CurrentValue;

    if (!hexValue.Equals(colorField._value)) {
      configEntry.Set(hexValue);
      colorField.SetRGBAInputs(hexValue);
    }
  }
}
