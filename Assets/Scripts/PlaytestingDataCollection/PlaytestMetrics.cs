using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlaytestMetrics : MonoBehaviour
{
    public static PlaytestMetrics Instance { get; private set; }

    private double Now => Time.realtimeSinceStartupAsDouble;
    private bool metricsFinished;

    // Dish completion: session start -> first dish -> second dish, etc.
    private bool isCooking;
    private string activeRecipeId;
    private readonly Dictionary<string, double> recipeQuestStartTimes = new();
    private readonly List<DurationResult> dishCompletionTime = new();

    // Individual minigame attempts for each recipe.
    private bool isMinigameRunning;
    private string activeMinigameId;
    private double minigameStartTime;
    private int activeMinigameAttempt;
    private readonly Dictionary<string, int> minigameAttemptCounts = new();
    private readonly List<MinigameAttemptResult> minigameCompletionTime = new();

    private class QuestMetrics
    {
        public string adventurerId;
        public double startTime;
    }

    private readonly Dictionary<string, QuestMetrics> activeQuests = new();
    private readonly List<DurationResult> questCompletionTime = new();

    private int completedQuests;
    private int pendingQuests;
    private int abandonedQuests;
    private int destroyedItems;
    private int badItems;

    // Tutorial configuration: 0 = unknown, 1 = Image, 2 = Dynamic, 3 = Video.
    private int tutorialType;
    // Last observed value of the existing gameplay counter (not a second counter).
    private int darkEntityCount;
    private DarkEntity darkEntity;

    [Serializable]
    public class DurationResult
    {
        public string id;
        public double durationSeconds;
    }

    [Serializable]
    public class MinigameAttemptResult
    {
        public string id;
        public int attempt;
        public double durationSeconds;
        public string result;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    public void ResetMetrics()
    {
        metricsFinished = false;
        isCooking = false;
        activeRecipeId = null;
        recipeQuestStartTimes.Clear();

        isMinigameRunning = false;
        activeMinigameId = null;
        minigameStartTime = 0;
        activeMinigameAttempt = 0;
        minigameCompletionTime.Clear();
        minigameAttemptCounts.Clear();

        dishCompletionTime.Clear();
        questCompletionTime.Clear();
        activeQuests.Clear();

        completedQuests = 0;
        pendingQuests = 0;
        abandonedQuests = 0;
        destroyedItems = 0;
        badItems = 0;
        tutorialType = 0;
        darkEntityCount = 0;
        darkEntity = null;

        // Also handle sessions started when the gameplay scene is already loaded.
        CaptureTutorialType(SceneManager.GetActiveScene());
    }

    // ==================== TUTORIAL ====================

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (metricsFinished || !GameEventLogger.IsSessionActive || tutorialType != 0)
            return;

        if (CaptureTutorialType(scene))
            GameEventLogger.SaveMetrics();
    }

    private bool CaptureTutorialType(Scene scene)
    {
        if (tutorialType != 0 || !scene.IsValid() || !scene.isLoaded)
            return false;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "Hud")
                continue;

            Transform image = root.transform.Find("ImageTutorial");
            Transform dynamicTutorial = root.transform.Find("DynamicTutorial");
            Transform video = root.transform.Find("VideoTutorialNew");

            if (image == null && dynamicTutorial == null && video == null)
                continue;

            // Read the configured checkbox state, even if the whole HUD is hidden.
            bool imageActive = image != null && image.gameObject.activeSelf;
            bool dynamicActive = dynamicTutorial != null && dynamicTutorial.gameObject.activeSelf;
            bool videoActive = video != null && video.gameObject.activeSelf;

            int activeCount = (imageActive ? 1 : 0)
                            + (dynamicActive ? 1 : 0)
                            + (videoActive ? 1 : 0);

            if (activeCount != 1)
            {
                Debug.LogWarning("[METRICS] Exactly one tutorial must be active. Tutorial type remains 0.");
                return false;
            }

            tutorialType = imageActive ? 1 : (dynamicActive ? 2 : 3);
            Debug.Log("[METRICS] Tutorial type: " + tutorialType);
            return true;
        }

        return false;
    }

    // ==================== DARK ENTITY ====================

    private int GetDarkEntityCount()
    {
        if (darkEntity == null)
            darkEntity = UnityEngine.Object.FindFirstObjectByType<DarkEntity>(
                FindObjectsInactive.Include);

        if (darkEntity != null)
            darkEntityCount = darkEntity.DarkEntityUsageCount;

        // Preserve the last recorded count if the gameplay object has been destroyed.
        return darkEntityCount;
    }

    // ==================== COOKING ====================

    public void DishStarted(string recipeId)
    {
        if (metricsFinished || isCooking || string.IsNullOrEmpty(recipeId)) return;
        activeRecipeId = recipeId;
        isCooking = true;
    }

    public void DishCompleted(string recipeId)
    {
        if (metricsFinished || !isCooking || activeRecipeId != recipeId)
            return;

        if (recipeQuestStartTimes.TryGetValue(recipeId, out double startTime))
        {
            dishCompletionTime.Add(new DurationResult
            {
                id = recipeId,
                durationSeconds = Math.Round(Now - startTime, 2)
            });

            recipeQuestStartTimes.Remove(recipeId);
            GameEventLogger.SaveMetrics();
        }
        else
        {
            Debug.LogWarning(
                "[METRICS] No quest start time found for recipe: " + recipeId
            );
        }

        ClearCooking();
    }

    private void ClearCooking()
    {
        isCooking = false;
        activeRecipeId = null;
    }

    public void RecipeQuestStarted(string recipeId)
    {
        if (metricsFinished || string.IsNullOrEmpty(recipeId))
            return;

        // Start timing only when the first quest for this recipe is accepted.
        if (recipeQuestStartTimes.ContainsKey(recipeId))
            return;

        recipeQuestStartTimes.Add(recipeId, Now);

        Debug.Log("[METRICS] Recipe quest timer started: " + recipeId);
    }

    public void DishFailed(string reason)
    {
        if (metricsFinished || !isCooking) return;
        isCooking = false;
        activeRecipeId = null;
        // Keep lastDishCompletionTime: failed attempts count toward the next dish.
    }

    // Compatibility with existing gameplay calls.
    public void RecipeSelected(string recipeId, bool hasIngredients) { }

    // ==================== COOKING MINIGAME ====================

    public void MinigameStarted(string recipeId)
    {
        if (metricsFinished || isMinigameRunning || string.IsNullOrEmpty(recipeId)) return;
        activeMinigameId = recipeId;
        minigameStartTime = Now;
        minigameAttemptCounts.TryGetValue(recipeId, out int attempts);
        activeMinigameAttempt = attempts + 1;
        minigameAttemptCounts[recipeId] = activeMinigameAttempt;
        isMinigameRunning = true;
    }

    public void MinigameCompleted(string recipeId)
    {
        if (metricsFinished || !isMinigameRunning || activeMinigameId != recipeId) return;
        EndMinigame("Completed");
    }

    public void MinigameCancelled()
    {
        if (metricsFinished || !isMinigameRunning) return;
        EndMinigame("Failed");
    }

    private void EndMinigame(string result)
    {
        minigameCompletionTime.Add(new MinigameAttemptResult
        {
            id = activeMinigameId,
            attempt = activeMinigameAttempt,
            durationSeconds = Math.Round(Math.Max(0, Now - minigameStartTime), 2),
            result = result
        });

        isMinigameRunning = false;
        activeMinigameId = null;
        minigameStartTime = 0;
        activeMinigameAttempt = 0;
        GameEventLogger.SaveMetrics();
    }

    // ==================== QUESTS ====================

    public void QuestPending(string questId)
    {
        if (metricsFinished || string.IsNullOrEmpty(questId) ||
            !activeQuests.ContainsKey(questId))
            return;

        pendingQuests++;
        activeQuests.Remove(questId);

        GameEventLogger.SaveMetrics();
    }

    public string QuestAccepted(string adventurerId, double? expectedSeconds = null)
    {
        if (metricsFinished) return null;

        string questId = Guid.NewGuid().ToString("N");
        activeQuests.Add(questId, new QuestMetrics
        {
            adventurerId = adventurerId,
            startTime = Now
        });
        GameEventLogger.SaveMetrics();
        return questId;
    }

    public void QuestCompleted(string questId)
    {
        if (metricsFinished || string.IsNullOrEmpty(questId) ||
            !activeQuests.TryGetValue(questId, out QuestMetrics quest)) return;

        questCompletionTime.Add(new DurationResult
        {
            id = quest.adventurerId,
            durationSeconds = Math.Round(Now - quest.startTime, 2)
        });

        completedQuests++;
        activeQuests.Remove(questId);
        GameEventLogger.SaveMetrics();
    }

    // Player rejected a quest offer before accepting it.
    public void QuestOfferAbandoned()
    {
        if (metricsFinished)
            return;

        abandonedQuests++;
        GameEventLogger.SaveMetrics();
    }

    // Kept for compatibility with previously accepted quests.
    public void QuestAbandoned(string questId, string reason)
    {
        if (metricsFinished || string.IsNullOrEmpty(questId) ||
            !activeQuests.ContainsKey(questId))
            return;

        activeQuests.Remove(questId);
        GameEventLogger.SaveMetrics();
    }

    // An unsuccessful haggle is a failed quest, not a player-abandoned quest.
    public void QuestFailed(string questId)
    {
        if (metricsFinished || string.IsNullOrEmpty(questId) || !activeQuests.Remove(questId)) return;
        GameEventLogger.SaveMetrics();
    }

    // Count one bad item whenever an offered reward triggers haggle.
    public void RewardAttempted(string questId, string itemId, object itemValue,
        string itemState, string outcome)
    {
        if (metricsFinished || string.IsNullOrEmpty(questId) || !activeQuests.ContainsKey(questId)) return;
        if (!string.Equals(outcome, "HaggleRequired", StringComparison.OrdinalIgnoreCase)) return;

        badItems++;
        GameEventLogger.SaveMetrics();
    }

    // Compatibility with existing QuestManager calls.
    public void SetQuestPreferences(string questId, string preferredItemId, string preferredItemState) { }
    public void AdventurerReturned(string questId) { }
    public void HaggleAttempted(string questId, bool successful, int roll, int attemptsLeft) { }
    public void RewardAccepted(string questId, string itemId, object itemValue, string itemState) { }
    public void RewardGiven(string questId, string itemId) { }

    // ==================== ITEMS ====================

    public void StationUsed(string stationId, string itemId, bool successful, bool itemDestroyed)
    {
        if (metricsFinished || !itemDestroyed) return;
        destroyedItems++;
        GameEventLogger.SaveMetrics();
    }

    // Kept for compatibility, but badItems is counted automatically by RewardAttempted.
    public void BadItemCreated() { }

    // ==================== JSON ====================

    public object GetResults(double totalPlaytime)
    {
        return new
        {
            dishCompletionTime,
            questCompletionTime,
            totalPlaytime,
            tutorialType,
            darkEntityCount = GetDarkEntityCount(),
            questsPending = pendingQuests,
            completedQuests,
            abandonedQuests,
            destroyedItems,
            badItems,
            minigameCompletionTime
        };
    }

    public static object EmptyResults(double totalPlaytime)
    {
        return new
        {
            dishCompletionTime = Array.Empty<DurationResult>(),
            questCompletionTime = Array.Empty<DurationResult>(),
            totalPlaytime,
            tutorialType = 0,
            darkEntityCount = 0,
            questsPending = 0,
            completedQuests = 0,
            abandonedQuests = 0,
            destroyedItems = 0,
            badItems = 0,
            minigameCompletionTime = Array.Empty<MinigameAttemptResult>()
        };
    }

    public void FinishMetrics()
    {
        if (metricsFinished) return;
        if (isMinigameRunning) EndMinigame("Unfinished");
        metricsFinished = true;
    }

    private void OnApplicationQuit()
    {
        GameEventLogger.EndSession();
    }
}
