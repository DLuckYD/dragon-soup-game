using UnityEngine;
using UnityEngine.Video;

public class IntroCutsceneStarter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CutscenePlayer cutscenePlayer;
    [SerializeField] private VideoPlayer introPlayer;

    [Header("Scene")]
    [SerializeField] private string gameplaySceneName = "SampleScene";

    private void Awake()
    {
        if (cutscenePlayer == null)
            cutscenePlayer = FindFirstObjectByType<CutscenePlayer>();
    }

    public void PlayIntro()
    {
        if (cutscenePlayer == null || introPlayer == null)
        {
            Debug.LogError("[IntroCutsceneStarter] CutscenePlayer or intro VideoPlayer is missing.");
            return;
        }

        cutscenePlayer.PlayIntro(introPlayer, gameplaySceneName);
    }
}
