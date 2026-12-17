using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using Debug = UnityEngine.Debug;

public sealed class GameEventLogger : MonoBehaviour
{
    public static GameEventLogger Instance { get; private set; }
    public static bool IsSessionActive => Instance != null && Instance.sessionClock != null;
    public static string CurrentSessionFolder => Instance != null ? Instance.sessionFolder : null;

    private Stopwatch sessionClock;
    private string sessionFolder;
    private string outputPath;
    private string participantId;
    private HardwareInfo hardware;
    private bool shuttingDown;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public static bool StartSession(string participantId)
    {
        if (Instance == null)
        {
            Debug.LogError("GameEventLogger is missing from the startup scene.");
            return false;
        }

        return Instance.BeginSession(participantId);
    }

    private bool BeginSession(string id)
    {
        if (shuttingDown || IsSessionActive)
            return false;

        if (string.IsNullOrWhiteSpace(id) || id.Length > 64 ||
            id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || id == "." || id == "..")
        {
            Debug.LogError("Invalid participant ID.");
            return false;
        }

        try
        {
            participantId = id.Trim();
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            sessionFolder = Path.Combine(desktopPath, "GameLogs", participantId);
            
            Directory.CreateDirectory(sessionFolder);
            int attempt = 1;

            do
            {
                outputPath = Path.Combine(
                    sessionFolder,
                    $"{participantId}_results_{attempt}.json"
                );

                attempt++;
            }
            while (File.Exists(outputPath));

            hardware = new HardwareInfo
            {
                cpu = SystemInfo.processorType,
                logicalProcessorCount = SystemInfo.processorCount,
                cpuFrequencyMHz = SystemInfo.processorFrequency,
                gpu = SystemInfo.graphicsDeviceName,
                gpuVendor = SystemInfo.graphicsDeviceVendor,
                gpuMemoryMB = SystemInfo.graphicsMemorySize,
                graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                graphicsDeviceVersion = SystemInfo.graphicsDeviceVersion,
                ramMB = SystemInfo.systemMemorySize,
                os = SystemInfo.operatingSystem,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                screenMode = Screen.fullScreenMode.ToString(),
                qualityLevel = QualitySettings.GetQualityLevel()
            };

            PlaytestMetrics.Instance?.ResetMetrics();
            sessionClock = Stopwatch.StartNew();
            SaveResults();
            Debug.Log("Playtest results: " + outputPath);
            return true;
        }
        catch (Exception ex)
        {
            sessionClock = null;
            Debug.LogError("Cannot start playtest recording: " + ex.Message);
            return false;
        }
    }

    // Compatibility for existing gameplay calls. No events are stored.
    public static void Log(string category, string action, string target = null, object data = null) { }

    // Call after each relevant gameplay metric so results survive a premature exit.
    public static void SaveMetrics()
    {
        if (IsSessionActive)
            Instance.SaveResults();
    }

    private void SaveResults()
    {
        if (!IsSessionActive || string.IsNullOrEmpty(outputPath))
            return;

        try
        {
            var result = new
            {
                participantId,
                hardware,
                metrics = PlaytestMetrics.Instance != null
                    ? PlaytestMetrics.Instance.GetResults(Math.Round(sessionClock.Elapsed.TotalSeconds, 2))
                    : PlaytestMetrics.EmptyResults(Math.Round(sessionClock.Elapsed.TotalSeconds, 2))
            };

            string json = JsonConvert.SerializeObject(result, Formatting.Indented);
            // Replace only after the new file is fully written.
            string tempPath = outputPath + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));
            if (File.Exists(outputPath)) File.Delete(outputPath);
            File.Move(tempPath, outputPath);
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to save playtest results: " + ex.Message);
        }
    }

    public static void EndSession()
    {
        if (Instance != null)
            Instance.FinishSession();
    }

    private void FinishSession()
    {
        if (!IsSessionActive)
            return;

        PlaytestMetrics.Instance?.FinishMetrics();
        // Save while the session clock is still active.
        SaveResults();
        sessionClock.Stop();
        sessionClock = null;
    }

    private void OnApplicationQuit()
    {
        shuttingDown = true;
        FinishSession();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        FinishSession();
        Instance = null;
    }

    private sealed class HardwareInfo
    {
        public string cpu;
        public int logicalProcessorCount;
        public int cpuFrequencyMHz;
        public string gpu;
        public string gpuVendor;
        public int gpuMemoryMB;
        public string graphicsApi;
        public string graphicsDeviceVersion;
        public int ramMB;
        public string os;
        public int screenWidth;
        public int screenHeight;
        public string screenMode;
        public int qualityLevel;
    }
}
