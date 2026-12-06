namespace EggTimer;

using ComfyLib;

using UnityEngine;

public struct TimedTarget {
  public TimedTargetKind Kind;
  public Component Target;
  public string Title;
  public string OutputLabel;

  public readonly bool IsValid => Kind != TimedTargetKind.None && Target;

  public readonly bool TrySample(TimerCardSample sample) {
    return Kind switch {
      TimedTargetKind.Plant => PlantSampler.TrySample((Plant) Target, Title, sample),
      TimedTargetKind.Fermenter => FermenterSampler.TrySample((Fermenter) Target, Title, sample),
      TimedTargetKind.EggGrow => EggGrowSampler.TrySample((EggGrow) Target, Title, sample),
      TimedTargetKind.CookingStation => CookingStationSampler.TrySample((CookingStation) Target, Title, sample),
      TimedTargetKind.Beehive => BeehiveSampler.TrySample((Beehive) Target, Title, OutputLabel, sample),
      TimedTargetKind.SapCollector => SapCollectorSampler.TrySample((SapCollector) Target, Title, OutputLabel, sample),
      TimedTargetKind.Smelter => SmelterSampler.TrySample((Smelter) Target, Title, sample),
      TimedTargetKind.Tameable => TameableSampler.TrySample((Tameable) Target, Title, sample),
      TimedTargetKind.Growup => GrowupSampler.TrySample((Growup) Target, Title, sample),
      _ => false,
    };
  }
}

public static class TimedTargetResolver {
  public static TimedTarget Resolve(GameObject hoverObject) {
    if (!hoverObject) {
      return default;
    }

    if (hoverObject.TryGetComponentInParent(out Plant plant) && plant.m_nview && plant.m_nview.IsValid()) {
      return new TimedTarget {
        Kind = TimedTargetKind.Plant,
        Target = plant,
        Title = TimerMath.LocalizeOrFallback(plant.m_name, "Plant"),
      };
    }

    if (hoverObject.TryGetComponentInParent(out Fermenter fermenter)
        && fermenter.m_nview
        && fermenter.m_nview.IsValid()) {
      return new TimedTarget {
        Kind = TimedTargetKind.Fermenter,
        Target = fermenter,
        Title = TimerMath.LocalizeOrFallback(fermenter.m_name, "Fermenter"),
      };
    }

    if (hoverObject.TryGetComponentInParent(out EggGrow eggGrow)) {
      ZNetView netView = eggGrow.m_nview ? eggGrow.m_nview : eggGrow.GetComponent<ZNetView>();

      if (netView && netView.IsValid()) {
        ItemDrop itemDrop = eggGrow.m_item ? eggGrow.m_item : eggGrow.GetComponent<ItemDrop>();
        string rawName = itemDrop?.m_itemData?.m_shared?.m_name;

        return new TimedTarget {
          Kind = TimedTargetKind.EggGrow,
          Target = eggGrow,
          Title = TimerMath.LocalizeOrFallback(rawName, "Egg"),
        };
      }
    }

    if (hoverObject.TryGetComponentInParent(out CookingStation cookingStation)
        && cookingStation.m_nview
        && cookingStation.m_nview.IsValid()) {
      return new TimedTarget {
        Kind = TimedTargetKind.CookingStation,
        Target = cookingStation,
        Title = TimerMath.LocalizeOrFallback(cookingStation.m_name, "Cooking Station"),
      };
    }

    if (hoverObject.TryGetComponentInParent(out Beehive beehive)
        && beehive.m_nview
        && beehive.m_nview.IsValid()) {
      string honeyName = beehive.m_honeyItem ? beehive.m_honeyItem.m_itemData.m_shared.m_name : null;

      return new TimedTarget {
        Kind = TimedTargetKind.Beehive,
        Target = beehive,
        Title = TimerMath.LocalizeOrFallback(beehive.m_name, "Beehive"),
        OutputLabel = TimerMath.LocalizeOrFallback(honeyName, "Honey"),
      };
    }

    if (hoverObject.TryGetComponentInParent(out SapCollector sapCollector)
        && sapCollector.m_nview
        && sapCollector.m_nview.IsValid()) {
      string sapName = sapCollector.m_spawnItem ? sapCollector.m_spawnItem.m_itemData.m_shared.m_name : null;

      return new TimedTarget {
        Kind = TimedTargetKind.SapCollector,
        Target = sapCollector,
        Title = TimerMath.LocalizeOrFallback(sapCollector.m_name, "Sap Extractor"),
        OutputLabel = TimerMath.LocalizeOrFallback(sapName, "Sap"),
      };
    }

    if (hoverObject.TryGetComponentInParent(out Smelter smelter)
        && smelter.m_nview
        && smelter.m_nview.IsValid()) {
      return new TimedTarget {
        Kind = TimedTargetKind.Smelter,
        Target = smelter,
        Title = TimerMath.LocalizeOrFallback(smelter.m_name, "Smelter"),
      };
    }

    if (hoverObject.TryGetComponentInParent(out Growup growup)) {
      ZNetView netView = growup.m_nview ? growup.m_nview : growup.GetComponent<ZNetView>();

      if (netView && netView.IsValid()) {
        Character character = growup.GetComponent<Character>();
        string rawName = character ? character.m_name : null;

        return new TimedTarget {
          Kind = TimedTargetKind.Growup,
          Target = growup,
          Title = TimerMath.LocalizeOrFallback(rawName, "Juvenile"),
        };
      }
    }

    if (hoverObject.TryGetComponentInParent(out Tameable tameable)
        && tameable.m_nview
        && tameable.m_nview.IsValid()) {
      string rawName = tameable.m_character ? tameable.m_character.m_name : tameable.m_piece?.m_name;

      return new TimedTarget {
        Kind = TimedTargetKind.Tameable,
        Target = tameable,
        Title = TimerMath.LocalizeOrFallback(rawName, "Creature"),
      };
    }

    return default;
  }
}
