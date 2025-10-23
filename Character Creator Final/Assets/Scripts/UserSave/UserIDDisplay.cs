using UnityEngine;
using UnityEngine.UI;

public class UserIDDisplay : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Text userIdText;
    [SerializeField] private Button copyButton;
    [SerializeField] private Text copiedFeedback;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject panel;

    private void Start()
    {
        // Setup button listeners
        if (copyButton != null)
            copyButton.onClick.AddListener(CopyToClipboard);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        // Update display
        UpdateDisplay();
    }

    private void OnEnable()
    {
        // Update display when panel is opened
        UpdateDisplay();

        // Clear feedback text
        if (copiedFeedback != null)
            copiedFeedback.text = "";
    }

    private void UpdateDisplay()
    {
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            string userId = FirebaseDataManager.Instance.GetCurrentUserId();

            if (userIdText != null)
            {
                userIdText.text = $"Your User ID:\n\n{userId}\n\nShare this ID with club admins to unlock items.";
            }
        }
        else
        {
            if (userIdText != null)
                userIdText.text = "Loading user ID...";
        }
    }

    private void CopyToClipboard()
    {
        if (FirebaseDataManager.Instance != null)
        {
            string userId = FirebaseDataManager.Instance.GetCurrentUserId();
            GUIUtility.systemCopyBuffer = userId;

            if (copiedFeedback != null)
            {
                copiedFeedback.text = "✓ Copied to clipboard!";
                copiedFeedback.color = Color.green;

                // Clear after 2 seconds
                Invoke(nameof(ClearFeedback), 2f);
            }

            Debug.Log("User ID copied to clipboard: " + userId);
        }
    }

    private void ClearFeedback()
    {
        if (copiedFeedback != null)
            copiedFeedback.text = "";
    }

    private void ClosePanel()
    {
        if (panel != null)
            panel.SetActive(false);
        else
            gameObject.SetActive(false);
    }

    public void OpenPanel()
    {
        if (panel != null)
            panel.SetActive(true);
        else
            gameObject.SetActive(true);

        UpdateDisplay();
    }
}