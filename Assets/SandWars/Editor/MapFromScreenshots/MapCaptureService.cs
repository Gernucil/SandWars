using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Параметры снимка сцены сверху и нарезки его на тайлы.
/// <para>
/// Разрешение выводится из площади в метрах и плотности «пикселей на метр», поэтому картинка
/// не растягивается: обе оси считаются с одной плотностью. Если результат больше
/// <see cref="MaxSidePixels"/>, обе стороны уменьшаются пропорционально.
/// </para>
/// </summary>
[Serializable]
public sealed class MapCaptureOptions
{
    [Tooltip("Центр снимка в мире: X и Z. Y берётся автоматически, камера смотрит вниз.")]
    public Vector2 Center = Vector2.zero;

    [Tooltip("Площадь снимка в метрах: ширина по X и длина по Z.")]
    public Vector2 WorldSize = new Vector2(3000f, 3000f);

    [Tooltip("Плотность снимка: сколько пикселей приходится на метр.")]
    public float PixelsPerMeter = 1f;

    [Tooltip("Предел стороны итоговой картинки (упирается в лимит GPU).")]
    public int MaxSidePixels = 8192;

    [Tooltip("Какие слои попадают в кадр.")]
    public LayerMask CullingMask = ~0;

    [Tooltip("Спрятать все корневые Canvas на время снимка, чтобы в кадр не попал UI.")]
    public bool HideCanvases = true;

    [Tooltip("Отключить туман на время снимка: сверху он закрашивает всю картинку.")]
    public bool DisableFog = true;

    [Tooltip("Прозрачный фон вместо чёрного.")]
    public bool TransparentBackground = true;

    [Tooltip("Куда сохранить снимок. Путь от корня проекта (Assets/...) или абсолютный.")]
    public string OutputPath = "Assets/SandWars/Map/Generated/SandWars_Capture.png";

    [Tooltip("Сразу нарезать снимок на равные тайлы.")]
    public bool SplitAfterCapture = true;

    [Tooltip("Папка для тайлов. По умолчанию рядом с картой, внутри Assets.")]
    public string TileFolder = "Assets/SandWars/Map/Tiles";

    [Tooltip("Сторона сетки: 3 — это 3x3 = девять равных тайлов.")]
    public int GridSize = 3;

    [Tooltip("Импортировать тайлы как Sprite — так их сразу можно ставить в UI Image.")]
    public bool TilesAsSprites;

    [Tooltip("Держать пиксели снимка читаемыми.")]
    public bool Readable = true;

    [Tooltip("Импортировать снимок без сжатия.")]
    public bool Uncompressed = true;
}

/// <summary>
/// Снимок сцены сверху ортокамерой и нарезка его на тайлы карты.
/// <para>
/// Камера временная: создаётся с <see cref="HideFlags.HideAndDontSave"/>, рендерит в
/// <see cref="RenderTexture"/> и сразу уничтожается. На время снимка прячутся корневые Canvas
/// и отключается туман — иначе в кадр попадёт UI или дымка.
/// </para>
/// <para>
/// Кадр режется на сетку <see cref="MapCaptureOptions.GridSize"/>×N (по умолчанию 3×3 — девять
/// равных тайлов). Стороны кадра заранее выравниваются под сетку, поэтому куски одинаковые,
/// а их объединение точно равно снимку.
/// </para>
/// </summary>
public static class MapCaptureService
{
    /// <summary>Имя файла тайла; совпадает с выражением по умолчанию в <see cref="MapTilesOptions"/>.</summary>
    public const string TileNameFormat = "tile_x{0}_y{1}.png";

    /// <summary>Высота, с которой снимается сцена. Ортокамере всё равно, важен только диапазон дальности.</summary>
    private const float CameraHeight = 500f;

    /// <summary>
    /// Считает итоговое разрешение снимка по площади и плотности.
    /// </summary>
    /// <param name="options">Параметры снимка.</param>
    /// <param name="wasLimited">Упирались ли в лимит стороны.</param>
    /// <returns>Размер картинки в пикселях.</returns>
    public static Vector2Int ComputeResolution(MapCaptureOptions options, out bool wasLimited)
    {
        wasLimited = false;

        var density = Mathf.Max(0.01f, options.PixelsPerMeter);
        var width = Mathf.RoundToInt(Mathf.Max(1f, options.WorldSize.x) * density);
        var height = Mathf.RoundToInt(Mathf.Max(1f, options.WorldSize.y) * density);

        var limit = Mathf.Clamp(options.MaxSidePixels, 64, Mathf.Max(64, SystemInfo.maxTextureSize));
        var longest = Mathf.Max(width, height);

        if (longest > limit)
        {
            // Обе стороны делим одинаково, иначе картинка растянется.
            var scale = limit / (float)longest;
            width = Mathf.Max(1, Mathf.RoundToInt(width * scale));
            height = Mathf.Max(1, Mathf.RoundToInt(height * scale));
            wasLimited = true;
        }

        if (!options.SplitAfterCapture)
            return new Vector2Int(width, height);

        // Выравниваем стороны под сетку: только тогда тайлы одинаковые и без остатка.
        var grid = Mathf.Clamp(options.GridSize, 1, 32);
        var alignedWidth = Mathf.Max(grid, Mathf.CeilToInt(width / (float)grid) * grid);
        var alignedHeight = Mathf.Max(grid, Mathf.CeilToInt(height / (float)grid) * grid);

        if (Mathf.Max(alignedWidth, alignedHeight) > limit)
        {
            // Выравнивание вверх могло выйти за лимит — тогда округляем вниз от исходной стороны,
            // иначе снимок окажется на grid-1 пикселей больше разрешённого.
            alignedWidth = Mathf.Max(grid, width / grid * grid);
            alignedHeight = Mathf.Max(grid, height / grid * grid);
            wasLimited = true;
        }

        return new Vector2Int(alignedWidth, alignedHeight);
    }

    /// <summary>
    /// Делает снимок сцены сверху, сохраняет его и при необходимости режет на тайлы.
    /// </summary>
    /// <param name="options">Параметры снимка.</param>
    /// <param name="log">Куда писать прогресс. Может быть <c>null</c>.</param>
    /// <returns>Сколько тайлов записано (0, если нарезка выключена).</returns>
    public static int Capture(MapCaptureOptions options, Action<string> log = null)
    {
        if (options == null)
            throw new ArgumentNullException(nameof(options));

        var resolution = ComputeResolution(options, out var wasLimited);
        if (wasLimited)
        {
            log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                "Разрешение урезано до лимита {0} px: снимок будет {1}x{2}.",
                options.MaxSidePixels, resolution.x, resolution.y));
        }

        if (resolution.x > 4096 || resolution.y > 4096)
        {
            log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                "Внимание: снимок {0}x{1} px — это {2} МБ в памяти, рендер может занять время.",
                resolution.x, resolution.y, (long)resolution.x * resolution.y * 4 / (1024 * 1024)));
        }

        Texture2D texture = null;
        try
        {
            texture = RenderTopDown(options, resolution.x, resolution.y, log);
            SaveTexture(texture, options.OutputPath, options.Readable, options.Uncompressed, log);

            if (!options.SplitAfterCapture)
                return 0;

            var tiles = SplitTexture(texture, options, log);
            return tiles;
        }
        finally
        {
            if (texture != null)
                UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    /// <summary>
    /// Рендерит сцену сверху в отдельную текстуру. Пиксели читаются снизу вверх,
    /// поэтому сохранённый PNG получается правильной стороной.
    /// </summary>
    /// <param name="options">Параметры кадра.</param>
    /// <param name="width">Ширина в пикселях.</param>
    /// <param name="height">Высота в пикселях.</param>
    /// <param name="log">Куда писать прогресс.</param>
    /// <returns>Новая читаемая текстура.</returns>
    public static Texture2D RenderTopDown(MapCaptureOptions options, int width, int height, Action<string> log)
    {
        var cameraObject = new GameObject("~MapCaptureCamera")
        {
            hideFlags = HideFlags.HideAndDontSave
        };

        var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            antiAliasing = 1,
            hideFlags = HideFlags.HideAndDontSave
        };

        var mutedCanvases = new List<Canvas>();
        var previousFog = RenderSettings.fog;
        var previousActive = RenderTexture.active;

        try
        {
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(0.01f, options.WorldSize.y) * 0.5f;
            camera.transform.position = new Vector3(options.Center.x, CameraHeight, options.Center.y);
            camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = CameraHeight * 4f;
            camera.cullingMask = options.CullingMask;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = options.TransparentBackground ? new Color(0f, 0f, 0f, 0f) : Color.black;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.useOcclusionCulling = false;
            camera.depth = -100f;

            DisablePostProcessing(camera);

            if (options.HideCanvases)
                MuteRootCanvases(mutedCanvases);

            if (options.DisableFog)
                RenderSettings.fog = false;

            if (!renderTexture.Create())
                throw new InvalidOperationException("Не удалось создать RenderTexture " + width + "x" + height + ".");

            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture.active = renderTexture;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply(false, false);

            log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                "Снимок готов: {0}x{1} px, центр ({2}; {3}), площадь {4}x{5} м.",
                width, height, options.Center.x, options.Center.y,
                options.WorldSize.x, options.WorldSize.y));

            return texture;
        }
        finally
        {
            RenderTexture.active = previousActive;
            RenderSettings.fog = previousFog;
            UnmuteCanvases(mutedCanvases);

            if (renderTexture != null)
            {
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }

            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }

    /// <summary>
    /// Режет текстуру на равные тайлы сетки <see cref="MapCaptureOptions.GridSize"/> и пишет их как
    /// <c>tile_x{0}_y{1}.png</c>.
    /// <para>
    /// Y считается снизу вверх: y = 0 — нижняя полоса картинки. Это совпадает с настройкой
    /// «Y растёт вверх» в склейке, поэтому обратная сборка даёт ту же ориентацию.
    /// Сторона снимка выравнивается под сетку в <see cref="ComputeResolution"/>, поэтому тайлы
    /// получаются одинаковыми, а их объединение точно равно исходнику. Если режут чужое
    /// изображение, которое не делится на сетку, крайние тайлы добиваются прозрачностью.
    /// </para>
    /// </summary>
    /// <param name="source">Читаемая текстура-снимок.</param>
    /// <param name="options">Откуда берутся папка, сетка и настройки импорта тайлов.</param>
    /// <param name="log">Куда писать прогресс.</param>
    /// <returns>Количество записанных файлов.</returns>
    public static int SplitTexture(Texture2D source, MapCaptureOptions options, Action<string> log)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));

        if (options == null)
            throw new ArgumentNullException(nameof(options));

        if (!source.isReadable)
            throw new InvalidOperationException("Текстура не читаемая — нарезка невозможна.");

        if (string.IsNullOrEmpty(options.TileFolder))
            throw new ArgumentException("Не задана папка для тайлов.");

        var grid = Mathf.Clamp(options.GridSize, 1, 32);
        var tileWidth = Mathf.CeilToInt(source.width / (float)grid);
        var tileHeight = Mathf.CeilToInt(source.height / (float)grid);
        var padded = tileWidth * grid != source.width || tileHeight * grid != source.height;

        var absoluteFolder = ToAbsoluteFolder(options.TileFolder);
        Directory.CreateDirectory(absoluteFolder);
        var insideAssets = IsInsideAssets(options.TileFolder);

        var written = 0;
        try
        {
            for (var row = 0; row < grid; row++)
            {
                for (var column = 0; column < grid; column++)
                {
                    var sourceX = column * tileWidth;
                    var sourceY = row * tileHeight;
                    var copyWidth = Mathf.Clamp(source.width - sourceX, 0, tileWidth);
                    var copyHeight = Mathf.Clamp(source.height - sourceY, 0, tileHeight);

                    var tile = new Texture2D(tileWidth, tileHeight, TextureFormat.RGBA32, false, false);
                    try
                    {
                        // Тайлы одинаковые по размеру: всё, что не попало из исходника, остаётся прозрачным.
                        var empty = new Color32[tileWidth * tileHeight];
                        tile.SetPixels32(empty);

                        if (copyWidth > 0 && copyHeight > 0)
                        {
                            tile.SetPixels(0, 0, copyWidth, copyHeight,
                                source.GetPixels(sourceX, sourceY, copyWidth, copyHeight));
                        }

                        tile.Apply(false, false);

                        var fileName = string.Format(CultureInfo.InvariantCulture, TileNameFormat, column, row);
                        SaveTile(tile, Path.Combine(absoluteFolder, fileName), insideAssets, options);
                        written++;
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(tile);
                    }
                }

                if (grid > 1)
                {
                    EditorUtility.DisplayProgressBar("Нарезка на тайлы",
                        "Строка " + (row + 1) + " из " + grid, (row + 1) / (float)grid);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (insideAssets)
            AssetDatabase.Refresh();

        if (padded)
        {
            log?.Invoke(string.Format(CultureInfo.InvariantCulture,
                "Внимание: {0}x{1} px не делится на {2} — крайние тайлы дополнены прозрачностью, " +
                "и их объединение больше исходника.",
                source.width, source.height, grid));
        }

        log?.Invoke(string.Format(CultureInfo.InvariantCulture,
            "Тайлы: {0} шт. по {1}x{2} px в {3} (сетка {4}x{4}).",
            written, tileWidth, tileHeight, options.TileFolder, grid));

        return written;
    }

    /// <summary>
    /// Режет на тайлы уже сохранённый PNG-ассет (читать из него удобнее, чем из памяти).
    /// </summary>
    /// <param name="assetPath">Путь к снимку.</param>
    /// <param name="options">Откуда берутся папка, сетка и настройки импорта тайлов.</param>
    /// <param name="log">Куда писать прогресс.</param>
    /// <returns>Количество записанных файлов.</returns>
    public static int SplitAsset(string assetPath, MapCaptureOptions options, Action<string> log)
    {
        if (options == null)
            throw new ArgumentNullException(nameof(options));

        var absolutePath = ToAbsolutePath(assetPath);
        if (!File.Exists(absolutePath))
            throw new FileNotFoundException("Не найден снимок: " + assetPath);

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(absolutePath)))
                throw new InvalidOperationException("Не читается как изображение: " + assetPath);

            return SplitTexture(texture, options, log);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    /// <summary>
    /// Пишет тайл: внутрь <c>Assets</c> — как ассет с настройками карты, иначе обычным файлом.
    /// </summary>
    private static void SaveTile(Texture2D tile, string absolutePath, bool insideAssets, MapCaptureOptions options)
    {
        if (!insideAssets)
        {
            File.WriteAllBytes(absolutePath, tile.EncodeToPNG());
            return;
        }

        var projectRoot = Directory.GetParent(Application.dataPath).FullName;
        var relativePath = absolutePath.Substring(projectRoot.Length)
            .TrimStart(Path.DirectorySeparatorChar, '/')
            .Replace('\\', '/');

        MapTilesStitcher.SavePng(tile, relativePath, true,
            options.Readable, options.Uncompressed, Mathf.Max(tile.width, tile.height), null);

        if (!options.TilesAsSprites)
            return;

        var importer = AssetImporter.GetAtPath(relativePath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.SaveAndReimport();
    }

    /// <summary>
    /// Сохраняет текстуру: внутрь <c>Assets</c> — как ассет с настройками карты, иначе просто файл.
    /// </summary>
    private static void SaveTexture(Texture2D texture, string path, bool readable, bool uncompressed, Action<string> log)
    {
        if (string.IsNullOrEmpty(path))
            throw new ArgumentException("Не задан путь сохранения снимка.");

        if (IsInsideAssets(path))
        {
            MapTilesStitcher.SavePng(texture, path, true, readable, uncompressed,
                Mathf.Max(texture.width, texture.height), log);
            return;
        }

        var absolutePath = ToAbsolutePath(path);
        var directory = Path.GetDirectoryName(absolutePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var bytes = texture.EncodeToPNG();
        File.WriteAllBytes(absolutePath, bytes);

        log?.Invoke(string.Format(CultureInfo.InvariantCulture,
            "Снимок сохранён вне Assets: {0} ({1} КБ).", path, bytes.Length / 1024));
    }

    /// <summary>Прячет корневые Canvas, чтобы UI не попал в кадр.</summary>
    private static void MuteRootCanvases(List<Canvas> muted)
    {
        var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var canvas in canvases)
        {
            if (!canvas.isRootCanvas || !canvas.enabled)
                continue;

            canvas.enabled = false;
            muted.Add(canvas);
        }
    }

    /// <summary>Возвращает Canvas в исходное состояние.</summary>
    private static void UnmuteCanvases(List<Canvas> muted)
    {
        foreach (var canvas in muted)
        {
            if (canvas != null)
                canvas.enabled = true;
        }

        muted.Clear();
    }

    /// <summary>
    /// Выключает пост-обработку у временной камеры через URP-компонент.
    /// <para>
    /// Через рефлексию: пакет URP подключён, но ссылаться на его сборку из Editor-скрипта не хочется.
    /// Иначе виньетка и блум из глобального Volume испортят карту.
    /// </para>
    /// </summary>
    private static void DisablePostProcessing(Camera camera)
    {
        var type = Type.GetType(
            "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");

        if (type == null)
            return;

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        var data = camera.gameObject.GetComponent(type);
        if (data == null)
            data = camera.gameObject.AddComponent(type);

        var property = type.GetProperty("renderPostProcessing", flags);
        if (property != null && property.CanWrite)
            property.SetValue(data, false);
    }

    /// <summary>Лежит ли путь внутри папки <c>Assets</c>.</summary>
    private static bool IsInsideAssets(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        return path.Replace('\\', '/').StartsWith("Assets/", StringComparison.Ordinal)
               || Path.GetFullPath(ToAbsolutePath(path)).StartsWith(
                   Path.GetFullPath(Application.dataPath), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Абсолютный путь файла или папки от корня проекта.</summary>
    private static string ToAbsolutePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        if (Path.IsPathRooted(path))
            return Path.GetFullPath(path);

        var projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.GetFullPath(Path.Combine(projectRoot, path));
    }

    /// <summary>Абсолютный путь к папке (для тайлов вне Assets).</summary>
    private static string ToAbsoluteFolder(string folder)
    {
        return ToAbsolutePath(folder);
    }
}
