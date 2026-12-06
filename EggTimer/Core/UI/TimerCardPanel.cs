namespace EggTimer;

using System;

using ComfyLib;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

using static PluginConfig;

public sealed class TimerCardPanel {
  public const int MaxRows = 6;
  public const float HorizontalPadding = 10f;
  public const float VerticalPadding = 8f;
  public const float HeaderBottomSpacing = 6f;
  public const float RowSpacing = 6f;

  static readonly Color _titleTextColor = new(1f, 0.855f, 0.42f, 1f);
  static readonly Color _dragHintColor = new(0.8f, 0.8f, 0.8f, 0.65f);

  public GameObject Panel { get; private set; }
  public RectTransform RectTransform { get; private set; }
  public Image Background { get; private set; }

  public Canvas SubCanvas { get; private set; }
  public GraphicRaycaster Raycaster { get; private set; }
  public CanvasGroup CanvasGroup { get; private set; }
  public PanelDragger PanelDragger { get; private set; }

  public TextMeshProUGUI TitleLabel { get; private set; }
  public TextMeshProUGUI StatusBadge { get; private set; }
  public TextMeshProUGUI DragHintLabel { get; private set; }

  readonly TimerRow[] _rows = new TimerRow[MaxRows];
  int _activeRowCount = 1;
  bool _showDragHint;
  string _lastTitle;
  string _lastStatusBadge;

  public TimerCardPanel(Transform parentTransform) {
    Panel = CreatePanel(parentTransform);
    RectTransform = Panel.GetComponent<RectTransform>();
    Background = Panel.GetComponent<Image>();

    SubCanvas = Panel.GetComponent<Canvas>();
    Raycaster = Panel.GetComponent<GraphicRaycaster>();
    CanvasGroup = Panel.GetComponent<CanvasGroup>();
    PanelDragger = Panel.GetComponent<PanelDragger>();

    TitleLabel = CreateHeaderLabel(RectTransform, "Title", TextAlignmentOptions.MidlineLeft, _titleTextColor);
    StatusBadge = CreateHeaderLabel(RectTransform, "StatusBadge", TextAlignmentOptions.MidlineRight, Color.white);

    for (int i = 0; i < MaxRows; i++) {
      _rows[i] = new TimerRow(RectTransform, i);
      _rows[i].Container.SetActive(i == 0);
    }

    DragHintLabel = CreateDragHintLabel(RectTransform);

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
    _lastTitle = null;
    _lastStatusBadge = null;

    for (int i = 0; i < MaxRows; i++) {
      _rows[i].ResetCache();
    }
  }

  public void Render(TimerCardSample sample) {
    SetActiveRowCount(sample.RowCount);

    if (!string.Equals(sample.Title, _lastTitle, StringComparison.Ordinal)) {
      _lastTitle = sample.Title;
      TitleLabel.SetText(sample.Title);
    }

    StatusBadge.SetColor(EvaluateBarColor(sample.HeaderState, sample.HeaderFill));

    if (!string.Equals(sample.StatusBadge, _lastStatusBadge, StringComparison.Ordinal)) {
      _lastStatusBadge = sample.StatusBadge;
      StatusBadge.SetText(sample.StatusBadge);
    }

    for (int i = 0; i < sample.RowCount; i++) {
      ref TimerRowSample rowSample = ref sample.Rows[i];
      _rows[i].Render(in rowSample, EvaluateBarColor(rowSample.BarState, rowSample.NormalizedFill));
    }
  }

  public void SetActiveRowCount(int rowCount) {
    int clampedCount = Mathf.Clamp(rowCount, 1, MaxRows);
    bool countChanged = clampedCount != _activeRowCount;
    _activeRowCount = clampedCount;

    for (int i = 0; i < MaxRows; i++) {
      bool shouldBeActive = i < clampedCount;

      if (_rows[i].Container.activeSelf != shouldBeActive) {
        _rows[i].Container.SetActive(shouldBeActive);
      }
    }

    if (countChanged) {
      RecalculateLayout();
    }
  }

  public void SetMenuInteractive(bool isMenuOpen, int menuSortingOrder = 0) {
    _showDragHint = isMenuOpen;

    if (SubCanvas && Panel && Panel.activeInHierarchy) {
      SubCanvas.overrideSorting = isMenuOpen;

      if (isMenuOpen) {
        SubCanvas.sortingOrder = menuSortingOrder + 1;
      }
    }

    Raycaster.enabled = isMenuOpen;
    CanvasGroup.SetBlocksRaycasts(isMenuOpen);
    PanelDragger.enabled = isMenuOpen;

    if (DragHintLabel.gameObject.activeSelf != isMenuOpen) {
      DragHintLabel.gameObject.SetActive(isMenuOpen);
    }

    RecalculateLayout();
  }

  public void RefreshStyle() {
    Background.SetColor(TimerCardBackgroundColor.Value);
    RecalculateLayout();
  }

  static Color EvaluateBarColor(TimerBarState state, float normalizedFill) {
    return state switch {
      TimerBarState.Active => Color.Lerp(ActiveStartColor.Value, ActiveEndColor.Value, Mathf.Clamp01(normalizedFill)),
      TimerBarState.Complete => ActiveEndColor.Value,
      TimerBarState.Danger => DangerColor.Value,
      TimerBarState.Paused => PausedColor.Value,
      _ => ActiveStartColor.Value,
    };
  }

  void RecalculateLayout() {
    int fontSize = TimerCardFontSize.Value;
    int badgeFontSize = Mathf.Max(10, fontSize - 1);
    int hintFontSize = Mathf.Max(10, fontSize - 2);
    bool showBar = ShowProgressBar.Value;

    float headerHeight = fontSize + 6f;
    float labelHeight = fontSize + 4f;
    float singleRowHeight = showBar ? (labelHeight + TimerRow.BarTopGap + TimerRow.BarHeight) : labelHeight;

    TitleLabel.SetFontSize(fontSize);
    TitleLabel.rectTransform
        .SetPosition(new(0f, -VerticalPadding))
        .SetSizeDelta(new(-(HorizontalPadding * 2f), headerHeight));

    StatusBadge.SetFontSize(badgeFontSize);
    StatusBadge.rectTransform
        .SetPosition(new(0f, -VerticalPadding))
        .SetSizeDelta(new(-(HorizontalPadding * 2f), headerHeight));

    float cursorY = VerticalPadding + headerHeight + HeaderBottomSpacing;

    for (int i = 0; i < _activeRowCount; i++) {
      _rows[i].SetStyle(fontSize, showBar, HorizontalPadding, cursorY);
      cursorY += singleRowHeight;

      if (i + 1 < _activeRowCount) {
        cursorY += RowSpacing;
      }
    }

    if (_showDragHint) {
      float hintHeight = hintFontSize + 4f;
      cursorY += RowSpacing;

      DragHintLabel.SetFontSize(hintFontSize);
      DragHintLabel.rectTransform
          .SetPosition(new(0f, -cursorY))
          .SetSizeDelta(new(-(HorizontalPadding * 2f), hintHeight));

      cursorY += hintHeight;
    }

    float totalHeight = cursorY + VerticalPadding;
    RectTransform.SetSizeDelta(new(TimerCardWidth.Value, totalHeight));
  }

  static GameObject CreatePanel(Transform parentTransform) {
    GameObject panel = new("TimerCard.Panel", typeof(RectTransform));
    panel.transform.SetParent(parentTransform, worldPositionStays: false);

    panel.GetComponent<RectTransform>()
        .SetAnchorMin(new(0.5f, 0.5f))
        .SetAnchorMax(new(0.5f, 0.5f))
        .SetPivot(new(0.5f, 0.5f))
        .SetPosition(TimerCardPosition.Value)
        .SetSizeDelta(new(TimerCardWidth.Value, 64f));

    panel.AddComponent<Image>()
        .SetColor(TimerCardBackgroundColor.Value)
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

  static TextMeshProUGUI CreateHeaderLabel(
      Transform parentTransform, string name, TextAlignmentOptions alignment, Color color) {
    TextMeshProUGUI label = UIBuilder.CreateTMPLabel(parentTransform);

    label
        .SetName(name)
        .SetAlignment(alignment)
        .SetColor(color)
        .SetRaycastTarget(false);

    label.rectTransform
        .SetAnchorMin(Vector2.up)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0.5f, 1f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(-20f, 20f));

    return label;
  }

  static TextMeshProUGUI CreateDragHintLabel(Transform parentTransform) {
    TextMeshProUGUI label = UIBuilder.CreateTMPLabel(parentTransform);

    label
        .SetName("DragHint")
        .SetAlignment(TextAlignmentOptions.Midline)
        .SetColor(_dragHintColor)
        .SetRaycastTarget(false)
        .SetText("Drag to move");

    label.rectTransform
        .SetAnchorMin(Vector2.up)
        .SetAnchorMax(Vector2.one)
        .SetPivot(new(0.5f, 1f))
        .SetPosition(Vector2.zero)
        .SetSizeDelta(new(-20f, 16f));

    label.gameObject.SetActive(false);

    return label;
  }
}
