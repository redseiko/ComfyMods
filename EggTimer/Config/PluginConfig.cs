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

  public static void BindConfig(ConfigFile config) {
    IsModEnabled =
        config.BindInOrder(
            "_Global",
            "isModEnabled",
            true,
            "Globally enable or disable this mod.");

    IsModEnabled.OnSettingChanged(TimerCardController.ToggleTimerCardPanel);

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

    ActiveStartColor =
        config.BindInOrder(
            "Colors",
            "activeStartColor",
            new Color(1f, 0.655f, 0.149f, 1f),
            "Progress color at 0% completion.");

    ActiveStartColor.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    ActiveEndColor =
        config.BindInOrder(
            "Colors",
            "activeEndColor",
            new Color(0.4f, 0.733f, 0.416f, 1f),
            "Progress color at 100% completion.");

    ActiveEndColor.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    DangerColor =
        config.BindInOrder(
            "Colors",
            "dangerColor",
            new Color(0.937f, 0.325f, 0.314f, 1f),
            "Warning color for overcooking food and fuel shortfalls.");

    DangerColor.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    PausedColor =
        config.BindInOrder(
            "Colors",
            "pausedColor",
            new Color(0.471f, 0.565f, 0.612f, 1f),
            "Color for paused or environmentally blocked timers.");

    PausedColor.OnSettingChanged(TimerCardController.RefreshPanelStyle);

    PlantTimerStyle =
        config.BindInOrder(
            "Timers",
            "plantTimerStyle",
            TimerDisplayStyle.CountdownAndPercentage,
            "Display format for growing crops, saplings, and pickable plants.");

    PlantTimerStyle.OnSettingChanged(TimerCardController.OnTimerConfigChanged);

    FermenterTimerStyle =
        config.BindInOrder(
            "Timers",
            "fermenterTimerStyle",
            TimerDisplayStyle.CountdownAndPercentage,
            "Display format for fermenter barrels.");

    FermenterTimerStyle.OnSettingChanged(TimerCardController.OnTimerConfigChanged);

    EggGrowTimerStyle =
        config.BindInOrder(
            "Timers",
            "eggGrowTimerStyle",
            TimerDisplayStyle.CountdownAndPercentage,
            "Display format for hatching Chicken and Asksvin eggs.");

    EggGrowTimerStyle.OnSettingChanged(TimerCardController.OnTimerConfigChanged);

    CookingStationTimerStyle =
        config.BindInOrder(
            "Timers",
            "cookingStationTimerStyle",
            TimerDisplayStyle.CountdownAndPercentage,
            "Display format for Cooking Stations and Stone Ovens.");

    CookingStationTimerStyle.OnSettingChanged(TimerCardController.OnTimerConfigChanged);

    BeehiveTimerStyle =
        config.BindInOrder(
            "Timers",
            "beehiveTimerStyle",
            TimerDisplayStyle.CountdownAndPercentage,
            "Display format for Beehive honey production.");

    BeehiveTimerStyle.OnSettingChanged(TimerCardController.OnTimerConfigChanged);

    SapCollectorTimerStyle =
        config.BindInOrder(
            "Timers",
            "sapCollectorTimerStyle",
            TimerDisplayStyle.CountdownAndPercentage,
            "Display format for Sap Extractor production.");

    SapCollectorTimerStyle.OnSettingChanged(TimerCardController.OnTimerConfigChanged);
  }
}
