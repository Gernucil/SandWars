using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Unity.Profiling;

/// <summary>
/// Замер кадра в собранном игроке. Включается только аргументом командной строки
/// <c>-perfbench</c>: в обычном запуске не делает ничего.
/// <para>
/// Пишет CSV рядом с исполняемым файлом (<c>perf_player.csv</c>) и завершает игру.
/// В редакторе цифры недостоверны (нет GPU-таймера и есть накладные редактора),
/// поэтому замер имеет смысл только в Development Build.
/// </para>
/// </summary>
public sealed class PerfBenchmark : MonoBehaviour
{
    private const string Argument = "-perfbench";
    private const float WarmupSeconds = 10f;
    private const float MeasureSeconds = 50f;

    private readonly List<string> _rows = new();
    private readonly List<float> _cpu = new();
    private readonly List<float> _gpu = new();
    private readonly List<float> _delta = new();

    private ProfilerRecorder _batches;
    private ProfilerRecorder _setPass;
    private ProfilerRecorder _triangles;
    private ProfilerRecorder _drawCalls;

    private float _startTime;
    private float _measureStart;
    private bool _measuring;
    private bool _finished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, Argument) < 0) return;

        var host = new GameObject("PerfBenchmark");
        DontDestroyOnLoad(host);
        host.AddComponent<PerfBenchmark>();
    }

    private void Awake()
    {
        _startTime = Time.realtimeSinceStartup;

        // Счётчики рендера доступны в Development Build; если маркера нет — просто пропускаем.
        _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");

        _rows.Add("t_s;dt_ms;cpu_ms;gpu_ms;batches;setpass;triangles;drawcalls;enemies;agents");
    }

    private void OnDestroy()
    {
        _batches.Dispose();
        _setPass.Dispose();
        _triangles.Dispose();
        _drawCalls.Dispose();
    }

    private void Update()
    {
        if (_finished) return;

        float now = Time.realtimeSinceStartup;
        float elapsed = now - _startTime;

        if (!_measuring)
        {
            if (elapsed < WarmupSeconds) return;

            _measuring = true;
            _measureStart = now;
        }

        var timings = new FrameTiming[1];
        FrameTimingManager.CaptureFrameTimings();
        uint count = FrameTimingManager.GetLatestTimings(1, timings);
        double cpu = count > 0 ? timings[0].cpuFrameTime : 0.0;
        double gpu = count > 0 ? timings[0].gpuFrameTime : 0.0;

        float dt = Time.unscaledDeltaTime * 1000f;
        if (dt > 0f && dt < 200f)
        {
            _cpu.Add((float)cpu);
            _gpu.Add((float)gpu);
            _delta.Add(dt);
        }

        var culture = CultureInfo.InvariantCulture;
        _rows.Add(string.Format(culture, "{0:F1};{1:F2};{2:F2};{3:F2};{4};{5};{6};{7}",
            now - _measureStart, dt, cpu, gpu,
            Read(_batches), Read(_setPass), Read(_triangles), Read(_drawCalls)));

        // Каждые 10 секунд — состояние мира, чтобы видеть волны врагов.
        int frame = _rows.Count - 1;
        if (frame % 300 == 0)
        {
            int enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length;
            int agents = FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Length;
            Debug.Log($"[PerfBenchmark] t={elapsed:F1}s enemies={enemies} agents={agents} cpu={cpu:F2} gpu={gpu:F2}");
        }

        if (now - _measureStart < MeasureSeconds) return;

        Finish();
    }

    private static long Read(ProfilerRecorder recorder) => recorder.Valid ? recorder.LastValue : -1;

    private void Finish()
    {
        _finished = true;

        string folder = Path.GetDirectoryName(Application.dataPath) ?? ".";
        string path = Path.Combine(folder, "perf_player.csv");

        try
        {
            File.WriteAllLines(path, _rows);
            Debug.Log($"[PerfBenchmark] csv -> {path} frames={_rows.Count - 1}");
            Debug.Log($"[PerfBenchmark] {Describe("dt", _delta)} {Describe("cpu", _cpu)} {Describe("gpu", _gpu)}");
        }
        catch (Exception ex)
        {
            Debug.LogError("[PerfBenchmark] не удалось записать CSV: " + ex);
        }

        Quit();
    }

    private static string Describe(string name, List<float> values)
    {
        if (values.Count == 0) return name + ": n=0";

        values.Sort();
        float sum = 0f;
        foreach (float v in values) sum += v;

        int n = values.Count;
        float mean = sum / n;
        float p50 = values[n / 2];
        float p95 = values[Mathf.Clamp((int)(n * 0.95f), 0, n - 1)];
        return string.Format(CultureInfo.InvariantCulture,
            "{0}: mean={1:F2} p50={2:F2} p95={3:F2} max={4:F2}", name, mean, p50, p95, values[n - 1]);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
