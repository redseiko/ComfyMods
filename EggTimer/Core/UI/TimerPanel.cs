namespace EggTimer;

using ComfyLib;

using UnityEngine;
using UnityEngine.UI;

using static PluginConfig;

public sealed class TimerPanel {
  public const float HorizontalPadding = 10f;
  public const float VerticalPadding = 8f;
  public const float HeaderBottomSpacing = 6f;
  public const float RowSpacing = 6f;

  public GameObject Panel { get; private set; }
  public RectTransform RectTransform { get; private set; }
  public Image Background { get; private set; }

  public Canvas SubCanvas { get; private set; }
  public GraphicRaycaster Raycaster { get; private set; }
  public CanvasGroup CanvasGroup { get; private set; }
  public PanelDragger PanelDragger { get; private set; }

  public TimerHeader Header { get; private set; }
  public TimerDragHint DragHint { get; private set; }

  readonly TimerRow[] _rows = new TimerRow[TimerInfo.MaxRows];
  int _activeRowCount = 1;
  PanelGrowDirection _growDirection;

  public TimerPanel(Transform parentTransform) {
    _growDirection = TimerPanelGrowDirection.Value;

    Panel = CreatePanel(parentTransform, _growDirection);
    RectTransform = Panel.GetComponent<RectTransform>();
    Background = Panel.GetComponent<Image>();

    SubCanvas = Panel.GetComponent<Canvas>();
    Raycaster = Panel.GetComponent<GraphicRaycaster>();
    CanvasGroup = Panel.GetComponent<CanvasGroup>();
    PanelDragger = Panel.GetComponent<PanelDragger>();

    Header = new TimerHeader(RectTransform);

    for (int i = 0; i < TimerInfo.MaxRows; i++) {
      _rows[i] = new TimerRow(RectTransform, i);
      _rows[i].SetVisible(i == 0);
    }

    DragHint = new TimerDragHint(RectTransform);

    SetActiveRowCount(1);
    RefreshStyle();
    SetMenuInteractive(false);
  }

  public void SetActive(bool active) {
    if (Panel && Panel.activeSelf != active) {
      Panel.SetActive(active);
    }
  }

  public void ResetRenderCache() {
    Header.ResetCache();

    for (int i = 0; i < TimerInfo.MaxRows; i++) {
      _rows[i].ResetCache();
    }
  }

  public void Render(TimerInfo info) {
    SetActiveRowCount(info.RowCount);
    Header.Render(info.Title, info.StatusText, TimerPalette.GetStatusColor(info.HeaderStatus, info.HeaderFill));

    for (int i = 0; i < info.RowCount; i++) {
      ref TimerRowInfo rowInfo = ref info.Rows[i];
      _rows[i].Render(in rowInfo, TimerPalette.GetStatusColor(rowInfo.Status, rowInfo.NormalizedFill));
    }
  }

  public void SetActiveRowCount(int rowCount) {
    int clampedCount = Mathf.Clamp(rowCount, 1, TimerInfo.MaxRows);
    bool countChanged = clampedCount != _activeRowCount;
    _activeRowCount = clampedCount;

    for (int i = 0; i < TimerInfo.MaxRows; i++) {
      _rows[i].SetVisible(i < clampedCount);
    }

    if (countChanged) {
      RecalculateLayout();
    }
  }

  public Vector2 SetGrowDirection(PanelGrowDirection growDirection) {
    Vector2 oldPivot = RectTransform.pivot;
    Vector2 newPivot = GetPivot(growDirection);
    Vector2 size = RectTransform.sizeDelta;

    Vector2 adjustedPosition =
        RectTransform.anchoredPosition
        + new Vector2((newPivot.x - oldPivot.x) * size.x, (newPivot.y - oldPivot.y) * size.y);

    _growDirection = growDirection;
    RectTransform
        .SetPivot(newPivot)
        .SetPosition(adjustedPosition);

    DragHint.SetStyle(TimerPanelFontSize.Value, _growDirection);
    return adjustedPosition;
  }

  public void SetMenuInteractive(bool isMenuOpen, int menuSortingOrder = 0) {
    if (SubCanvas && Panel && Panel.activeInHierarchy) {
      SubCanvas.overrideSorting = isMenuOpen;

      if (isMenuOpen) {
        SubCanvas.sortingOrder = menuSortingOrder + 1;
      }
    }

    Raycaster.enabled = isMenuOpen;
    CanvasGroup.SetBlocksRaycasts(isMenuOpen);
    PanelDragger.enabled = isMenuOpen;
    DragHint.SetVisible(isMenuOpen);
  }

  public void RefreshStyle() {
    Background.SetColor(TimerPanelBackgroundColor.Value);
    RecalculateLayout();
  }

  void RecalculateLayout() {
    int fontSize = TimerPanelFontSize.Value;
    bool showBar = ShowProgressBar.Value;

    float cursorY = VerticalPadding;
    cursorY += Header.SetStyle(fontSize, HorizontalPadding, cursorY) + HeaderBottomSpacing;

    for (int i = 0; i < _activeRowCount; i++) {
      cursorY += _rows[i].SetStyle(fontSize, showBar, HorizontalPadding, cursorY);

      if (i + 1 < _activeRowCount) {
        cursorY += RowSpacing;
      }
    }

    RectTransform.SetSizeDelta(new(TimerPanelWidth.Value, cursorY + VerticalPadding));
    DragHint.SetStyle(fontSize, _growDirection);
  }

  static Vector2 GetPivot(PanelGrowDirection growDirection) {
    return growDirection == PanelGrowDirection.BottomUp ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 1f);
  }

  static GameObject CreatePanel(Transform parentTransform, PanelGrowDirection growDirection) {
    GameObject panel = new("TimerPanel", typeof(RectTransform));
    panel.transform.SetParent(parentTransform, worldPositionStays: false);

    panel.GetComponent<RectTransform>()
        .SetAnchorMin(new(0.5f, 0.5f))
        .SetAnchorMax(new(0.5f, 0.5f))
        .SetPivot(GetPivot(growDirection))
        .SetPosition(TimerPanelPosition.Value)
        .SetSizeDelta(new(TimerPanelWidth.Value, 64f));

    panel.AddComponent<Image>()
        .SetColor(TimerPanelBackgroundColor.Value)
        .SetRaycastTarget(true);

    Canvas subCanvas = panel.AddComponent<Canvas>();
    subCanvas.overrideSorting = false;

    panel.AddComponent<GraphicRaycaster>();

    panel.AddComponent<CanvasGroup>()
        .SetBlocksRaycasts(false);

    PanelDragger dragger = panel.AddComponent<PanelDragger>();
    dragger.SetTargetRectTransform(panel.GetComponent<RectTransform>());

    return panel;
  }
}
