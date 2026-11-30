using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class EndingCutsceneStarter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CutscenePlayer cutscenePlayer;
    [SerializeField] private DarkEntity darkEntity;
    [SerializeField] private RecipeDatabase recipeDatabase;

    [Header("Ending Videos")]
    [SerializeField] private VideoPlayer badEndingPlayer;
    [SerializeField] private VideoPlayer goodEndingPlayer;

    [Header("Fade")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField, Min(0f)] private float fadeOutDuration = 1f;

    [Header("Ending Logic")]
    [SerializeField] private bool badEndingIfDarkEntityWasUsed = true;

    [Header("Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isPlayingEnding;

    private void Awake()
    {
        if (cutscenePlayer == null)
            cutscenePlayer = FindFirstObjectByType<CutscenePlayer>();
        if (darkEntity == null)
            darkEntity = FindFirstObjectByType<DarkEntity>();

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
            fadeCanvasGroup.gameObject.SetActive(false);
        }
    }

    public void PlayEnding()
    {
        if (isPlayingEnding) return;
        StartCoroutine(PlayEndingRoutine());
    }

    private IEnumerator PlayEndingRoutine()
    {
        isPlayingEnding = true;

        if (cutscenePlayer == null || recipeDatabase == null)
        {
            Debug.LogError("[EndingCutsceneStarter] CutscenePlayer or RecipeDatabase is missing.");
            isPlayingEnding = false;
            yield break;
        }

        VideoPlayer selectedEnding = GetSelectedEndingPlayer();
        if (selectedEnding == null)
        {
            Debug.LogError("[EndingCutsceneStarter] Selected ending VideoPlayer is missing.");
            isPlayingEnding = false;
            yield break;
        }

        yield return FadeToBlack();

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.blocksRaycasts = false;
            fadeCanvasGroup.gameObject.SetActive(false);
        }

        cutscenePlayer.PlayEnding(selectedEnding, mainMenuSceneName);
    }

    private IEnumerator FadeToBlack()
    {
        if (fadeCanvasGroup == null) yield break;

        fadeCanvasGroup.gameObject.SetActive(true);
        fadeCanvasGroup.blocksRaycasts = true;
        fadeCanvasGroup.alpha = 0f;

        if (fadeOutDuration <= 0f)
        {
            fadeCanvasGroup.alpha = 1f;
            yield break;
        }

        float timer = 0f;
        while (timer < fadeOutDuration)
        {
            timer += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(0f, 1f, Mathf.Clamp01(timer / fadeOutDuration));
            yield return null;
        }

        fadeCanvasGroup.alpha = 1f;
    }

    private VideoPlayer GetSelectedEndingPlayer()
    {
        int usageCount = darkEntity != null ? darkEntity.DarkEntityUsageCount : 0;
        int recipeCount = recipeDatabase.GetAllRecipes().Count;
        bool darkEntityWasUsed = usageCount >= (recipeCount / 2) + 1;

        if (badEndingIfDarkEntityWasUsed)
            return darkEntityWasUsed ? badEndingPlayer : goodEndingPlayer;

        return darkEntityWasUsed ? goodEndingPlayer : badEndingPlayer;
    }
}
