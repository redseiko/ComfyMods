namespace EggTimer;

using ComfyLib;

using UnityEngine;

public static class HoverTargetSelector {
  public static TimerTarget Select(GameObject hoverObject) {
    if (!hoverObject) {
      return default;
    }

    if (TrySelectNetComponent(hoverObject, out Plant plant, p => p.m_nview)) {
      return CreateTarget(TimerTargetType.Plant, plant, plant.m_name, "Plant");
    }

    if (TrySelectNetComponent(hoverObject, out Fermenter fermenter, f => f.m_nview)) {
      return CreateTarget(TimerTargetType.Fermenter, fermenter, fermenter.m_name, "Fermenter");
    }

    if (TrySelectEggGrow(hoverObject, out TimerTarget eggTarget)) {
      return eggTarget;
    }

    if (TrySelectNetComponent(hoverObject, out CookingStation station, s => s.m_nview)) {
      return CreateTarget(TimerTargetType.CookingStation, station, station.m_name, "Cooking Station");
    }

    if (TrySelectNetComponent(hoverObject, out Beehive beehive, b => b.m_nview)) {
      return CreateTarget(TimerTargetType.Beehive, beehive, beehive.m_name, "Beehive");
    }

    if (TrySelectNetComponent(hoverObject, out SapCollector collector, c => c.m_nview)) {
      return CreateTarget(TimerTargetType.SapCollector, collector, collector.m_name, "Sap Extractor");
    }

    if (TrySelectNetComponent(hoverObject, out Smelter smelter, s => s.m_nview)) {
      return CreateTarget(TimerTargetType.Smelter, smelter, smelter.m_name, "Smelter");
    }

    if (TrySelectGrowup(hoverObject, out TimerTarget growupTarget)) {
      return growupTarget;
    }

    if (TrySelectNetComponent(hoverObject, out Tameable tameable, t => t.m_nview)) {
      string rawName = tameable.m_character ? tameable.m_character.m_name : tameable.m_piece?.m_name;
      return CreateTarget(TimerTargetType.Tameable, tameable, rawName, "Creature");
    }

    if (TrySelectNetComponent(hoverObject, out Fireplace fireplace, f => f.m_nview)) {
      return CreateTarget(TimerTargetType.Fireplace, fireplace, fireplace.m_name, "Fireplace");
    }

    return default;
  }

  static bool TrySelectNetComponent<T>(
      GameObject hoverObject, out T component, System.Func<T, ZNetView> netViewSelector)
      where T : Component {
    if (hoverObject.TryGetComponentInParent(out component)) {
      ZNetView netView = netViewSelector(component);
      return netView && netView.IsValid();
    }

    return false;
  }

  static bool TrySelectEggGrow(GameObject hoverObject, out TimerTarget target) {
    target = default;

    if (!hoverObject.TryGetComponentInParent(out EggGrow eggGrow)) {
      return false;
    }

    ZNetView netView = eggGrow.m_nview ? eggGrow.m_nview : eggGrow.GetComponent<ZNetView>();

    if (!netView || !netView.IsValid()) {
      return false;
    }

    ItemDrop itemDrop = eggGrow.m_item ? eggGrow.m_item : eggGrow.GetComponent<ItemDrop>();

    target = new TimerTarget {
      Type = TimerTargetType.EggGrow,
      Target = eggGrow,
      Title = LocalizationCache.GetItemName(itemDrop, "Egg"),
    };

    return true;
  }

  static bool TrySelectGrowup(GameObject hoverObject, out TimerTarget target) {
    target = default;

    if (!hoverObject.TryGetComponentInParent(out Growup growup)) {
      return false;
    }

    ZNetView netView = growup.m_nview ? growup.m_nview : growup.GetComponent<ZNetView>();

    if (!netView || !netView.IsValid()) {
      return false;
    }

    Character character = growup.GetComponent<Character>();
    string rawName = character ? character.m_name : null;

    target = CreateTarget(TimerTargetType.Growup, growup, rawName, "Juvenile");
    return true;
  }

  static TimerTarget CreateTarget(TimerTargetType type, Component component, string rawName, string fallback) {
    return new TimerTarget {
      Type = type,
      Target = component,
      Title = LocalizationCache.Localize(rawName, fallback),
    };
  }
}
