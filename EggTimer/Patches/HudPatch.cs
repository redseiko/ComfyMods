namespace EggTimer;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(Hud))]
static class HudPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(Hud.Awake))]
  static void AwakePostfix(Hud __instance) {
    if (IsModEnabled.Value) {
      TimerPanelController.CreatePanel(__instance);
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Hud.UpdateCrosshair))]
  static void UpdateCrosshairPostfix(Player player) {
    if (IsModEnabled.Value) {
      TimerPanelController.OnCrosshairUpdated(player);
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Hud.OnDestroy))]
  static void OnDestroyPrefix() {
    TimerPanelController.DestroyPanel();
  }
}
