using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class FarmMobileUI : MonoBehaviour
{
    private static readonly string[] ButtonLabels =
    {
        "CUỐC", "GIEO HẠT", "TƯỚI",
        "THU HOẠCH", "ĐỔI HẠT", "BÓN PHÂN",
        "CHO ĂN", "NÓI CHUYỆN", "MUA HẠT",
        "MUA CỎ", "BÁN", "CHẾ TẠO",
        "NGỦ", "LƯU"
    };

    private static readonly Color PanelColor = new Color(0.12f, 0.17f, 0.15f, 0.88f);
    private static readonly Color ButtonColor = new Color(0.25f, 0.39f, 0.28f, 0.95f);

    private FarmGameManager _game;
    private FarmVirtualJoystick _joystick;
    private InputActionMap _uiActions;
    private Transform _canvasTransform;
    private Text _statusText;
    private Text _inventoryText;
    private Text _messageText;
    private Text _toolText;

    public Vector2 MoveInput
    {
        get { return _joystick != null ? _joystick.Value : Vector2.zero; }
    }

    public void Initialize(FarmGameManager game)
    {
        _game = game;
        CreateEventSystem();
        CreateCanvas();
        CreateJoystick();
        CreateActionButtons();
    }

    public void SetHud(
        string status, string inventory, string message, FarmTool tool, FarmCrop seed)
    {
        if (_statusText == null)
        {
            return;
        }

        _statusText.text = status;
        _inventoryText.text = inventory;
        _messageText.text = message;
        _toolText.text = "DỤNG CỤ: " + ToolName(tool) +
                         "    HẠT: " + CropName(seed);
    }

    private void CreateEventSystem()
    {
        GameObject eventSystemObject = new GameObject("Farm UI Event System");
        eventSystemObject.transform.SetParent(transform, false);
        EventSystem eventSystem = eventSystemObject.AddComponent<EventSystem>();
        eventSystem.sendNavigationEvents = false;
        InputSystemUIInputModule inputModule =
            eventSystemObject.AddComponent<InputSystemUIInputModule>();

        _uiActions = new InputActionMap("Farm UI");
        InputAction point = _uiActions.AddAction(
            "Point", InputActionType.PassThrough, expectedControlLayout: "Vector2");
        point.AddBinding("<Mouse>/position");
        point.AddBinding("<Touchscreen>/primaryTouch/position");

        InputAction click = _uiActions.AddAction(
            "Click", InputActionType.PassThrough, expectedControlLayout: "Button");
        click.AddBinding("<Mouse>/leftButton");
        click.AddBinding("<Touchscreen>/primaryTouch/press");

        inputModule.point = InputActionReference.Create(point);
        inputModule.leftClick = InputActionReference.Create(click);
        _uiActions.Enable();
    }

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Farm Mobile HUD");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        _canvasTransform = canvasObject.transform;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        _statusText = CreateText(canvasObject.transform, "Farm Status",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(12f, -10f), new Vector2(1240f, 48f), 25, TextAnchor.MiddleLeft);
        _inventoryText = CreateText(canvasObject.transform, "Farm Inventory",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(12f, -60f), new Vector2(1340f, 58f), 19, TextAnchor.MiddleLeft);
        _toolText = CreateText(canvasObject.transform, "Selected Tool",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-14f, -10f), new Vector2(560f, 48f), 21, TextAnchor.MiddleRight);
        _messageText = CreateText(canvasObject.transform, "Farm Message",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 160f), new Vector2(760f, 66f), 20, TextAnchor.MiddleCenter);
    }

    private void CreateJoystick()
    {
        RectTransform root = CreatePanel(_canvasTransform, "Move Joystick",
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(26f, 24f), new Vector2(220f, 220f), new Color(0f, 0f, 0f, 0f));
        Image background = root.GetComponent<Image>();
        background.raycastTarget = true;
        background.color = new Color(0.1f, 0.14f, 0.13f, 0.5f);

        RectTransform knob = CreatePanel(root, "Joystick Knob",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(86f, 86f), new Color(0.75f, 0.82f, 0.68f, 0.8f));
        knob.GetComponent<Image>().raycastTarget = false;
        _joystick = root.gameObject.AddComponent<FarmVirtualJoystick>();
        _joystick.Initialize(root, knob);

        CreateText(root, "Move Label", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(180f, 32f),
            16, TextAnchor.MiddleCenter, false).text = "DI CHUYỂN";
    }

    private void CreateActionButtons()
    {
        Action[] actions =
        {
            delegate { _game.UseTool(FarmTool.Hoe); },
            delegate { _game.UseTool(FarmTool.Plant); },
            delegate { _game.UseTool(FarmTool.Water); },
            delegate { _game.UseTool(FarmTool.Harvest); },
            _game.CycleSeed,
            _game.FertilizePlot,
            _game.FeedAnimals,
            _game.TalkToMerchant,
            _game.BuySeeds,
            _game.BuyHay,
            _game.SellHarvest,
            _game.CraftFertilizer,
            _game.Sleep,
            _game.SaveGame
        };

        for (int i = 0; i < actions.Length; i++)
        {
            int column = i % 3;
            int row = i / 3;
            RectTransform buttonRect = CreatePanel(_canvasTransform, ButtonLabels[i],
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-22f - column * 132f, 22f + row * 70f),
                new Vector2(122f, 62f), ButtonColor);
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonRect.GetComponent<Image>();
            button.onClick.AddListener(actions[i].Invoke);
            CreateText(buttonRect, ButtonLabels[i] + " Label",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.zero, 16, TextAnchor.MiddleCenter, false)
                .text = ButtonLabels[i];
        }

        RectTransform statusPanel = CreatePanel(_canvasTransform, "HUD Background",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -4f), new Vector2(0f, 126f), PanelColor);
        statusPanel.SetAsFirstSibling();
    }

    private static RectTransform CreatePanel(
        Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = panel.GetComponent<Image>();
        image.color = color;
        return rect;
    }

    private static Text CreateText(
        Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment,
        bool addBacking = true)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        if (addBacking)
        {
            textObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        }

        return text;
    }

    private static string ToolName(FarmTool tool)
    {
        switch (tool)
        {
            case FarmTool.Hoe: return "CUỐC";
            case FarmTool.Plant: return "GIEO HẠT";
            case FarmTool.Water: return "TƯỚI";
            case FarmTool.Harvest: return "THU HOẠCH";
            default: return tool.ToString().ToUpperInvariant();
        }
    }

    private static string CropName(FarmCrop crop)
    {
        switch (crop)
        {
            case FarmCrop.Carrot: return "CÀ RỐT";
            case FarmCrop.Tomato: return "CÀ CHUA";
            case FarmCrop.Turnip: return "CỦ CẢI";
            default: return "KHÔNG CÓ";
        }
    }

    private void OnDestroy()
    {
        if (_uiActions != null)
        {
            _uiActions.Dispose();
        }
    }

}
