using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

[Serializable]
public class VideoTutorialPage
{
    [Header("Tutorial")]
    public TutorialID tutorialId;

    public int tutorialNumber;
    public string tutorialName;

    [TextArea(3, 8)]
    public string tutorialDescription;

    [Header("Video")]
    public VideoClip video;

    public bool loopVideo = true;
}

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