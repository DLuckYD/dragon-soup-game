using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlaytestTimerManager : MonoBehaviour
{
    [Header("Playtest Settings")]
    [SerializeField, Min(0.1f)]
    private float playtestDurationMinutes = 1f;

    [Header("UI")]
    [SerializeField] private GameObject endPlaytestPanel;
    [SerializeField] private Button returnButton;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private float elapsedTime;
    private bool isPlaytestFinished;

    private void Start()
    {
        elapsedTime = 0f;
        isPlaytestFinished = false;

        endPlaytestPanel.SetActive(false);

        returnButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Update()
    {
        if (isPlaytestFinished)
            return;

        elapsedTime += Time.unscaledDeltaTime;

        if (elapsedTime >= playtestDurationMinutes * 60f)
        {
            FinishPlaytest();
        }
    }

    private void FinishPlaytest()
    {
        isPlaytestFinished = true;

        Debug.Log("Playtest finished!");

        GameEventLogger.EndSession();

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        endPlaytestPanel.SetActive(true);

        AkUnitySoundEngine.SetState("Game_State", "Cutscene");
    }

    public void ReturnToMainMenu()
    {
        GameEventLogger.EndSession();

        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (returnButton != null)
            returnButton.onClick.RemoveListener(ReturnToMainMenu);
    }
}