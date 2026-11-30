namespace Atlas;

using System;

using HarmonyLib;

using UnityEngine;

[HarmonyPatch(typeof(Utils))]
static class UtilsPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(Utils.SmallPosition))]
  static void SmallPositionPostfix(Vector3 v, ref ValueTuple<bool, Vector2s> __result) {
    if (__result.Item1
        && (!((float) __result.Item2.x).Equals(v.x) || !((float) __result.Item2.y).Equals(v.z))) {
      __result = new ValueTuple<bool, Vector2s>(false, Vector2s.zero);
    }
  }
}

