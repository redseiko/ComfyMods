namespace EggTimer;

using UnityEngine;

public struct TimerTarget {
  public TimerTargetType Type;
  public Component Target;
  public string Title;

  public readonly bool IsValid => Type != TimerTargetType.None && Target;

  public readonly bool TryRead(TimerInfo info) {
    return Type switch {
      TimerTargetType.Plant => PlantTimer.TryRead((Plant) Target, Title, info),
      TimerTargetType.Fermenter => FermenterTimer.TryRead((Fermenter) Target, Title, info),
      TimerTargetType.EggGrow => EggGrowTimer.TryRead((EggGrow) Target, Title, info),
      TimerTargetType.CookingStation => CookingStationTimer.TryRead((CookingStation) Target, Title, info),
      TimerTargetType.Beehive => BeehiveTimer.TryRead((Beehive) Target, Title, info),
      TimerTargetType.SapCollector => SapCollectorTimer.TryRead((SapCollector) Target, Title, info),
      TimerTargetType.Smelter => SmelterTimer.TryRead((Smelter) Target, Title, info),
      TimerTargetType.Tameable => TameableTimer.TryRead((Tameable) Target, Title, info),
      TimerTargetType.Growup => GrowupTimer.TryRead((Growup) Target, Title, info),
      TimerTargetType.Fireplace => FireplaceTimer.TryRead((Fireplace) Target, Title, info),
      _ => false,
    };
  }
}
