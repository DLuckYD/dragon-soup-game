using System;
using System.Collections.Generic;
using UnityEngine;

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
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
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
