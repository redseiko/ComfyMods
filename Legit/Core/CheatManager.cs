namespace Legit;

using static PluginConfig;

public static class CheatManager {
  public static void RemoveCheatedFlag(ItemDrop.ItemData itemData) {
    if (itemData.m_cheated
        && IsModEnabled.Value
        && RemoveExistingItemCheatedFlag.Value
        && itemData.m_shared != null
        && !itemData.HasCheatedProperties()) {
      itemData.m_cheated = false;
    }
  }

  public static void UpdateCheatedFlag(ItemDrop.ItemData target, ItemDrop.ItemData source) {
    if ((!target.m_cheated && !source.m_cheated) || !IsModEnabled.Value) {
      return;
    }

    if (RemoveExistingItemCheatedFlag.Value
        || (PreventCheatPropagation.Value && target.m_cheated != source.m_cheated)) {
      target.m_cheated = target.HasCheatedProperties() || source.HasCheatedProperties();
    }
  }

  public static bool SetCheatedFlagDelegate(bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      return false;
    }

    return cheated;
  }
}
