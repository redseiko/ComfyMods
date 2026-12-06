namespace EggTimer;

using static PluginConfig;

public static class FermenterTimer {
  public static bool TryRead(Fermenter fermenter, string title, TimerInfo info) {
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
      string pausedStatus = !fermenter.m_hasRoof ? "No Roof" : "Exposed";
      info.SetSinglePaused(title, contentLabel, pausedStatus, elapsedSeconds: 0.0, totalSeconds, style);
      return true;
    }

    double elapsedSeconds = fermenter.GetFermentationTime();

    if (elapsedSeconds < 0.0) {
      return false;
    }

    info.SetSingleProgress(
        title,
        rowLabel: contentLabel,
        activeStatus: "Fermenting",
        completeStatus: "Ready",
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

    Fermenter.ItemConversion conversion = fermenter.GetItemConversion(contentHash);

    if (conversion?.m_to != null) {
      return LocalizationCache.GetItemName(conversion.m_to, "Fermenting");
    }

    return LocalizationCache.Localize(fermenter.GetContentName(), "Fermenting");
  }
}
