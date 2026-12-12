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
        typeof(int), typeof(int), typeof(float), typeof(Vector2i), typeof(bool), typeof(int), typeof(int), typeof(long),
        typeof(string), typeof(Dictionary<string, string>), typeof(int), typeof(bool), typeof(bool), typeof(bool) ])]
  static void AddItemByHashPrefix(ref bool cheated) {
    if (cheated && IsModEnabled.Value && RemoveExistingItemCheatedFlag.Value) {
      cheated = false;
    }
  }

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

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Inventory.AddItem), [typeof(ItemDrop.ItemData)])]
  static void AddItemDataPrefix(ItemDrop.ItemData item) {
    CheatManager.RemoveCheatedFlag(item);
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Inventory.AddItem), [typeof(ItemDrop.ItemData)])]
  static IEnumerable<CodeInstruction> AddItemTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Inventory), nameof(Inventory.FindFreeStackItem))))
        .ThrowIfInvalid("Could not patch Inventory.AddItem(ItemData)! (find-free-stack-item)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(InventoryPatch), nameof(FindFreeStackItemDelegate))))
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldc_I4_1),
            new CodeMatch(
                OpCodes.Stfld, AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_cheated))))
        .ThrowIfInvalid("Could not patch Inventory.AddItem(ItemData)! (m-cheated)")
        .InsertAndAdvance(new CodeInstruction(OpCodes.Dup))
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(InventoryPatch), nameof(SetStackCheatedFlagDelegate))))
        .InstructionEnumeration();
  }

  static bool SetStackCheatedFlagDelegate(ItemDrop.ItemData target, bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      return target.m_cheated;
    }

    return cheated;
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Inventory.AddItem), [typeof(ItemDrop.ItemData), typeof(Vector2i)])]
  static void AddItemDataPosPrefix(ItemDrop.ItemData item) {
    CheatManager.RemoveCheatedFlag(item);
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Inventory.AddItem), [typeof(ItemDrop.ItemData), typeof(Vector2i)])]
  static IEnumerable<CodeInstruction> AddItemPosTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Inventory), nameof(Inventory.FindFreeStackItem))))
        .ThrowIfInvalid("Could not patch Inventory.AddItem(ItemData, Vector2i)! (find-free-stack-item)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(InventoryPatch), nameof(FindFreeStackItemDelegate))))
        .InstructionEnumeration();
  }

  static ItemDrop.ItemData FindFreeStackItemDelegate(ItemDrop.ItemData target, ItemDrop.ItemData source) {
    if (target != null) {
      CheatManager.UpdateCheatedFlag(target, source);
    }

    return target;
  }

  [HarmonyPrefix]
  [HarmonyPatch(
      nameof(Inventory.AddItem),
      [typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int), typeof(bool)])]
  static void AddItemAtGridPrefix(ItemDrop.ItemData item) {
    CheatManager.RemoveCheatedFlag(item);
  }

  [HarmonyTranspiler]
  [HarmonyPatch(
      nameof(Inventory.AddItem),
      [typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int), typeof(bool)])]
  static IEnumerable<CodeInstruction> AddItemAtGridTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Dup),
            new CodeMatch(
                OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_stack))),
            new CodeMatch(OpCodes.Ldloc_S),
            new CodeMatch(OpCodes.Add),
            new CodeMatch(
                OpCodes.Stfld, AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_stack))))
        .ThrowIfInvalid("Could not patch Inventory.AddItem(ItemData, int, int, int, bool)! (add-to-stack)")
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Dup),
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(CheatManager), nameof(CheatManager.UpdateCheatedFlag))))
        .InstructionEnumeration();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Inventory.ItemCheated), [typeof(Piece.Requirement[]), typeof(int), typeof(bool)])]
  static void ItemCheatedRequirementsPostfix(ref bool __result) {
    if (__result && IsModEnabled.Value && PreventCheatPropagation.Value) {
      __result = false;
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Inventory.ItemCheated), [typeof(string), typeof(int), typeof(bool)])]
  static void ItemCheatedNamePostfix(ref bool __result) {
    if (__result && IsModEnabled.Value && PreventCheatPropagation.Value) {
      __result = false;
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Inventory.CheatedDamagingItemEquipped))]
  static void CheatedDamagingItemEquippedPostfix(Inventory __instance, ref bool __result) {
    if (!__result || !IsModEnabled.Value || !PreventCheatPropagation.Value) {
      return;
    }

    foreach (ItemDrop.ItemData equippedItem in __instance.GetEquippedItems()) {
      if (equippedItem.m_cheated && equippedItem.HasCheatedProperties()) {
        return;
      }
    }

    __result = false;
  }
}
