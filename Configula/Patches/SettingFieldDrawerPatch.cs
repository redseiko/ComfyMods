namespace Configula;

using ConfigurationManager;

using HarmonyLib;

[HarmonyPatch(typeof(SettingFieldDrawer))]
static class SettingFieldDrawerPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(SettingFieldDrawer.ClearCache))]
  static void ClearCachePostfix() {
    ConfigulaManager.ClearCaches();
  }
}
