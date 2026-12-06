namespace EggTimer;

using System;
using System.Collections.Generic;

using ComfyLib;

using UnityEngine;

using static PluginConfig;

public struct TimedTarget {
  const double BeehiveInterpolationCapSeconds = 10.5;
  const double SapCollectorInterpolationCapSeconds = 5.5;
  const double CookingInterpolationCapSeconds = 1.25;

  static readonly int[] _cookingSlotKeyHashes = [
    "slot0".GetStableHashCode(),
    "slot1".GetStableHashCode(),
    "slot2".GetStableHashCode(),
    "slot3".GetStableHashCode(),
    "slot4".GetStableHashCode(),
    "slot5".GetStableHashCode(),
  ];

  static readonly int[] _cookingSlotStatusKeyHashes = [
    "slotstatus0".GetStableHashCode(),
    "slotstatus1".GetStableHashCode(),
    "slotstatus2".GetStableHashCode(),
    "slotstatus3".GetStableHashCode(),
    "slotstatus4".GetStableHashCode(),
    "slotstatus5".GetStableHashCode(),
  ];

  static readonly Dictionary<string, string> _cookingItemLabelCache = new(StringComparer.Ordinal);

  static int _cachedFermenterContentHash;
  static string _cachedFermenterContentLabel = "Fermenting";

  public TimedTargetKind Kind;
  public string CachedTitle;
  public string CachedOutputLabel;
  public Plant Plant;
  public Fermenter Fermenter;
  public EggGrow EggGrow;
  public CookingStation CookingStation;
  public Beehive Beehive;
  public SapCollector SapCollector;

  public readonly bool IsValid => Kind != TimedTargetKind.None;

  public readonly bool TrySample(TimerCardSample sample) {
    return Kind switch {
      TimedTargetKind.Plant => TrySamplePlant(Plant, CachedTitle, sample),
      TimedTargetKind.Fermenter => TrySampleFermenter(Fermenter, CachedTitle, sample),
      TimedTargetKind.EggGrow => TrySampleEggGrow(EggGrow, CachedTitle, sample),
      TimedTargetKind.CookingStation => TrySampleCookingStation(CookingStation, CachedTitle, sample),
      TimedTargetKind.Beehive => TrySampleBeehive(Beehive, CachedTitle, CachedOutputLabel, sample),
      TimedTargetKind.SapCollector => TrySampleSapCollector(SapCollector, CachedTitle, CachedOutputLabel, sample),
      _ => false,
    };
  }

  static bool TrySamplePlant(Plant plant, string cachedTitle, TimerCardSample sample) {
    TimerDisplayStyle style = PlantTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !plant
        || !plant.m_nview
        || !plant.m_nview.IsValid()
        || plant.m_status != Plant.Status.Healthy
        || !ZNet.m_instance) {
      return false;
    }

    double totalSeconds = plant.GetGrowTime();

    if (totalSeconds <= 0.0) {
      return false;
    }

    double elapsedSeconds = plant.TimeSincePlanted();
    PopulateSingleRowProgress(
        sample,
        cachedTitle,
        rowLabel: "Remaining",
        activeBadge: "Growing",
        completeBadge: "Ready",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }

  static bool TrySampleFermenter(Fermenter fermenter, string cachedTitle, TimerCardSample sample) {
    TimerDisplayStyle style = FermenterTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !fermenter
        || !fermenter.m_nview
        || !fermenter.m_nview.IsValid()
        || !ZNet.m_instance) {
      return false;
    }

    if (!PrivateArea.CheckAccess(fermenter.transform.position, radius: 0f, flash: false)) {
      return false;
    }

    if (fermenter.GetStatus() != Fermenter.Status.Fermenting) {
      return false;
    }

    double totalSeconds = fermenter.m_fermentationDuration;

    if (totalSeconds <= 0.0) {
      return false;
    }

    string contentLabel = GetFermenterContentLabel(fermenter);

    if (!fermenter.m_hasRoof || fermenter.m_exposed) {
      string pausedBadge = !fermenter.m_hasRoof ? "No Roof" : "Exposed";
      PopulateSingleRowPaused(sample, cachedTitle, contentLabel, pausedBadge, elapsedSeconds: 0.0, totalSeconds, style);
      return true;
    }

    double elapsedSeconds = fermenter.GetFermentationTime();

    if (elapsedSeconds < 0.0) {
      return false;
    }

    PopulateSingleRowProgress(
        sample,
        cachedTitle,
        rowLabel: contentLabel,
        activeBadge: "Fermenting",
        completeBadge: "Ready",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }

  static bool TrySampleEggGrow(EggGrow eggGrow, string cachedTitle, TimerCardSample sample) {
    TimerDisplayStyle style = EggGrowTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled || !eggGrow || !ZNet.m_instance) {
      return false;
    }

    ZNetView netView = eggGrow.m_nview ? eggGrow.m_nview : eggGrow.GetComponent<ZNetView>();
    ItemDrop itemDrop = eggGrow.m_item ? eggGrow.m_item : eggGrow.GetComponent<ItemDrop>();

    if (!netView || !netView.IsValid() || !itemDrop || itemDrop.m_itemData == null) {
      return false;
    }

    double totalSeconds = eggGrow.m_growTime;

    if (totalSeconds <= 0.0) {
      return false;
    }

    if (itemDrop.m_itemData.m_stack > 1) {
      PopulateSingleRowPaused(sample, cachedTitle, "Hatching", "Stacked", elapsedSeconds: 0.0, totalSeconds, style);
      return true;
    }

    ZDO zdo = netView.GetZDO();

    if (zdo == null) {
      return false;
    }

    float growStart = zdo.GetFloat(ZDOVars.s_growStart, 0f);

    if (growStart <= 0f) {
      if (eggGrow.m_requireNearbyFire
          && !EffectArea.IsPointInsideArea(eggGrow.transform.position, EffectArea.Type.Heat, 0.5f)) {
        PopulateSingleRowPaused(sample, cachedTitle, "Hatching", "Too Cold", elapsedSeconds: 0.0, totalSeconds, style);
        return true;
      }

      if (eggGrow.m_requireUnderRoof) {
        Cover.GetCoverForPoint(
            eggGrow.transform.position, out float coverPercentage, out bool underRoof, 0.1f);

        if (!underRoof) {
          PopulateSingleRowPaused(sample, cachedTitle, "Hatching", "No Roof", elapsedSeconds: 0.0, totalSeconds, style);
          return true;
        }

        if (coverPercentage < eggGrow.m_requireCoverPercentige) {
          PopulateSingleRowPaused(sample, cachedTitle, "Hatching", "Exposed", elapsedSeconds: 0.0, totalSeconds, style);
          return true;
        }
      }

      PopulateSingleRowProgress(
          sample,
          cachedTitle,
          rowLabel: "Hatching",
          activeBadge: "Warming",
          completeBadge: "Hatching",
          elapsedSeconds: 0.0,
          totalSeconds,
          style);

      return true;
    }

    double elapsed = ZNet.m_instance.GetTimeSeconds() - (double) growStart;

    PopulateSingleRowProgress(
        sample,
        cachedTitle,
        rowLabel: "Hatching",
        activeBadge: "Warm",
        completeBadge: "Hatching",
        elapsed,
        totalSeconds,
        style);

    return true;
  }

  static bool TrySampleCookingStation(
      CookingStation cookingStation, string cachedTitle, TimerCardSample sample) {
    TimerDisplayStyle style = CookingStationTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !cookingStation
        || !cookingStation.m_nview
        || !cookingStation.m_nview.IsValid()
        || cookingStation.m_slots == null
        || !ZNet.m_instance) {
      return false;
    }

    ZDO zdo = cookingStation.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    int slotCapacity = Mathf.Min(cookingStation.m_slots.Length, TimerCardPanel.MaxRows);
    string overcookedPrefabName = cookingStation.m_overCookedItem ? cookingStation.m_overCookedItem.name : null;

    bool haveUncookedSlot = false;

    for (int i = 0; i < slotCapacity; i++) {
      string slotItem = zdo.GetString(_cookingSlotKeyHashes[i], string.Empty);

      if (slotItem.Length > 0 && !cookingStation.IsItemDone(slotItem)) {
        haveUncookedSlot = true;
        break;
      }
    }

    string pausedBadge = null;
    bool isHeating;

    if (cookingStation.m_requireFire) {
      isHeating = cookingStation.IsFireLit();

      if (!isHeating) {
        pausedBadge = "No Fire";
      }
    } else if (cookingStation.m_useFuel) {
      if (cookingStation.GetFuel() <= 0f) {
        isHeating = false;
        pausedBadge = "No Fuel";
      } else {
        isHeating = cookingStation.m_useFueldWhileEmpty || haveUncookedSlot;

        if (!isHeating) {
          pausedBadge = "Idle";
        }
      }
    } else {
      isHeating = true;
    }

    double subTickDelta =
        isHeating
            ? GetInterpolatedTickDeltaFromTicks(zdo.GetLong(ZDOVars.s_startTime, 0L), CookingInterpolationCapSeconds)
            : 0.0;

    int rowCount = 0;
    bool anyDanger = false;
    float maxActiveFill = 0f;
    int stateHash = (int) style;

    for (int i = 0; i < slotCapacity; i++) {
      string itemName = zdo.GetString(_cookingSlotKeyHashes[i], string.Empty);

      if (itemName.Length == 0) {
        continue;
      }

      CookingStation.Status slotStatus = (CookingStation.Status) zdo.GetInt(_cookingSlotStatusKeyHashes[i], 0);

      if (slotStatus == CookingStation.Status.Burnt
          || (overcookedPrefabName != null && string.Equals(itemName, overcookedPrefabName, StringComparison.Ordinal))) {
        continue;
      }

      CookingStation.ItemConversion conversion = cookingStation.GetItemConversion(itemName);

      if (conversion == null || conversion.m_cookTime <= 0f) {
        continue;
      }

      double cookDuration = conversion.m_cookTime;
      double cookedTime = zdo.GetFloat(_cookingSlotKeyHashes[i], 0f) + subTickDelta;
      bool isOvercookingStage = slotStatus == CookingStation.Status.Done || cookedTime > cookDuration;

      if (isOvercookingStage && !cookingStation.m_canOvercookItems) {
        continue;
      }

      string slotLabel = GetCookingItemLabel(conversion, itemName);
      float normalizedFill;
      int remainingSeconds;
      int percentInt;
      TimerBarState barState;

      if (isOvercookingStage) {
        double burnElapsed = cookedTime - cookDuration;
        double clampedBurn =
            burnElapsed < 0.0
                ? 0.0
                : (burnElapsed > cookDuration ? cookDuration : burnElapsed);

        double burnRemaining = cookDuration - clampedBurn;
        normalizedFill = (float) (burnRemaining / cookDuration);
        remainingSeconds = burnRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) burnRemaining);
        percentInt = Mathf.Clamp(Mathf.CeilToInt(normalizedFill * 100f), 0, 100);
        barState = isHeating ? TimerBarState.Danger : TimerBarState.Paused;

        if (isHeating) {
          anyDanger = true;
        }
      } else {
        double clampedCook =
            cookedTime < 0.0
                ? 0.0
                : (cookedTime > cookDuration ? cookDuration : cookedTime);

        double cookRemaining = cookDuration - clampedCook;
        normalizedFill = (float) (clampedCook / cookDuration);
        remainingSeconds = cookRemaining <= 0.0 ? 0 : Mathf.CeilToInt((float) cookRemaining);
        percentInt = remainingSeconds == 0 ? 100 : Mathf.Clamp(Mathf.FloorToInt(normalizedFill * 100f), 0, 99);
        barState = isHeating ? TimerBarState.Active : TimerBarState.Paused;

        if (normalizedFill > maxActiveFill) {
          maxActiveFill = normalizedFill;
        }
      }

      sample.Rows[rowCount] = new TimerRowSample {
        Label = slotLabel,
        NormalizedFill = normalizedFill,
        RemainingSeconds = remainingSeconds,
        PercentInt = percentInt,
        DisplayStyle = style,
        BarState = barState,
      };

      stateHash = CombineHash(stateHash, remainingSeconds, percentInt, (int) barState);
      rowCount++;
    }

    if (rowCount == 0) {
      return false;
    }

    sample.Title = cachedTitle;
    sample.RowCount = rowCount;

    if (!isHeating) {
      sample.HeaderState = TimerBarState.Paused;
      sample.HeaderFill = maxActiveFill;
      sample.StatusBadge = pausedBadge ?? "Paused";
    } else if (anyDanger) {
      sample.HeaderState = TimerBarState.Danger;
      sample.HeaderFill = 1f;
      sample.StatusBadge = "Overcooking!";
    } else {
      sample.HeaderState = TimerBarState.Active;
      sample.HeaderFill = maxActiveFill;
      sample.StatusBadge = "Cooking";
    }

    sample.SecondStateHash = CombineHash(stateHash, rowCount, (int) sample.HeaderState, sample.StatusBadge.GetHashCode());
    return true;
  }

  static string GetCookingItemLabel(CookingStation.ItemConversion conversion, string fallbackKey) {
    if (_cookingItemLabelCache.TryGetValue(fallbackKey, out string cachedLabel)) {
      return cachedLabel;
    }

    string rawTargetName = conversion.m_to ? conversion.m_to.m_itemData.m_shared.m_name : null;
    string localized = LocalizeOrFallback(rawTargetName, fallbackKey);
    _cookingItemLabelCache[fallbackKey] = localized;

    return localized;
  }

  static bool TrySampleBeehive(
      Beehive beehive, string cachedTitle, string cachedOutputLabel, TimerCardSample sample) {
    TimerDisplayStyle style = BeehiveTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !beehive
        || !beehive.m_nview
        || !beehive.m_nview.IsValid()
        || !ZNet.m_instance) {
      return false;
    }

    if (!PrivateArea.CheckAccess(beehive.transform.position, radius: 0f, flash: false)) {
      return false;
    }

    int honeyLevel = beehive.GetHoneyLevel();

    if (honeyLevel >= beehive.m_maxHoney) {
      return false;
    }

    double totalSeconds = beehive.m_secPerUnit;

    if (totalSeconds <= 0.0) {
      return false;
    }

    ZDO zdo = beehive.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    double baseProduct = zdo.GetFloat(ZDOVars.s_product, 0f);

    if (!beehive.CheckBiome()) {
      PopulateSingleRowPaused(sample, cachedTitle, cachedOutputLabel, "Wrong Biome", baseProduct, totalSeconds, style);
      return true;
    }

    if (!beehive.HaveFreeSpace()) {
      PopulateSingleRowPaused(sample, cachedTitle, cachedOutputLabel, "Need Space", baseProduct, totalSeconds, style);
      return true;
    }

    double interpolatedElapsed =
        baseProduct + GetInterpolatedSubTickDelta(zdo, BeehiveInterpolationCapSeconds);

    PopulateSingleRowProgress(
        sample,
        cachedTitle,
        rowLabel: cachedOutputLabel,
        activeBadge: "Happy",
        completeBadge: "Ready",
        interpolatedElapsed,
        totalSeconds,
        style);

    return true;
  }

  static bool TrySampleSapCollector(
      SapCollector sapCollector, string cachedTitle, string cachedOutputLabel, TimerCardSample sample) {
    TimerDisplayStyle style = SapCollectorTimerStyle.Value;

    if (style == TimerDisplayStyle.Disabled
        || !sapCollector
        || !sapCollector.m_nview
        || !sapCollector.m_nview.IsValid()
        || !ZNet.m_instance) {
      return false;
    }

    int sapLevel = sapCollector.GetLevel();

    if (sapLevel >= sapCollector.m_maxLevel) {
      return false;
    }

    double totalSeconds = sapCollector.m_secPerUnit;

    if (totalSeconds <= 0.0) {
      return false;
    }

    ZDO zdo = sapCollector.m_nview.GetZDO();

    if (zdo == null) {
      return false;
    }

    double baseProduct = zdo.GetFloat(ZDOVars.s_product, 0f);

    if (!sapCollector.m_root) {
      PopulateSingleRowPaused(sample, cachedTitle, cachedOutputLabel, "Not Connected", baseProduct, totalSeconds, style);
      return true;
    }

    if (!sapCollector.m_root.CanDrain(1f)) {
      PopulateSingleRowPaused(sample, cachedTitle, cachedOutputLabel, "Root Empty", baseProduct, totalSeconds, style);
      return true;
    }

    double interpolatedElapsed =
        baseProduct + GetInterpolatedSubTickDelta(zdo, SapCollectorInterpolationCapSeconds);

    string activeBadge = sapCollector.m_root.IsLevelLow() ? "Draining Slow" : "Draining";

    PopulateSingleRowProgress(
        sample,
        cachedTitle,
        rowLabel: cachedOutputLabel,
        activeBadge,
        completeBadge: "Ready",
        interpolatedElapsed,
        totalSeconds,
        style);

    return true;
  }

  static double GetInterpolatedSubTickDelta(ZDO zdo, double maxDeltaSeconds) {
    return GetInterpolatedTickDeltaFromTicks(zdo.GetLong(ZDOVars.s_lastTime, 0L), maxDeltaSeconds);
  }

  static double GetInterpolatedTickDeltaFromTicks(long lastTicks, double maxDeltaSeconds) {
    if (lastTicks <= 0L) {
      return 0.0;
    }

    double deltaSeconds = (ZNet.m_instance.GetTime() - new DateTime(lastTicks)).TotalSeconds;

    if (deltaSeconds <= 0.0) {
      return 0.0;
    }

    return deltaSeconds > maxDeltaSeconds ? maxDeltaSeconds : deltaSeconds;
  }

  static string GetFermenterContentLabel(Fermenter fermenter) {
    int contentHash = fermenter.GetContent();

    if (contentHash == 0) {
      return "Fermenting";
    }

    if (contentHash == _cachedFermenterContentHash) {
      return _cachedFermenterContentLabel;
    }

    Fermenter.ItemConversion conversion = fermenter.GetItemConversion(contentHash);
    string rawName =
        conversion?.m_to != null
            ? conversion.m_to.m_itemData.m_shared.m_name
            : fermenter.GetContentName();

    _cachedFermenterContentHash = contentHash;
    _cachedFermenterContentLabel = LocalizeOrFallback(rawName, "Fermenting");

    return _cachedFermenterContentLabel;
  }

  static void PopulateSingleRowProgress(
      TimerCardSample sample,
      string title,
      string rowLabel,
      string activeBadge,
      string completeBadge,
      double elapsedSeconds,
      double totalSeconds,
      TimerDisplayStyle style) {
    double clampedElapsed =
        elapsedSeconds < 0.0
            ? 0.0
            : (elapsedSeconds > totalSeconds ? totalSeconds : elapsedSeconds);

    double remaining = totalSeconds - clampedElapsed;
    float normalizedFill = (float) (clampedElapsed / totalSeconds);
    int remainingSeconds = remaining <= 0.0 ? 0 : Mathf.CeilToInt((float) remaining);
    int percentInt = remainingSeconds == 0 ? 100 : Mathf.Clamp(Mathf.FloorToInt(normalizedFill * 100f), 0, 99);
    TimerBarState barState = remainingSeconds == 0 ? TimerBarState.Complete : TimerBarState.Active;

    sample.Title = title;
    sample.StatusBadge = remainingSeconds == 0 ? completeBadge : activeBadge;
    sample.HeaderState = barState;
    sample.HeaderFill = normalizedFill;
    sample.RowCount = 1;

    sample.Rows[0] = new TimerRowSample {
      Label = rowLabel,
      NormalizedFill = normalizedFill,
      RemainingSeconds = remainingSeconds,
      PercentInt = percentInt,
      DisplayStyle = style,
      BarState = barState,
    };

    sample.SecondStateHash = CombineHash((int) style, remainingSeconds, percentInt, (int) barState);
  }

  static void PopulateSingleRowPaused(
      TimerCardSample sample,
      string title,
      string rowLabel,
      string pausedBadge,
      double elapsedSeconds,
      double totalSeconds,
      TimerDisplayStyle style) {
    double clampedElapsed =
        elapsedSeconds < 0.0
            ? 0.0
            : (elapsedSeconds > totalSeconds ? totalSeconds : elapsedSeconds);

    double remaining = totalSeconds - clampedElapsed;
    float normalizedFill = totalSeconds > 0.0 ? (float) (clampedElapsed / totalSeconds) : 0f;
    int remainingSeconds = remaining <= 0.0 ? 0 : Mathf.CeilToInt((float) remaining);
    int percentInt = Mathf.Clamp(Mathf.FloorToInt(normalizedFill * 100f), 0, 99);

    sample.Title = title;
    sample.StatusBadge = pausedBadge;
    sample.HeaderState = TimerBarState.Paused;
    sample.HeaderFill = normalizedFill;
    sample.RowCount = 1;

    sample.Rows[0] = new TimerRowSample {
      Label = rowLabel,
      NormalizedFill = normalizedFill,
      RemainingSeconds = remainingSeconds,
      PercentInt = percentInt,
      DisplayStyle = style,
      BarState = TimerBarState.Paused,
    };

    sample.SecondStateHash = CombineHash((int) style, remainingSeconds, pausedBadge.GetHashCode(), percentInt);
  }

  public static string LocalizeOrFallback(string rawText, string fallback) {
    if (string.IsNullOrEmpty(rawText)) {
      return fallback;
    }

    return Localization.m_instance != null ? Localization.m_instance.Localize(rawText) : rawText;
  }

  static int CombineHash(int a, int b, int c, int d) {
    unchecked {
      int hash = 17;
      hash = (hash * 31) + a;
      hash = (hash * 31) + b;
      hash = (hash * 31) + c;
      hash = (hash * 31) + d;
      return hash;
    }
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
        CachedTitle = TimedTarget.LocalizeOrFallback(plant.m_name, "Plant"),
        Plant = plant,
      };
    }

    if (hoverObject.TryGetComponentInParent(out Fermenter fermenter)
        && fermenter.m_nview
        && fermenter.m_nview.IsValid()) {
      return new TimedTarget {
        Kind = TimedTargetKind.Fermenter,
        CachedTitle = TimedTarget.LocalizeOrFallback(fermenter.m_name, "Fermenter"),
        Fermenter = fermenter,
      };
    }

    if (hoverObject.TryGetComponentInParent(out EggGrow eggGrow)) {
      ZNetView netView = eggGrow.m_nview ? eggGrow.m_nview : eggGrow.GetComponent<ZNetView>();

      if (netView && netView.IsValid()) {
        ItemDrop itemDrop = eggGrow.m_item ? eggGrow.m_item : eggGrow.GetComponent<ItemDrop>();
        string rawName = itemDrop?.m_itemData?.m_shared?.m_name;

        return new TimedTarget {
          Kind = TimedTargetKind.EggGrow,
          CachedTitle = TimedTarget.LocalizeOrFallback(rawName, "Egg"),
          EggGrow = eggGrow,
        };
      }
    }

    if (hoverObject.TryGetComponentInParent(out CookingStation cookingStation)
        && cookingStation.m_nview
        && cookingStation.m_nview.IsValid()) {
      return new TimedTarget {
        Kind = TimedTargetKind.CookingStation,
        CachedTitle = TimedTarget.LocalizeOrFallback(cookingStation.m_name, "Cooking Station"),
        CookingStation = cookingStation,
      };
    }

    if (hoverObject.TryGetComponentInParent(out Beehive beehive)
        && beehive.m_nview
        && beehive.m_nview.IsValid()) {
      string honeyName = beehive.m_honeyItem ? beehive.m_honeyItem.m_itemData.m_shared.m_name : null;

      return new TimedTarget {
        Kind = TimedTargetKind.Beehive,
        CachedTitle = TimedTarget.LocalizeOrFallback(beehive.m_name, "Beehive"),
        CachedOutputLabel = TimedTarget.LocalizeOrFallback(honeyName, "Honey"),
        Beehive = beehive,
      };
    }

    if (hoverObject.TryGetComponentInParent(out SapCollector sapCollector)
        && sapCollector.m_nview
        && sapCollector.m_nview.IsValid()) {
      string sapName = sapCollector.m_spawnItem ? sapCollector.m_spawnItem.m_itemData.m_shared.m_name : null;

      return new TimedTarget {
        Kind = TimedTargetKind.SapCollector,
        CachedTitle = TimedTarget.LocalizeOrFallback(sapCollector.m_name, "Sap Extractor"),
        CachedOutputLabel = TimedTarget.LocalizeOrFallback(sapName, "Sap"),
        SapCollector = sapCollector,
      };
    }

    return default;
  }
}
