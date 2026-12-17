using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Сборка Development Build с Autoconnect Profiler (для замеров производительности).
/// Запуск: <c>unity build --execute-method BuildPerf.Run --target StandaloneWindows64</c>
/// или вручную из этого метода.
/// </summary>
public static class BuildPerf
{
    /// <summary>Сцена, которая попадает в билд: замер идёт на реальной игре, не на тестовой.</summary>
    private const string MainScenePath = "Assets/SandWars/Scenes/MainScene.unity";

    private const string OutputPath = "Builds/PerfDev/SandWarsPerf.exe";

    /// <summary>Собирает Development Build с подключённым профайлером.</summary>
    public static void Run()
    {
        string marker = "Temp/build_perf_result.txt";
        if (System.IO.File.Exists(marker)) System.IO.File.Delete(marker);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { MainScenePath },
            locationPathName = OutputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
                      | BuildOptions.ConnectWithProfiler // Autoconnect Profiler
                      | BuildOptions.AllowDebugging
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        string line = $"[BuildPerf] result={summary.result} size={summary.totalSize} errors={summary.totalErrors} " +
                      $"warnings={summary.totalWarnings} time={summary.totalTime}";

        Debug.Log(line);

        // Маркер на диске: script eval может отвалиться по таймауту, пока идёт сборка.
        System.IO.File.WriteAllText("Temp/build_perf_result.txt", line);

        if (summary.result != BuildResult.Succeeded)
            throw new Exception("[BuildPerf] build failed: " + summary.result);
    }
}
