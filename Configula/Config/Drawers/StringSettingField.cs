namespace Configula;

using ConfigurationManager;

using UnityEngine;

public static class StringSettingField {
  static readonly GUILayoutOption[] _textFieldOptions = [GUILayout.MinWidth(75f), GUILayout.ExpandWidth(true)];

  public static void DrawString(SettingEntryBase configEntry) {
    string configValue = (string) configEntry.Get() ?? string.Empty;

    string textValue = GUILayout.TextField(configValue, GUIResources.WordWrapTextField, _textFieldOptions);

    if (textValue != configValue) {
      configEntry.Set(textValue);
    }
  }
}
