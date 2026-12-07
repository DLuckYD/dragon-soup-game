using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "VideoTutorialData",
    menuName = "Scriptable Objects/VideoTutorialData"
)]
public class VideoTutorialData : ScriptableObject
{
    [SerializeField]
    private List<VideoTutorialPage> pages = new();

    public IReadOnlyList<VideoTutorialPage> Pages => pages;

    public VideoTutorialPage GetTutorial(TutorialID id)
    {
        foreach (VideoTutorialPage page in pages)
        {
            if (page.tutorialId == id)
                return page;
        }

        return null;
    }
}