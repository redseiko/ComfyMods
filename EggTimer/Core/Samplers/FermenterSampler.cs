namespace EggTimer;

using static PluginConfig;

public static class FermenterSampler {
  static int _cachedContentHash;
  static string _cachedContentLabel = "Fermenting";

  public static bool TrySample(Fermenter fermenter, string title, TimerCardSample sample) {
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

    string contentLabel = GetContentLabel(fermenter);

    if (!fermenter.m_hasRoof || fermenter.m_exposed) {
      string pausedBadge = !fermenter.m_hasRoof ? "No Roof" : "Exposed";
      TimerMath.PopulateSingleRowPaused(sample, title, contentLabel, pausedBadge, elapsedSeconds: 0.0, totalSeconds, style);
      return true;
    }

    double elapsedSeconds = fermenter.GetFermentationTime();

    if (elapsedSeconds < 0.0) {
      return false;
    }

    TimerMath.PopulateSingleRowProgress(
        sample,
        title,
        rowLabel: contentLabel,
        activeBadge: "Fermenting",
        completeBadge: "Ready",
        elapsedSeconds,
        totalSeconds,
        style);

    return true;
  }

  static string GetContentLabel(Fermenter fermenter) {
    int contentHash = fermenter.GetContent();

    if (contentHash == 0) {
      return "Fermenting";
    }

    if (contentHash == _cachedContentHash) {
      return _cachedContentLabel;
    }

    Fermenter.ItemConversion conversion = fermenter.GetItemConversion(contentHash);
    string rawName =
        conversion?.m_to != null
            ? conversion.m_to.m_itemData.m_shared.m_name
            : fermenter.GetContentName();

    _cachedContentHash = contentHash;
    _cachedContentLabel = TimerMath.LocalizeOrFallback(rawName, "Fermenting");

    return _cachedContentLabel;
  }
}
