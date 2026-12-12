namespace Legit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(CharacterDrop))]
static class CharacterDropPatch {
  [HarmonyPrefix]
  [HarmonyPatch(nameof(CharacterDrop.DropItems))]
  static void DropItemsPrefix(ref bool cheated) {
    if (cheated
        && IsModEnabled.Value
        && (PreventItemCheatedFlag.Value || RemoveExistingItemCheatedFlag.Value)) {
      cheated = false;
    }
  }
}
