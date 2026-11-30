namespace Legit;

using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(Inventory))]
static class InventoryPatch {
  [HarmonyPrefix]
  [HarmonyPatch(
      nameof(Inventory.AddItem),
      argumentTypes: [
        typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Vector2i),
        typeof(bool), typeof(bool), typeof(bool) ])]
  static void AddItemByNamePrefix(ref bool cheated) {
    if (cheated && IsModEnabled.Value && PreventItemCheatedFlag.Value) {
      cheated = false;
    }
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Inventory.AddItem), [typeof(ItemDrop.ItemData)])]
  static IEnumerable<CodeInstruction> AddItemTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldc_I4_1),
            new CodeMatch(
                OpCodes.Stfld,
                AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_cheated))))
        .ThrowIfInvalid("Could not patch Inventory.AddItem()! (m-cheated)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(CheatManager), nameof(CheatManager.SetCheatedDelegate))))
        .InstructionEnumeration();
  }
}
