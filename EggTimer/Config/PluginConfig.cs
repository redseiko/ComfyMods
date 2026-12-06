namespace EggTimer;

using BepInEx.Configuration;

using ComfyLib;

using UnityEngine;

public static class PluginConfig {
  public static ConfigEntry<bool> IsModEnabled { get; private set; }

  public static ConfigEntry<Vector2> TimerCardPosition { get; private set; }
  public static ConfigEntry<float> TimerCardWidth { get; private set; }
  public static ConfigEntry<int> TimerCardFontSize { get; private set; }
  public static ConfigEntry<Color> TimerCardBackgroundColor { get; private set; }
  public static ConfigEntry<bool> ShowProgressBar { get; private set; }
  public static ConfigEntry<bool> ShowPausedTimers { get; private set; }

  public static ConfigEntry<Color> ActiveStartColor { get; private set; }
  public static ConfigEntry<Color> ActiveEndColor { get; private set; }
  public static ConfigEntry<Color> DangerColor { get; private set; }
  public static ConfigEntry<Color> PausedColor { get; private set; }

  public static ConfigEntry<TimerDisplayStyle> PlantTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> FermenterTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> EggGrowTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> CookingStationTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> BeehiveTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> SapCollectorTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> SmelterTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> TameableTimerStyle { get; private set; }
  public static ConfigEntry<TimerDisplayStyle> GrowupTimerStyle { get; private set; }

  public static void BindConfig(ConfigFile config) {
    IsModEnabled =
        config.BindInOrder(
            "_Global",
            "isModEnabled",
            true,
            "Globally enable or disable this mod.");

    IsModEnabled.OnSettingChanged(TimerCardController.ToggleTimerCardPanel);

    BindPanelConfig(config);
    BindColorConfig(config);
    BindTimersConfig(config);
  }

  static void BindPanelConfig(ConfigFile config) {
    TimerCardPosition =
        config.BindInOrder(
            "Panel",
            "timerCardPosition",
            new Vector2(0f, -72f),
            "TimerCardPanel position offset from screen center.");

    TimerCardPosition.OnSettingChanged(TimerCardController.SetPanelPosition);

    TimerCardWidth =
        config.BindInOrder(
            "Panel",
            "timerCardWidth",
            250f,
            "TimerCardPanel width in pixels.",
            new AcceptableValueRange<float>(160f, 450f));

    TimerCardWidth.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    TimerCardFontSize =
        config.BindInOrder(
            "Panel",
            "timerCardFontSize",
            14,
            "TimerCardPanel font size.",
            new AcceptableValueRange<int>(10, 28));

    TimerCardFontSize.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    TimerCardBackgroundColor =
        config.BindInOrder(
            "Panel",
            "timerCardBackgroundColor",
            new Color(0f, 0f, 0f, 0.75f),
            "TimerCardPanel background color.");

    TimerCardBackgroundColor.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    ShowProgressBar =
        config.BindInOrder(
            "Panel",
            "showProgressBar",
            true,
            "Show the horizontal progress bar on timer rows.");

    ShowProgressBar.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    ShowPausedTimers =
        config.BindInOrder(
            "Panel",
            "showPausedTimers",
            true,
            "Show TimerCardPanel in paused state when active items are blocked by environment.");

    ShowPausedTimers.OnSettingChanged(TimerCardController.OnTimerConfigChanged);
  }

  static void BindColorConfig(ConfigFile config) {
    ActiveStartColor = BindColor(
        config,
        "activeStartColor",
        new Color(1f, 0.655f, 0.149f, 1f),
        "Progress color at 0% completion.");

    ActiveEndColor = BindColor(
        config,
        "activeEndColor",
        new Color(0.4f, 0.733f, 0.416f, 1f),
        "Progress color at 100% completion.");

    DangerColor = BindColor(
        config,
        "dangerColor",
        new Color(0.937f, 0.325f, 0.314f, 1f),
        "Warning color for overcooking food and fuel shortfalls.");

    PausedColor = BindColor(
        config,
        "pausedColor",
        new Color(0.471f, 0.565f, 0.612f, 1f),
        "Color for paused or environmentally blocked timers.");
  }

  static void BindTimersConfig(ConfigFile config) {
    PlantTimerStyle = BindTimerStyle(
        config,
        "plantTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for growing crops, saplings, and pickable plants.");

    FermenterTimerStyle = BindTimerStyle(
        config,
        "fermenterTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for fermenter barrels.");

    EggGrowTimerStyle = BindTimerStyle(
        config,
        "eggGrowTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for hatching Chicken and Asksvin eggs.");

    CookingStationTimerStyle = BindTimerStyle(
        config,
        "cookingStationTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for Cooking Stations and Stone Ovens.");

    BeehiveTimerStyle = BindTimerStyle(
        config,
        "beehiveTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for Beehive honey production.");

    SapCollectorTimerStyle = BindTimerStyle(
        config,
        "sapCollectorTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for Sap Extractor production.");

    SmelterTimerStyle = BindTimerStyle(
        config,
        "smelterTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for Smelters, Blast Furnaces, Kilns, Windmills, Spinning Wheels, and Eitr Refineries.");

    TameableTimerStyle = BindTimerStyle(
        config,
        "tameableTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for creatures being tamed.");

    GrowupTimerStyle = BindTimerStyle(
        config,
        "growupTimerStyle",
        TimerDisplayStyle.CountdownAndPercentage,
        "Display format for juvenile creatures growing into adults.");
  }

  static ConfigEntry<Color> BindColor(ConfigFile config, string key, Color defaultValue, string description) {
    ConfigEntry<Color> entry = config.BindInOrder("Colors", key, defaultValue, description);
    entry.OnSettingChanged(TimerCardController.RefreshPanelStyle);
    return entry;
  }

  static ConfigEntry<TimerDisplayStyle> BindTimerStyle(
      ConfigFile config, string key, TimerDisplayStyle defaultValue, string description) {
    ConfigEntry<TimerDisplayStyle> entry = config.BindInOrder("Timers", key, defaultValue, description);
    entry.OnSettingChanged(TimerCardController.OnTimerConfigChanged);
    return entry;
  }
}
