namespace Legit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(ItemDrop))]
static class ItemDropPatch {
  [HarmonyPrefix]
  [HarmonyPatch(nameof(ItemDrop.OnCreateNew), [typeof(ItemDrop), typeof(bool)])]
  static void OnCreateNewPrefix(ref bool cheated) {
    if (cheated && IsModEnabled.Value && PreventItemCheatedFlag.Value) {
      cheated = false;
    }
  }
}
