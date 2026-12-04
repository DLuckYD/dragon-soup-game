using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class VideoTutorialPageUI : MonoBehaviour
{
    [Header("Video")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private RawImage rawImage;

    [Header("Text")]
    [SerializeField] private TMP_Text tutorialNumberText;
    [SerializeField] private TMP_Text tutorialNameText;
    [SerializeField] private TMP_Text tutorialDescriptionText;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button closeButton;
    
    [Header("Video Playback Settings")]
    [SerializeField] private bool autoPlayVideo = true;
    
    private RenderTexture renderTexture;

    private bool waitingForPreview;
    private bool playRequested;

    private void Awake()
    {
        playButton.onClick.AddListener(Play);
        pauseButton.onClick.AddListener(Pause);
        replayButton.onClick.AddListener(Replay);
        closeButton.onClick.AddListener(RequestClose);

        videoPlayer.playOnAwake = false;

        // Video playback is independent of Time.timeScale.
        videoPlayer.timeReference = VideoTimeReference.Freerun;

        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.frameReady += OnFrameReady;
    }

    public void Initialize(VideoTutorialPage page)
    {
        Stop();

        tutorialNameText.text = page.tutorialName;
        tutorialDescriptionText.text = page.tutorialDescription;
        
        Debug.Log(
            $"[VIDEO UI] Tutorial: {page.tutorialName}\n" +
            $"TMP text: {tutorialNameText.text}\n" +
            $"TMP object: {tutorialNameText.gameObject.name}\n" +
            $"TMP active: {tutorialNameText.gameObject.activeInHierarchy}\n" +
            $"UI instance: {gameObject.name}"
        );

        if (tutorialNumberText != null)
            tutorialNumberText.text = page.tutorialNumber.ToString();

        videoPlayer.clip = page.video;
        videoPlayer.isLooping = page.loopVideo;

        if (renderTexture == null)
        {
            renderTexture = new RenderTexture(1280, 720, 0);
            renderTexture.Create();
        }

        videoPlayer.targetTexture = renderTexture;
        rawImage.texture = renderTexture;

        // Clear the previous video's frame.
        var previous = RenderTexture.active;
        RenderTexture.active = renderTexture;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = previous;

        waitingForPreview = false;
        playRequested = false;

        if (videoPlayer.clip != null)
        {
            videoPlayer.sendFrameReadyEvents = true;
            videoPlayer.Prepare();
        }
    }

    public void Play()
    {
        if (videoPlayer.clip == null)
            return;

        playRequested = true;
        waitingForPreview = false;

        videoPlayer.sendFrameReadyEvents = false;
        videoPlayer.Play();
    }

    public void Pause()
    {
        playRequested = false;
        waitingForPreview = false;

        videoPlayer.Pause();
    }

    public void Replay()
    {
        if (videoPlayer.clip == null)
            return;

        playRequested = true;
        waitingForPreview = false;

        videoPlayer.sendFrameReadyEvents = false;

        videoPlayer.Stop();
        videoPlayer.Play();
    }

    public void Stop()
    {
        waitingForPreview = false;
        playRequested = false;

        videoPlayer.sendFrameReadyEvents = false;
        videoPlayer.Stop();
    }
    
    private void RequestClose()
    {
        Debug.Log("[VIDEO TUTORIAL] Close button clicked");

        if (VideoTutorialManager.Instance == null)
        {
            Debug.LogError("[VIDEO TUTORIAL] VideoTutorialManager.Instance is NULL!");
            return;
        }

        VideoTutorialManager.Instance.CloseTutorial();
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
        if (source.clip == null)
            return;

        // Automatically start video playback
        if (autoPlayVideo || playRequested)
        {
            waitingForPreview = false;
            source.sendFrameReadyEvents = false;

            source.Play();
            return;
        }

        // Show the first frame and wait for Play button
        waitingForPreview = true;
        source.frame = 0;
        source.Play();
    }

    private void OnFrameReady(VideoPlayer source, long frameIdx)
    {
        if (!waitingForPreview)
            return;

        waitingForPreview = false;

        source.Pause();
        source.sendFrameReadyEvents = false;
    }

    private void OnDestroy()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(Play);

        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(Pause);

        if (replayButton != null)
            replayButton.onClick.RemoveListener(Replay);
        
        closeButton.onClick.RemoveListener(RequestClose);

        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.frameReady -= OnFrameReady;

            videoPlayer.Stop();
            videoPlayer.targetTexture = null;
        }

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }
    }
}