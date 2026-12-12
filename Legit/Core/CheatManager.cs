namespace Legit;

using static PluginConfig;

public static class CheatManager {
  public static void RemoveCheatedFlag(ItemDrop.ItemData itemData) {
    if (itemData.m_cheated
        && IsModEnabled.Value
        && RemoveExistingItemCheatedFlag.Value
        && !itemData.HasCheatedProperties()) {
      itemData.m_cheated = false;
    }
  }

  public static void ResolveMergedStack(ItemDrop.ItemData target, ItemDrop.ItemData source) {
    if ((!target.m_cheated && !source.m_cheated) || !IsModEnabled.Value) {
      return;
    }

    if (RemoveExistingItemCheatedFlag.Value
        || (PreventCheatPropagation.Value && target.m_cheated != source.m_cheated)) {
      target.m_cheated = target.HasCheatedProperties() || source.HasCheatedProperties();
    }
  }

  public static bool SetCheatedDelegate(bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      return false;
    }

    return cheated;
  }
}
