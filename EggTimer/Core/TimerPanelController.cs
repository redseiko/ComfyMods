namespace EggTimer;

using System.Collections;

using ComfyLib;

using UnityEngine;

using static PluginConfig;

public static class TimerPanelController {
  static readonly TimerInfo _liveInfo = new();
  static readonly TimerInfo _previewInfo = TimerInfo.CreatePreview();

  static Coroutine _updateCoroutine;
  static GameObject _lastHoverObject;
  static TimerTarget _currentTarget;
  static bool _isMenuOpen;
  static int _menuSortingOrder = 10;

  public static TimerPanel TimerPanel { get; private set; }

  public static bool HasValidPanel() {
    return TimerPanel?.Panel;
  }

  public static void ToggleTimerPanel() {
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

    TimerPanel = new TimerPanel(hud.m_rootObject.transform);
    TimerPanel.RectTransform.SetPosition(TimerPanelPosition.Value);
    TimerPanel.PanelDragger.OnPanelDragEnd.AddListener(OnPanelDragEnd);

    _isMenuOpen = Menu.m_instance && Menu.m_instance.m_root && Menu.m_instance.m_root.gameObject.activeSelf;
    _updateCoroutine = hud.StartCoroutine(UpdateTimerPanelCoroutine());

    ApplyCurrentState();
  }

  public static void DestroyPanel() {
    if (_updateCoroutine != null && Hud.m_instance) {
      Hud.m_instance.StopCoroutine(_updateCoroutine);
    }

    _updateCoroutine = null;
    _lastHoverObject = null;
    _currentTarget = default;

    if (TimerPanel?.Panel) {
      Object.Destroy(TimerPanel.Panel);
    }

    TimerPanel = null;
  }

  public static void OnCrosshairUpdated(Player player) {
    if (_isMenuOpen || !HasValidPanel()) {
      return;
    }

    if (IsGameplayHoverBlocked()) {
      if (_lastHoverObject != null || _currentTarget.IsValid) {
        _lastHoverObject = null;
        _currentTarget = default;
        TimerPanel.SetActive(false);
      }

      return;
    }

    GameObject hoverObject = player ? player.m_hovering : null;

    if (ReferenceEquals(hoverObject, _lastHoverObject)) {
      return;
    }

    _lastHoverObject = hoverObject;
    _currentTarget = HoverTargetSelector.Select(hoverObject);
    RefreshGameplayPanel();
  }

  public static void SetMenuOpen(bool isMenuOpen, int menuSortingOrder = 10) {
    _isMenuOpen = isMenuOpen;

    if (isMenuOpen) {
      _menuSortingOrder = menuSortingOrder;
    }

    ApplyCurrentState();
  }

  public static void SetPanelPosition(Vector2 position) {
    if (HasValidPanel()) {
      TimerPanel.RectTransform.SetPosition(position);
    }
  }

  public static void SetPanelGrowDirection(PanelGrowDirection growDirection) {
    if (HasValidPanel()) {
      Vector2 adjustedPosition = TimerPanel.SetGrowDirection(growDirection);
      TimerPanelPosition.Value = adjustedPosition;
    }
  }

  public static void RefreshPanelStyle() {
    if (!HasValidPanel()) {
      return;
    }

    TimerPanel.RefreshStyle();
    TimerPanel.ResetRenderCache();
    ApplyCurrentState();
  }

  public static void OnTimerConfigChanged() {
    if (!HasValidPanel()) {
      return;
    }

    if (Player.m_localPlayer) {
      _lastHoverObject = Player.m_localPlayer.m_hovering;
      _currentTarget = HoverTargetSelector.Select(_lastHoverObject);
    }

    TimerPanel.ResetRenderCache();
    ApplyCurrentState();
  }

  static IEnumerator UpdateTimerPanelCoroutine() {
    WaitForSeconds waitInterval = new(seconds: 0.2f);

    while (true) {
      yield return waitInterval;

      if (!HasValidPanel()) {
        continue;
      }

      if (_isMenuOpen) {
        if (_currentTarget.IsValid && _currentTarget.TryRead(_liveInfo)) {
          TimerPanel.Render(_liveInfo);
        }

        continue;
      }

      if (_currentTarget.IsValid) {
        RefreshGameplayPanel();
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
    TimerPanelPosition.Value = anchoredPosition;
  }

  static void ApplyCurrentState() {
    if (!HasValidPanel()) {
      return;
    }

    if (_isMenuOpen) {
      TimerPanel.SetActive(true);
      TimerPanel.SetMenuInteractive(true, _menuSortingOrder);

      if (_currentTarget.IsValid && _currentTarget.TryRead(_liveInfo)) {
        TimerPanel.Render(_liveInfo);
      } else {
        TimerPanel.Render(_previewInfo);
      }

      return;
    }

    TimerPanel.SetMenuInteractive(false);
    RefreshGameplayPanel();
  }

  static void RefreshGameplayPanel() {
    if (!_currentTarget.IsValid
        || IsGameplayHoverBlocked()
        || !_currentTarget.TryRead(_liveInfo)
        || (_liveInfo.HeaderStatus == TimerStatus.Paused && !ShowPausedTimers.Value)) {
      TimerPanel.SetActive(false);
      return;
    }

    TimerPanel.SetActive(true);
    TimerPanel.Render(_liveInfo);
  }
}
