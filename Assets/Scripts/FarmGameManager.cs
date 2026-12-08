using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public enum FarmTool
{
    Hoe,
    Plant,
    Water,
    Harvest
}

public enum FarmCrop
{
    None,
    Carrot,
    Tomato,
    Turnip
}

public enum FarmItem
{
    CarrotSeed,
    TomatoSeed,
    TurnipSeed,
    Carrot,
    Tomato,
    Turnip,
    Hay,
    Egg,
    Milk,
    Fertilizer,
    Wood,
    Stone
}

public sealed class FarmGameManager : MonoBehaviour
{
    private const float InteractionRange = 1.8f;
    private const int SaveVersion = 1;
    private static readonly FarmCrop[] SeedOrder =
    {
        FarmCrop.Carrot,
        FarmCrop.Tomato,
        FarmCrop.Turnip
    };

    private readonly Dictionary<FarmItem, int> _inventory = new Dictionary<FarmItem, int>();
    private readonly List<FarmPlot> _plots = new List<FarmPlot>();
    private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();
    private readonly List<Sprite> _generatedSprites = new List<Sprite>();

    private Transform _player;
    private Sprite[] _characterFrames;
    private FarmMobileUI _ui;
    private Sprite _drySoilSprite;
    private Sprite _wetSoilSprite;
    private Sprite[,] _cropSprites;
    private Vector3 _merchantPosition;
    private string _savePath;
    private string _message = "Chào mừng bạn đến với nông trại!";
    private float _minutes = 8f * 60f;
    private float _hudRefreshTimer;
    private int _day = 1;
    private int _gold = 100;
    private int _seedIndex;
    private int _questState;
    private bool _isRaining;
    private bool _animalsFed;
    private FarmTool _selectedTool = FarmTool.Hoe;

    public void Initialize(Transform player, Sprite[] characterFrames)
    {
        _player = player;
        _characterFrames = characterFrames;
        _savePath = Path.Combine(Application.persistentDataPath, "farmlife-save.json");
        _merchantPosition = TileToWorld(34, 21);

        CreateGameplaySprites();
        CreatePlots();
        CreateMerchant();
        LoadGame();
        RefreshAllPlotVisuals();
        RefreshHud();
    }

    public void SetUI(FarmMobileUI ui)
    {
        _ui = ui;
        RefreshHud();
    }

    private void Update()
    {
        if (_player == null)
        {
            return;
        }

        _minutes += Time.deltaTime * 2f;
        if (_minutes >= 22f * 60f)
        {
            AdvanceDay();
        }

        _hudRefreshTimer -= Time.deltaTime;
        if (_hudRefreshTimer <= 0f)
        {
            _hudRefreshTimer = 0.5f;
            RefreshHud();
        }
    }

    public void UseTool(FarmTool tool)
    {
        _selectedTool = tool;
        FarmPlot plot = FindNearestPlot();
        if (plot == null)
        {
            SetMessage("Hãy đến gần một ô đất hơn.");
            return;
        }

        switch (tool)
        {
            case FarmTool.Hoe:
                Till(plot);
                break;
            case FarmTool.Plant:
                Plant(plot);
                break;
            case FarmTool.Water:
                Water(plot);
                break;
            case FarmTool.Harvest:
                Harvest(plot);
                break;
        }

        UpdatePlotVisual(plot);
        RefreshHud();
    }

    public void UseSelectedTool()
    {
        UseTool(_selectedTool);
    }

    public void CycleSeed()
    {
        _seedIndex = (_seedIndex + 1) % SeedOrder.Length;
        SetMessage("Đã chọn hạt giống " + CropName(SeedOrder[_seedIndex]) + ".");
    }

    public void FertilizePlot()
    {
        FarmPlot plot = FindNearestPlot();
        if (plot == null || !plot.tilled || plot.crop == FarmCrop.None)
        {
            SetMessage("Hãy chọn ô đã trồng cây để bón phân.");
            return;
        }

        if (!RemoveItem(FarmItem.Fertilizer, 1))
        {
            SetMessage("Không có phân bón. Hãy chế tạo từ gỗ và đá.");
            return;
        }

        plot.growth++;
        UpdatePlotVisual(plot);
        SetMessage("Cây trồng đã lớn nhanh hơn.");
    }

    public void FeedAnimals()
    {
        Vector2 penCenter = TileToWorld(9, 8);
        if (Vector2.Distance(_player.position, penCenter) > 8f)
        {
            SetMessage("Hãy đến chuồng để cho vật nuôi ăn.");
            return;
        }

        if (_animalsFed)
        {
            SetMessage("Hôm nay vật nuôi đã được cho ăn.");
            return;
        }

        if (!RemoveItem(FarmItem.Hay, 1))
        {
            SetMessage("Hết cỏ khô. Hãy mua thêm ở cửa hàng.");
            return;
        }

        _animalsFed = true;
        SetMessage("Đã cho vật nuôi ăn. Ngày mai chúng sẽ cho sản phẩm.");
    }

    public void TalkToMerchant()
    {
        if (Vector2.Distance(_player.position, _merchantPosition) > 2.5f)
        {
            SetMessage("Hãy tìm thương nhân gần nhà.");
            return;
        }

        if (_questState == 0)
        {
            _questState = 1;
            SetMessage("Nhiệm vụ: mang cho thương nhân 3 củ cà rốt.");
        }
        else if (_questState == 1 && RemoveItem(FarmItem.Carrot, 3))
        {
            _questState = 2;
            _gold += 60;
            SetMessage("Hoàn thành nhiệm vụ! Bạn nhận được 60 vàng.");
        }
        else if (_questState == 1)
        {
            SetMessage("Thương nhân vẫn cần 3 củ cà rốt.");
        }
        else
        {
            SetMessage("Thương nhân cảm ơn bạn đã giúp nông trại.");
        }

        RefreshHud();
    }

    public void BuySeeds()
    {
        const int price = 20;
        if (_gold < price)
        {
            SetMessage("Không đủ vàng. Hãy bán nông sản trước.");
            return;
        }

        if (!AddItem(FarmItem.CarrotSeed, 5))
        {
            SetMessage("Túi đồ đã đầy.");
            return;
        }

        _gold -= price;
        SetMessage("Đã mua 5 hạt cà rốt với giá 20 vàng.");
    }

    public void BuyHay()
    {
        const int price = 10;
        if (_gold < price)
        {
            SetMessage("Không đủ vàng để mua cỏ khô.");
            return;
        }

        if (!AddItem(FarmItem.Hay, 5))
        {
            SetMessage("Túi đồ đã đầy.");
            return;
        }

        _gold -= price;
        SetMessage("Đã mua 5 bó cỏ khô với giá 10 vàng.");
    }

    public void SellHarvest()
    {
        int soldCount = 0;
        int earnings = 0;
        FarmItem[] saleItems =
        {
            FarmItem.Carrot,
            FarmItem.Tomato,
            FarmItem.Turnip,
            FarmItem.Egg,
            FarmItem.Milk
        };

        foreach (FarmItem item in saleItems)
        {
            int amount = GetItemCount(item);
            if (amount == 0)
            {
                continue;
            }

            soldCount += amount;
            earnings += amount * SellPrice(item);
            _inventory.Remove(item);
        }

        if (soldCount == 0)
        {
            SetMessage("Không có nông sản hoặc sản phẩm vật nuôi để bán.");
            return;
        }

        _gold += earnings;
        SetMessage("Đã bán " + soldCount + " sản phẩm, nhận " + earnings + " vàng.");
    }

    public void CraftFertilizer()
    {
        if (GetItemCount(FarmItem.Wood) < 3 || GetItemCount(FarmItem.Stone) < 2)
        {
            SetMessage("Chế tạo phân bón cần 3 gỗ và 2 đá.");
            return;
        }

        if (GetItemCount(FarmItem.Fertilizer) == 0 && _inventory.Count >= 20)
        {
            SetMessage("Túi đồ đã đầy.");
            return;
        }

        RemoveItem(FarmItem.Wood, 3);
        RemoveItem(FarmItem.Stone, 2);
        AddItem(FarmItem.Fertilizer, 2);
        SetMessage("Đã chế tạo 2 phân bón.");
    }

    public void Sleep()
    {
        AdvanceDay();
    }

    public void SaveGame()
    {
        if (_player == null || string.IsNullOrEmpty(_savePath))
        {
            return;
        }

        FarmSaveData data = CreateSaveData();
        string json = JsonUtility.ToJson(data, true);

        try
        {
            File.WriteAllText(_savePath, json);
            SetMessage("Đã lưu nông trại.");
        }
        catch (IOException exception)
        {
            Debug.LogError("Không thể lưu nông trại: " + exception.Message);
            SetMessage("Lưu thất bại. Hãy kiểm tra quyền truy cập bộ nhớ.");
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError("Không thể lưu nông trại: " + exception.Message);
            SetMessage("Lưu thất bại. Hãy kiểm tra quyền truy cập bộ nhớ.");
        }
        catch (ArgumentException exception)
        {
            Debug.LogError("Không thể lưu nông trại: " + exception.Message);
            SetMessage("Lưu thất bại vì đường dẫn không hợp lệ.");
        }
    }

    private void Till(FarmPlot plot)
    {
        if (plot.tilled)
        {
            SetMessage("Ô đất này đã được cuốc.");
            return;
        }

        plot.tilled = true;
        SetMessage("Đã cuốc đất. Hãy gieo hạt.");
    }

    private void Plant(FarmPlot plot)
    {
        if (!plot.tilled || plot.crop != FarmCrop.None)
        {
            SetMessage("Hãy cuốc một ô đất trống trước khi gieo hạt.");
            return;
        }

        FarmCrop crop = SeedOrder[_seedIndex];
        FarmItem seed = SeedItem(crop);
        if (!RemoveItem(seed, 1))
        {
            SetMessage("Bạn không có hạt giống " + CropName(crop) + ".");
            return;
        }

        plot.crop = crop;
        plot.growth = 0;
        SetMessage("Đã gieo " + CropName(crop) + ". Hãy tưới cây mỗi ngày.");
    }

    private void Water(FarmPlot plot)
    {
        if (!plot.tilled)
        {
            SetMessage("Hãy cuốc đất trước khi tưới.");
            return;
        }

        if (plot.watered)
        {
            SetMessage("Hôm nay ô đất này đã được tưới.");
            return;
        }

        plot.watered = true;
        SetMessage(plot.crop == FarmCrop.None ? "Đã tưới đất." : "Đã tưới cây.");
    }

    private void Harvest(FarmPlot plot)
    {
        if (plot.crop == FarmCrop.None || plot.growth < GrowthDays(plot.crop))
        {
            SetMessage("Cây này chưa đến lúc thu hoạch.");
            return;
        }

        FarmItem produce = ProduceItem(plot.crop);
        int yield = plot.crop == FarmCrop.Tomato ? 2 : 1;
        if (!AddItem(produce, yield))
        {
            SetMessage("Túi đồ đã đầy. Hãy bán nông sản trước khi thu hoạch.");
            return;
        }

        plot.crop = FarmCrop.None;
        plot.growth = 0;
        plot.watered = false;
        SetMessage("Đã thu hoạch " + yield + " " + ItemName(produce) + ".");
    }

    private void AdvanceDay()
    {
        bool rainToday = (_day + 1) % 5 == 0;
        foreach (FarmPlot plot in _plots)
        {
            if (plot.crop != FarmCrop.None && (plot.watered || rainToday))
            {
                plot.growth++;
            }

            plot.watered = false;
            UpdatePlotVisual(plot);
        }

        if (_animalsFed)
        {
            AddItem(FarmItem.Egg, 2);
            AddItem(FarmItem.Milk, 1);
        }

        _animalsFed = false;
        _day++;
        _minutes = 8f * 60f;
        _isRaining = _day % 5 == 0;
        SetMessage(rainToday
            ? "Trời mưa đã tưới giúp cây trồng."
            : "Ngày mới bắt đầu. Hãy chăm sóc cây và vật nuôi.");
        SaveGame();
    }

    private FarmPlot FindNearestPlot()
    {
        FarmPlot nearest = null;
        float nearestDistance = InteractionRange;
        foreach (FarmPlot plot in _plots)
        {
            float distance = Vector2.Distance(_player.position, plot.position);
            if (distance <= nearestDistance)
            {
                nearest = plot;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private void CreatePlots()
    {
        int[] tileX = { 20, 23, 26, 29 };
        int[] tileY = { 10, 13, 20 };

        foreach (int y in tileY)
        {
            foreach (int x in tileX)
            {
                FarmPlot plot = new FarmPlot(x, y, TileToWorld(x, y));
                GameObject plotObject = new GameObject("Farm Plot " + x + " " + y);
                plotObject.transform.SetParent(transform, false);
                plotObject.transform.position = plot.position;
                plot.renderer = plotObject.AddComponent<SpriteRenderer>();
                plot.renderer.sortingOrder = 0;
                plot.renderer.enabled = false;
                plot.visual = plotObject;
                _plots.Add(plot);
            }
        }
    }

    private void CreateMerchant()
    {
        if (_characterFrames == null || _characterFrames.Length == 0)
        {
            Debug.LogError("Cần có sprite nhân vật để tạo thương nhân.");
            return;
        }

        GameObject merchant = new GameObject("Farm Merchant");
        merchant.transform.SetParent(transform, false);
        merchant.transform.position = _merchantPosition;
        merchant.transform.localScale = Vector3.one * 1.35f;
        SpriteRenderer renderer = merchant.AddComponent<SpriteRenderer>();
        renderer.sprite = _characterFrames[0];
        renderer.sortingOrder = 1;
    }

    private void CreateGameplaySprites()
    {
        _drySoilSprite = CreateSoilSprite(false);
        _wetSoilSprite = CreateSoilSprite(true);
        _cropSprites = new Sprite[3, 3];

        for (int crop = 0; crop < 3; crop++)
        {
            for (int stage = 0; stage < 3; stage++)
            {
                _cropSprites[crop, stage] = CreateCropSprite((FarmCrop)(crop + 1), stage);
            }
        }
    }

    private Sprite CreateSoilSprite(bool wet)
    {
        Color32[] pixels = new Color32[16 * 16];
        Color32 ground = wet
            ? new Color32(83, 61, 49, 255)
            : new Color32(118, 75, 49, 255);
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = ground;
        }

        Color32 detail = wet
            ? new Color32(106, 82, 64, 255)
            : new Color32(145, 94, 57, 255);
        for (int y = 2; y < 16; y += 5)
        {
            FillPixels(pixels, 16, 2 + y % 4, y, 10, 1, detail);
        }

        return CreateSprite(pixels, 16, 16, new Vector2(0.5f, 0.5f), "Farm Soil");
    }

    private Sprite CreateCropSprite(FarmCrop crop, int stage)
    {
        const int width = 16;
        const int height = 24;
        Color32[] pixels = new Color32[width * height];
        FillPixels(pixels, width, 0, 0, width, 8,
            new Color32(118, 75, 49, 255));
        FillPixels(pixels, width, 0, 7, width, 1,
            new Color32(91, 56, 39, 255));

        Color32 darkLeaf = new Color32(42, 94, 46, 255);
        Color32 leaf = new Color32(64, 129, 55, 255);
        Color32 brightLeaf = new Color32(105, 163, 67, 255);
        int plantHeight = 5 + stage * 4;
        FillPixels(pixels, width, 7, 8, 2, plantHeight, darkLeaf);
        FillPixels(pixels, width, 3, 10, 5, 2 + stage, leaf);
        FillPixels(pixels, width, 8, 11 + stage, 5, 2, brightLeaf);
        FillPixels(pixels, width, 5, 14 + stage, 4, 2, brightLeaf);

        Color32 fruit = crop == FarmCrop.Carrot
            ? new Color32(229, 124, 45, 255)
            : crop == FarmCrop.Tomato
                ? new Color32(196, 57, 47, 255)
                : new Color32(174, 106, 183, 255);
        if (stage >= GrowthDays(crop) - 1)
        {
            FillPixels(pixels, width, 6, 8 + plantHeight, 5, 4, fruit);
            FillPixels(pixels, width, 7, 10 + plantHeight, 3, 1,
                new Color32(245, 180, 77, 255));
        }

        return CreateSprite(pixels, width, height, new Vector2(0.5f, 0.24f),
            CropName(crop) + " Stage " + stage);
    }

    private Sprite CreateSprite(
        Color32[] pixels, int width, int height, Vector2 pivot, string spriteName)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = spriteName + " Texture";
        texture.filterMode = FilterMode.Point;
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        Sprite sprite = Sprite.Create(
            texture, new Rect(0f, 0f, width, height), pivot, 16f);
        sprite.name = spriteName;
        _generatedTextures.Add(texture);
        _generatedSprites.Add(sprite);
        return sprite;
    }

    private static void FillPixels(
        Color32[] pixels, int width, int x, int y, int rectWidth, int rectHeight, Color32 color)
    {
        for (int py = Mathf.Max(0, y); py < Mathf.Min(24, y + rectHeight); py++)
        {
            for (int px = Mathf.Max(0, x); px < Mathf.Min(width, x + rectWidth); px++)
            {
                pixels[py * width + px] = color;
            }
        }
    }

    private void UpdatePlotVisual(FarmPlot plot)
    {
        if (plot.renderer == null)
        {
            return;
        }

        plot.renderer.enabled = plot.tilled;
        if (!plot.tilled)
        {
            return;
        }

        if (plot.crop == FarmCrop.None)
        {
            plot.renderer.sprite = plot.watered ? _wetSoilSprite : _drySoilSprite;
            return;
        }

        int cropIndex = (int)plot.crop - 1;
        int stage = Mathf.Clamp(plot.growth, 0, 2);
        plot.renderer.sprite = _cropSprites[cropIndex, stage];
    }

    private void RefreshAllPlotVisuals()
    {
        foreach (FarmPlot plot in _plots)
        {
            UpdatePlotVisual(plot);
        }
    }

    private void LoadGame()
    {
        if (!File.Exists(_savePath))
        {
            StartNewGame();
            return;
        }

        try
        {
            string json = File.ReadAllText(_savePath);
            FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(json);
            if (data == null || data.version != SaveVersion)
            {
                Debug.LogError("Tệp lưu nông trại trống hoặc không tương thích phiên bản.");
                StartNewGame();
                return;
            }

            ApplySaveData(data);
            SetMessage("Đã tải dữ liệu nông trại.");
        }
        catch (IOException exception)
        {
            Debug.LogError("Không thể tải dữ liệu nông trại: " + exception.Message);
            StartNewGame();
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError("Không thể tải dữ liệu nông trại: " + exception.Message);
            StartNewGame();
        }
        catch (ArgumentException exception)
        {
            Debug.LogError("Không thể đọc dữ liệu nông trại: " + exception.Message);
            StartNewGame();
        }
    }

    private void StartNewGame()
    {
        _day = 1;
        _gold = 100;
        _minutes = 8f * 60f;
        _questState = 0;
        _animalsFed = false;
        _isRaining = _day % 5 == 0;
        _inventory.Clear();
        AddItem(FarmItem.CarrotSeed, 8);
        AddItem(FarmItem.TomatoSeed, 5);
        AddItem(FarmItem.TurnipSeed, 5);
        AddItem(FarmItem.Hay, 5);
        AddItem(FarmItem.Wood, 8);
        AddItem(FarmItem.Stone, 6);
        SetMessage("Chào mừng! Cuốc đất, gieo hạt và tưới cây để bắt đầu.");
    }

    private void ApplySaveData(FarmSaveData data)
    {
        _day = Mathf.Max(1, data.day);
        _gold = Mathf.Max(0, data.gold);
        _minutes = Mathf.Clamp(data.minutes, 8f * 60f, 22f * 60f);
        _questState = Mathf.Clamp(data.questState, 0, 2);
        _animalsFed = data.animalsFed;
        _isRaining = data.day % 5 == 0;
        _inventory.Clear();

        if (data.items != null)
        {
            foreach (FarmItemSave item in data.items)
            {
                if (item.amount > 0 && Enum.IsDefined(typeof(FarmItem), item.item))
                {
                    AddItem(item.item, item.amount);
                }
            }
        }

        if (data.plots != null)
        {
            foreach (FarmPlotSave savedPlot in data.plots)
            {
                FarmPlot plot = _plots.Find(
                    candidate => candidate.tileX == savedPlot.tileX &&
                                 candidate.tileY == savedPlot.tileY);
                if (plot == null)
                {
                    continue;
                }

                plot.tilled = savedPlot.tilled;
                plot.watered = savedPlot.watered;
                plot.crop = Enum.IsDefined(typeof(FarmCrop), savedPlot.crop)
                    ? savedPlot.crop
                    : FarmCrop.None;
                plot.growth = Mathf.Max(0, savedPlot.growth);
            }
        }

        _player.position = new Vector3(data.playerX, data.playerY, 0f);
    }

    private FarmSaveData CreateSaveData()
    {
        FarmSaveData data = new FarmSaveData
        {
            version = SaveVersion,
            day = _day,
            gold = _gold,
            minutes = _minutes,
            questState = _questState,
            animalsFed = _animalsFed,
            playerX = _player.position.x,
            playerY = _player.position.y
        };

        foreach (KeyValuePair<FarmItem, int> item in _inventory)
        {
            data.items.Add(new FarmItemSave { item = item.Key, amount = item.Value });
        }

        foreach (FarmPlot plot in _plots)
        {
            data.plots.Add(new FarmPlotSave
            {
                tileX = plot.tileX,
                tileY = plot.tileY,
                tilled = plot.tilled,
                watered = plot.watered,
                crop = plot.crop,
                growth = plot.growth
            });
        }

        return data;
    }

    private bool AddItem(FarmItem item, int amount)
    {
        if (amount <= 0)
        {
            return false;
        }

        if (!_inventory.ContainsKey(item) && _inventory.Count >= 20)
        {
            return false;
        }

        _inventory[item] = GetItemCount(item) + amount;
        return true;
    }

    private bool RemoveItem(FarmItem item, int amount)
    {
        if (amount <= 0 || GetItemCount(item) < amount)
        {
            return false;
        }

        int left = GetItemCount(item) - amount;
        if (left == 0)
        {
            _inventory.Remove(item);
        }
        else
        {
            _inventory[item] = left;
        }

        return true;
    }

    private int GetItemCount(FarmItem item)
    {
        return _inventory.TryGetValue(item, out int count) ? count : 0;
    }

    private void RefreshHud()
    {
        if (_ui != null)
        {
            _ui.SetHud(StatusText(), InventoryText(), _message, _selectedTool,
                SeedOrder[_seedIndex]);
        }
    }

    private void SetMessage(string message)
    {
        _message = message;
        RefreshHud();
    }

    private string StatusText()
    {
        string[] seasons = { "Xuân", "Hạ", "Thu", "Đông" };
        int seasonIndex = ((_day - 1) / 28) % seasons.Length;
        int dayOfSeason = ((_day - 1) % 28) + 1;
        int hour = Mathf.FloorToInt(_minutes / 60f);
        int minute = Mathf.FloorToInt(_minutes % 60f);
        string weather = _isRaining ? "Mưa" : "Nắng";
        return "Ngày " + _day + "  Mùa " + seasons[seasonIndex] + " " + dayOfSeason +
               "     " + hour.ToString("00") + ":" + minute.ToString("00") +
               "  " + weather + "     " + _gold + " vàng";
    }

    private string InventoryText()
    {
        StringBuilder builder = new StringBuilder("TÚI ĐỒ  ");
        foreach (FarmItem item in Enum.GetValues(typeof(FarmItem)))
        {
            int count = GetItemCount(item);
            if (count > 0)
            {
                builder.Append(ItemName(item)).Append(' ').Append(count).Append("   ");
            }
        }

        return builder.ToString();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveGame();
        }
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in _generatedSprites)
        {
            if (sprite != null)
            {
                Destroy(sprite);
            }
        }

        foreach (Texture2D texture in _generatedTextures)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }

    private static int GrowthDays(FarmCrop crop)
    {
        switch (crop)
        {
            case FarmCrop.Carrot: return 2;
            case FarmCrop.Tomato: return 3;
            case FarmCrop.Turnip: return 2;
            default: return int.MaxValue;
        }
    }

    private static FarmItem SeedItem(FarmCrop crop)
    {
        switch (crop)
        {
            case FarmCrop.Carrot: return FarmItem.CarrotSeed;
            case FarmCrop.Tomato: return FarmItem.TomatoSeed;
            default: return FarmItem.TurnipSeed;
        }
    }

    private static FarmItem ProduceItem(FarmCrop crop)
    {
        switch (crop)
        {
            case FarmCrop.Carrot: return FarmItem.Carrot;
            case FarmCrop.Tomato: return FarmItem.Tomato;
            default: return FarmItem.Turnip;
        }
    }

    private static int SellPrice(FarmItem item)
    {
        switch (item)
        {
            case FarmItem.Carrot: return 12;
            case FarmItem.Tomato: return 18;
            case FarmItem.Turnip: return 10;
            case FarmItem.Egg: return 8;
            case FarmItem.Milk: return 15;
            default: return 0;
        }
    }

    private static string CropName(FarmCrop crop)
    {
        switch (crop)
        {
            case FarmCrop.Carrot: return "cà rốt";
            case FarmCrop.Tomato: return "cà chua";
            case FarmCrop.Turnip: return "củ cải";
            default: return "không có";
        }
    }

    private static string ItemName(FarmItem item)
    {
        switch (item)
        {
            case FarmItem.CarrotSeed: return "hạt cà rốt";
            case FarmItem.TomatoSeed: return "hạt cà chua";
            case FarmItem.TurnipSeed: return "hạt củ cải";
            case FarmItem.Carrot: return "cà rốt";
            case FarmItem.Tomato: return "cà chua";
            case FarmItem.Turnip: return "củ cải";
            case FarmItem.Hay: return "cỏ khô";
            case FarmItem.Egg: return "trứng";
            case FarmItem.Milk: return "sữa";
            case FarmItem.Fertilizer: return "phân bón";
            case FarmItem.Wood: return "gỗ";
            case FarmItem.Stone: return "đá";
            default: return item.ToString();
        }
    }

    private static Vector3 TileToWorld(int tileX, int tileY)
    {
        return new Vector3(
            tileX - FarmMapBuilder.MapWidth / 2f + 0.5f,
            tileY - FarmMapBuilder.MapHeight / 2f + 0.5f,
            0f);
    }

    private sealed class FarmPlot
    {
        public readonly int tileX;
        public readonly int tileY;
        public readonly Vector3 position;
        public GameObject visual;
        public SpriteRenderer renderer;
        public bool tilled;
        public bool watered;
        public FarmCrop crop;
        public int growth;

        public FarmPlot(int x, int y, Vector3 worldPosition)
        {
            tileX = x;
            tileY = y;
            position = worldPosition;
        }
    }

    [Serializable]
    private sealed class FarmSaveData
    {
        public int version;
        public int day;
        public int gold;
        public float minutes;
        public int questState;
        public bool animalsFed;
        public float playerX;
        public float playerY;
        public List<FarmItemSave> items = new List<FarmItemSave>();
        public List<FarmPlotSave> plots = new List<FarmPlotSave>();
    }

    [Serializable]
    private sealed class FarmItemSave
    {
        public FarmItem item;
        public int amount;
    }

    [Serializable]
    private sealed class FarmPlotSave
    {
        public int tileX;
        public int tileY;
        public bool tilled;
        public bool watered;
        public FarmCrop crop;
        public int growth;
    }
}
