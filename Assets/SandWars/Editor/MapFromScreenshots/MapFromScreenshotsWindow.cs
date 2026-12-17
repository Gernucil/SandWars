using System;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Окно <c>Tools/SandWars/Map From Screenshots</c>: склеивает орто-тайлы карты в одно изображение.
/// <para>
/// Окно ничего не перезаписывает без подтверждения и не трогает сцены с префабами — только создаёт
/// новые ассеты в <c>Assets/</c>. Параметры переживают перезапуск редактора: они лежат в <see cref="EditorPrefs"/>.
/// </para>
/// </summary>
public sealed class MapFromScreenshotsWindow : EditorWindow
{
    /// <summary>Ключ <see cref="EditorPrefs"/>, под которым лежат параметры склейки.</summary>
    private const string OptionsPrefsKey = "SandWars.MapFromScreenshots.Options.v1";

    /// <summary>Ключ <see cref="EditorPrefs"/> для параметров снимка.</summary>
    private const string CapturePrefsKey = "SandWars.MapFromScreenshots.Capture.v3";

    /// <summary>До какого размера ужимается предпросмотр (полная склейка считается только при сохранении).</summary>
    private const int PreviewMaxDimension = 1024;

    /// <summary>Выражение имени тайлов по умолчанию: ровно две группы захвата, расширение — незахватывающее.</summary>
    private const string DefaultTileRegex = @"tile_x(-?\d+)_y(-?\d+)\.(?:png|jpg|jpeg)$";

    private MapTilesOptions _options = new MapTilesOptions();
    private MapCaptureOptions _capture = new MapCaptureOptions();
    private MapTileLayout _layout;
    private Texture2D _preview;
    private Vector2 _scroll;
    private string _report = string.Empty;
    private bool _showAdvanced;

    /// <summary>Открывает окно из меню.</summary>
    [MenuItem("Tools/SandWars/Map From Screenshots", false, 100)]
    public static void Open()
    {
        var window = GetWindow<MapFromScreenshotsWindow>(false, "Map From Screenshots", true);
        window.minSize = new Vector2(480f, 560f);
        window.Show();
    }

    private void OnEnable()
    {
        LoadOptions();
    }

    private void OnDisable()
    {
        SaveOptions();
        DestroyPreview();
    }

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        EditorGUILayout.LabelField("Склейка карты из орто-тайлов", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Вход: папка с тайлами вида tile_x0_y0.png. Выход: одно изображение-карта в Assets.\n" +
            "Сцены и префабы не изменяются, существующие ассеты перезаписываются только после подтверждения.",
            MessageType.Info);

        DrawCaptureSection();
        DrawSourceSection();
        DrawLayoutSection();
        DrawOutputSection();
        DrawMetadataSection();
        DrawPreview();
        DrawActions();

        EditorGUILayout.EndScrollView();
    }

    /// <summary>Секция снимка сцены сверху и нарезки на тайлы.</summary>
    private void DrawCaptureSection()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Снимок сцены сверху", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Ортокамера снимает открытую сцену сверху и режет кадр на тайлы tile_x*_y*. " +
            "UI-канвасы и туман на время снимка отключаются, сцена не меняется.",
            MessageType.None);

        _capture.Center = EditorGUILayout.Vector2Field(
            new GUIContent("Центр X/Z, м", "Точка, вокруг которой снимаем."), _capture.Center);

        _capture.WorldSize = EditorGUILayout.Vector2Field(
            new GUIContent("Площадь X/Z, м", "Сколько метров по ширине и длине попадает в кадр."), _capture.WorldSize);

        _capture.PixelsPerMeter = EditorGUILayout.FloatField(
            new GUIContent("Плотность, px/м", "Пиксели = метры × плотность; обе оси считаются одинаково."),
            Mathf.Max(0.01f, _capture.PixelsPerMeter));

        var resolution = MapCaptureService.ComputeResolution(_capture, out var wasLimited);
        var megapixels = resolution.x * resolution.y / 1000000f;
        EditorGUILayout.LabelField("Кадр",
            string.Format("{0}x{1} px ({2:0.0} Мпикс){3}", resolution.x, resolution.y, megapixels,
                wasLimited ? ", урезано лимитом" : string.Empty),
            EditorStyles.miniLabel);

        if (resolution.x > 4096 || resolution.y > 4096)
        {
            EditorGUILayout.HelpBox(
                "Большой кадр: рендер и запись займут время, в памяти это " +
                (resolution.x * resolution.y * 4L / (1024 * 1024)) + " МБ.",
                MessageType.Warning);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Взять из SceneView", GUILayout.Height(22f)))
                TakeFromSceneView();

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Снять и нарезать", GUILayout.Height(22f)))
                    CaptureScene();
            }
        }

        _capture.CullingMask = EditorGUILayout.MaskField(
            new GUIContent("Слои", "Какие слои попадают в кадр."),
            _capture.CullingMask.value, UnityEditorInternal.InternalEditorUtility.layers);
        _capture.HideCanvases = EditorGUILayout.Toggle(new GUIContent("Прятать Canvas (UI)"), _capture.HideCanvases);
        _capture.DisableFog = EditorGUILayout.Toggle(new GUIContent("Отключать туман"), _capture.DisableFog);
        _capture.TransparentBackground = EditorGUILayout.Toggle(
            new GUIContent("Прозрачный фон"), _capture.TransparentBackground);

        using (new EditorGUILayout.HorizontalScope())
        {
            _capture.OutputPath = EditorGUILayout.TextField(new GUIContent("Снимок"), _capture.OutputPath);

            if (GUILayout.Button("…", GUILayout.Width(28f)))
                BrowseCapturePath();
        }

        _capture.SplitAfterCapture = EditorGUILayout.Toggle(
            new GUIContent("Сразу нарезать"), _capture.SplitAfterCapture);

        if (_capture.SplitAfterCapture)
        {
            EditorGUI.indentLevel++;

            using (new EditorGUILayout.HorizontalScope())
            {
                _capture.TileFolder = EditorGUILayout.TextField(new GUIContent("Папка тайлов"), _capture.TileFolder);

                if (GUILayout.Button("…", GUILayout.Width(28f)))
                    BrowseTileFolder();
            }

            _capture.GridSize = Mathf.Clamp(
                EditorGUILayout.IntField(
                    new GUIContent("Сетка N×N", "Сторона сетки: 3 — это девять равных тайлов. Снимок выравнивается под неё."),
                    Mathf.Max(1, _capture.GridSize)),
                1, 16);

            var grid = Mathf.Clamp(_capture.GridSize, 1, 16);
            EditorGUILayout.LabelField("Тайлы",
                string.Format("{0} шт. по {1}x{2} px", grid * grid, resolution.x / grid, resolution.y / grid),
                EditorStyles.miniLabel);

            _capture.TilesAsSprites = EditorGUILayout.Toggle(
                new GUIContent("Тайлы как Sprite (UI)", "Импортировать куски типом Sprite — сразу годятся для Image."),
                _capture.TilesAsSprites);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Нарезать сохранённый снимок", GUILayout.Height(22f)))
                    SplitSavedCapture();
            }

            EditorGUI.indentLevel--;
        }
    }

    /// <summary>Секция с папкой источника и выражением имени.</summary>
    private void DrawSourceSection()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Источник", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            _options.SourceFolder = EditorGUILayout.TextField(
                new GUIContent("Папка с тайлами", "Абсолютный путь или путь от корня проекта."),
                _options.SourceFolder);

            if (GUILayout.Button("Выбрать", GUILayout.Width(80f)))
                BrowseSourceFolder();
        }

        _options.NameRegex = EditorGUILayout.TextField(
            new GUIContent("Выражение имени", "Ровно две группы захвата: X тайла и Y тайла."),
            _options.NameRegex);

        _options.FlipY = EditorGUILayout.Toggle(
            new GUIContent("Y растёт вверх", "Включено: тайл с максимальным Y — верхняя строка изображения."),
            _options.FlipY);
    }

    /// <summary>Секция со сканированием и описанием найденной сетки.</summary>
    private void DrawLayoutSection()
    {
        EditorGUILayout.Space(6f);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Сканировать и показать превью", GUILayout.Height(24f)))
                ScanAndPreview();

            if (GUILayout.Button("Открыть папку", GUILayout.Width(120f), GUILayout.Height(24f)))
                RevealSourceFolder();
        }

        if (_layout == null)
            return;

        EditorGUILayout.HelpBox(_layout.Describe(), _layout.IsValid ? MessageType.Info : MessageType.Error);

        if (_layout.IgnoredFiles.Count > 0)
            EditorGUILayout.HelpBox(_layout.DescribeIgnored(), MessageType.Warning);
    }

    /// <summary>Секция с путём сохранения и настройками импорта.</summary>
    private void DrawOutputSection()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Выход", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            _options.OutputPath = EditorGUILayout.TextField(
                new GUIContent("Карта (PNG)", "Путь от корня проекта, начинается с Assets/."),
                _options.OutputPath);

            if (GUILayout.Button("…", GUILayout.Width(28f)))
                BrowseOutputPath();
        }

        _options.MaxDimension = EditorGUILayout.IntField(
            new GUIContent("Максимум стороны, px", "Если склейка больше — уменьшается в целое число раз."),
            Mathf.Max(64, _options.MaxDimension));

        _options.ExportHeightmap = EditorGUILayout.Toggle(
            new GUIContent("Плюс карта высот", "Сохранить чёрно-белую карту высот из яркости картинки."),
            _options.ExportHeightmap);

        if (_options.ExportHeightmap)
        {
            EditorGUI.indentLevel++;
            using (new EditorGUILayout.HorizontalScope())
            {
                _options.HeightmapPath = EditorGUILayout.TextField(
                    new GUIContent("Карта высот (PNG)"), _options.HeightmapPath);

                if (GUILayout.Button("…", GUILayout.Width(28f)))
                    BrowseHeightmapPath();
            }

            _options.InvertHeightmap = EditorGUILayout.Toggle(
                new GUIContent("Инвертировать высоты", "Тёмное станет высоким."),
                _options.InvertHeightmap);
            EditorGUI.indentLevel--;
        }

        _showAdvanced = EditorGUILayout.Foldout(_showAdvanced, "Дополнительно", true);
        if (_showAdvanced)
        {
            EditorGUI.indentLevel++;
            _options.ImporterMaxSize = EditorGUILayout.IntField(
                new GUIContent("Max Texture Size", "Настройка импортёра; большее он ужмёт сам."),
                Mathf.Max(32, _options.ImporterMaxSize));
            _options.Readable = EditorGUILayout.Toggle(
                new GUIContent("Readable", "Нужно, чтобы другие инструменты могли читать пиксели."),
                _options.Readable);
            _options.Uncompressed = EditorGUILayout.Toggle(
                new GUIContent("Без сжатия", "Для карты и мини-карты обычно да."),
                _options.Uncompressed);
            EditorGUI.indentLevel--;
        }
    }

    /// <summary>Секция с масштабом карты в метрах — уходит в JSON рядом с картинкой.</summary>
    private void DrawMetadataSection()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Масштаб (для метаданных)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "На пиксели не влияет: значения пишутся в JSON рядом с картой, чтобы мини-карта и рельеф знали масштаб.",
            MessageType.None);

        _options.MapWidthMeters = EditorGUILayout.FloatField(
            new GUIContent("Ширина карты, м"), Mathf.Max(0f, _options.MapWidthMeters));
        _options.MapHeightMeters = EditorGUILayout.FloatField(
            new GUIContent("Длина карты, м"), Mathf.Max(0f, _options.MapHeightMeters));
        _options.MaxHeightMeters = EditorGUILayout.FloatField(
            new GUIContent("Максимальная высота, м"), Mathf.Max(0f, _options.MaxHeightMeters));

        if (_layout != null && _layout.IsValid && _options.MapWidthMeters > 0f)
        {
            var pixelsPerMeter = _layout.OutputWidth / _options.MapWidthMeters;
            EditorGUILayout.LabelField(
                "Плотность", string.Format("{0:0.##} px/м (по ширине склейки)", pixelsPerMeter),
                EditorStyles.miniLabel);
        }
    }

    /// <summary>Показывает ужатый предпросмотр результата.</summary>
    private void DrawPreview()
    {
        if (_preview == null)
            return;

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField(
            string.Format("Предпросмотр {0}x{1} px", _preview.width, _preview.height),
            EditorStyles.boldLabel);

        var available = Mathf.Max(128f, position.width - 48f);
        var width = Mathf.Min(available, _preview.width);
        var height = width * _preview.height / (float)_preview.width;

        GUILayout.Label(_preview, GUILayout.Width(width), GUILayout.Height(height));
    }

    /// <summary>Кнопки запуска и лог.</summary>
    private void DrawActions()
    {
        EditorGUILayout.Space(10f);

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Склеить и сохранить", GUILayout.Height(32f)))
                StitchAndSave();
        }

        if (!string.IsNullOrEmpty(_report))
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Лог", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(_report, MessageType.None);
        }
    }

    /// <summary>Сканирует папку и строит ужатый предпросмотр.</summary>
    private void ScanAndPreview()
    {
        DestroyPreview();
        _layout = MapTilesStitcher.Scan(_options);
        AppendLog(_layout.Describe());

        if (!_layout.IsValid)
        {
            Repaint();
            return;
        }

        try
        {
            var previewOptions = _options.Clone();
            previewOptions.MaxDimension = PreviewMaxDimension;
            _preview = MapTilesStitcher.Stitch(previewOptions, _layout, AppendLog);
        }
        catch (Exception exception)
        {
            AppendLog("Ошибка предпросмотра: " + exception.Message);
            Debug.LogException(exception);
        }

        Repaint();
    }

    /// <summary>Полный прогон с сохранением ассетов.</summary>
    private void StitchAndSave()
    {
        _layout = MapTilesStitcher.Scan(_options);
        if (!_layout.IsValid)
        {
            AppendLog(_layout.Error);
            return;
        }

        if (!ConfirmOverwrite(_options.OutputPath, "Карта"))
            return;

        if (_options.ExportHeightmap && !ConfirmOverwrite(_options.HeightmapPath, "Карта высот"))
            return;

        try
        {
            var savedPath = MapTilesStitcher.Run(_options, AppendLog);
            AppendLog("Готово: " + savedPath);

            var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(savedPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }
        catch (Exception exception)
        {
            AppendLog("Ошибка: " + exception.Message);
            Debug.LogException(exception);
        }

        Repaint();
    }

    /// <summary>Спрашивает подтверждение, если файл уже существует.</summary>
    private static bool ConfirmOverwrite(string assetPath, string title)
    {
        if (!MapTilesStitcher.AssetExists(assetPath))
            return true;

        return EditorUtility.DisplayDialog(
            "Перезапись: " + title,
            "Файл уже существует:\n" + assetPath + "\n\nПерезаписать его?",
            "Перезаписать", "Отмена");
    }

    /// <summary>Берёт центр и площадь из текущего SceneView — удобно кадрировать снимок.</summary>
    private void TakeFromSceneView()
    {
        var view = SceneView.lastActiveSceneView;
        if (view == null)
        {
            AppendLog("Нет активного SceneView.");
            return;
        }

        _capture.Center = new Vector2(view.pivot.x, view.pivot.z);

        // SceneView.size — половина высоты вида; ширину берём из аспекта камеры вида.
        var height = Mathf.Max(1f, view.size * 2f);
        var width = Mathf.Max(1f, height * view.camera.aspect);
        _capture.WorldSize = new Vector2(width, height);

        AppendLog(string.Format("Из SceneView: центр ({0:0.#}; {1:0.#}), площадь {2:0.#}x{3:0.#} м.",
            _capture.Center.x, _capture.Center.y, _capture.WorldSize.x, _capture.WorldSize.y));

        Repaint();
    }

    /// <summary>Снимает сцену сверху, сохраняет кадр и при включённой нарезке переключает склейку на тайлы.</summary>
    private void CaptureScene()
    {
        try
        {
            var tiles = MapCaptureService.Capture(_capture, AppendLog);

            if (_capture.SplitAfterCapture && tiles > 0)
            {
                _options.SourceFolder = _capture.TileFolder;
                _options.FlipY = true;
                _options.NameRegex = DefaultTileRegex;
                AppendLog("Источник склейки переключён на папку тайлов.");
                ScanAndPreview();
            }
        }
        catch (Exception exception)
        {
            AppendLog("Ошибка снимка: " + exception.Message);
            Debug.LogException(exception);
        }

        Repaint();
    }

    /// <summary>Режет на тайлы уже сохранённый снимок.</summary>
    private void SplitSavedCapture()
    {
        if (!System.IO.File.Exists(ToAbsolutePath(_capture.OutputPath)))
        {
            AppendLog("Снимок не найден: " + _capture.OutputPath);
            return;
        }

        try
        {
            MapCaptureService.SplitAsset(_capture.OutputPath, _capture, AppendLog);
        }
        catch (Exception exception)
        {
            AppendLog("Ошибка нарезки: " + exception.Message);
            Debug.LogException(exception);
        }

        Repaint();
    }

    /// <summary>Путь сохранения снимка (можно и вне Assets).</summary>
    private void BrowseCapturePath()
    {
        var selected = EditorUtility.SaveFilePanel(
            "Куда сохранить снимок", GetProjectDirectory(_capture.OutputPath),
            "SandWars_Capture", "png");

        if (!string.IsNullOrEmpty(selected))
            _capture.OutputPath = MakeProjectRelative(selected);
    }

    /// <summary>Папка для тайлов (можно и вне Assets).</summary>
    private void BrowseTileFolder()
    {
        var selected = EditorUtility.OpenFolderPanel(
            "Папка для тайлов", ToAbsolutePath(_capture.TileFolder), string.Empty);

        if (!string.IsNullOrEmpty(selected))
            _capture.TileFolder = MakeProjectRelative(selected);
    }

    private void BrowseSourceFolder()
    {
        var selected = EditorUtility.OpenFolderPanel(
            "Папка с тайлами",
            string.IsNullOrEmpty(_options.SourceFolder) ? string.Empty : ToAbsolutePath(_options.SourceFolder),
            string.Empty);

        if (string.IsNullOrEmpty(selected))
            return;

        _options.SourceFolder = MakeProjectRelative(selected);
        _layout = null;
        DestroyPreview();
        Repaint();
    }

    private void BrowseOutputPath()
    {
        var directory = GetProjectDirectory(_options.OutputPath);
        var selected = EditorUtility.SaveFilePanelInProject(
            "Куда сохранить карту", "SandWars_Map", "png",
            "Выберите место внутри Assets", directory);

        if (!string.IsNullOrEmpty(selected))
            _options.OutputPath = selected;
    }

    private void BrowseHeightmapPath()
    {
        var directory = GetProjectDirectory(_options.HeightmapPath);
        var selected = EditorUtility.SaveFilePanelInProject(
            "Куда сохранить карту высот", "SandWars_Heightmap", "png",
            "Выберите место внутри Assets", directory);

        if (!string.IsNullOrEmpty(selected))
            _options.HeightmapPath = selected;
    }

    private void RevealSourceFolder()
    {
        var path = ToAbsolutePath(_options.SourceFolder);
        if (string.IsNullOrEmpty(path) || !System.IO.Directory.Exists(path))
        {
            AppendLog("Папка источника не найдена.");
            return;
        }

        EditorUtility.RevealInFinder(path);
    }

    /// <summary>Добавляет строку в лог окна.</summary>
    private void AppendLog(string line)
    {
        if (string.IsNullOrEmpty(line))
            return;

        if (_report.Length > 0)
            _report += "\n";

        _report += line;

        const int maxLength = 4000;
        if (_report.Length > maxLength)
            _report = _report.Substring(_report.Length - maxLength);
    }

    private void DestroyPreview()
    {
        if (_preview == null)
            return;

        UnityEngine.Object.DestroyImmediate(_preview);
        _preview = null;
    }

    private void LoadOptions()
    {
        var json = EditorPrefs.GetString(OptionsPrefsKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var loaded = JsonUtility.FromJson<MapTilesOptions>(json);
                if (loaded != null)
                    _options = loaded;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Map From Screenshots: не удалось прочитать сохранённые параметры — " + exception.Message);
            }
        }

        var captureJson = EditorPrefs.GetString(CapturePrefsKey, string.Empty);
        if (!string.IsNullOrEmpty(captureJson))
        {
            try
            {
                var loaded = JsonUtility.FromJson<MapCaptureOptions>(captureJson);
                if (loaded != null)
                    _capture = loaded;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Map From Screenshots: не удалось прочитать параметры снимка — " + exception.Message);
            }
        }
    }

    private void SaveOptions()
    {
        EditorPrefs.SetString(OptionsPrefsKey, JsonUtility.ToJson(_options));
        EditorPrefs.SetString(CapturePrefsKey, JsonUtility.ToJson(_capture));
    }

    /// <summary>Корень проекта (папка над <c>Assets</c>).</summary>
    private static string ProjectRoot
    {
        get { return System.IO.Directory.GetParent(Application.dataPath).FullName; }
    }

    private static string ToAbsolutePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        if (System.IO.Path.IsPathRooted(path))
            return path;

        return System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectRoot, path));
    }

    /// <summary>Превращает абсолютный путь внутри проекта в относительный, иначе оставляет как есть.</summary>
    private static string MakeProjectRelative(string absolutePath)
    {
        var root = ProjectRoot.Replace('\\', '/').TrimEnd('/') + "/";
        var normalized = absolutePath.Replace('\\', '/');

        if (normalized.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            return normalized.Substring(root.Length);

        return absolutePath;
    }

    private static string GetProjectDirectory(string assetPath)
    {
        var directory = System.IO.Path.GetDirectoryName(assetPath);
        return string.IsNullOrEmpty(directory) ? "Assets" : directory.Replace('\\', '/');
    }
}
