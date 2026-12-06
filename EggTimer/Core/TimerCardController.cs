namespace EggTimer;

using System.Collections;

using ComfyLib;

using UnityEngine;

using static PluginConfig;

public static class TimerCardController {
  static readonly TimerCardSample _liveSample = new();
  static readonly TimerCardSample _previewSample = CreateMenuPreviewSample();

  static Coroutine _updateCoroutine;
  static GameObject _lastHoverObject;
  static TimedTarget _currentTarget;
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

    ApplyCurrentState();
  }

  public static void DestroyPanel() {
    if (_updateCoroutine != null && Hud.m_instance) {
      Hud.m_instance.StopCoroutine(_updateCoroutine);
    }

    _updateCoroutine = null;
    _lastHoverObject = null;
    _currentTarget = default;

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
    RefreshGameplayCard();
  }

  public static void SetMenuOpen(bool isMenuOpen) {
    _isMenuOpen = isMenuOpen;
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
    CardPanel.ResetRenderCache();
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

    CardPanel.ResetRenderCache();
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
          CardPanel.Render(_liveSample);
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

  static void ApplyCurrentState() {
    if (!HasValidPanel()) {
      return;
    }

    if (_isMenuOpen) {
      CardPanel.SetActive(true);
      CardPanel.SetMenuInteractive(true, GetMenuSortingOrder());

      if (_currentTarget.IsValid && _currentTarget.TrySample(_liveSample)) {
        CardPanel.Render(_liveSample);
      } else {
        CardPanel.Render(_previewSample);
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
      CardPanel.SetActive(false);
      return;
    }

    CardPanel.SetActive(true);
    CardPanel.Render(_liveSample);
  }

  static TimerCardSample CreateMenuPreviewSample() {
    TimerCardSample sample = new() {
      Title = "EggTimer",
      StatusBadge = "Preview",
      HeaderState = TimerBarState.Active,
      HeaderFill = 0.64f,
      RowCount = 1,
    };

    sample.Rows[0] = new TimerRowSample {
      Label = "Remaining",
      NormalizedFill = 0.64f,
      RemainingSeconds = 754,
      PercentInt = 64,
      DisplayStyle = TimerDisplayStyle.CountdownAndPercentage,
      BarState = TimerBarState.Active,
    };

    return sample;
  }
}
