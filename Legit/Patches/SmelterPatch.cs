namespace Legit;

using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(Smelter))]
static class SmelterPatch {
  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Smelter.OnAddOre))]
  static IEnumerable<CodeInstruction> OnAddOreTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(
                OpCodes.Ldfld,
                AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_cheated))))
        .ThrowIfInvalid("Could not patch Smelter.OnAddOre()! (m-cheated)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(CheatManager), nameof(CheatManager.SetCheatedDelegate))))
        .InstructionEnumeration();
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Smelter.QueueOre))]
  static void QueueOrePrefix(ref bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      cheated = false;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Smelter.Spawn))]
  static void SpawnPrefix(Smelter __instance) {
    if (!IsModEnabled.Value
        || (!PreventCheatPropagation.Value && !RemoveExistingItemCheatedFlag.Value)) {
      return;
    }

    ZDO zdo = __instance.m_nview.GetZDO();

    if (zdo.GetBool(ZDOVars.s_cheatedQueued, false)) {
      zdo.Set(ZDOVars.s_cheatedQueued, false);
    }
  }
}
