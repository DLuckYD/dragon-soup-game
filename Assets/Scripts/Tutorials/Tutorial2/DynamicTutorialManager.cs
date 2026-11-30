using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DynamicTutorialManager : MonoBehaviour
{
    public static DynamicTutorialManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private NavigationNotificationUI notificationUI;

    [Header("Timed Tutorial Duration")]
    [SerializeField, Min(0.1f)] private float findCauldronDuration = 5f;
    [SerializeField, Min(0.1f)] private float findAdventurerDuration = 5f;
    [SerializeField, Min(0.1f)] private float findUpgradeStationDuration = 5f;

    private HashSet<TutorialID> completedTutorials = new();

    private TutorialID? activeTutorial;
    private Coroutine timedTutorialCoroutine;
    private bool isTimedTutorialActive;

    private readonly Dictionary<TutorialID, TutorialID> nextTutorial = new()
{
    { TutorialID.Movement, TutorialID.CameraLook },
    { TutorialID.CameraLook, TutorialID.FindCauldron },
    { TutorialID.TalkToAdventurerToGetRequest, TutorialID.FindUpgradeStation },
    { TutorialID.GiveItemToAdventurer , TutorialID.FindDismantleAxe },
};

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        PlayerInteraction.OnInteraction += ShowInteractionTutorial;
        PlayerInteraction.OnEndedInteraction += HideTutorial;
    }

    private void OnDisable()
    {
        PlayerInteraction.OnInteraction -= ShowInteractionTutorial;
        PlayerInteraction.OnEndedInteraction -= HideTutorial;

        if (timedTutorialCoroutine != null)
        {
            StopCoroutine(timedTutorialCoroutine);
            timedTutorialCoroutine = null;
        }

        isTimedTutorialActive = false;
    }

    private void Start()
    {
        if (!IsCompleted(TutorialID.Movement))
        {
            ShowTutorial(TutorialID.Movement, "Use", "WASD", "to move");
        }
        else if (!IsCompleted(TutorialID.CameraLook))
        {
            ShowTutorial(TutorialID.CameraLook, "Move", "Mouse", "to look around");
        }
    }

    public bool IsCompleted(TutorialID id)
    {
        return completedTutorials.Contains(id);
    }

    public void ShowTutorial(
        TutorialID id,
        string prefix,
        string key,
        string action)
    {
        if (IsCompleted(id))
            return;

        // Already showing this tutorial.
        if (activeTutorial == id)
            return;

        if (activeTutorial.HasValue)
            return;

        activeTutorial = id;

        notificationUI.ShowMessage(prefix, key, action);

        //GameEventLogger.Log(
        //    "Tutorial",
        //    "Shown",
        //    id.ToString()
        //);
    }

    public void ShowTimedTutorial(
        TutorialID id,
        string message,
        float duration)
    {
        if (IsCompleted(id))
            return;

        if (activeTutorial.HasValue)
            return;

        completedTutorials.Add(id);

        activeTutorial = id;
        isTimedTutorialActive = true;

        notificationUI.ShowMessage(message, "", "");

        timedTutorialCoroutine = StartCoroutine(
            HideAfterDelay(id, duration)
        );
    }

    private IEnumerator HideAfterDelay(TutorialID id, float duration)
    {
        yield return new WaitForSecondsRealtime(duration);

        timedTutorialCoroutine = null;
        HideTutorial(id);
    }

    private void ShowInteractionTutorial(
        TutorialID id,
        string prefix,
        string key,
        string message)
    {
        ShowTutorial(id, prefix, key, message);
    }

    public void HideTutorial(TutorialID id)
    {
        if (activeTutorial != id)
            return;

        if (timedTutorialCoroutine != null)
        {
            StopCoroutine(timedTutorialCoroutine);
            timedTutorialCoroutine = null;
        }

        isTimedTutorialActive = false;
        activeTutorial = null;

        notificationUI.HideMessage();

        //GameEventLogger.Log(
        //    category: "Tutorial",
        //    action: "TutorialHidden",
        //    target: id.ToString()
        //);
    }

    public void CompleteTutorial(TutorialID id)
    {
        if (!completedTutorials.Add(id))
            return;

        HideTutorial(id);

        Debug.Log($"[TUTORIAL] Completed: {id}");

        //GameEventLogger.Log(
        //    category: "Tutorial",
        //    action: "Completed",
        //    target: id.ToString()
        //);

        if (nextTutorial.TryGetValue(id, out TutorialID next))
        {
            ShowNextTutorial(next);
        }
    }

    private void ShowNextTutorial(TutorialID id)
    {
        switch (id)
        {
            case TutorialID.CameraLook:
                ShowTutorial(
                    id,
                    "Move",
                    "Mouse",
                    "to look around"
                );
                break;

            case TutorialID.FindCauldron:
                ShowTimedTutorial(
                    id,
                    "Your job is to prepare meals for adventurers. First, find the cauldron!",
                    findCauldronDuration
                );
                break;

            case TutorialID.FindUpgradeStation:
                ShowTimedTutorial(
                    id,
                    "Adventurers have different upgrade preferences. Find an upgrade station!",
                    findUpgradeStationDuration
                );
                break;
            case TutorialID.FindDismantleAxe:
                ShowTimedTutorial(
                    id,
                    "Some items can be dismantled into parts. Find an axe to get more reward items!",
                    findUpgradeStationDuration
                );
                break;
        }
    }

    public bool IsActiveTutorial(TutorialID id)
    {
        return activeTutorial == id;
    }
}
