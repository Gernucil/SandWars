using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Параметры склейки карты из орто-тайлов.
/// <para>
/// Хранится как обычный <see cref="Serializable"/>-объект: окно редактора пишет его в <c>EditorPrefs</c>,
/// а внешние скрипты (eval, батчи) могут собрать его руками и вызвать <see cref="MapTilesStitcher.Run"/>.
/// </para>
/// </summary>
[Serializable]
public sealed class MapTilesOptions
{
    [Tooltip("Папка с тайлами вида tile_x0_y0.png. Абсолютный путь или путь от корня проекта.")]
    public string SourceFolder = "";

    [Tooltip("Регулярное выражение для имени файла. Ровно две группы захвата: X тайла и Y тайла. " +
             "Расширение описывайте незахватывающей группой (?:png|jpg), иначе групп станет три.")]
    public string NameRegex = @"tile_x(-?\d+)_y(-?\d+)\.(?:png|jpg|jpeg)$";

    [Tooltip("Если включено, тайл с максимальным Y ложится верхней строкой изображения. " +
             "Если выключено — минимальный Y ложится верхней строкой.")]
    public bool FlipY = true;

    [Tooltip("Максимальный размер стороны итогового изображения. Если склейка больше — она уменьшается в целое число раз.")]
    public int MaxDimension = 8192;

    [Tooltip("Куда сохранить итоговое изображение. Путь от корня проекта, начинается с Assets/.")]
    public string OutputPath = "Assets/SandWars/Map/Generated/SandWars_Map.png";

    [Tooltip("Дополнительно сохранить чёрно-белую карту высот из яркости того же изображения.")]
    public bool ExportHeightmap;

    [Tooltip("Куда сохранить карту высот.")]
    public string HeightmapPath = "Assets/SandWars/Map/Generated/SandWars_Heightmap.png";

    [Tooltip("Инвертировать карту высот: тёмное станет высоким.")]
    public bool InvertHeightmap;

    [Tooltip("Держать пиксели читаемыми (нужно для будущих инструментов: мини-карта, рельеф).")]
    public bool Readable = true;

    [Tooltip("Импортировать без сжатия. Для карты и мини-карты обычно да.")]
    public bool Uncompressed = true;

    [Tooltip("Max Texture Size в настройках импорта (импортёр всё равно ужмёт большее).")]
    public int ImporterMaxSize = 8192;

    [Tooltip("Ширина карты в метрах. Только для метаданных, на пиксели не влияет.")]
    public float MapWidthMeters = 1000f;

    [Tooltip("Длина карты в метрах. Только для метаданных, на пиксели не влияет.")]
    public float MapHeightMeters = 1000f;

    [Tooltip("Максимальная высота рельефа в метрах. Только для метаданных, на пиксели не влияет.")]
    public float MaxHeightMeters = 60f;

    /// <summary>Независимая копия параметров (для предпросмотра и повторных прогонов).</summary>
    public MapTilesOptions Clone()
    {
        return JsonUtility.FromJson<MapTilesOptions>(JsonUtility.ToJson(this));
    }
}

/// <summary>Один тайл карты: координата в сетке и путь к файлу.</summary>
public sealed class MapTile
{
    /// <summary>X тайла в сетке (из имени файла).</summary>
    public int X;

    /// <summary>Y тайла в сетке (из имени файла).</summary>
    public int Y;

    /// <summary>Абсолютный путь к файлу тайла.</summary>
    public string Path;
}

/// <summary>
/// Результат сканирования папки: какие тайлы найдены и какую сетку они образуют.
/// </summary>
public sealed class MapTileLayout
{
    /// <summary>Найденные тайлы.</summary>
    public readonly List<MapTile> Tiles = new List<MapTile>();

    /// <summary>Файлы в папке, которые не подошли под выражение или не картинки.</summary>
    public readonly List<string> IgnoredFiles = new List<string>();

    /// <summary>Минимальный X сетки.</summary>
    public int MinX;

    /// <summary>Минимальный Y сетки.</summary>
    public int MinY;

    /// <summary>Максимальный X сетки.</summary>
    public int MaxX;

    /// <summary>Максимальный Y сетки.</summary>
    public int MaxY;

    /// <summary>Ширина одного тайла в пикселях (по первому найденному).</summary>
    public int TileWidth;

    /// <summary>Высота одного тайла в пикселях (по первому найденному).</summary>
    public int TileHeight;

    /// <summary>Сколько ячеек сетки осталось без файла.</summary>
    public int MissingCount;

    /// <summary>Причина, по которой раскладка невалидна. <c>null</c>, если всё хорошо.</summary>
    public string Error;

    /// <summary>Количество колонок в сетке.</summary>
    public int Columns { get { return MaxX - MinX + 1; } }

    /// <summary>Количество строк в сетке.</summary>
    public int Rows { get { return MaxY - MinY + 1; } }

    /// <summary>Ширина склейки без учёта уменьшения.</summary>
    public int OutputWidth { get { return Columns * TileWidth; } }

    /// <summary>Высота склейки без учёта уменьшения.</summary>
    public int OutputHeight { get { return Rows * TileHeight; } }

    /// <summary>Можно ли склеивать по этой раскладке.</summary>
    public bool IsValid { get { return string.IsNullOrEmpty(Error); } }

    /// <summary>Человекочитаемое описание раскладки для лога и окна.</summary>
    public string Describe()
    {
        if (!IsValid)
            return "Раскладка не готова: " + Error;

        var sb = new StringBuilder();
        sb.AppendFormat(CultureInfo.InvariantCulture,
            "Тайлов: {0}. Сетка {1}x{2} (X {3}..{4}, Y {5}..{6}). Тайл {7}x{8} px. Итог: {9}x{10} px.",
            Tiles.Count, Columns, Rows, MinX, MaxX, MinY, MaxY,
            TileWidth, TileHeight, OutputWidth, OutputHeight);

        if (MissingCount > 0)
            sb.AppendFormat(CultureInfo.InvariantCulture, " Пропусков в сетке: {0}.", MissingCount);

        return sb.ToString();
    }

    /// <summary>Текстовая сводка по пропущенным файлам (если были).</summary>
    public string DescribeIgnored()
    {
        if (IgnoredFiles.Count == 0)
            return string.Empty;

        return "Не подошли: " + string.Join(", ", IgnoredFiles.ToArray());
    }
}

/// <summary>
/// Склеивает набор орто-тайлов в одно изображение-карту.
/// <para>
/// Инструмент ничего не меняет в существующих сценах и префабах: он только читает исходные PNG
/// и создаёт новые ассеты (карту, карту высот, метаданные). Перезапись существующего файла
/// подтверждает вызывающая сторона — <see cref="Run"/> пишет без вопросов.
/// </para>
/// </summary>
public static class MapTilesStitcher
{
    /// <summary>Причина последней ошибки чтения тайла (для текста исключения).</summary>
    private const string NoPixelsMessage = "Не удалось прочитать пиксели изображения";

    /// <summary>
    /// Сканирует папку, находит тайлы по имени и определяет сетку.
    /// </summary>
    /// <param name="options">Параметры: папка, выражение, направление Y.</param>
    /// <returns>Раскладка; при ошибке поле <see cref="MapTileLayout.Error"/> заполнено.</returns>
    public static MapTileLayout Scan(MapTilesOptions options)
    {
        var layout = new MapTileLayout();

        if (options == null)
        {
            layout.Error = "Параметры не заданы.";
            return layout;
        }

        var folder = ToAbsolutePath(options.SourceFolder);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
        {
            layout.Error = "Папка не найдена: " + options.SourceFolder;
            return layout;
        }

        var regex = TryCreateTileRegex(options.NameRegex, out var regexError);
        if (regex == null)
        {
            layout.Error = regexError;
            return layout;
        }

        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        var files = Directory.GetFiles(folder, "*", SearchOption.TopDirectoryOnly);
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            var extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg")
                continue;

            var match = regex.Match(Path.GetFileName(file));
            if (!match.Success)
            {
                layout.IgnoredFiles.Add(Path.GetFileName(file));
                continue;
            }

            if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var x) ||
                !int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var y))
            {
                layout.IgnoredFiles.Add(Path.GetFileName(file));
                continue;
            }

            var key = x + ":" + y;
            if (seen.TryGetValue(key, out var previous))
            {
                layout.Error = string.Format(CultureInfo.InvariantCulture,
                    "Две картинки на одну ячейку x={0} y={1}: {2} и {3}.",
                    x, y, Path.GetFileName(previous), Path.GetFileName(file));
                return layout;
            }

            seen[key] = file;
            layout.Tiles.Add(new MapTile { X = x, Y = y, Path = file });
        }

        if (layout.Tiles.Count == 0)
        {
            layout.Error = "В папке нет картинок под выражение \"" + options.NameRegex + "\".";
            return layout;
        }

        layout.MinX = int.MaxValue;
        layout.MinY = int.MaxValue;
        layout.MaxX = int.MinValue;
        layout.MaxY = int.MinValue;

        foreach (var tile in layout.Tiles)
        {
            layout.MinX = Mathf.Min(layout.MinX, tile.X);
            layout.MaxX = Mathf.Max(layout.MaxX, tile.X);
            layout.MinY = Mathf.Min(layout.MinY, tile.Y);
            layout.MaxY = Mathf.Max(layout.MaxY, tile.Y);
        }

        layout.MissingCount = layout.Columns * layout.Rows - layout.Tiles.Count;

        if (!TryReadSize(layout.Tiles[0].Path, out var width, out var height, out var sizeError))
        {
            layout.Error = sizeError;
            return layout;
        }

        layout.TileWidth = width;
        layout.TileHeight = height;
        return layout;
    }

    /// <summary>
    /// Склеивает тайлы в одну текстуру. Пиксели идут снизу вверх, как в <see cref="Texture2D"/>,
    /// поэтому ориентация картинки в PNG остаётся правильной.
    /// </summary>
    /// <param name="options">Параметры (нужны <see cref="MapTilesOptions.FlipY"/> и лимит размера).</param>
    /// <param name="layout">Раскладка из <see cref="Scan"/>.</param>
    /// <param name="log">Куда писать прогресс и предупреждения. Может быть <c>null</c>.</param>
    /// <returns>Новая текстура. Уничтожать через <c>DestroyImmediate</c> после использования.</returns>
    public static Texture2D Stitch(MapTilesOptions options, MapTileLayout layout, Action<string> log)
    {
        if (options == null)
            throw new ArgumentNullException(nameof(options));

        if (layout == null || !layout.IsValid)
            throw new InvalidOperationException("Раскладка не готова: " + (layout != null ? layout.Error : "null"));

        var maxDimension = Mathf.Clamp(options.MaxDimension, 64, Mathf.Max(64, SystemInfo.maxTextureSize));
        var fullWidth = layout.OutputWidth;
        var fullHeight = layout.OutputHeight;

        var factor = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(fullWidth, fullHeight) / (float)maxDimension));
        var tileWidth = Mathf.Max(1, layout.TileWidth / factor);
        var tileHeight = Mathf.Max(1, layout.TileHeight / factor);
        var width = layout.Columns * tileWidth;
        var height = layout.Rows * tileHeight;

        if (factor > 1)
        {
            log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                "Склейка {0}x{1} px больше лимита {2} — уменьшаю в {3} раз(а) до {4}x{5} px.",
                fullWidth, fullHeight, maxDimension, factor, width, height));
        }

        if ((long)width * height > 64L * 1024L * 1024L)
            log?.Invoke("Внимание: изображение больше 64 Мпикс — операция может занять время и память.");

        var lookup = new Dictionary<string, MapTile>(layout.Tiles.Count, StringComparer.Ordinal);
        foreach (var tile in layout.Tiles)
            lookup[tile.X + ":" + tile.Y] = tile;

        var buffer = new Color32[width * height];
        var placed = 0;

        try
        {
            for (var row = 0; row < layout.Rows; row++)
            {
                var tileY = options.FlipY ? layout.MaxY - row : layout.MinY + row;
                var destinationRow = (layout.Rows - 1 - row) * tileHeight;

                for (var column = 0; column < layout.Columns; column++)
                {
                    var tileX = layout.MinX + column;

                    if (!lookup.TryGetValue(tileX + ":" + tileY, out var tile))
                    {
                        log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                            "Нет тайла x={0} y={1} — в сетке останется прозрачная дырка.", tileX, tileY));
                        continue;
                    }

                    var pixels = ReadPixels(tile.Path, out var sourceWidth, out var sourceHeight);
                    if (sourceWidth != layout.TileWidth || sourceHeight != layout.TileHeight)
                    {
                        log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                            "Тайл {0} размером {1}x{2}, ожидался {3}x{4} — пропущен.",
                            Path.GetFileName(tile.Path), sourceWidth, sourceHeight, layout.TileWidth, layout.TileHeight));
                        continue;
                    }

                    var blockWidth = tileWidth;
                    var blockHeight = tileHeight;

                    if (factor > 1)
                    {
                        pixels = Downscale(pixels, sourceWidth, sourceHeight, factor, out var scaledWidth, out var scaledHeight);
                        if (scaledWidth != tileWidth || scaledHeight != tileHeight)
                        {
                            log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                                "Тайл {0} после уменьшения стал {1}x{2} вместо {3}x{4} — пропущен.",
                                Path.GetFileName(tile.Path), scaledWidth, scaledHeight, tileWidth, tileHeight));
                            continue;
                        }
                    }

                    CopyRows(pixels, blockWidth, blockHeight,
                        buffer, width,
                        column * tileWidth, destinationRow);

                    placed++;
                }

                if (layout.Rows > 1)
                {
                    var progress = (float)row / layout.Rows;
                    EditorUtility.DisplayProgressBar("Склейка карты", "Строка " + (row + 1) + " из " + layout.Rows, progress);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels32(buffer);
        texture.Apply(false, false);

        log?.Invoke(string.Format(CultureInfo.InvariantCulture,
            "Склеено тайлов: {0} из {1}. Итог: {2}x{3} px.", placed, layout.Tiles.Count, width, height));

        return texture;
    }

    /// <summary>
    /// Полный прогон: скан, склейка, сохранение карты (и карты высот, если включено) и метаданных.
    /// </summary>
    /// <param name="options">Параметры прогона.</param>
    /// <param name="log">Куда писать прогресс. Может быть <c>null</c>.</param>
    /// <returns>Путь сохранённого изображения относительно корня проекта.</returns>
    public static string Run(MapTilesOptions options, Action<string> log = null)
    {
        if (options == null)
            throw new ArgumentNullException(nameof(options));

        var layout = Scan(options);
        if (!layout.IsValid)
            throw new InvalidOperationException(layout.Error);

        log?.Invoke(layout.Describe());
        if (layout.IgnoredFiles.Count > 0)
            log?.Invoke(layout.DescribeIgnored());

        Texture2D texture = null;
        try
        {
            texture = Stitch(options, layout, log);

            SavePng(texture, options.OutputPath, true,
                options.Readable, options.Uncompressed, options.ImporterMaxSize, log);

            if (options.ExportHeightmap)
            {
                var heightmap = ToGrayscale(texture, options.InvertHeightmap);
                try
                {
                    SavePng(heightmap, options.HeightmapPath, false,
                        options.Readable, options.Uncompressed, options.ImporterMaxSize, log);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(heightmap);
                }
            }

            WriteMetadata(options, layout, texture, log);
            AssetDatabase.SaveAssets();
            return options.OutputPath;
        }
        finally
        {
            if (texture != null)
                UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    /// <summary>Есть ли уже ассет по этому пути (нужно для подтверждения перезаписи).</summary>
    public static bool AssetExists(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath))
            return false;

        return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath) != null
               || File.Exists(ToAbsolutePath(assetPath));
    }

    /// <summary>
    /// Сохраняет текстуру как PNG в проект и настраивает импортёр.
    /// </summary>
    /// <param name="texture">Что сохранять.</param>
    /// <param name="assetPath">Путь от корня проекта, начинается с <c>Assets/</c>.</param>
    /// <param name="srgb">Линейные картинки (карта высот) импортируются с выключенным sRGB.</param>
    /// <param name="readable">Держать пиксели читаемыми.</param>
    /// <param name="uncompressed">Без сжатия.</param>
    /// <param name="importerMaxSize">Max Texture Size у импортёра.</param>
    /// <param name="log">Куда писать прогресс.</param>
    public static void SavePng(Texture2D texture, string assetPath, bool srgb,
        bool readable, bool uncompressed, int importerMaxSize, Action<string> log)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));

        ValidateAssetPath(assetPath);
        if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Изображение сохраняется только в .png: " + assetPath);

        EnsureAssetFolder(assetPath);

        var bytes = texture.EncodeToPNG();
        if (bytes == null || bytes.Length == 0)
            throw new InvalidOperationException("Не удалось закодировать PNG: " + assetPath);

        File.WriteAllBytes(ToAbsolutePath(assetPath), bytes);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        ApplyImporterSettings(assetPath, srgb, readable, uncompressed, importerMaxSize, log);

        log?.Invoke(string.Format(CultureInfo.InvariantCulture,
            "Сохранено: {0} ({1} КБ).", assetPath, bytes.Length / 1024));
    }

    /// <summary>
    /// Приводит изображение к оттенкам серого по яркости — заготовка карты высот.
    /// </summary>
    /// <param name="source">Исходное изображение карты.</param>
    /// <param name="invert">Инвертировать: тёмное станет высоким.</param>
    /// <returns>Новая одноканальная по смыслу текстура в формате RGBA32.</returns>
    public static Texture2D ToGrayscale(Texture2D source, bool invert)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));

        var pixels = source.GetPixels32();
        for (var i = 0; i < pixels.Length; i++)
        {
            var pixel = pixels[i];
            var luminance = (byte)Mathf.Clamp(Mathf.RoundToInt(0.299f * pixel.r + 0.587f * pixel.g + 0.114f * pixel.b), 0, 255);
            if (invert)
                luminance = (byte)(255 - luminance);

            pixels[i] = new Color32(luminance, luminance, luminance, 255);
        }

        var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }

    /// <summary>
    /// Настраивает импортёр текстуры под карту: без мипмапов, без NPOT-ужатия, Clamp.
    /// </summary>
    private static void ApplyImporterSettings(string assetPath, bool srgb,
        bool readable, bool uncompressed, int importerMaxSize, Action<string> log)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            log?.Invoke("Не удалось получить TextureImporter для " + assetPath + " — настройки импорта не тронуты.");
            return;
        }

        importer.textureType = TextureImporterType.Default;
        importer.maxTextureSize = Mathf.Clamp(importerMaxSize, 32, Mathf.Max(32, SystemInfo.maxTextureSize));
        importer.mipmapEnabled = false;
        importer.isReadable = readable;
        importer.sRGBTexture = srgb;
        importer.alphaIsTransparency = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = uncompressed
            ? TextureImporterCompression.Uncompressed
            : TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();

        log?.Invoke(string.Format(CultureInfo.InvariantCulture,
            "Импорт: maxSize {0}, без сжатия: {1}, readable: {2}.",
            importer.maxTextureSize, uncompressed, readable));
    }

    /// <summary>
    /// Пишет рядом с картой JSON с масштабом: метры, пиксели на метр, размер сетки.
    /// </summary>
    private static void WriteMetadata(MapTilesOptions options, MapTileLayout layout, Texture2D texture, Action<string> log)
    {
        var metadata = new MapMetadata
        {
            MapName = Path.GetFileNameWithoutExtension(options.OutputPath),
            ImageWidth = texture.width,
            ImageHeight = texture.height,
            MapWidthMeters = options.MapWidthMeters,
            MapHeightMeters = options.MapHeightMeters,
            MaxHeightMeters = options.MaxHeightMeters,
            PixelsPerMeterX = options.MapWidthMeters > 0f ? texture.width / options.MapWidthMeters : 0f,
            PixelsPerMeterY = options.MapHeightMeters > 0f ? texture.height / options.MapHeightMeters : 0f,
            TileColumns = layout.Columns,
            TileRows = layout.Rows,
            TileWidth = layout.TileWidth,
            TileHeight = layout.TileHeight,
            FlipY = options.FlipY,
            SourceFolder = options.SourceFolder,
            CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
        };

        var jsonPath = Path.ChangeExtension(options.OutputPath, ".json");
        ValidateAssetPath(jsonPath);
        EnsureAssetFolder(jsonPath);
        File.WriteAllText(ToAbsolutePath(jsonPath), JsonUtility.ToJson(metadata, true), new UTF8Encoding(false));
        AssetDatabase.ImportAsset(jsonPath, ImportAssetOptions.ForceUpdate);

        log?.Invoke("Метаданные: " + jsonPath);
    }

    /// <summary>Метаданные карты, сохраняются рядом с изображением.</summary>
    [Serializable]
    private sealed class MapMetadata
    {
        public string MapName;
        public int ImageWidth;
        public int ImageHeight;
        public float MapWidthMeters;
        public float MapHeightMeters;
        public float MaxHeightMeters;
        public float PixelsPerMeterX;
        public float PixelsPerMeterY;
        public int TileColumns;
        public int TileRows;
        public int TileWidth;
        public int TileHeight;
        public bool FlipY;
        public string SourceFolder;
        public string CreatedAt;
    }

    /// <summary>Создаёт регулярное выражение и проверяет, что в нём ровно две группы захвата.</summary>
    private static Regex TryCreateTileRegex(string pattern, out string error)
    {
        error = null;

        if (string.IsNullOrEmpty(pattern))
        {
            error = "Не задано выражение имени файла.";
            return null;
        }

        Regex regex;
        try
        {
            regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException exception)
        {
            error = "Выражение не компилируется: " + exception.Message;
            return null;
        }

        if (regex.GetGroupNumbers().Length != 3)
        {
            error = "В выражении должно быть ровно две группы захвата: X и Y. " +
                    "Расширение описывайте незахватывающей группой, например \\.(?:png|jpg|jpeg)$.";
            return null;
        }

        return regex;
    }

    /// <summary>Читает только размеры картинки, не поднимая полный массив пикселей.</summary>
    private static bool TryReadSize(string path, out int width, out int height, out string error)
    {
        width = 0;
        height = 0;
        error = null;

        try
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path)))
                {
                    error = "Не читается как изображение: " + Path.GetFileName(path);
                    return false;
                }

                width = texture.width;
                height = texture.height;
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
        catch (Exception exception)
        {
            error = "Ошибка чтения " + Path.GetFileName(path) + ": " + exception.Message;
            return false;
        }
    }

    /// <summary>Читает пиксели тайла (снизу вверх, как у Texture2D).</summary>
    private static Color32[] ReadPixels(string path, out int width, out int height)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(path)))
                throw new InvalidOperationException(NoPixelsMessage + ": " + Path.GetFileName(path));

            width = texture.width;
            height = texture.height;
            return texture.GetPixels32();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    /// <summary>Уменьшает тайл в целое число раз усреднением блоков.</summary>
    private static Color32[] Downscale(Color32[] source, int width, int height, int factor,
        out int resultWidth, out int resultHeight)
    {
        resultWidth = Mathf.Max(1, width / factor);
        resultHeight = Mathf.Max(1, height / factor);

        var result = new Color32[resultWidth * resultHeight];
        var samples = factor * factor;

        for (var y = 0; y < resultHeight; y++)
        {
            var sourceY = y * factor;
            for (var x = 0; x < resultWidth; x++)
            {
                var sourceX = x * factor;
                int red = 0, green = 0, blue = 0, alpha = 0;

                for (var offsetY = 0; offsetY < factor; offsetY++)
                {
                    var row = Mathf.Min(height - 1, sourceY + offsetY) * width;
                    for (var offsetX = 0; offsetX < factor; offsetX++)
                    {
                        var pixel = source[row + Mathf.Min(width - 1, sourceX + offsetX)];
                        red += pixel.r;
                        green += pixel.g;
                        blue += pixel.b;
                        alpha += pixel.a;
                    }
                }

                result[y * resultWidth + x] = new Color32(
                    (byte)(red / samples),
                    (byte)(green / samples),
                    (byte)(blue / samples),
                    (byte)(alpha / samples));
            }
        }

        return result;
    }

    /// <summary>Копирует блок тайла в общий буфер построчно.</summary>
    private static void CopyRows(Color32[] source, int sourceWidth, int sourceHeight,
        Color32[] destination, int destinationWidth, int destinationX, int destinationY)
    {
        for (var row = 0; row < sourceHeight; row++)
        {
            Array.Copy(source, row * sourceWidth,
                destination, (destinationY + row) * destinationWidth + destinationX,
                sourceWidth);
        }
    }

    /// <summary>Путь от корня проекта: <c>Assets/...</c> превращается в абсолютный.</summary>
    private static string ToAbsolutePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        if (Path.IsPathRooted(path))
            return path;

        var projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.GetFullPath(Path.Combine(projectRoot, path));
    }

    /// <summary>Создаёт папки ассета, если их ещё нет.</summary>
    private static void EnsureAssetFolder(string assetPath)
    {
        var directory = Path.GetDirectoryName(assetPath);
        if (string.IsNullOrEmpty(directory))
            return;

        var absolute = ToAbsolutePath(directory);
        if (Directory.Exists(absolute))
            return;

        Directory.CreateDirectory(absolute);
        AssetDatabase.Refresh();
    }

    /// <summary>Проверяет, что путь ведёт внутрь папки <c>Assets</c>.</summary>
    private static void ValidateAssetPath(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath))
            throw new ArgumentException("Путь сохранения не задан.");

        if (!assetPath.Replace('\\', '/').StartsWith("Assets/", StringComparison.Ordinal))
            throw new ArgumentException("Путь должен начинаться с Assets/: " + assetPath);
    }
}
