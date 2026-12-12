namespace Legit;

using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(ItemDrop))]
static class ItemDropPatch {
  [HarmonyPrefix]
  [HarmonyPatch(nameof(ItemDrop.OnCreateNew), [typeof(ItemDrop), typeof(bool)])]
  static void OnCreateNewPrefix(ref bool cheated) {
    if (cheated
        && IsModEnabled.Value
        && (PreventItemCheatedFlag.Value || RemoveExistingItemCheatedFlag.Value)) {
      cheated = false;
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(ItemDrop.LoadFromZDO))]
  static void LoadFromZDOPostfix(ItemDrop.ItemData itemData) {
    CheatManager.RemoveCheatedFlag(itemData);
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(ItemDrop.AutoStackItems))]
  static IEnumerable<CodeInstruction> AutoStackItemsTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(
                OpCodes.Ldfld,
                AccessTools.Field(typeof(ItemDrop), nameof(ItemDrop.m_nview))),
            new CodeMatch(
                OpCodes.Callvirt,
                AccessTools.Method(typeof(ZNetView), nameof(ZNetView.Destroy))))
        .ThrowIfInvalid("Could not patch ItemDrop.AutoStackItems()! (destroy)")
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Dup),
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(ItemDropPatch), nameof(AutoStackItemsDelegate))))
        .InstructionEnumeration();
  }

  static void AutoStackItemsDelegate(ItemDrop absorbedDrop, ItemDrop targetDrop) {
    CheatManager.ResolveMergedStack(targetDrop.m_itemData, absorbedDrop.m_itemData);
  }
}
