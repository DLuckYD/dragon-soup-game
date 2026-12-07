using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class CutscenePlayer : MonoBehaviour
{
    private enum CutsceneType { None, Intro, Ending }

    [Header("Cutscene UI")]
    [SerializeField] private GameObject cutsceneRoot;

    [Header("Objects To Hide")]
    [SerializeField] private GameObject[] objectsToHideDuringCutscene;

    [Header("Components To Disable")]
    [SerializeField] private MonoBehaviour[] componentsToDisableDuringCutscene;

    [Header("Settings")]
    [SerializeField] private bool pauseGameDuringCutscene = true;
    [SerializeField] private bool hideCursorDuringCutscene = true;

    [Header("Intro - Participant Panel")]
    [SerializeField] private GameObject participantPanel;
    [SerializeField] private TMP_InputField participantIdInput;
    [SerializeField] private Button startGameButton;

    [Header("Ending - End Panel")]
    [SerializeField] private GameObject endingPanel;
    [SerializeField] private Button returnToMainMenuButton;
    
    [Header("Performance Diagnostics")]
    [SerializeField] private bool enableLoadingDiagnostics = false;

    [SerializeField] private int diagnosticFrameRate = 5;

    private VideoPlayer activePlayer;
    private CutsceneType activeType = CutsceneType.None;
    private string sceneAfterVideo;
    private bool isPlaying;
    private bool cutsceneFinished;
    private float previousTimeScale = 1f;

    private void Awake()
    {
        if (cutsceneRoot != null) cutsceneRoot.SetActive(false);
        if (participantPanel != null) participantPanel.SetActive(false);
        if (endingPanel != null) endingPanel.SetActive(false);

        if (startGameButton != null)
            startGameButton.onClick.AddListener(OnStartGameClicked);
        if (returnToMainMenuButton != null)
            returnToMainMenuButton.onClick.AddListener(OnReturnToMainMenuClicked);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void OnDestroy()
    {
        if (startGameButton != null)
            startGameButton.onClick.RemoveListener(OnStartGameClicked);
        if (returnToMainMenuButton != null)
            returnToMainMenuButton.onClick.RemoveListener(OnReturnToMainMenuClicked);
        if (activePlayer != null)
            activePlayer.loopPointReached -= OnVideoFinished;
    }

    // Kept for existing intro callers.
    public void PlayAndLoadScene(VideoPlayer videoPlayer, string sceneName)
    {
        PlayIntro(videoPlayer, sceneName);
    }

    public void PlayIntro(VideoPlayer videoPlayer, string gameplaySceneName)
    {
        if (participantPanel == null || participantIdInput == null || startGameButton == null)
        {
            Debug.LogError("[CutscenePlayer] Intro participant UI is not assigned.");
            return;
        }

        StartCutscene(videoPlayer, gameplaySceneName, CutsceneType.Intro);
    }

    public void PlayEnding(VideoPlayer videoPlayer, string mainMenuSceneName)
    {
        if (endingPanel == null || returnToMainMenuButton == null)
        {
            Debug.LogError("[CutscenePlayer] Ending panel or button is not assigned.");
            return;
        }

        StartCutscene(videoPlayer, mainMenuSceneName, CutsceneType.Ending);
    }

    private void StartCutscene(VideoPlayer videoPlayer, string sceneName, CutsceneType type)
    {
        if (isPlaying) return;

        if (videoPlayer == null || string.IsNullOrWhiteSpace(sceneName) || cutsceneRoot == null)
        {
            Debug.LogError("[CutscenePlayer] VideoPlayer, cutsceneRoot or target scene is missing.");
            return;
        }

        isPlaying = true;
        cutsceneFinished = false;
        activeType = type;
        sceneAfterVideo = sceneName;
        activePlayer = videoPlayer;

        if (participantPanel != null) participantPanel.SetActive(false);
        if (endingPanel != null) endingPanel.SetActive(false);
        if (type == CutsceneType.Intro)
        {
            participantIdInput.text = "";
            startGameButton.interactable = true;
        }
        else
        {
            returnToMainMenuButton.interactable = true;
        }

        AkUnitySoundEngine.SetState("Game_State", "Cutscene");
        PrepareCutsceneState();
        PrepareVideoPlayer(videoPlayer);

        videoPlayer.Stop();
        videoPlayer.Play();
        Debug.Log("[CutscenePlayer] Playing " + type + " video: " + videoPlayer.name);
    }

    private void PrepareVideoPlayer(VideoPlayer player)
    {
        player.playOnAwake = false;
        player.isLooping = false;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.loopPointReached -= OnVideoFinished;
        player.loopPointReached += OnVideoFinished;
    }

    private void PrepareCutsceneState()
    {
        previousTimeScale = Time.timeScale;
        if (pauseGameDuringCutscene) Time.timeScale = 0f;

        cutsceneRoot.SetActive(true);

        if (objectsToHideDuringCutscene != null)
            foreach (GameObject obj in objectsToHideDuringCutscene)
                if (obj != null) obj.SetActive(false);

        if (componentsToDisableDuringCutscene != null)
            foreach (MonoBehaviour component in componentsToDisableDuringCutscene)
                if (component != null) component.enabled = false;

        if (hideCursorDuringCutscene)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        if (source != activePlayer || !isPlaying) return;

        source.loopPointReached -= OnVideoFinished;
        source.Stop();
        cutsceneFinished = true;

        if (cutsceneRoot != null) cutsceneRoot.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (activeType == CutsceneType.Intro)
        {
            participantPanel.SetActive(true);
            participantIdInput.Select();
            participantIdInput.ActivateInputField();
        }
        else if (activeType == CutsceneType.Ending)
        {
            // Finish the playtest before returning to MainMenu.
            GameEventLogger.EndSession();
            endingPanel.SetActive(true);
        }
    }

    public void OnStartGameClicked()
    {
        if (!cutsceneFinished || activeType != CutsceneType.Intro) return;

        string participantId = participantIdInput.text.Trim();
        if (string.IsNullOrWhiteSpace(participantId))
        {
            Debug.LogWarning("[CutscenePlayer] Participant ID is required.");
            return;
        }

        if (!GameEventLogger.StartSession(participantId))
        {
            Debug.LogError("[CutscenePlayer] Failed to start playtest session.");
            return;
        }

        startGameButton.interactable = false;
        LoadTargetScene();
    }

    public void OnReturnToMainMenuClicked()
    {
        if (!cutsceneFinished || activeType != CutsceneType.Ending) return;

        returnToMainMenuButton.interactable = false;
        // Safe if the session was already ended after the video.
        GameEventLogger.EndSession();
        LoadTargetScene();
    }

    private void LoadTargetScene()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        isPlaying = false;

        if (enableLoadingDiagnostics)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = diagnosticFrameRate;

            Debug.Log("[Diagnostics] FPS limit enabled.");
        }

        SceneManager.LoadSceneAsync(sceneAfterVideo);
    }
}
