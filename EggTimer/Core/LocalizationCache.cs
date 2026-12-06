namespace EggTimer;

using System;
using System.Collections.Generic;

public static class LocalizationCache {
  static readonly Dictionary<string, string> _localizedByToken = new(StringComparer.Ordinal);

  public static string Localize(string rawText, string fallback) {
    if (string.IsNullOrEmpty(rawText)) {
      return fallback;
    }

    if (Localization.m_instance == null) {
      return rawText;
    }

    if (_localizedByToken.TryGetValue(rawText, out string cached)) {
      return cached;
    }

    string localized = Localization.m_instance.Localize(rawText);
    _localizedByToken[rawText] = localized;

    return localized;
  }

  public static string GetItemName(ItemDrop itemDrop, string fallback) {
    string rawName = itemDrop ? itemDrop.m_itemData?.m_shared?.m_name : null;
    return Localize(rawName, fallback);
  }
}
