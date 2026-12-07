using System;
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