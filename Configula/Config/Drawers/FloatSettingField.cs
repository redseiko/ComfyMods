namespace Configula;

using System.Collections.Generic;

using ConfigurationManager;

public sealed class FloatSettingField {
  public readonly FloatInputField ValueInput = new(string.Empty);

  public void SetValue(float value) {
    ValueInput.SetValue(value);
  }

  public float GetValue() {
    return ValueInput.CurrentValue;
  }

  public void DrawField() {
    ValueInput.DrawField();
  }

  static readonly Dictionary<SettingEntryBase, FloatSettingField> _floatSettingFieldCache = [];

  public static void ClearCache() {
    _floatSettingFieldCache.Clear();
  }

  public static void DrawFloat(SettingEntryBase configEntry) {
    float configValue = (float) configEntry.Get();

    if (!_floatSettingFieldCache.TryGetValue(configEntry, out FloatSettingField floatField)) {
      floatField = new();
      floatField.SetValue(configValue);

      _floatSettingFieldCache[configEntry] = floatField;
    } else if (GUIFocus.HasChanged() || GUIHelper.IsEnterPressed() || !floatField.GetValue().Equals(configValue)) {
      floatField.SetValue(configValue);
    }

    floatField.DrawField();
    float value = floatField.GetValue();

    if (!value.Equals(configValue)) {
      configEntry.Set(value);
    }
  }
}
