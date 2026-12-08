using UnityEngine;

public sealed class FarmMapBuilder : MonoBehaviour
{
    public const int MapWidth = 48;
    public const int MapHeight = 36;

    private const int PixelsPerTile = 16;
    private const int TextureWidth = MapWidth * PixelsPerTile;
    private const int TextureHeight = MapHeight * PixelsPerTile;

    private static readonly Color32[] GrassColors =
    {
        new Color32(112, 160, 76, 255),
        new Color32(118, 166, 80, 255),
        new Color32(108, 153, 72, 255),
        new Color32(124, 170, 83, 255)
    };

    private static readonly Color32 Dirt = new Color32(163, 111, 65, 255);
    private static readonly Color32 Soil = new Color32(119, 72, 48, 255);
    private static readonly Color32 DarkSoil = new Color32(91, 56, 39, 255);
    private static readonly Color32 Wood = new Color32(119, 68, 43, 255);
    private static readonly Color32 WoodLight = new Color32(171, 109, 66, 255);
    private static readonly Color32 Roof = new Color32(62, 83, 117, 255);
    private static readonly Color32 RoofLight = new Color32(91, 119, 153, 255);
    private static readonly Color32 LeafDark = new Color32(42, 94, 46, 255);
    private static readonly Color32 Leaf = new Color32(64, 129, 55, 255);
    private static readonly Color32 LeafLight = new Color32(105, 163, 67, 255);

    private Texture2D _mapTexture;
    private Sprite _mapSprite;

    public Vector3 Build(Sprite[] cowSprites, Sprite[] chickenSprites)
    {
        Color32[] pixels = new Color32[TextureWidth * TextureHeight];
        DrawGround(pixels);
        DrawFarmyard(pixels);
        DrawCrops(pixels);
        DrawOrchard(pixels);
        DrawPond(pixels);
        DrawTopForest(pixels);
        DrawPaths(pixels);
        DrawFence(pixels);
        DrawBuildings(pixels);

        _mapTexture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false);
        _mapTexture.name = "Generated Farm Map";
        _mapTexture.filterMode = FilterMode.Point;
        _mapTexture.wrapMode = TextureWrapMode.Clamp;
        _mapTexture.SetPixels32(pixels);
        _mapTexture.Apply(false, false);

        _mapSprite = Sprite.Create(
            _mapTexture,
            new Rect(0f, 0f, TextureWidth, TextureHeight),
            new Vector2(0.5f, 0.5f),
            PixelsPerTile);
        _mapSprite.name = "Generated Farm Map";

        GameObject ground = new GameObject("Farm Ground");
        ground.transform.SetParent(transform, false);
        SpriteRenderer renderer = ground.AddComponent<SpriteRenderer>();
        renderer.sprite = _mapSprite;
        renderer.sortingOrder = -10;

        CreateAnimals(cowSprites, chickenSprites);
        return Vector3.zero;
    }

    private static void DrawGround(Color32[] pixels)
    {
        for (int tileY = 0; tileY < MapHeight; tileY++)
        {
            for (int tileX = 0; tileX < MapWidth; tileX++)
            {
                uint hash = (uint)(tileX * 73856093 ^ tileY * 19349663);
                int grassIndex = (int)(hash % (uint)GrassColors.Length);
                Color32 grass = GrassColors[grassIndex];
                TileRect(pixels, tileX, tileY, 1, 1, grass);

                if (hash % 5 == 0)
                {
                    int px = tileX * PixelsPerTile + (int)(hash % 11) + 2;
                    int py = tileY * PixelsPerTile + (int)(hash >> 8) % 12 + 2;
                    PixelRect(pixels, px, py, 2, 1, LeafLight);
                    PixelRect(pixels, px + 3, py - 1, 1, 2, Leaf);
                }
            }
        }

        TileRect(pixels, 0, 17, MapWidth, 19, Dirt);
        TileRect(pixels, 0, 16, MapWidth, 1, new Color32(183, 132, 81, 255));
        TileRect(pixels, 0, 15, MapWidth, 1, new Color32(144, 96, 59, 255));
        TileRect(pixels, 1, 1, 17, 15, GrassColors[1]);
        TileRect(pixels, 17, 1, 1, 15, Dirt);

        DrawGrassTufts(pixels);
    }

    private static void DrawFarmyard(Color32[] pixels)
    {
        TileRect(pixels, 18, 4, 14, 3, Soil);
    }

    private static void DrawPaths(Color32[] pixels)
    {
        TileRect(pixels, 0, 16, MapWidth, 3, new Color32(178, 129, 79, 255));
        TileRect(pixels, 15, 0, 3, 35, new Color32(177, 127, 79, 255));
        TileRect(pixels, 8, 22, 32, 2, new Color32(174, 123, 74, 255));

        DrawCobblestonePath(pixels, 0, 16, MapWidth, 2, 1);
        DrawCobblestonePath(pixels, 15, 0, 2, 35, 2);
        DrawCobblestonePath(pixels, 8, 22, 32, 2, 3);
    }

    private static void DrawCrops(Color32[] pixels)
    {
        TileRect(pixels, 19, 9, 13, 6, Soil);
        TileRect(pixels, 19, 19, 13, 4, Soil);

        int[] rows = { 10, 13, 20 };
        for (int row = 0; row < rows.Length; row++)
        {
            int y = rows[row];
            TileRect(pixels, 19, y, 13, 1, DarkSoil);
            for (int x = 20; x < 32; x += 2)
            {
                DrawCrop(pixels, x, y + 1, (x + row) % 3);
            }
        }

        for (int x = 20; x < 32; x += 3)
        {
            DrawCrop(pixels, x, 5, x % 3);
        }
    }

    private static void DrawCrop(Color32[] pixels, int tileX, int tileY, int cropType)
    {
        int x = tileX * PixelsPerTile + 8;
        int y = tileY * PixelsPerTile + 5;
        PixelRect(pixels, x - 1, y - 2, 3, 6, LeafDark);
        PixelRect(pixels, x - 5, y + 1, 5, 2, Leaf);
        PixelRect(pixels, x + 1, y + 2, 5, 2, LeafLight);
        PixelRect(pixels, x - 4, y + 4, 3, 2, Leaf);
        PixelRect(pixels, x + 2, y + 5, 3, 2, LeafDark);

        if (cropType == 0)
        {
            PixelRect(pixels, x - 2, y + 5, 3, 3, new Color32(207, 72, 55, 255));
            PixelRect(pixels, x - 1, y + 7, 1, 1, new Color32(246, 147, 72, 255));
        }
        else if (cropType == 1)
        {
            PixelRect(pixels, x - 2, y + 5, 4, 3, new Color32(219, 140, 50, 255));
        }
        else
        {
            PixelRect(pixels, x - 3, y + 4, 6, 4, new Color32(117, 160, 57, 255));
            PixelRect(pixels, x - 2, y + 6, 4, 1, new Color32(181, 207, 93, 255));
        }
    }

    private static void DrawOrchard(Color32[] pixels)
    {
        TileRect(pixels, 34, 10, 13, 13, Soil);
        for (int i = 0; i < 3; i++)
        {
            int x = 36 + i * 4;
            int y = 14 + (i % 2);
            DrawTree(pixels, x, y, 2, i);
        }
    }

    private static void DrawPond(Color32[] pixels)
    {
        DrawEllipse(pixels, 42 * PixelsPerTile, 5 * PixelsPerTile,
            7 * PixelsPerTile, 4 * PixelsPerTile, new Color32(125, 83, 49, 255));
        DrawEllipse(pixels, 42 * PixelsPerTile, 5 * PixelsPerTile,
            6 * PixelsPerTile, 3 * PixelsPerTile, new Color32(76, 135, 186, 255));
        DrawEllipse(pixels, 42 * PixelsPerTile, 5 * PixelsPerTile,
            5 * PixelsPerTile, 2 * PixelsPerTile, new Color32(79, 157, 202, 255));

        for (int i = 0; i < 8; i++)
        {
            int x = 37 * PixelsPerTile + i * 11;
            int y = 4 * PixelsPerTile + (i % 3) * 13;
            PixelRect(pixels, x, y, 7, 2, new Color32(151, 199, 222, 255));
        }

        DrawReeds(pixels, 36, 8);
        DrawReeds(pixels, 46, 7);
    }

    private static void DrawReeds(Color32[] pixels, int tileX, int tileY)
    {
        int x = tileX * PixelsPerTile;
        int y = tileY * PixelsPerTile;
        PixelRect(pixels, x, y, 2, 9, LeafDark);
        PixelRect(pixels, x - 3, y + 5, 4, 2, Leaf);
        PixelRect(pixels, x + 1, y + 7, 5, 2, LeafLight);
    }

    private static void DrawFence(Color32[] pixels)
    {
        int left = 2 * PixelsPerTile;
        int right = 17 * PixelsPerTile;
        int bottom = 2 * PixelsPerTile;
        int top = 15 * PixelsPerTile;
        DrawFenceLine(pixels, left, top, right, top, true);
        DrawFenceLine(pixels, left, bottom, left, top, false);
        DrawFenceLine(pixels, right, bottom, right, top, false);
        DrawFenceLine(pixels, left, bottom, 9 * PixelsPerTile, bottom, true);
        DrawFenceLine(pixels, 12 * PixelsPerTile, bottom, right, bottom, true);
    }

    private static void DrawFenceLine(
        Color32[] pixels, int startX, int startY, int endX, int endY, bool horizontal)
    {
        Color32 shadow = new Color32(82, 49, 33, 255);
        Color32 rail = new Color32(151, 91, 52, 255);
        int length = horizontal ? endX - startX : endY - startY;

        if (horizontal)
        {
            PixelRect(pixels, startX, startY, length, 3, shadow);
            PixelRect(pixels, startX, startY + 2, length, 2, rail);
            PixelRect(pixels, startX, startY + 10, length, 3, shadow);
            PixelRect(pixels, startX, startY + 12, length, 2, rail);
        }
        else
        {
            PixelRect(pixels, startX, startY, 3, length, shadow);
            PixelRect(pixels, startX + 2, startY, 2, length, rail);
            PixelRect(pixels, startX + 10, startY, 3, length, shadow);
            PixelRect(pixels, startX + 12, startY, 2, length, rail);
        }

        int postStep = 2 * PixelsPerTile;
        for (int offset = 0; offset <= length; offset += postStep)
        {
            int x = horizontal ? startX + offset : startX;
            int y = horizontal ? startY : startY + offset;
            PixelRect(pixels, x - 2, y - 2, 6, 18, Wood);
            PixelRect(pixels, x - 1, y - 2, 3, 17, WoodLight);
        }
    }

    private static void DrawBuildings(Color32[] pixels)
    {
        DrawWindmill(pixels);
        DrawShed(pixels);
        DrawBarn(pixels);
        DrawHouse(pixels);
    }

    private static void DrawWindmill(Color32[] pixels)
    {
        TileRect(pixels, 4, 23, 7, 5, new Color32(126, 128, 136, 255));
        TileRect(pixels, 4, 23, 7, 1, new Color32(93, 96, 104, 255));
        for (int y = 24; y < 28; y += 2)
        {
            TileRect(pixels, 4, y, 7, 1, new Color32(163, 165, 169, 255));
        }

        TileRect(pixels, 4, 28, 7, 6, Wood);
        TileRect(pixels, 5, 29, 5, 4, WoodLight);
        TileRect(pixels, 6, 28, 3, 4, new Color32(58, 45, 39, 255));
        PixelRect(pixels, 7 * PixelsPerTile - 2, 28 * PixelsPerTile, 4, 40,
            new Color32(225, 175, 103, 255));
        DrawRoofRows(pixels, 4, 33, 7, 3, new Color32(91, 62, 48, 255));

        int centerX = 7 * PixelsPerTile;
        int centerY = 33 * PixelsPerTile;
        Color32 blade = new Color32(205, 182, 136, 255);
        DrawLine(pixels, centerX - 77, centerY - 77, centerX + 77, centerY + 77, blade, 5);
        DrawLine(pixels, centerX - 77, centerY + 77, centerX + 77, centerY - 77, blade, 5);
        PixelRect(pixels, centerX - 5, centerY - 5, 10, 10, Wood);
    }

    private static void DrawShed(Color32[] pixels)
    {
        TileRect(pixels, 3, 9, 8, 5, Wood);
        TileRect(pixels, 2, 13, 10, 2, Roof);
        TileRect(pixels, 3, 14, 8, 1, RoofLight);
        TileRect(pixels, 4, 9, 6, 1, new Color32(209, 178, 119, 255));
        TileRect(pixels, 5, 9, 4, 3, new Color32(135, 90, 54, 255));
        TileRect(pixels, 6, 9, 2, 2, new Color32(198, 157, 94, 255));
        DrawRoofRows(pixels, 2, 13, 10, 2, Roof);
    }

    private static void DrawBarn(Color32[] pixels)
    {
        DrawRoofTriangle(pixels, 16, 29, 17, 6, Roof);
        TileRect(pixels, 17, 29, 15, 1, RoofLight);
        TileRect(pixels, 18, 23, 13, 7, new Color32(148, 79, 60, 255));
        TileRect(pixels, 19, 24, 11, 5, new Color32(174, 96, 69, 255));

        for (int y = 24; y < 30; y += 2)
        {
            TileRect(pixels, 19, y, 11, 1, new Color32(129, 68, 55, 255));
        }

        TileRect(pixels, 22, 23, 6, 6, new Color32(102, 57, 43, 255));
        TileRect(pixels, 23, 23, 4, 5, new Color32(153, 84, 55, 255));
        PixelRect(pixels, 24 * PixelsPerTile - 1, 23 * PixelsPerTile, 2, 5 * PixelsPerTile,
            new Color32(78, 47, 39, 255));
        DrawLine(pixels, 22 * PixelsPerTile, 23 * PixelsPerTile,
            24 * PixelsPerTile, 28 * PixelsPerTile, WoodLight, 3);
        DrawLine(pixels, 28 * PixelsPerTile, 23 * PixelsPerTile,
            26 * PixelsPerTile, 28 * PixelsPerTile, WoodLight, 3);
        TileRect(pixels, 19, 27, 2, 2, new Color32(104, 153, 183, 255));
        TileRect(pixels, 28, 27, 2, 2, new Color32(104, 153, 183, 255));
    }

    private static void DrawHouse(Color32[] pixels)
    {
        DrawRoofTriangle(pixels, 34, 28, 14, 6, Roof);
        TileRect(pixels, 35, 28, 13, 1, RoofLight);
        TileRect(pixels, 36, 22, 11, 7, new Color32(219, 190, 132, 255));
        TileRect(pixels, 37, 23, 9, 5, new Color32(234, 207, 151, 255));
        TileRect(pixels, 40, 22, 3, 5, new Color32(131, 77, 52, 255));
        TileRect(pixels, 38, 25, 2, 2, new Color32(94, 147, 182, 255));
        TileRect(pixels, 44, 25, 2, 2, new Color32(94, 147, 182, 255));
        PixelRect(pixels, 38 * PixelsPerTile, 25 * PixelsPerTile, 2 * PixelsPerTile, 2, Wood);
        PixelRect(pixels, 44 * PixelsPerTile, 25 * PixelsPerTile, 2 * PixelsPerTile, 2, Wood);
        DrawRoofRows(pixels, 35, 28, 13, 5, RoofLight);
        TileRect(pixels, 39, 22, 1, 1, new Color32(222, 184, 122, 255));
        TileRect(pixels, 44, 22, 1, 1, new Color32(222, 184, 122, 255));
    }

    private static void DrawRoofTriangle(
        Color32[] pixels, int tileX, int tileY, int width, int height, Color32 color)
    {
        for (int row = 0; row < height; row++)
        {
            int inset = Mathf.RoundToInt(row * width / (2f * height));
            int rowX = tileX + inset;
            int rowWidth = width - inset * 2;
            TileRect(pixels, rowX, tileY + row, rowWidth, 1,
                row % 2 == 0 ? color : RoofLight);

            for (int x = rowX + (row % 2); x < rowX + rowWidth; x += 2)
            {
                PixelRect(pixels, x * PixelsPerTile, (tileY + row) * PixelsPerTile,
                    1, PixelsPerTile, RoofLight);
            }
        }
    }

    private static void DrawRoofRows(
        Color32[] pixels, int tileX, int tileY, int width, int height, Color32 color)
    {
        for (int y = 0; y < height; y++)
        {
            int rowY = tileY + y;
            TileRect(pixels, tileX, rowY, width, 1, (y % 2 == 0) ? color : Roof);
            for (int x = tileX + (y % 2); x < tileX + width; x += 2)
            {
                PixelRect(pixels, x * PixelsPerTile, rowY * PixelsPerTile,
                    1, PixelsPerTile, RoofLight);
            }
        }
    }

    private static void DrawTopForest(Color32[] pixels)
    {
        for (int x = -1; x < MapWidth; x += 5)
        {
            DrawTree(pixels, x, 33, 2, x);
        }
    }

    private static void DrawTree(Color32[] pixels, int tileX, int tileY, int radius, int seed)
    {
        int centerX = tileX * PixelsPerTile + PixelsPerTile / 2;
        int centerY = tileY * PixelsPerTile + PixelsPerTile / 2;
        int rx = radius * PixelsPerTile;
        int ry = radius * PixelsPerTile * 3 / 4;
        DrawEllipse(pixels, centerX, centerY - PixelsPerTile / 2, rx, ry,
            new Color32(73, 58, 39, 255));
        PixelRect(pixels, centerX - 5, centerY - ry, 10, ry, Wood);
        DrawEllipse(pixels, centerX, centerY, rx, ry, LeafDark);
        DrawEllipse(pixels, centerX - rx / 4, centerY + ry / 5,
            rx * 3 / 4, ry * 3 / 4, Leaf);
        DrawEllipse(pixels, centerX + rx / 4, centerY + ry / 4,
            rx / 2, ry / 2, LeafLight);

        int fruitCount = radius + 1;
        for (int i = 0; i < fruitCount; i++)
        {
            int fruitX = centerX - rx / 2 + ((seed * 17 + i * 23) % Mathf.Max(1, rx));
            int fruitY = centerY - ry / 3 + ((seed * 11 + i * 13) % Mathf.Max(1, ry));
            Color32 fruit = i % 2 == 0
                ? new Color32(229, 174, 58, 255)
                : new Color32(202, 72, 54, 255);
            PixelRect(pixels, fruitX, fruitY, 4, 4, fruit);
        }
    }

    private static void DrawGrassTufts(Color32[] pixels)
    {
        for (int x = 3; x < 17; x += 3)
        {
            for (int y = 3 + x % 2; y < 15; y += 4)
            {
                int px = x * PixelsPerTile + (x * 7 % 10);
                int py = y * PixelsPerTile + (y * 5 % 10);
                PixelRect(pixels, px, py, 3, 2, Leaf);
                PixelRect(pixels, px + 2, py + 2, 2, 2, LeafLight);
            }
        }
    }

    private static void DrawCobblestonePath(
        Color32[] pixels, int tileX, int tileY, int width, int height, int seed)
    {
        Color32[] stones =
        {
            new Color32(159, 167, 165, 255),
            new Color32(182, 187, 179, 255),
            new Color32(135, 150, 153, 255),
            new Color32(201, 198, 183, 255)
        };

        for (int y = tileY; y < tileY + height; y++)
        {
            for (int x = tileX; x < tileX + width; x++)
            {
                uint hash = (uint)(x * 92837111 ^ y * 689287499 ^ seed * 283923481);
                if (hash % 3 == 0)
                {
                    int px = x * PixelsPerTile + 2 + (int)(hash % 6);
                    int py = y * PixelsPerTile + 3 + (int)(hash >> 8) % 6;
                    Color32 stone = stones[(int)(hash % (uint)stones.Length)];
                    PixelRect(pixels, px, py, 7, 4, stone);
                    PixelRect(pixels, px + 1, py + 4, 5, 1,
                        new Color32(117, 108, 93, 255));
                }
            }
        }
    }

    private static void DrawEllipse(
        Color32[] pixels, int centerX, int centerY, int radiusX, int radiusY, Color32 color)
    {
        int minX = Mathf.Max(0, centerX - radiusX);
        int maxX = Mathf.Min(TextureWidth - 1, centerX + radiusX);
        int minY = Mathf.Max(0, centerY - radiusY);
        int maxY = Mathf.Min(TextureHeight - 1, centerY + radiusY);
        float radiusXSquared = radiusX * radiusX;
        float radiusYSquared = radiusY * radiusY;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float dx = x - centerX;
                float dy = y - centerY;
                if (dx * dx / radiusXSquared + dy * dy / radiusYSquared <= 1f)
                {
                    pixels[y * TextureWidth + x] = color;
                }
            }
        }
    }

    private static void DrawLine(
        Color32[] pixels, int x0, int y0, int x1, int y1, Color32 color, int thickness)
    {
        int dx = Mathf.Abs(x1 - x0);
        int sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0);
        int sy = y0 < y1 ? 1 : -1;
        int error = dx + dy;

        while (true)
        {
            PixelRect(pixels, x0 - thickness / 2, y0 - thickness / 2,
                thickness, thickness, color);
            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int doubledError = 2 * error;
            if (doubledError >= dy)
            {
                error += dy;
                x0 += sx;
            }

            if (doubledError <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }

    private static void TileRect(
        Color32[] pixels, int x, int y, int width, int height, Color32 color)
    {
        PixelRect(pixels, x * PixelsPerTile, y * PixelsPerTile,
            width * PixelsPerTile, height * PixelsPerTile, color);
    }

    private static void PixelRect(
        Color32[] pixels, int x, int y, int width, int height, Color32 color)
    {
        int minX = Mathf.Max(0, x);
        int minY = Mathf.Max(0, y);
        int maxX = Mathf.Min(TextureWidth, x + width);
        int maxY = Mathf.Min(TextureHeight, y + height);
        for (int py = minY; py < maxY; py++)
        {
            int rowStart = py * TextureWidth;
            for (int px = minX; px < maxX; px++)
            {
                pixels[rowStart + px] = color;
            }
        }
    }

    private static Vector3 TileToWorld(int tileX, int tileY)
    {
        return new Vector3(
            tileX - MapWidth / 2f + 0.5f,
            tileY - MapHeight / 2f + 0.5f,
            0f);
    }

    private void CreateAnimals(Sprite[] cows, Sprite[] chickens)
    {
        int[] cowX = { 5, 12, 8 };
        int[] cowY = { 6, 5, 3 };
        for (int i = 0; i < cowX.Length; i++)
        {
            CreateAnimal("Cow " + (i + 1), cows[i % cows.Length], cowX[i], cowY[i], 1.15f);
        }

        int[] chickenX = { 3, 14, 13, 6 };
        int[] chickenY = { 4, 9, 12, 3 };
        for (int i = 0; i < chickenX.Length; i++)
        {
            CreateAnimal("Chicken " + (i + 1),
                chickens[i % chickens.Length], chickenX[i], chickenY[i], 1.1f);
        }
    }

    private void CreateAnimal(string objectName, Sprite sprite, int tileX, int tileY, float scale)
    {
        if (sprite == null)
        {
            Debug.LogError(objectName + " has no sprite assigned.");
            return;
        }

        GameObject animal = new GameObject(objectName);
        animal.transform.SetParent(transform, false);
        animal.transform.localPosition = TileToWorld(tileX, tileY);
        animal.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = animal.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 1;
    }

    private void OnDestroy()
    {
        if (_mapSprite != null)
        {
            Destroy(_mapSprite);
        }

        if (_mapTexture != null)
        {
            Destroy(_mapTexture);
        }
    }
}
