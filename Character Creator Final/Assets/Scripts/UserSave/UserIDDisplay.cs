using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays user ID and allows copying to clipboard
/// FIXED: Properly handles text display with explicit string building
/// </summary>
public class UserIDDisplay : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Text userIdText;
    [SerializeField] private Button copyButton;
    [SerializeField] private Text copiedFeedback;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject panel;

    [Header("Settings")]
    [SerializeField] private float retryDelay = 0.5f;
    [SerializeField] private int maxRetries = 10;
    [SerializeField] private bool showDebugLogs = true;

    private int retryCount = 0;
    private string cachedUserId = "";

    private void Start()
    {
        if (copyButton != null)
            copyButton.onClick.AddListener(CopyToClipboard);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        ValidateUIReferences();

        // Don't update immediately - wait for Firebase
        Invoke(nameof(UpdateDisplay), 0.2f);
    }

    private void OnEnable()
    {
        retryCount = 0;

        // Small delay before updating
        Invoke(nameof(UpdateDisplay), 0.1f);

        if (copiedFeedback != null)
            copiedFeedback.text = "";
    }

    private void ValidateUIReferences()
    {
        if (userIdText == null)
        {
            Debug.LogError("UserIDDisplay: userIdText is NOT assigned in Inspector!");
        }
        else
        {
            if (showDebugLogs)
                Debug.Log($"UserIDDisplay: userIdText reference OK - GameObject: {userIdText.gameObject.name}");
        }
    }

    private void UpdateDisplay()
    {
        if (showDebugLogs)
            Debug.Log($"UserIDDisplay: UpdateDisplay() called (retry {retryCount}/{maxRetries})");

        // Check if FirebaseDataManager exists and is loaded
        if (FirebaseDataManager.Instance == null)
        {
            if (showDebugLogs)
                Debug.LogWarning("UserIDDisplay: FirebaseDataManager.Instance is NULL");

            SetTextSafely("Loading user ID...");
            RetryUpdateDisplay();
            return;
        }

        if (!FirebaseDataManager.Instance.IsDataLoaded())
        {
            if (showDebugLogs)
                Debug.LogWarning("UserIDDisplay: Firebase data not loaded yet");

            SetTextSafely("Loading user ID...");
            RetryUpdateDisplay();
            return;
        }

        // Get user ID
        string userId = FirebaseDataManager.Instance.GetCurrentUserId();

        if (showDebugLogs)
        {
            Debug.Log($"UserIDDisplay: Retrieved user ID from Firebase");
            Debug.Log($"UserIDDisplay: User ID value: '{userId}'");
            Debug.Log($"UserIDDisplay: User ID length: {(userId != null ? userId.Length : 0)}");
            Debug.Log($"UserIDDisplay: User ID is null: {userId == null}");
            Debug.Log($"UserIDDisplay: User ID is empty: {string.IsNullOrEmpty(userId)}");
        }

        // Check if we got a valid user ID
        if (string.IsNullOrEmpty(userId))
        {
            if (showDebugLogs)
                Debug.LogWarning("UserIDDisplay: User ID is null or empty, will retry");

            SetTextSafely("Loading user ID...");
            RetryUpdateDisplay();
            return;
        }

        // We have a valid user ID!
        cachedUserId = userId;

        // Build the display text explicitly (not using string interpolation)
        string displayText = "Your User ID:\n\n" + userId + "\n\nShare this ID with club admins to unlock items.";

        if (showDebugLogs)
        {
            Debug.Log($"UserIDDisplay: Built display text");
            Debug.Log($"UserIDDisplay: Display text length: {displayText.Length}");
            Debug.Log($"UserIDDisplay: Display text preview: {displayText.Substring(0, Mathf.Min(50, displayText.Length))}...");
        }

        // Set the text
        SetTextSafely(displayText);

        if (showDebugLogs)
            Debug.Log($"UserIDDisplay: ✓ User ID displayed successfully!");
    }

    /// <summary>
    /// Safely set text with multiple validation checks
    /// </summary>
    private void SetTextSafely(string text)
    {
        if (userIdText == null)
        {
            Debug.LogError("UserIDDisplay: Cannot set text - userIdText is NULL!");
            return;
        }

        if (text == null)
        {
            Debug.LogError("UserIDDisplay: Cannot set text - text parameter is NULL!");
            text = "Error: Text is null";
        }

        // Set the text
        userIdText.text = text;

        // Force canvas update
        if (userIdText.canvas != null)
        {
            Canvas.ForceUpdateCanvases();
        }

        // Double-check it was set
        if (showDebugLogs)
        {
            Debug.Log($"UserIDDisplay: Text set to: '{userIdText.text}'");
            Debug.Log($"UserIDDisplay: Text length after setting: {userIdText.text.Length}");
            Debug.Log($"UserIDDisplay: Text component enabled: {userIdText.enabled}");
            Debug.Log($"UserIDDisplay: Text GameObject active: {userIdText.gameObject.activeInHierarchy}");
        }
    }

    private void RetryUpdateDisplay()
    {
        if (retryCount < maxRetries)
        {
            retryCount++;
            float delay = retryDelay * retryCount;

            if (showDebugLogs)
                Debug.Log($"UserIDDisplay: Scheduling retry {retryCount}/{maxRetries} in {delay}s");

            Invoke(nameof(UpdateDisplay), delay);
        }
        else
        {
            string errorText = "Error: Could not load User ID.\n\nPlease close and reopen this panel.";
            SetTextSafely(errorText);
            Debug.LogError("UserIDDisplay: Failed to load user ID after max retries");
        }
    }

    private void CopyToClipboard()
    {
        string userId = cachedUserId;

        // Try to get fresh ID
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            string freshUserId = FirebaseDataManager.Instance.GetCurrentUserId();
            if (!string.IsNullOrEmpty(freshUserId))
            {
                userId = freshUserId;
                cachedUserId = freshUserId;
            }
        }

        if (string.IsNullOrEmpty(userId))
        {
            ShowFeedback("❌ User ID not available", Color.red);
            Debug.LogWarning("UserIDDisplay: Cannot copy - User ID is empty");
            return;
        }

        WebGLClipboard.Copy(userId);
        ShowFeedback("✓ Copied to clipboard!", Color.green);

        if (showDebugLogs)
            Debug.Log($"UserIDDisplay: Copied user ID to clipboard: {userId}");
    }

    private void ShowFeedback(string message, Color color)
    {
        if (copiedFeedback != null)
        {
            copiedFeedback.text = message;
            copiedFeedback.color = color;
            CancelInvoke(nameof(ClearFeedback));
            Invoke(nameof(ClearFeedback), 2f);
        }

        if (showDebugLogs)
            Debug.Log($"UserIDDisplay: Feedback - {message}");
    }

    private void ClearFeedback()
    {
        if (copiedFeedback != null)
            copiedFeedback.text = "";
    }

    private void ClosePanel()
    {
        CancelInvoke(nameof(UpdateDisplay));
        CancelInvoke(nameof(ClearFeedback));

        if (panel != null)
            panel.SetActive(false);
        else
            gameObject.SetActive(false);
    }

    public void OpenPanel()
    {
        retryCount = 0;
        cachedUserId = "";

        if (panel != null)
            panel.SetActive(true);
        else
            gameObject.SetActive(true);

        // Delay before updating
        Invoke(nameof(UpdateDisplay), 0.1f);
    }

#if UNITY_EDITOR
    [ContextMenu("Debug: Show Current User ID")]
    private void DebugShowUserId()
    {
        Debug.Log("=== USER ID DEBUG ===");

        if (FirebaseDataManager.Instance != null)
        {
            bool isLoaded = FirebaseDataManager.Instance.IsDataLoaded();
            string userId = FirebaseDataManager.Instance.GetCurrentUserId();
            string userEmail = FirebaseDataManager.Instance.GetCurrentUserEmail();

            Debug.Log($"FirebaseDataManager.Instance: EXISTS");
            Debug.Log($"IsDataLoaded(): {isLoaded}");
            Debug.Log($"GetCurrentUserId() returned: '{userId}'");
            Debug.Log($"User ID is null: {userId == null}");
            Debug.Log($"User ID is empty: {string.IsNullOrEmpty(userId)}");
            Debug.Log($"User ID length: {(userId != null ? userId.Length : 0)}");
            Debug.Log($"User Email: '{userEmail}'");
            Debug.Log($"Cached User ID: '{cachedUserId}'");
        }
        else
        {
            Debug.LogError("FirebaseDataManager.Instance is NULL!");
        }

        Debug.Log("--- UI References ---");
        Debug.Log($"userIdText assigned: {userIdText != null}");
        if (userIdText != null)
        {
            Debug.Log($"userIdText.text: '{userIdText.text}'");
            Debug.Log($"userIdText.text length: {userIdText.text.Length}");
            Debug.Log($"userIdText GameObject: {userIdText.gameObject.name}");
            Debug.Log($"userIdText active: {userIdText.gameObject.activeInHierarchy}");
            Debug.Log($"userIdText enabled: {userIdText.enabled}");
        }
        Debug.Log("===================");
    }

    [ContextMenu("Debug: Force Refresh Display")]
    private void DebugForceRefresh()
    {
        Debug.Log("Forcing display refresh...");
        retryCount = 0;
        UpdateDisplay();
    }

    [ContextMenu("Debug: Test With Fake ID")]
    private void DebugTestWithFakeId()
    {
        Debug.Log("Testing with fake user ID...");
        string fakeId = "TEST_USER_ID_ABC123XYZ";
        string displayText = "Your User ID:\n\n" + fakeId + "\n\nShare this ID with club admins to unlock items.";
        SetTextSafely(displayText);
        Debug.Log("Check the UI - you should see the fake ID!");
    }
#endif
}