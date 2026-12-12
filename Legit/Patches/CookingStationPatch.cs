namespace Legit;

using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(CookingStation))]
static class CookingStationPatch {
  [HarmonyTranspiler]
  [HarmonyPatch(nameof(CookingStation.CookItem))]
  static IEnumerable<CodeInstruction> CookItemTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(
                OpCodes.Ldfld,
                AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_cheated))))
        .ThrowIfInvalid("Could not patch CookingStation.CookItem()! (m-cheated)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(CheatManager), nameof(CheatManager.SetCheatedDelegate))))
        .InstructionEnumeration();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(CookingStation.GetSlot))]
  static void GetSlotPostfix(ref bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      cheated = false;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(CookingStation.SetSlot))]
  static void SetSlotPrefix(ref bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      cheated = false;
    }
  }
}
