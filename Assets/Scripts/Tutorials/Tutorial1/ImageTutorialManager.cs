using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class ImageTutorialManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Transform contentParent;
    [SerializeField] private ImageTutorialWindow windowPrefab;
    [SerializeField] private ScrollRect scrollRect;

    [Header("Navigation")]
    [SerializeField] private Button nextWindowButton;
    [SerializeField] private Button previousWindowButton;
    [SerializeField] private Button closeWindowButton;

    [Header("Input")]
    [SerializeField] private InputActionReference openTutorialAction;

    [Header("Testing")]
    [SerializeField] private ImageTutorialData testTutorial;

    private CursorLockMode previousLockState;
    private bool previousCursorVisibility;

    private bool isTutorialOpen;

    private int currentPageIndex;
    private int totalPages;

    private void OnEnable()
    {
        if (openTutorialAction != null)
            openTutorialAction.action.Enable();
    }

    private void Start()
    {
        tutorialPanel.SetActive(false);

        nextWindowButton.onClick.AddListener(NextWindow);
        previousWindowButton.onClick.AddListener(PreviousWindow);
        closeWindowButton.onClick.AddListener(CloseTutorial);
    }

    public void ShowTutorial(ImageTutorialData tutorial)
    {
        if (tutorial == null)
        {
            Debug.LogWarning("ImageTutorialData is missing!");
            return;
        }

        if (!isTutorialOpen)
        {
            previousLockState = Cursor.lockState;
            previousCursorVisibility = Cursor.visible;
        }

        isTutorialOpen = true;

        tutorialPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ClearTutorial();

        foreach (var page in tutorial.Pages)
        {
            ImageTutorialWindow window =
                Instantiate(windowPrefab, contentParent);

            window.Initialize(page);
        }

        totalPages = tutorial.Pages.Count;
        currentPageIndex = 0;

        Canvas.ForceUpdateCanvases();

        if (scrollRect != null)
        {
            scrollRect.StopMovement();
            scrollRect.horizontalNormalizedPosition = 0f;
        }

        UpdateNavigationButtons();
    }

    public void NextWindow()
    {
        if (!isTutorialOpen || currentPageIndex >= totalPages - 1)
            return;

        currentPageIndex++;

        UpdatePagePosition();
        UpdateNavigationButtons();
    }

    public void PreviousWindow()
    {
        Debug.Log($"[PREVIOUS] Clicked! Current index: {currentPageIndex}");

        if (!isTutorialOpen || currentPageIndex <= 0)
            return;

        currentPageIndex--;

        UpdatePagePosition();
        UpdateNavigationButtons();

        Debug.Log($"[PREVIOUS] New index: {currentPageIndex}");
    }

    private void UpdatePagePosition()
    {
        if (scrollRect == null || totalPages <= 1)
            return;

        scrollRect.StopMovement();

        scrollRect.horizontalNormalizedPosition =
            (float)currentPageIndex / (totalPages - 1);
    }

    private void UpdateNavigationButtons()
    {
        if (nextWindowButton != null)
        {
            nextWindowButton.interactable =
                currentPageIndex < totalPages - 1;
        }

        if (previousWindowButton != null)
        {
            previousWindowButton.interactable =
                currentPageIndex > 0;
        }
    }

    public void CloseTutorial()
    {
        if (!isTutorialOpen)
            return;

        isTutorialOpen = false;

        tutorialPanel.SetActive(false);

        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisibility;
    }

    private void ClearTutorial()
    {
        foreach (Transform child in contentParent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    private void Update()
    {
        // Open tutorial with Z
        if (!isTutorialOpen &&
            openTutorialAction != null &&
            openTutorialAction.action.WasPressedThisFrame())
        {
            ShowTutorial(testTutorial);
            return;
        }

        // Close tutorial with Escape
        if (isTutorialOpen &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseTutorial();
        }
    }

    private void OnDestroy()
    {
        if (nextWindowButton != null)
            nextWindowButton.onClick.RemoveListener(NextWindow);

        if (previousWindowButton != null)
            previousWindowButton.onClick.RemoveListener(PreviousWindow);

        if (closeWindowButton != null)
            closeWindowButton.onClick.RemoveListener(CloseTutorial);
    }
}