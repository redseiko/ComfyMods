namespace PostalCode;

using System.Collections.Generic;

using ComfyLib;

using UnityEngine;

public static class ListLocationCommand {
  [ComfyCommand]
  public static Terminal.ConsoleCommand Register() {
    return new Terminal.ConsoleCommand(
        "list-location",
        "(PostalCode) list-location [--prefab=<string> | --position=<x,y,z> | --sector=<x,y>]",
        Run);
  }

  public static object Run(Terminal.ConsoleEventArgs args) {
    return Run(new ComfyArgs(args));
  }

  public static bool Run(ComfyArgs args) {
    if (!ZoneSystem.s_instance) {
      PostalCode.LogError("Missing ZoneSystem instance.");
      return false;
    }

    bool hasPrefab = args.TryGetValue("prefab", "p", out string prefabName);
    bool hasPosition = args.TryGetValue("position", "pos", out string positionArg);
    bool hasSector = args.TryGetValue("sector", "s", out string sectorArg);

    int modeCount = (hasPrefab ? 1 : 0) + (hasPosition ? 1 : 0) + (hasSector ? 1 : 0);

    if (modeCount != 1) {
      PostalCode.LogError("Specify exactly one of --prefab, --position or --sector.");
      return false;
    }

    ZoneSystem zoneSystem = ZoneSystem.s_instance;

    if (hasPrefab) {
      if (string.IsNullOrEmpty(prefabName)) {
        PostalCode.LogError("Missing or invalid value for --prefab arg.");
        return false;
      }

      return ListByPrefab(zoneSystem, prefabName);
    }

    if (hasPosition) {
      if (!positionArg.TryParseVector3(out Vector3 position)) {
        PostalCode.LogError("Missing or invalid value for --position arg.");
        return false;
      }

      return ListByPosition(zoneSystem, position);
    }

    if (!sectorArg.TryParseVector2s(out Vector2s sector)) {
      PostalCode.LogError("Missing or invalid value for --sector arg.");
      return false;
    }

    return ListBySector(zoneSystem, sector);
  }

  static bool ListByPrefab(ZoneSystem zoneSystem, string prefabName) {
    List<string> positions = [];

    foreach (ZoneSystem.LocationInstance locationInstance in zoneSystem.m_locationInstances.Values) {
      if (locationInstance.m_location?.m_prefabName == prefabName) {
        positions.Add(locationInstance.m_position.ToString("F0"));
      }
    }

    PostalCode.LogInfo(
        positions.Count > 0
            ? $"Found {positions.Count} locations matching prefab: {prefabName}\n{string.Join("\n", positions)}"
            : $"Found 0 locations matching prefab: {prefabName}");

    return true;
  }

  static bool ListByPosition(ZoneSystem zoneSystem, Vector3 position) {
    Vector2s sector = ZoneSystem.GetZone(position);

    if (zoneSystem.m_locationInstances.TryGetValue(sector, out ZoneSystem.LocationInstance instance)) {
      PostalCode.LogInfo(
          $"Found location {instance.m_location?.m_prefabName} at "
              + $"sector: {sector}, position: {instance.m_position:F0}, generated: {instance.m_placed}.");
    } else {
      PostalCode.LogInfo($"No location was found at sector: {sector}, position: {position:F0}.");
    }

    return true;
  }

  static bool ListBySector(ZoneSystem zoneSystem, Vector2s sector) {
    if (zoneSystem.m_locationInstances.TryGetValue(sector, out ZoneSystem.LocationInstance instance)) {
      PostalCode.LogInfo(
          $"Found location {instance.m_location?.m_prefabName} at "
              + $"sector: {sector}, position: {instance.m_position:F0}, generated: {instance.m_placed}.");
    } else {
      PostalCode.LogInfo($"No location was found at sector: {sector}.");
    }

    return true;
  }
}
