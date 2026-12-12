namespace Legit;

using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(Fermenter))]
static class FermenterPatch {
  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Fermenter.AddItem))]
  static IEnumerable<CodeInstruction> AddItemTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(
                OpCodes.Ldfld,
                AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_cheated))))
        .ThrowIfInvalid("Could not patch Fermenter.AddItem()! (m-cheated)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(CheatManager), nameof(CheatManager.SetCheatedDelegate))))
        .InstructionEnumeration();
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Fermenter.RPC_AddItem))]
  static void RPC_AddItemPrefix(ref bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      cheated = false;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Fermenter.DelayedTap))]
  static void DelayedTapPrefix(Fermenter __instance) {
    if (__instance.m_delayedTapItemCheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      __instance.m_delayedTapItemCheated = false;
    }
  }
}
