namespace Legit;

using HarmonyLib;

[HarmonyPatch(typeof(ItemDrop.ItemData))]
static class ItemDataPatch {
  [HarmonyPrefix]
  [HarmonyPatch(nameof(ItemDrop.ItemData.Save), [typeof(ZPackage)])]
  static void SavePrefix(ItemDrop.ItemData __instance) {
    CheatManager.RemoveCheatedFlag(__instance);
  }
}
