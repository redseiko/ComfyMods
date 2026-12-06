namespace EggTimer;

using System.Collections;

using ComfyLib;

using UnityEngine;

using static PluginConfig;

public static class TimerCardController {
  static readonly TimerCardSample _liveSample = new();
  static readonly string[] _lastRowLabels = new string[TimerCardPanel.MaxRows];

  static Coroutine _updateCoroutine;
  static GameObject _lastHoverObject;
  static TimedTarget _currentTarget;

  static string _lastTitle;
  static string _lastStatusBadge;
  static int _lastSecondStateHash = -1;
  static bool _isMenuOpen;

  public static TimerCardPanel CardPanel { get; private set; }

  public static bool HasValidPanel() {
    return CardPanel?.Panel;
  }

  public static void ToggleTimerCardPanel() {
    DestroyPanel();

    if (IsModEnabled.Value && Hud.m_instance && Hud.m_instance.m_rootObject) {
      CreatePanel(Hud.m_instance);
    }
  }

  public static void CreatePanel(Hud hud) {
    DestroyPanel();

    if (!IsModEnabled.Value || !hud || !hud.m_rootObject) {
      return;
    }

    CardPanel = new TimerCardPanel(hud.m_rootObject.transform);
    CardPanel.RectTransform.SetPosition(TimerCardPosition.Value);
    CardPanel.PanelDragger.OnPanelDragEnd.AddListener(OnPanelDragEnd);

    _isMenuOpen = Menu.m_instance && Menu.m_instance.m_root && Menu.m_instance.m_root.gameObject.activeSelf;
    _updateCoroutine = hud.StartCoroutine(UpdateTimerCardCoroutine());

    ResetRenderCache();
    ApplyCurrentState();
  }

  public static void DestroyPanel() {
    if (_updateCoroutine != null && Hud.m_instance) {
      Hud.m_instance.StopCoroutine(_updateCoroutine);
    }

    _updateCoroutine = null;
    _lastHoverObject = null;
    _currentTarget = default;
    ResetRenderCache();

    if (CardPanel?.Panel) {
      Object.Destroy(CardPanel.Panel);
    }

    CardPanel = null;
  }

  public static void OnCrosshairUpdated(Player player) {
    if (_isMenuOpen || !HasValidPanel()) {
      return;
    }

    if (IsGameplayHoverBlocked()) {
      if (_lastHoverObject != null || _currentTarget.IsValid) {
        _lastHoverObject = null;
        _currentTarget = default;
        ResetRenderCache();
        CardPanel.SetActive(false);
      }

      return;
    }

    GameObject hoverObject = player ? player.m_hovering : null;

    if (ReferenceEquals(hoverObject, _lastHoverObject)) {
      return;
    }

    _lastHoverObject = hoverObject;
    _currentTarget = TimedTargetResolver.Resolve(hoverObject);
    ResetRenderCache();
    RefreshGameplayCard();
  }

  public static void SetMenuOpen(bool isMenuOpen) {
    _isMenuOpen = isMenuOpen;
    ResetRenderCache();
    ApplyCurrentState();
  }

  public static void SetPanelPosition(Vector2 position) {
    if (HasValidPanel()) {
      CardPanel.RectTransform.SetPosition(position);
    }
  }

  public static void RefreshPanelStyle() {
    if (!HasValidPanel()) {
      return;
    }

    CardPanel.RefreshStyle();
    ResetRenderCache();
    ApplyCurrentState();
  }

  public static void OnTimerConfigChanged() {
    if (!HasValidPanel()) {
      return;
    }

    if (Player.m_localPlayer) {
      _lastHoverObject = Player.m_localPlayer.m_hovering;
      _currentTarget = TimedTargetResolver.Resolve(_lastHoverObject);
    }

    ResetRenderCache();
    ApplyCurrentState();
  }

  static IEnumerator UpdateTimerCardCoroutine() {
    WaitForSeconds waitInterval = new(seconds: 0.2f);

    while (true) {
      yield return waitInterval;

      if (!HasValidPanel()) {
        continue;
      }

      if (_isMenuOpen) {
        if (_currentTarget.IsValid && _currentTarget.TrySample(_liveSample)) {
          RenderSample(_liveSample);
        }

        continue;
      }

      if (_currentTarget.IsValid) {
        RefreshGameplayCard();
      }
    }
  }

  static bool IsGameplayHoverBlocked() {
    return InventoryGui.IsVisible()
        || Minimap.IsOpen()
        || StoreGui.IsVisible()
        || Hud.IsPieceSelectionVisible()
        || (TextViewer.m_instance && TextViewer.m_instance.IsVisible());
  }

  static void OnPanelDragEnd(Vector2 anchoredPosition) {
    TimerCardPosition.Value = anchoredPosition;
  }

  static int GetMenuSortingOrder() {
    if (Menu.m_instance && Menu.m_instance.TryGetComponentInParent(out Canvas menuCanvas)) {
      return menuCanvas.sortingOrder;
    }

    return 10;
  }

  static void ResetRenderCache() {
    _lastTitle = null;
    _lastStatusBadge = null;
    _lastSecondStateHash = -1;

    for (int i = 0; i < _lastRowLabels.Length; i++) {
      _lastRowLabels[i] = null;
    }
  }

  static void ApplyCurrentState() {
    if (!HasValidPanel()) {
      return;
    }

    if (_isMenuOpen) {
      CardPanel.SetActive(true);
      CardPanel.SetMenuInteractive(true, GetMenuSortingOrder());

      if (_currentTarget.IsValid && _currentTarget.TrySample(_liveSample)) {
        RenderSample(_liveSample);
      } else {
        RenderMenuPreview();
      }

      return;
    }

    CardPanel.SetMenuInteractive(false);
    RefreshGameplayCard();
  }

  static void RefreshGameplayCard() {
    if (!_currentTarget.IsValid
        || IsGameplayHoverBlocked()
        || !_currentTarget.TrySample(_liveSample)
        || (_liveSample.HeaderState == TimerBarState.Paused && !ShowPausedTimers.Value)) {
      if (CardPanel.Panel.activeSelf) {
        ResetRenderCache();
        CardPanel.SetActive(false);
      }

      return;
    }

    CardPanel.SetActive(true);
    RenderSample(_liveSample);
  }

  static void RenderSample(TimerCardSample sample) {
    CardPanel.SetActiveRowCount(sample.RowCount);

    if (!string.Equals(sample.Title, _lastTitle, System.StringComparison.Ordinal)) {
      _lastTitle = sample.Title;
      CardPanel.TitleLabel.SetText(sample.Title);
    }

    Color headerColor = CardPanel.EvaluateBarColor(sample.HeaderState, sample.HeaderFill);
    CardPanel.StatusBadge.SetColor(headerColor);

    if (!string.Equals(sample.StatusBadge, _lastStatusBadge, System.StringComparison.Ordinal)) {
      _lastStatusBadge = sample.StatusBadge;
      CardPanel.StatusBadge.SetText(sample.StatusBadge);
    }

    bool secondChanged = sample.SecondStateHash != _lastSecondStateHash;
    _lastSecondStateHash = sample.SecondStateHash;

    for (int i = 0; i < sample.RowCount; i++) {
      ref TimerRowSample rowSample = ref sample.Rows[i];
      TimerRow row = CardPanel[i];

      if (!string.Equals(rowSample.Label, _lastRowLabels[i], System.StringComparison.Ordinal)) {
        _lastRowLabels[i] = rowSample.Label;
        row.NameLabel.SetText(rowSample.Label);
      }

      if (secondChanged) {
        ZeroAllocTimerText.WriteValue(row.ValueLabel, in rowSample);
      }

      row.SetProgress(
          rowSample.NormalizedFill,
          CardPanel.EvaluateBarColor(rowSample.BarState, rowSample.NormalizedFill));
    }
  }

  static void RenderMenuPreview() {
    TimerRowSample previewSample = new() {
      Label = "Remaining",
      NormalizedFill = 0.64f,
      RemainingSeconds = 754,
      PercentInt = 64,
      DisplayStyle = TimerDisplayStyle.CountdownAndPercentage,
      BarState = TimerBarState.Active,
    };

    CardPanel.SetActiveRowCount(1);
    CardPanel.TitleLabel.SetText("EggTimer");
    CardPanel.StatusBadge.SetColor(CardPanel.EvaluateBarColor(TimerBarState.Active, previewSample.NormalizedFill));
    CardPanel.StatusBadge.SetText("Preview");

    TimerRow row = CardPanel[0];
    row.NameLabel.SetText(previewSample.Label);
    ZeroAllocTimerText.WriteValue(row.ValueLabel, in previewSample);
    row.SetProgress(
        previewSample.NormalizedFill,
        CardPanel.EvaluateBarColor(previewSample.BarState, previewSample.NormalizedFill));
  }
}
