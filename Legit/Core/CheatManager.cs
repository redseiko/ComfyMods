namespace Legit;

using static PluginConfig;

public static class CheatManager {
  public static bool SetCheatedDelegate(bool cheated) {
    if (cheated && IsModEnabled.Value && PreventCheatPropagation.Value) {
      return false;
    }

    return cheated;
  }
}
