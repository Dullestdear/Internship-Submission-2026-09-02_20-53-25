using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The entire battle interface, built at runtime: phase banner, objective counter,
// selected unit card, hint line, End Turn button and the victory/defeat panel.
// Damage numbers are world anchored labels that float up and fade out.

public class BattleHUD : MonoBehaviour
{
    public static BattleHUD Instance { get; private set; }

    private static readonly Color PlayerAccent = new Color(0.29f, 0.85f, 0.55f);
    private static readonly Color EnemyAccent = new Color(0.95f, 0.38f, 0.32f);
    private static readonly Color GoldText = new Color(1f, 0.82f, 0.40f);
    private static readonly Color PanelColour = new Color(0.055f, 0.065f, 0.09f, 0.90f);
    private static readonly Color BarColour = new Color(0.14f, 0.16f, 0.20f, 0.95f);
    private static readonly Color SoftText = new Color(0.80f, 0.84f, 0.90f);
    private static readonly Color DimText = new Color(0.55f, 0.60f, 0.66f);

    private const float PopupLife = 0.9f;
    private const float HealthBarWidth = 302f;

    private class FloatingPopup
    {
        public TextMeshProUGUI Text;
        public RectTransform Rect;
        public Vector3 World;
        public float Age;
    }

    private TurnManager director;
    private Canvas canvas;
    private RectTransform popupLayer;
    private readonly List<FloatingPopup> popups = new List<FloatingPopup>();

    private TextMeshProUGUI roundLabel;
    private TextMeshProUGUI turnLabel;
    private TextMeshProUGUI objectiveLabel;
    private Image bannerStripe;

    private Button endTurnButton;
    private Image endTurnImage;

    private GameObject unitCard;
    private Image unitStripe;
    private TextMeshProUGUI unitName;
    private TextMeshProUGUI unitStats;
    private TextMeshProUGUI unitHealth;
    private Image unitHealthFill;
    private TextMeshProUGUI moveState;
    private TextMeshProUGUI attackState;

    private TextMeshProUGUI hintLabel;

    private GameObject resultPanel;
    private TextMeshProUGUI resultTitle;
    private TextMeshProUGUI resultBody;
    private Button restartButton;

    private bool resultShown;

    // ---------------------------------------------------------------- construction

    public void Build(TurnManager manager)
    {
        director = manager;
        Instance = this;

        CreateCanvas();
        BuildBanner();
        BuildEndTurnButton();
        BuildUnitCard();
        BuildHintLine();
        BuildResultPanel();
    }

    private void CreateCanvas()
    {
        // A root canvas keeps screen space overlay coordinates independent of the scene
        GameObject host = new GameObject("Battle HUD", typeof(RectTransform));

        canvas = host.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = host.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        host.AddComponent<GraphicRaycaster>();

        // Damage numbers live on their own layer so screen-to-world maths stays simple
        popupLayer = NewRect("Popups", canvas.transform);
        popupLayer.anchorMin = Vector2.zero;
        popupLayer.anchorMax = Vector2.one;
        popupLayer.pivot = Vector2.zero;
        popupLayer.offsetMin = Vector2.zero;
        popupLayer.offsetMax = Vector2.zero;
    }

    private void BuildBanner()
    {
        Image banner = Panel(canvas.transform, "Banner", PanelColour);
        Corner(banner.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -24f), new Vector2(460f, 104f));

        bannerStripe = Panel(banner.rectTransform, "Stripe", PlayerAccent);
        Stretch(bannerStripe.rectTransform, 0f, 0f, 454f, 0f);

        roundLabel = Label(banner.rectTransform, "Round", 15f, TextAlignmentOptions.TopLeft, DimText);
        Corner(roundLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -10f), new Vector2(300f, 22f));

        turnLabel = Label(banner.rectTransform, "Phase", 28f, TextAlignmentOptions.TopLeft, PlayerAccent);
        turnLabel.fontStyle = FontStyles.Bold;
        Corner(turnLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -32f), new Vector2(340f, 40f));

        objectiveLabel = Label(banner.rectTransform, "Objective", 16f, TextAlignmentOptions.TopLeft, GoldText);
        Corner(objectiveLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -74f), new Vector2(410f, 24f));
    }

    private void BuildEndTurnButton()
    {
        endTurnButton = MakeButton(canvas.transform, "End Turn", "END TURN  (SPACE)", PlayerAccent, HandleEndTurn);
        endTurnImage = (Image)endTurnButton.targetGraphic;
        Corner(endTurnButton.image.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-24f, -24f), new Vector2(260f, 72f));
    }

    private void BuildUnitCard()
    {
        Image card = Panel(canvas.transform, "Unit Card", PanelColour);
        unitCard = card.gameObject;
        Corner(card.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(24f, -40f), new Vector2(346f, 176f));

        unitStripe = Panel(card.rectTransform, "Stripe", PlayerAccent);
        Stretch(unitStripe.rectTransform, 0f, 0f, 340f, 0f);

        unitName = Label(card.rectTransform, "Name", 24f, TextAlignmentOptions.TopLeft, Color.white);
        unitName.fontStyle = FontStyles.Bold;
        Corner(unitName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -14f), new Vector2(300f, 30f));

        Image bar = Panel(card.rectTransform, "Health Bar", BarColour);
        Corner(bar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -52f), new Vector2(HealthBarWidth, 22f));

        unitHealthFill = Panel(bar.rectTransform, "Fill", PlayerAccent);
        unitHealthFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        unitHealthFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        unitHealthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        unitHealthFill.rectTransform.anchoredPosition = Vector2.zero;
        unitHealthFill.rectTransform.sizeDelta = new Vector2(HealthBarWidth, 0f);

        unitHealth = Label(bar.rectTransform, "Health Value", 15f, TextAlignmentOptions.Center, Color.white);
        Stretch(unitHealth.rectTransform, 0f, 0f, 0f, 0f);

        unitStats = Label(card.rectTransform, "Stats", 17f, TextAlignmentOptions.TopLeft, SoftText);
        Corner(unitStats.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -84f), new Vector2(302f, 26f));

        moveState = Label(card.rectTransform, "Move State", 16f, TextAlignmentOptions.TopLeft, SoftText);
        Corner(moveState.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -118f), new Vector2(150f, 28f));

        attackState = Label(card.rectTransform, "Attack State", 16f, TextAlignmentOptions.TopLeft, SoftText);
        Corner(attackState.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(180f, -118f), new Vector2(150f, 28f));

        unitCard.SetActive(false);
    }

    private void BuildHintLine()
    {
        Image hint = Panel(canvas.transform, "Hint", new Color(0.055f, 0.065f, 0.09f, 0.75f));
        Corner(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 26f), new Vector2(880f, 56f));

        hintLabel = Label(hint.rectTransform, "Hint Text", 19f, TextAlignmentOptions.Center, SoftText);
        Stretch(hintLabel.rectTransform, 16f, 0f, 16f, 0f);
        hintLabel.text = string.Empty;
    }

    private void BuildResultPanel()
    {
        Image dim = Panel(canvas.transform, "Result", new Color(0.02f, 0.03f, 0.05f, 0.78f));
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);
        resultPanel = dim.gameObject;

        Image card = Panel(dim.rectTransform, "Result Card", PanelColour);
        Corner(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(640f, 360f));

        resultTitle = Label(card.rectTransform, "Title", 46f, TextAlignmentOptions.Center, PlayerAccent);
        resultTitle.fontStyle = FontStyles.Bold;
        Corner(resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -36f), new Vector2(560f, 70f));

        resultBody = Label(card.rectTransform, "Body", 20f, TextAlignmentOptions.Center, SoftText);
        Corner(resultBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -116f), new Vector2(560f, 110f));

        restartButton = MakeButton(card.rectTransform, "Restart", "BATTLE AGAIN", PlayerAccent, HandleRestart);
        Corner(restartButton.image.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 30f), new Vector2(280f, 64f));

        resultPanel.SetActive(false);
    }

    // ---------------------------------------------------------------- public API

    public void SetTurn(bool playerTurn, int round)
    {
        if (turnLabel == null)
        {
            return;
        }

        Color accent = playerTurn ? PlayerAccent : EnemyAccent;
        turnLabel.text = playerTurn ? "YOUR TURN" : "ENEMY TURN";
        turnLabel.color = accent;
        bannerStripe.color = accent;
        roundLabel.text = $"ROUND {round}";

        if (endTurnImage != null)
        {
            endTurnImage.color = playerTurn ? PlayerAccent : new Color(0.30f, 0.33f, 0.38f);
        }

        if (endTurnButton != null)
        {
            endTurnButton.interactable = playerTurn && !resultShown;
        }
    }

    public void SetObjective(int enemiesLeft)
    {
        if (objectiveLabel != null)
        {
            objectiveLabel.text = $"ENEMIES REMAINING  {enemiesLeft}";
        }
    }

    public void SetHint(string message)
    {
        if (hintLabel != null)
        {
            hintLabel.text = message ?? string.Empty;
        }
    }

    public void ShowUnit(Unit unit)
    {
        if (unitCard == null)
        {
            return;
        }

        if (unit == null || !unit.IsAlive)
        {
            unitCard.SetActive(false);
            return;
        }

        unitCard.SetActive(true);

        Color accent = unit.Side == Team.Player ? PlayerAccent : EnemyAccent;
        unitStripe.color = accent;
        unitName.text = unit.DisplayName;
        unitName.color = Color.white;

        float percentage = unit.MaxHealth > 0 ? (float)unit.Health / unit.MaxHealth : 0f;
        unitHealthFill.rectTransform.sizeDelta = new Vector2(HealthBarWidth * Mathf.Clamp01(percentage), 0f);
        unitHealthFill.color = Color.Lerp(EnemyAccent, accent, Mathf.Clamp01(percentage + 0.15f));
        unitHealth.text = $"{unit.Health} / {unit.MaxHealth}";

        unitStats.text = $"DMG {unit.AttackDamage}    MOV {unit.MoveRange}    RNG {unit.AttackRange}";

        moveState.text = unit.HasMoved
            ? "<color=#7E858F>MOVE USED</color>"
            : "<color=#57D68A>MOVE READY</color>";

        attackState.text = unit.HasAttacked
            ? "<color=#7E858F>ATTACK USED</color>"
            : "<color=#FF7A5E>ATTACK READY</color>";
    }

    public void ShowResult(bool victory, int round)
    {
        if (resultPanel == null)
        {
            return;
        }

        resultShown = true;
        resultPanel.SetActive(true);

        resultTitle.text = victory ? "VICTORY" : "DEFEAT";
        resultTitle.color = victory ? PlayerAccent : EnemyAccent;

        resultBody.text = victory
            ? $"The field is yours.\nEvery enemy fell in {round} round{(round == 1 ? string.Empty : "s")}."
            : $"Your squad was wiped out.\nThe enemy held the field for {round} round{(round == 1 ? string.Empty : "s")}.";

        if (endTurnButton != null)
        {
            endTurnButton.interactable = false;
        }

        if (restartButton != null)
        {
            restartButton.interactable = true;
        }
    }

    /// <summary>Spawns a floating combat number above a world position.</summary>
    public void Popup(Vector3 worldPosition, string message, Color colour)
    {
        if (popupLayer == null || canvas == null)
        {
            return;
        }

        TextMeshProUGUI text = Label(popupLayer, "Damage", 34f, TextAlignmentOptions.Center, colour);
        text.fontStyle = FontStyles.Bold;
        text.text = message;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(240f, 60f);

        popups.Add(new FloatingPopup
        {
            Text = text,
            Rect = rect,
            World = worldPosition,
            Age = 0f
        });
    }

    // ---------------------------------------------------------------- per frame

    private void Update()
    {
        if (popups.Count == 0)
        {
            return;
        }

        Camera view = Camera.main;
        float scale = canvas != null ? Mathf.Max(0.0001f, canvas.scaleFactor) : 1f;
        float delta = Time.unscaledDeltaTime;

        for (int i = popups.Count - 1; i >= 0; i--)
        {
            FloatingPopup popup = popups[i];
            popup.Age += delta;

            if (popup.Text == null || popup.Age >= PopupLife)
            {
                if (popup.Text != null)
                {
                    Destroy(popup.Text.gameObject);
                }

                popups.RemoveAt(i);
                continue;
            }

            float life = popup.Age / PopupLife;

            // Rise and fade, with a quick punch at the start
            Vector3 world = popup.World + Vector3.up * (popup.Age * 1.4f);
            Vector3 screen = view != null ? view.WorldToScreenPoint(world) : Vector3.zero;

            if (screen.z <= 0f)
            {
                popup.Text.alpha = 0f;
                continue;
            }

            popup.Rect.anchoredPosition = new Vector2(screen.x, screen.y) / scale;
            popup.Text.alpha = 1f - Mathf.Pow(life, 2.5f);
            popup.Rect.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(Mathf.Clamp01(popup.Age / 0.18f) * Mathf.PI));
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (canvas != null)
        {
            Destroy(canvas.gameObject);
        }
    }

    // ---------------------------------------------------------------- button handlers

    private void HandleEndTurn()
    {
        if (director != null && !resultShown)
        {
            director.EndPlayerTurn();
        }
    }

    private void HandleRestart()
    {
        if (restartButton != null)
        {
            restartButton.interactable = false;
        }

        if (director != null)
        {
            director.RestartBattle();
        }
    }

    // ---------------------------------------------------------------- building blocks

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image Panel(Transform parent, string name, Color colour)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        Image image = go.AddComponent<Image>();
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Label(Transform parent, string name, float size,
        TextAlignmentOptions alignment, Color colour)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = alignment;
        text.color = colour;
        text.raycastTarget = false;
        text.margin = Vector4.zero;
        return text;
    }

    private static Button MakeButton(Transform parent, string name, string caption,
        Color background, UnityEngine.Events.UnityAction onClick)
    {
        Image image = Panel(parent, name, background);
        image.raycastTarget = true;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colours = button.colors;
        colours.normalColor = Color.white;
        colours.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colours.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colours.selectedColor = Color.white;
        colours.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
        colours.fadeDuration = 0.08f;
        button.colors = colours;

        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;

        TextMeshProUGUI text = Label(image.rectTransform, "Label", 20f, TextAlignmentOptions.Center,
            new Color(0.04f, 0.06f, 0.08f));
        text.fontStyle = FontStyles.Bold;
        text.text = caption;
        Stretch(text.rectTransform, 8f, 0f, 8f, 0f);

        button.onClick.AddListener(onClick);
        return button;
    }

    private static void Corner(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}
