namespace Legit;

using BepInEx.Configuration;

using ComfyLib;

public static class PluginConfig {
  public static ConfigFile CurrentConfig { get; private set; }
  public static ConfigEntry<bool> IsModEnabled { get; private set; }

  public static ConfigEntry<bool> PreventZDOCheatedFlag { get; private set; }
  public static ConfigEntry<bool> PreventItemCheatedFlag { get; private set; }
  public static ConfigEntry<bool> PreventCheatPropagation { get; private set; }

  public static void BindConfig(ConfigFile config) {
    CurrentConfig = config;

    IsModEnabled =
        config.BindInOrder(
            "_Global",
            "isModEnabled",
            true,
            "Globally enable or disable this mod.");

    PreventZDOCheatedFlag =
        config.BindInOrder(
            "Cheats",
            "preventZDOCheatedFlag",
            true,
            "Prevents CheatUtils.SetCheated() from setting ZDOVars.s_cheated on ZDOs.");

    PreventItemCheatedFlag =
        config.BindInOrder(
            "Cheats",
            "preventItemCheatedFlag",
            true,
            "Prevents newly created ItemDrop, CharacterDrop and Inventory items from being flagged as cheated.");

    PreventCheatPropagation =
        config.BindInOrder(
            "Cheats",
            "preventCheatPropagation",
            true,
            "Prevents cheated flags from propagating via stations, piece drops, default chests and stack merging.");
  }
}
