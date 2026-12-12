namespace Legit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(CheatUtils))]
static class CheatUtilsPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(CheatUtils.IsCheated), [typeof(ZDO)])]
  static void IsCheatedPostfix(ref bool __result) {
    if (__result && IsModEnabled.Value && PreventCheatPropagation.Value) {
      __result = false;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(CheatUtils.SetCheated), [typeof(ZDO)])]
  static bool SetCheatedPrefix() {
    if (IsModEnabled.Value && PreventZDOCheatedFlag.Value) {
      return false;
    }

    return true;
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(CheatUtils.SetCheated), [typeof(ZDO), typeof(bool)])]
  static void SetCheatedBoolPrefix(ref bool isCheated) {
    if (isCheated && IsModEnabled.Value && PreventZDOCheatedFlag.Value) {
      isCheated = false;
    }
  }
}
