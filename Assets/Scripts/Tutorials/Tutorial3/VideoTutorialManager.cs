using System.Collections.Generic;
using UnityEngine;

public class VideoTutorialManager : MonoBehaviour
{
    public static VideoTutorialManager Instance { get; private set; }
    [Header("UI References")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private VideoTutorialPageUI tutorialWindow;

    [Header("Tutorial Data")]
    [SerializeField] private VideoTutorialData tutorialData;

    [Header("Starting Tutorial")]
    [SerializeField] private bool showMovementTutorialOnStart = false;
    [SerializeField] private TutorialID startingTutorial = TutorialID.Movement;
    
    public bool IsTutorialOpen => isTutorialOpen;
    
    private CursorLockMode previousLockState;
    private bool previousCursorVisibility;
    private float previousTimeScale = 1f;

    private bool isTutorialOpen;

    private TutorialID? activeTutorial;

    private readonly HashSet<TutorialID> acknowledgedTutorials = new();
    
    private readonly Queue<TutorialID> pendingTutorials = new();
    private readonly HashSet<TutorialID> queuedTutorials = new();
    
    
    private readonly Dictionary<TutorialID, TutorialID> nextTutorial = new()
    {
        { TutorialID.Movement, TutorialID.CameraLook },
        { TutorialID.CameraLook, TutorialID.FindCauldron },
        { TutorialID.TalkToAdventurerToGetRequest, TutorialID.FindUpgradeStation },
        { TutorialID.GiveItemToAdventurer, TutorialID.FindDismantleAxe },
    };

    private void Start()
    {
        if (showMovementTutorialOnStart)
        {
            ShowTutorial(startingTutorial);
        }
    }
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        tutorialPanel.SetActive(false);
    }

    private void OnEnable()
    {
        PlayerInteraction.OnInteraction += HandleInteraction;
    }

    private void OnDisable()
    {
        PlayerInteraction.OnInteraction -= HandleInteraction;
    }
    
    private void LateUpdate()
    {
        if (!isTutorialOpen)
            return;

        if (Cursor.lockState != CursorLockMode.None)
            Cursor.lockState = CursorLockMode.None;

        if (!Cursor.visible)
            Cursor.visible = true;
    }

    private void HandleInteraction(
        TutorialID id,
        string prefix,
        string key,
        string suffix)
    {
        ShowTutorial(id);
    }

    public void ShowTutorial(TutorialID id)
    {
        if (acknowledgedTutorials.Contains(id))
            return;

        if (tutorialData == null)
            return;

        VideoTutorialPage page = tutorialData.GetTutorial(id);

        if (page == null)
        {
            Debug.LogWarning($"[VIDEO] Tutorial data not found: {id}");
            return;
        }

        if (isTutorialOpen)
        {
            if (queuedTutorials.Add(id))
            {
                pendingTutorials.Enqueue(id);
            }

            return;
        }

        acknowledgedTutorials.Add(id);
        activeTutorial = id;

        Debug.Log($"[VIDEO] Opening tutorial: {id}");

        previousLockState = Cursor.lockState;
        previousCursorVisibility = Cursor.visible;
        previousTimeScale = Time.timeScale;

        isTutorialOpen = true;

        tutorialPanel.SetActive(true);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        tutorialWindow.Initialize(page);
    }

    public void CloseTutorial()
    {
        if (!isTutorialOpen)
            return;

        TutorialID? closedTutorial = activeTutorial;

        tutorialWindow.Stop();

        isTutorialOpen = false;
        activeTutorial = null;

        tutorialPanel.SetActive(false);

        Time.timeScale = previousTimeScale;

        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisibility;

        // Open the next tutorial, if one is configured.
        if (closedTutorial.HasValue &&
            nextTutorial.TryGetValue(closedTutorial.Value, out TutorialID next))
        {
            ShowTutorial(next);
        }
    }

    private void OnDestroy()
    {
        if (isTutorialOpen)
        {
            Time.timeScale = previousTimeScale;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}