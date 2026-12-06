namespace EggTimer;

using System;

using HarmonyLib;

using UnityEngine;
using UnityEngine.UI;

using static PluginConfig;

[HarmonyPatch(typeof(Menu))]
static class MenuPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(Menu.Start))]
  static void StartPostfix(Menu __instance) {
    if (IsModEnabled.Value) {
      SetupMenu(__instance);
    }
  }

  static void SetupMenu(Menu menu) {
    if (!menu || !menu.m_menuDialog) {
      return;
    }

    foreach (Transform child in menu.m_menuDialog) {
      if (child.name.StartsWith("darken", StringComparison.Ordinal) && child.TryGetComponent(out Image image)) {
        image.raycastTarget = false;
      }
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Menu.Show))]
  static void ShowPostfix(Menu __instance) {
    if (IsModEnabled.Value) {
      SetupMenu(__instance);
      TimerCardController.SetMenuOpen(true);
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Menu.Hide))]
  static void HidePostfix() {
    TimerCardController.SetMenuOpen(false);
  }
}

