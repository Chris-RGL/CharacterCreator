using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Admin panel for club members to unlock items for users
/// Requires admin authentication to access
/// </summary>
public class AdminUnlockPanel : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private InputField userIdInput; // Changed from userEmailInput
    [SerializeField] private InputField itemIDInput;
    [SerializeField] private InputField adminPasswordInput;
    [SerializeField] private Button unlockItemButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Text feedbackText;
    [SerializeField] private Text statusText;

    [Header("Admin Verification")]
    [SerializeField] private string adminPassword = "ChangeMe123!"; // TODO: Store securely in Firebase
    [SerializeField] private List<string> authorizedAdminEmails = new List<string>(); // Authorized admin emails

    [Header("Validation")]
    [SerializeField] private BodyPartsSelector bodyPartsSelector; // To validate item IDs exist

    [Header("Visual Feedback")]
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color errorColor = Color.red;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private float feedbackDisplayTime = 3f;

    private bool isAdminAuthenticated = false;
    private float feedbackTimer = 0f;

    private void OnEnable()
    {
        if (unlockItemButton != null)
            unlockItemButton.onClick.AddListener(OnUnlockButtonClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        ResetPanel();
    }

    private void OnDisable()
    {
        if (unlockItemButton != null)
            unlockItemButton.onClick.RemoveListener(OnUnlockButtonClicked);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);
    }

    private void Update()
    {
        // Auto-clear feedback after time
        if (feedbackTimer > 0)
        {
            feedbackTimer -= Time.deltaTime;
            if (feedbackTimer <= 0 && feedbackText != null)
            {
                feedbackText.text = "";
            }
        }
    }

    private void ResetPanel()
    {
        if (userIdInput != null) userIdInput.text = "";
        if (itemIDInput != null) itemIDInput.text = "";
        if (adminPasswordInput != null) adminPasswordInput.text = "";
        if (feedbackText != null) feedbackText.text = "";

        isAdminAuthenticated = false;
        UpdateStatusText();
    }

    private void OnUnlockButtonClicked()
    {
        // Step 1: Verify admin password
        if (!isAdminAuthenticated)
        {
            if (!VerifyAdminPassword())
            {
                ShowFeedback("Invalid admin password", errorColor);
                return;
            }

            isAdminAuthenticated = true;
            UpdateStatusText();
            ShowFeedback("Admin authenticated! Now enter user ID and item ID.", successColor);
            return;
        }

        // Step 2: Validate inputs
        string userId = userIdInput != null ? userIdInput.text.Trim() : "";
        string itemID = itemIDInput != null ? itemIDInput.text.Trim() : "";

        if (string.IsNullOrEmpty(userId))
        {
            ShowFeedback("Please enter user ID", warningColor);
            return;
        }

        if (string.IsNullOrEmpty(itemID))
        {
            ShowFeedback("Please enter item ID", warningColor);
            return;
        }

        // Step 3: Validate item exists
        if (!ValidateItemExists(itemID))
        {
            ShowFeedback($"Item ID '{itemID}' not found in system", errorColor);
            return;
        }

        // Step 4: Unlock item for user via Firebase
        UnlockItemForUser(userId, itemID);
    }

    private bool VerifyAdminPassword()
    {
        if (adminPasswordInput == null)
            return false;

        string enteredPassword = adminPasswordInput.text;

        // Basic password check (you should enhance this with Firebase Admin verification)
        return enteredPassword == adminPassword;
    }

    private bool ValidateItemExists(string itemID)
    {
        if (bodyPartsSelector == null)
        {
            Debug.LogError("AdminUnlockPanel: BodyPartsSelector not assigned in Inspector!");
            ShowFeedback("System error: Body parts selector missing", errorColor);
            return false;
        }

        // ✅ FIX: Use GetAllBodyPartsAcrossAllCategories() to search ALL items (including locked)
        SO_BodyPart[] allBodyParts = bodyPartsSelector.GetAllBodyPartsAcrossAllCategories();

        if (allBodyParts == null || allBodyParts.Length == 0)
        {
            Debug.LogError("AdminUnlockPanel: No body parts found!");
            return false;
        }

        Debug.Log($"Validating item ID: '{itemID}' across {allBodyParts.Length} body parts");

        foreach (SO_BodyPart bodyPart in allBodyParts)
        {
            if (bodyPart != null)
            {
                // Check if this body part matches the unlockableID
                if (bodyPart.unlockableID == itemID)
                {
                    Debug.Log($"✓ MATCH FOUND: {bodyPart.bodyPartName} has unlockableID: {itemID}");

                    // Verify this is actually an unlockable item
                    if (!bodyPart.isUnlockable)
                    {
                        ShowFeedback($"Warning: '{itemID}' is a base item (not unlockable)", warningColor);
                        Debug.LogWarning($"Item '{itemID}' has isUnlockable = false");
                        // Still return true since the ID exists
                    }

                    return true;
                }
            }
        }

        Debug.LogWarning($"Item ID '{itemID}' not found after checking {allBodyParts.Length} body parts");
        return false;
    }

    private void UnlockItemForUser(string userId, string itemID)
    {
        ShowFeedback("Processing unlock request...", warningColor);

        // Use AdminUnlockManager to handle the Firebase operation
        if (AdminUnlockManager.Instance != null)
        {
            AdminUnlockManager.Instance.UnlockItemForUser(
                userId,
                itemID,
                OnUnlockSuccess,
                OnUnlockFailure
            );
        }
        else
        {
            ShowFeedback("Admin system not initialized", errorColor);
            Debug.LogError("AdminUnlockPanel: AdminUnlockManager.Instance is null");
        }
    }

    private void OnUnlockSuccess(string userId, string itemID)
    {
        ShowFeedback($"Successfully unlocked {itemID} for user {userId}!", successColor);

        // Log the action
        Debug.Log($"[ADMIN ACTION] Unlocked item '{itemID}' for user '{userId}'");

        // Clear inputs for next unlock
        if (itemIDInput != null) itemIDInput.text = "";
        if (userIdInput != null) userIdInput.text = "";
    }

    private void OnUnlockFailure(string error)
    {
        ShowFeedback($"Unlock failed: {error}", errorColor);
        Debug.LogError($"AdminUnlockPanel: Unlock operation failed - {error}");
    }

    private void ShowFeedback(string message, Color color)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
            feedbackText.color = color;
            feedbackTimer = feedbackDisplayTime;
        }

        Debug.Log($"AdminUnlockPanel: {message}");
    }

    private void UpdateStatusText()
    {
        if (statusText != null)
        {
            if (isAdminAuthenticated)
            {
                statusText.text = "Admin Authenticated ✓";
                statusText.color = successColor;
            }
            else
            {
                statusText.text = "Enter Admin Password";
                statusText.color = Color.white;
            }
        }
    }

    public void ClosePanel()
    {
        ResetPanel();
        gameObject.SetActive(false);
    }

    public void OpenPanel()
    {
        ResetPanel();
        gameObject.SetActive(true);
    }

#if UNITY_EDITOR
    [ContextMenu("Test: Validate Item ID")]
    private void TestValidateItemID()
    {
        if (itemIDInput != null && !string.IsNullOrEmpty(itemIDInput.text))
        {
            bool exists = ValidateItemExists(itemIDInput.text);
            Debug.Log($"Item ID '{itemIDInput.text}' exists: {exists}");
        }
    }

    [ContextMenu("Debug: List All Body Parts")]
    private void DebugListAllBodyParts()
    {
        if (bodyPartsSelector == null)
        {
            Debug.LogError("BodyPartsSelector not assigned!");
            return;
        }

        SO_BodyPart[] allParts = bodyPartsSelector.GetAllBodyPartsAcrossAllCategories();
        Debug.Log($"=== ALL BODY PARTS ({allParts.Length} total) ===");

        foreach (SO_BodyPart part in allParts)
        {
            if (part != null)
            {
                string unlockStatus = part.isUnlockable ? "UNLOCKABLE" : "BASE ITEM";
                Debug.Log($"- {part.bodyPartName} | ID: '{part.unlockableID}' | Status: {unlockStatus}");
            }
        }
    }
#endif
}