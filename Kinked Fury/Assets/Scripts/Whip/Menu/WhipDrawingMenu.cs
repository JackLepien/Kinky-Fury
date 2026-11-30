using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KinkedFury.Whip
{
    /// <summary>
    /// Pause-menu whip editor (uGUI, built in code at startup). The player draws on a grid panel with a static
    /// player sprite in the centre; every stroke must start on a fixed anchor ring pinned to the in-game hand,
    /// and one grid cell equals one world unit, so the drawing is shown at true scale. The finished drawing is a
    /// draft: it can be saved into the selected loadout slot (J/K/L), cleared, and slots can be deleted.
    /// While open, time is paused and the gameplay behaviours listed below are disabled.
    /// </summary>
    public class WhipDrawingMenu : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WhipLoadoutHolder loadoutHolder;
        [Tooltip("The player's sprite renderer; drawn in the drawing panel at its in-game size.")]
        [SerializeField] private SpriteRenderer playerVisual;
        [Tooltip("The player's physics root, drawn at the centre of the panel. Leave empty if the sprite renderer is the root.")]
        [SerializeField] private Transform playerRoot;
        [Tooltip("The still pose shown in the panel (for example the first idle frame). Leave empty to show the renderer's current sprite.")]
        [SerializeField] private Sprite portrait;
        [Tooltip("The in-game hand (where the whip launches). The anchor ring is pinned to the same spot on the sprite.")]
        [SerializeField] private Transform hand;
        [Tooltip("Gameplay components to switch off while the menu is open (player controller, whip attack, ...).")]
        [SerializeField] private Behaviour[] disableWhileOpen;

        [Header("Input")]
        [SerializeField] private Key toggleKey = Key.Tab;

        [Header("Drawing")]
        [Tooltip("Zoom is automatic: the panel is zoomed in as far as it can go while a maximum-length whip, drawn in any " +
                 "direction from the anchor, stays this many world units short of the panel edge.")]
        [SerializeField, Min(0f)] private float edgeMarginUnits = 0.5f;
        [Tooltip("How close (world units) to the anchor a stroke must begin.")]
        [SerializeField, Min(0.05f)] private float anchorRadius = 0.6f;
        [Tooltip("Mouse samples closer together than this (world units) are ignored.")]
        [SerializeField] private float minPointDistance = 0.05f;
        [SerializeField] private WhipStatTuning tuning = new WhipStatTuning();

        [Header("Processing (Simplify > Spline)")]
        [SerializeField] private float simplifyTolerance = 0.08f;
        [SerializeField, Min(1)] private int splineSamplesPerSegment = 8;

        private static readonly Vector2 PanelSize = new Vector2(1020f, 1020f); // canvas units; the canvas is 1080 high
        private static readonly Color CyanAccent = new Color(0f, 0.9f, 1f, 1f);
        private static readonly Color ButtonNormal = new Color(0.22f, 0.19f, 0.32f, 1f);
        private static readonly Color ButtonHighlight = new Color(0.32f, 0.28f, 0.45f, 1f);
        private static readonly Color ButtonSelected = new Color(0f, 0.42f, 0.5f, 1f);

        // UI
        private GameObject canvasRoot;
        private Canvas canvas;
        private RectTransform panelRect;
        private UILineGraphic gridMinor, gridMajor, anchorMarker, rawStroke, finalStroke;
        private Image playerImage;
        private readonly Button[] slotButtons = new Button[WhipLoadout.SlotCount];
        private readonly TMP_Text[] slotTexts = new TMP_Text[WhipLoadout.SlotCount];
        private TMP_Text statsText, statusText;

        // State
        private WhipDrawingSpace space;
        private StrokeAccumulator accumulator;
        private bool drawing;
        private WhipShape draftShape;
        private bool uiDirty;
        private float savedTimeScale = 1f;
        private float laidOutScale;          // canvas scale the panel geometry was last built for
        private Vector2 laidOutPanelCentre;  // panel centre (screen pixels) it was last built for
        private readonly List<Behaviour> disabledByMenu = new List<Behaviour>();

        public bool IsOpen { get; private set; }

        private WhipLoadout Loadout => loadoutHolder.Loadout;

        private void Awake()
        {
            if (loadoutHolder == null || playerVisual == null || hand == null)
            {
                Debug.LogError("WhipDrawingMenu needs a loadout holder, player visual, and hand assigned.", this);
                enabled = false;
                return;
            }
            BuildUi();
            canvasRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (loadoutHolder != null) Loadout.Changed += MarkUiDirty;
        }

        private void OnDisable()
        {
            if (loadoutHolder != null) Loadout.Changed -= MarkUiDirty;
            if (IsOpen) Close(); // never leave the game paused if this component is turned off while open
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard[toggleKey].wasPressedThisFrame) { if (IsOpen) Close(); else Open(); }
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) Close();

            if (!IsOpen) return;

            // J/K/L choose which slot the menu edits. (Outside the menu the same keys swing the slot.)
            for (int slot = 0; slot < WhipLoadout.SlotCount; slot++)
            {
                if (keyboard[WhipLoadoutHolder.SlotKey(slot)].wasPressedThisFrame) Loadout.Select(slot);
            }

            // A window resize changes the canvas scale and moves the panel; the pixel-snapped grid must follow.
            if (!Mathf.Approximately(canvas.scaleFactor, laidOutScale) || (Vector2)panelRect.position != laidOutPanelCentre)
            {
                LayoutPanel();
                uiDirty = true;
            }
            HandleDrawing();
            if (uiDirty) RefreshUi();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;

            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            disabledByMenu.Clear();
            foreach (Behaviour behaviour in disableWhileOpen)
            {
                if (behaviour != null && behaviour.enabled)
                {
                    behaviour.enabled = false;
                    disabledByMenu.Add(behaviour);
                }
            }
            loadoutHolder.HudVisible = false;

            drawing = false;
            accumulator = null;
            draftShape = null;
            SetStatus("Draw a whip: press on the gold ring and drag.");
            canvasRoot.SetActive(true);
            Canvas.ForceUpdateCanvases(); // lay the panel out now: the grid snapping needs its on-screen position
            LayoutPanel();
            RefreshUi();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            drawing = false;
            accumulator = null;
            canvasRoot.SetActive(false);
            Time.timeScale = savedTimeScale;
            foreach (Behaviour behaviour in disabledByMenu)
            {
                if (behaviour != null) behaviour.enabled = true;
            }
            disabledByMenu.Clear();
            loadoutHolder.HudVisible = true;
        }

        // ---------- drawing ----------

        private void HandleDrawing()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 screen = mouse.position.ReadValue();
            bool inPanel = RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, screen, null, out Vector2 local)
                           && panelRect.rect.Contains(local);

            if (mouse.leftButton.wasPressedThisFrame && inPanel)
            {
                if (space.IsNearAnchor(local, anchorRadius)) BeginStroke();
                else SetStatus("Start the line on the gold anchor ring.");
            }
            else if (drawing && mouse.leftButton.isPressed)
            {
                // Clamp so dragging outside the panel keeps drawing along its edge instead of dropping the stroke.
                Rect bounds = panelRect.rect;
                Vector2 clamped = new Vector2(Mathf.Clamp(local.x, bounds.xMin, bounds.xMax),
                                              Mathf.Clamp(local.y, bounds.yMin, bounds.yMax));
                accumulator.Add(space.ToUnits(clamped));
                uiDirty = true;
            }

            if (drawing && mouse.leftButton.wasReleasedThisFrame) FinishStroke();
        }

        private void BeginStroke()
        {
            accumulator = new StrokeAccumulator(tuning.maxLength, minPointDistance);
            accumulator.Begin(Vector2.zero); // the first point is exactly the anchor
            drawing = true;
            draftShape = null;
            SetStatus("");
        }

        private void FinishStroke()
        {
            drawing = false;
            List<Vector2> processed = WhipStrokeProcessing.Process(accumulator.Points, simplifyTolerance, splineSamplesPerSegment);
            WhipStats stats = WhipStatCalculator.Calculate(processed, tuning);
            // The length that counts is the processed whip's (smoothing can shave a little off the raw stroke).
            bool longEnough = stats.Length >= tuning.MinLength;
            draftShape = longEnough ? WhipShape.FromPoints(processed, stats) : null;
            accumulator = null;
            if (draftShape != null)
            {
                SetStatus($"Drawing ready. Save it to slot {WhipLoadoutHolder.SlotLabel(Loadout.Selected)}.");
            }
            else
            {
                SetStatus($"Too short: {stats.Length:0.0} of the {tuning.MinLength:0.0} minimum. Draw a longer line.");
            }
            uiDirty = true;
        }

        // ---------- button actions ----------

        private void SaveToSelectedSlot()
        {
            if (draftShape == null) { SetStatus("Nothing to save. Draw a whip first."); return; }
            string label = WhipLoadoutHolder.SlotLabel(Loadout.Selected);
            Loadout.SetShape(Loadout.Selected, draftShape); // overwrites whatever was in the slot
            draftShape = null;
            SetStatus($"Saved to slot {label}.");
        }

        private void ClearDrawing()
        {
            drawing = false;
            accumulator = null;
            draftShape = null;
            SetStatus("Drawing cleared.");
            uiDirty = true;
        }

        private void DeleteSelectedSlot()
        {
            string label = WhipLoadoutHolder.SlotLabel(Loadout.Selected);
            if (Loadout.GetShape(Loadout.Selected) == null) { SetStatus($"Slot {label} is already empty."); return; }
            Loadout.Clear(Loadout.Selected);
            SetStatus($"Deleted slot {label}.");
        }

        // ---------- refresh ----------

        private void MarkUiDirty() => uiDirty = true;

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }

        private void RefreshUi()
        {
            uiDirty = false;

            // Slot buttons.
            for (int i = 0; i < WhipLoadout.SlotCount; i++)
            {
                WhipShape saved = Loadout.GetShape(i);
                string contents = saved == null ? "Empty" : $"Length {saved.Stats.Length:0.0}   Height {saved.Stats.Height:0.0}";
                slotTexts[i].text = $"{WhipLoadoutHolder.SlotLabel(i)}   {contents}";
                ColorBlock colors = slotButtons[i].colors;
                colors.normalColor = i == Loadout.Selected ? ButtonSelected : ButtonNormal;
                colors.highlightedColor = i == Loadout.Selected ? ButtonSelected : ButtonHighlight;
                slotButtons[i].colors = colors;
            }

            // What the canvas shows: the stroke being drawn, else the draft, else the selected slot's saved whip.
            WhipShape shown = draftShape ?? Loadout.GetShape(Loadout.Selected);

            rawStroke.Clear();
            if (drawing && accumulator != null) rawStroke.AddPath(ToPixels(accumulator.Points));
            rawStroke.Apply();

            finalStroke.Clear();
            if (!drawing && shown != null) finalStroke.AddPath(ToPixels(shown.LocalPoints));
            finalStroke.Apply();

            string slotLabel = WhipLoadoutHolder.SlotLabel(Loadout.Selected);
            if (drawing && accumulator != null)
            {
                string cap = accumulator.IsCapped ? "  (LENGTH CAP)" : "";
                statsText.text = $"Drawing...\nLength {accumulator.Length:0.0} / {tuning.maxLength:0.0}{cap}\nMinimum {tuning.MinLength:0.0}";
            }
            else if (shown != null)
            {
                WhipStats s = shown.Stats;
                string header = draftShape != null ? "Draft (not saved)" : $"Slot {slotLabel} (saved)";
                statsText.text = $"{header}\n" +
                                 $"Length {s.Length:0.0} / {tuning.maxLength:0.0} (min {tuning.MinLength:0.0})\n" +
                                 $"Width {s.Width:0.0}   Height {s.Height:0.0}\n" +
                                 $"Defense {s.Defense:0.00}\n" +
                                 $"Hitbox radius {s.HitboxRadius:0.00}\n" +
                                 $"Damage: root {s.Zones.DamageAt(0f, s.Length):0.#}, body {s.Zones.BaseDamage:0.#}, tip {s.Zones.DamageAt(s.Length, s.Length):0.#}";
            }
            else
            {
                statsText.text = $"Slot {slotLabel} is empty.\nDraw a whip to see its stats.";
            }
        }

        private List<Vector2> ToPixels(IReadOnlyList<Vector2> unitPoints)
        {
            var pixels = new List<Vector2>(unitPoints.Count);
            for (int i = 0; i < unitPoints.Count; i++) pixels.Add(space.ToPixels(unitPoints[i]));
            return pixels;
        }

        // ---------- panel layout (anchor-dependent parts, rebuilt on every open) ----------

        private void LayoutPanel()
        {
            float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;

            // The anchor sits where the hand is relative to the player, in the same facing-right frame the
            // drawn whip uses, so what the player sees here is where the whip will leave the character.
            Transform origin = playerRoot != null ? playerRoot : playerVisual.transform;
            Vector2 handOffset = hand.position - origin.position;

            // Zoom as far as the panel allows while a full-length whip still fits with the configured margin.
            float fitUnitPixels = WhipDrawingSpace.FitPixelsPerUnit(PanelSize, handOffset, tuning.maxLength, edgeMarginUnits);

            // One whip unit must also span a whole number of screen pixels, or grid cells come out different
            // widths. Rounding DOWN keeps the margin at least as large as requested. Everything (anchor ring,
            // stroke input, sprite size) uses this same scale, so proportions stay true.
            float cellScreenPixels = Mathf.Max(2f, Mathf.Floor(fitUnitPixels * scale));
            float unitPixels = cellScreenPixels / scale; // canvas units per whip unit
            space = new WhipDrawingSpace(unitPixels, handOffset * unitPixels);
            laidOutScale = canvas.scaleFactor;
            laidOutPanelCentre = panelRect.position;

            // Player sprite at its in-game size, with its pivot where the sprite's pivot sits relative to the
            // player's root in the game, so the hand lands on the same spot of the art as it does in play.
            Sprite sprite = portrait != null ? portrait : playerVisual.sprite;
            Vector3 spriteScale = playerVisual.transform.lossyScale;
            Vector2 worldSize;
            Vector2 imagePivot;
            if (sprite != null)
            {
                worldSize = sprite.rect.size / sprite.pixelsPerUnit;
                imagePivot = sprite.pivot / sprite.rect.size;
            }
            else
            {
                worldSize = Vector2.one; // no sprite: a plain 1x1-unit block scaled by the transform
                imagePivot = new Vector2(0.5f, 0.5f);
            }
            playerImage.sprite = sprite;
            playerImage.color = playerVisual.color;
            playerImage.rectTransform.pivot = imagePivot;
            playerImage.rectTransform.sizeDelta =
                new Vector2(worldSize.x * Mathf.Abs(spriteScale.x), worldSize.y * Mathf.Abs(spriteScale.y)) * unitPixels;
            Vector2 spriteOffset = playerVisual.transform.position - origin.position;
            playerImage.rectTransform.anchoredPosition = spriteOffset * unitPixels;

            // Grid lines are aligned to the anchor, so a cell is one unit measured from the hand. Each line is
            // exactly one screen pixel wide and centred on a pixel (floor + 0.5); a line centred on a pixel
            // boundary would smear across two pixels and look thicker or fainter than its neighbours.
            gridMinor.Clear();
            gridMajor.Clear();
            gridMinor.Thickness = gridMajor.Thickness = 1f / scale;
            Vector2 half = PanelSize * 0.5f;
            Vector2 anchor = space.AnchorPixels;
            Vector2 panelCentre = laidOutPanelCentre;
            for (int k = Mathf.CeilToInt((-half.x - anchor.x) / unitPixels); anchor.x + k * unitPixels <= half.x; k++)
            {
                float x = WhipDrawingSpace.GridLineCoordinate(panelCentre.x, anchor.x, k, cellScreenPixels, scale);
                (k % 5 == 0 ? gridMajor : gridMinor).AddPath(new[] { new Vector2(x, -half.y), new Vector2(x, half.y) });
            }
            for (int k = Mathf.CeilToInt((-half.y - anchor.y) / unitPixels); anchor.y + k * unitPixels <= half.y; k++)
            {
                float y = WhipDrawingSpace.GridLineCoordinate(panelCentre.y, anchor.y, k, cellScreenPixels, scale);
                (k % 5 == 0 ? gridMajor : gridMinor).AddPath(new[] { new Vector2(-half.x, y), new Vector2(half.x, y) });
            }
            gridMinor.Apply();
            gridMajor.Apply();

            // Anchor ring plus centre dot.
            anchorMarker.Clear();
            const int ringSegments = 32;
            var ring = new List<Vector2>(ringSegments + 1);
            for (int i = 0; i <= ringSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / ringSegments;
                ring.Add(anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * anchorRadius * unitPixels);
            }
            anchorMarker.AddPath(ring);
            anchorMarker.AddPath(new[] { anchor });
            anchorMarker.Apply();
        }

        // ---------- UI construction ----------

        private void BuildUi()
        {
            EnsureEventSystem();

            canvasRoot = new GameObject("Whip Drawing Menu UI", typeof(RectTransform));
            canvasRoot.transform.SetParent(transform, false);
            canvas = canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            // The canvas is scaled to the window, so images would otherwise sit on fractional screen pixels.
            // Pixel Perfect snaps their rects to whole pixels. (Text is TextMeshPro, which stays sharp at any
            // scale; UILineGraphic builds its own vertices and snaps the grid itself, so it is unaffected.)
            canvas.pixelPerfect = true;
            var scaler = canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f; // the panel is tall, so match height keeps it fully visible
            canvasRoot.AddComponent<GraphicRaycaster>();

            Image dim = NewImage("Dim", canvasRoot.transform, new Color(0.04f, 0.02f, 0.09f, 0.94f));
            Stretch(dim.rectTransform);

            // Layout model: a centred horizontal row [drawing panel | side column]; the side column is a vertical stack.
            RectTransform row = NewRect("Content", canvasRoot.transform);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0.5f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 24f;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            row.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image panel = NewImage("Drawing Panel", row, new Color(0.09f, 0.07f, 0.15f, 1f));
            panelRect = panel.rectTransform;
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            SetPreferredSize(panelRect, PanelSize.x, PanelSize.y);
            gridMinor = NewLines("Grid", panelRect, new Color(1f, 1f, 1f, 0.07f), 1f);
            gridMajor = NewLines("Grid Major", panelRect, new Color(1f, 1f, 1f, 0.2f), 2f);
            playerImage = NewImage("Player", panelRect, Color.white);
            playerImage.raycastTarget = false;
            rawStroke = NewLines("Raw Stroke", panelRect, new Color(0.65f, 0.4f, 0.95f, 0.6f), 3f);
            finalStroke = NewLines("Whip Stroke", panelRect, CyanAccent, 5f);
            anchorMarker = NewLines("Anchor", panelRect, new Color(1f, 0.82f, 0.2f, 1f), 3f);

            RectTransform side = NewRect("Side Column", row);
            SetPreferredSize(side, 420f, PanelSize.y);
            var sideLayout = side.gameObject.AddComponent<VerticalLayoutGroup>();
            sideLayout.spacing = 12f;
            sideLayout.childControlWidth = sideLayout.childControlHeight = true;
            sideLayout.childForceExpandWidth = true;
            sideLayout.childForceExpandHeight = false;

            NewLabel("Title", side, "Whip Drawing", 34, FontStyles.Bold, 50f);
            for (int i = 0; i < WhipLoadout.SlotCount; i++)
            {
                int slot = i;
                slotButtons[i] = NewButton($"Slot {i + 1}", side, 64f, () => Loadout.Select(slot), out slotTexts[i]);
                slotTexts[i].alignment = TextAlignmentOptions.MidlineLeft;
                slotTexts[i].rectTransform.offsetMin = new Vector2(16f, 0f);
            }
            statsText = NewLabel("Stats", side, "", 22, FontStyles.Normal, 190f);
            statusText = NewLabel("Status", side, "", 20, FontStyles.Italic, 70f);
            statusText.color = new Color(1f, 0.82f, 0.2f, 1f);

            NewButton("Save", side, 56f, SaveToSelectedSlot, out TMP_Text saveLabel);
            saveLabel.text = "Save to selected slot";
            NewButton("Clear", side, 56f, ClearDrawing, out TMP_Text clearLabel);
            clearLabel.text = "Clear drawing";
            NewButton("Delete", side, 56f, DeleteSelectedSlot, out TMP_Text deleteLabel);
            deleteLabel.text = "Delete selected slot";
            NewButton("Close", side, 56f, Close, out TMP_Text closeLabel);
            closeLabel.text = "Close menu";

            TMP_Text hint = NewLabel("Hint", side, $"J / K / L select a slot.   {toggleKey} or Esc closes.", 18, FontStyles.Normal, 50f);
            hint.color = new Color(1f, 1f, 1f, 0.6f);
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            // The project uses the Input System only, so the legacy StandaloneInputModule would not work.
            eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private UILineGraphic NewLines(string name, Transform parent, Color color, float thickness)
        {
            var lines = NewRect(name, parent).gameObject.AddComponent<UILineGraphic>();
            Stretch(lines.rectTransform); // same size and centre pivot as the panel, so local coordinates match
            lines.color = color;
            lines.Thickness = thickness;
            lines.raycastTarget = false;
            return lines;
        }

        private static TMP_Text NewLabel(string name, Transform parent, string text, float size, FontStyles style, float height)
        {
            var label = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = size;
            label.fontStyle = style;
            label.text = text;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            label.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return label;
        }

        private Button NewButton(string name, Transform parent, float height, UnityEngine.Events.UnityAction onClick, out TMP_Text label)
        {
            Image background = NewImage(name, parent, Color.white); // white so the Button's tint colours show true
            background.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = ButtonNormal;
            colors.highlightedColor = ButtonHighlight;
            colors.pressedColor = new Color(0.15f, 0.13f, 0.22f, 1f);
            colors.selectedColor = ButtonNormal;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            var buttonLabel = NewRect("Label", background.transform).gameObject.AddComponent<TextMeshProUGUI>();
            Stretch(buttonLabel.rectTransform);
            buttonLabel.fontSize = 22;
            buttonLabel.color = Color.white;
            buttonLabel.alignment = TextAlignmentOptions.Center;
            buttonLabel.raycastTarget = false;
            label = buttonLabel;
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetPreferredSize(RectTransform rect, float width, float height)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
        }
    }
}
