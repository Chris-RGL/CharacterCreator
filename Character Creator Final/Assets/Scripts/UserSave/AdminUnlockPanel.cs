using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Admin panel for club members to unlock items for users
/// Requires admin authentication to access
/// UPDATED: Separate authentication and unlock buttons, auto-detect email vs userId, paste support
/// </summary>
public class AdminUnlockPanel : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private InputField userIdInput;
    [SerializeField] private InputField itemIDInput;
    [SerializeField] private InputField adminPasswordInput;
    [SerializeField] private Button verifyAdminButton; // Separate verify button
    [SerializeField] private Button unlockItemButton; // Only unlocks items
    [SerializeField] private Button lookupEmailButton; // NEW: Optional manual lookup button
    [SerializeField] private Button closeButton;
    [SerializeField] private Text feedbackText;
    [SerializeField] private Text statusText;
    [SerializeField] private Text userIdDisplayText; // NEW: Shows found userId when email is used

    [Header("Authentication Visual Feedback")]
    [SerializeField] private Image authenticationStatusImage; // Shows lock/unlock sprite
    [SerializeField] private Sprite lockedSprite; // Sprite when not authenticated
    [SerializeField] private Sprite unlockedSprite; // Sprite when authenticated

    [Header("Admin Verification")]
    [SerializeField] private string adminPassword = "ChangeMe123!"; // TODO: Store securely in Firebase
    [SerializeField] private List<string> authorizedAdminEmails = new List<string>(); // Authorized admin emails

    [Header("Validation")]
    [SerializeField] private BodyPartsSelector bodyPartsSelector; // To validate item IDs exist

    [Header("Visual Feedback")]
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color errorColor = Color.red;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color infoColor = Color.cyan;
    [SerializeField] private float feedbackDisplayTime = 3f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private bool isAdminAuthenticated = false;
    private float feedbackTimer = 0f;
    private string lookedUpUserId = ""; // NEW: Stores userId found from email lookup

    private void OnEnable()
    {
        if (verifyAdminButton != null)
            verifyAdminButton.onClick.AddListener(OnVerifyAdminButtonClicked);

        if (unlockItemButton != null)
            unlockItemButton.onClick.AddListener(OnUnlockButtonClicked);

        if (lookupEmailButton != null)
            lookupEmailButton.onClick.AddListener(OnLookupEmailButtonClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        // NEW: Enable paste functionality for input fields
        EnablePasteSupport();

        ResetPanel();
    }

    private void OnDisable()
    {
        if (verifyAdminButton != null)
            verifyAdminButton.onClick.RemoveListener(OnVerifyAdminButtonClicked);

        if (unlockItemButton != null)
            unlockItemButton.onClick.RemoveListener(OnUnlockButtonClicked);

        if (lookupEmailButton != null)
            lookupEmailButton.onClick.RemoveListener(OnLookupEmailButtonClicked);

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

        // NEW: Handle paste shortcuts
        HandlePasteShortcuts();
    }

    /// <summary>
    /// NEW: Enable paste support for WebGL input fields
    /// </summary>
    private void EnablePasteSupport()
    {
        // Enable paste for all input fields
        if (userIdInput != null)
        {
            // WebGL paste workaround - allow contentType to be standard
            userIdInput.contentType = InputField.ContentType.Standard;
        }

        if (itemIDInput != null)
        {
            itemIDInput.contentType = InputField.ContentType.Standard;
        }

        if (adminPasswordInput != null)
        {
            // Keep password field as password type but allow standard characters
            adminPasswordInput.contentType = InputField.ContentType.Password;
        }
    }

    /// <summary>
    /// NEW: Handle paste keyboard shortcuts (Ctrl+V / Cmd+V)
    /// </summary>
    private void HandlePasteShortcuts()
    {
        // Check for Ctrl+V (Windows/Linux) or Cmd+V (Mac)
        if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
             Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand)) &&
            Input.GetKeyDown(KeyCode.V))
        {
            // Determine which field is focused and paste clipboard content
            if (userIdInput != null && userIdInput.isFocused)
            {
                PasteToInputField(userIdInput);
            }
            else if (itemIDInput != null && itemIDInput.isFocused)
            {
                PasteToInputField(itemIDInput);
            }
            else if (adminPasswordInput != null && adminPasswordInput.isFocused)
            {
                PasteToInputField(adminPasswordInput);
            }
        }
    }

    /// <summary>
    /// NEW: Paste clipboard content to input field
    /// </summary>
    private void PasteToInputField(InputField inputField)
    {
        string clipboardText = GUIUtility.systemCopyBuffer;
        if (!string.IsNullOrEmpty(clipboardText))
        {
            inputField.text = clipboardText.Trim();
            if (showDebugLogs)
                Debug.Log($"Pasted text to {inputField.name}: {clipboardText.Trim()}");
        }
    }

    private void ResetPanel()
    {
        if (userIdInput != null) userIdInput.text = "";
        if (itemIDInput != null) itemIDInput.text = "";
        if (adminPasswordInput != null) adminPasswordInput.text = "";
        if (feedbackText != null) feedbackText.text = "";
        if (userIdDisplayText != null) userIdDisplayText.text = "";

        isAdminAuthenticated = false;
        lookedUpUserId = "";
        UpdateAuthenticationUI();
    }

    /// <summary>
    /// Separate button click handler for admin verification
    /// </summary>
    private void OnVerifyAdminButtonClicked()
    {
        if (!VerifyAdminAccess())
        {
            // VerifyAdminAccess() already shows appropriate error message
            return;
        }

        isAdminAuthenticated = true;
        UpdateAuthenticationUI();
        ShowFeedback("Admin authenticated! You can now unlock items.", successColor);
    }

    /// <summary>
    /// NEW: Optional manual email lookup button
    /// </summary>
    private void OnLookupEmailButtonClicked()
    {
        if (!isAdminAuthenticated)
        {
            ShowFeedback("Please verify admin access first", warningColor);
            return;
        }

        string input = userIdInput != null ? userIdInput.text.Trim() : "";

        if (string.IsNullOrEmpty(input))
        {
            ShowFeedback("Please enter an email address to lookup", warningColor);
            return;
        }

        if (!IsEmail(input))
        {
            ShowFeedback("Please enter a valid email address", warningColor);
            return;
        }

        LookupUserByEmail(input);
    }

    /// <summary>
    /// UPDATED: Now handles unlocking with auto-detection of email vs userId
    /// </summary>
    private void OnUnlockButtonClicked()
    {
        // Check if admin is authenticated
        if (!isAdminAuthenticated)
        {
            ShowFeedback("Please verify admin access first", warningColor);
            return;
        }

        // Validate inputs
        string userInput = userIdInput != null ? userIdInput.text.Trim() : "";
        string itemID = itemIDInput != null ? itemIDInput.text.Trim() : "";

        if (string.IsNullOrEmpty(userInput))
        {
            ShowFeedback("Please enter user ID or email", warningColor);
            return;
        }

        if (string.IsNullOrEmpty(itemID))
        {
            ShowFeedback("Please enter item ID", warningColor);
            return;
        }

        // Validate item exists
        if (!ValidateItemExists(itemID))
        {
            ShowFeedback($"Item ID '{itemID}' not found in system", errorColor);
            return;
        }

        // NEW: Auto-detect if input is email or userId
        if (IsEmail(userInput))
        {
            // It's an email - need to lookup userId first
            ShowFeedback("Email detected. Looking up user ID...", infoColor);
            LookupUserByEmail(userInput);
        }
        else
        {
            // It's a userId - proceed directly to unlock
            UnlockItemForUser(userInput, itemID);
        }
    }

    /// <summary>
    /// NEW: Check if string is an email address
    /// </summary>
    private bool IsEmail(string input)
    {
        if (string.IsNullOrEmpty(input))
            return false;

        // Simple email validation - contains @ and has characters before and after
        int atIndex = input.IndexOf('@');
        if (atIndex <= 0 || atIndex >= input.Length - 1)
            return false;

        // Check for at least one dot after @
        int dotIndex = input.IndexOf('.', atIndex);
        if (dotIndex <= atIndex + 1 || dotIndex >= input.Length - 1)
            return false;

        return true;
    }

    /// <summary>
    /// NEW: Look up user by email address
    /// </summary>
    private void LookupUserByEmail(string email)
    {
        if (AdminUnlockManager.Instance != null)
        {
            AdminUnlockManager.Instance.LookupUserIdByEmail(
                email,
                OnEmailLookupSuccess,
                OnEmailLookupFailure
            );
        }
        else
        {
            ShowFeedback("Admin system not initialized", errorColor);
            Debug.LogError("AdminUnlockPanel: AdminUnlockManager.Instance is null");
        }
    }

    /// <summary>
    /// NEW: Callback when email lookup succeeds
    /// </summary>
    private void OnEmailLookupSuccess(string userId)
    {
        lookedUpUserId = userId;

        // Display the found userId
        if (userIdDisplayText != null)
        {
            userIdDisplayText.text = $"Found User ID: {userId}";
            userIdDisplayText.color = successColor;
        }

        ShowFeedback($"Found user! User ID: {userId}", successColor);

        // Auto-proceed to unlock if item ID is already entered
        string itemID = itemIDInput != null ? itemIDInput.text.Trim() : "";
        if (!string.IsNullOrEmpty(itemID))
        {
            // Small delay to let user see the found ID
            Invoke(nameof(ProceedWithLookedUpUser), 1f);
        }
    }

    /// <summary>
    /// NEW: Proceed with unlock using looked up user ID
    /// </summary>
    private void ProceedWithLookedUpUser()
    {
        string itemID = itemIDInput != null ? itemIDInput.text.Trim() : "";
        if (!string.IsNullOrEmpty(lookedUpUserId) && !string.IsNullOrEmpty(itemID))
        {
            UnlockItemForUser(lookedUpUserId, itemID);
        }
    }

    /// <summary>
    /// NEW: Callback when email lookup fails
    /// </summary>
    private void OnEmailLookupFailure(string error)
    {
        lookedUpUserId = "";

        if (userIdDisplayText != null)
        {
            userIdDisplayText.text = "";
        }

        ShowFeedback($"Email lookup failed: {error}", errorColor);
    }

    /// <summary>
    /// Verify admin access - checks BOTH password AND authorization
    /// </summary>
    private bool VerifyAdminAccess()
    {
        if (adminPasswordInput == null)
        {
            ShowFeedback("System error: Password input missing", errorColor);
            return false;
        }

        // Check if current user is authorized FIRST
        if (!IsUserAuthorizedAdmin())
        {
            ShowFeedback("Access Denied: You are not authorized to use this admin panel", errorColor);
            Debug.LogWarning($"AdminUnlockPanel: Unauthorized access attempt by user");
            return false;
        }

        // Only check password if user is authorized
        string enteredPassword = adminPasswordInput.text;

        if (string.IsNullOrEmpty(enteredPassword))
        {
            ShowFeedback("Please enter admin password", warningColor);
            return false;
        }

        if (enteredPassword != adminPassword)
        {
            ShowFeedback("Invalid admin password", errorColor);
            return false;
        }

        // Both authorization and password are correct
        return true;
    }

    /// <summary>
    /// Check if the current logged-in user is in the authorized admin list
    /// </summary>
    private bool IsUserAuthorizedAdmin()
    {
        // Get current user's email from FirebaseDataManager
        if (FirebaseDataManager.Instance == null)
        {
            Debug.LogError("AdminUnlockPanel: FirebaseDataManager not found!");
            return false;
        }

        string currentUserEmail = FirebaseDataManager.Instance.GetCurrentUserEmail();

        if (string.IsNullOrEmpty(currentUserEmail))
        {
            Debug.LogWarning("AdminUnlockPanel: Current user email is empty");
            return false;
        }

        // Check if current user's email is in the authorized list
        bool isAuthorized = authorizedAdminEmails.Contains(currentUserEmail);

        if (!isAuthorized)
        {
            Debug.LogWarning($"AdminUnlockPanel: User '{currentUserEmail}' is not in authorized admin list");
        }

        return isAuthorized;
    }

    private bool ValidateItemExists(string itemID)
    {
        if (bodyPartsSelector == null)
        {
            Debug.LogError("AdminUnlockPanel: BodyPartsSelector not assigned in Inspector!");
            ShowFeedback("System error: Body parts selector missing", errorColor);
            return false;
        }

        // Use GetAllBodyPartsAcrossAllCategories() to search ALL items (including locked)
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

        // Clear inputs for next unlock (keep authentication active)
        if (itemIDInput != null) itemIDInput.text = "";
        if (userIdInput != null) userIdInput.text = "";
        if (userIdDisplayText != null) userIdDisplayText.text = "";
        lookedUpUserId = "";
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

    /// <summary>
    /// Update all authentication-related UI elements
    /// </summary>
    private void UpdateAuthenticationUI()
    {
        // Update status text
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

        // Update lock/unlock sprite
        if (authenticationStatusImage != null)
        {
            if (isAdminAuthenticated && unlockedSprite != null)
            {
                authenticationStatusImage.sprite = unlockedSprite;
            }
            else if (!isAdminAuthenticated && lockedSprite != null)
            {
                authenticationStatusImage.sprite = lockedSprite;
            }
        }

        // Enable/disable unlock button based on authentication status
        if (unlockItemButton != null)
        {
            unlockItemButton.interactable = isAdminAuthenticated;
        }

        // Enable/disable lookup button based on authentication status
        if (lookupEmailButton != null)
        {
            lookupEmailButton.interactable = isAdminAuthenticated;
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

    [ContextMenu("Debug: Check Current User Authorization")]
    private void DebugCheckAuthorization()
    {
        if (FirebaseDataManager.Instance != null)
        {
            string currentEmail = FirebaseDataManager.Instance.GetCurrentUserEmail();
            bool isAuthorized = authorizedAdminEmails.Contains(currentEmail);

            Debug.Log($"=== ADMIN AUTHORIZATION CHECK ===");
            Debug.Log($"Current User Email: {currentEmail}");
            Debug.Log($"Is Authorized: {isAuthorized}");
            Debug.Log($"Authorized Admins ({authorizedAdminEmails.Count}):");
            foreach (string email in authorizedAdminEmails)
            {
                Debug.Log($"  - {email}");
            }
        }
        else
        {
            Debug.LogError("FirebaseDataManager not found!");
        }
    }

    [ContextMenu("Test: Toggle Authentication")]
    private void TestToggleAuthentication()
    {
        isAdminAuthenticated = !isAdminAuthenticated;
        UpdateAuthenticationUI();
        Debug.Log($"Authentication status toggled to: {isAdminAuthenticated}");
    }

    [ContextMenu("Test: Email Detection")]
    private void TestEmailDetection()
    {
        if (userIdInput != null && !string.IsNullOrEmpty(userIdInput.text))
        {
            bool isEmail = IsEmail(userIdInput.text);
            Debug.Log($"Input '{userIdInput.text}' is email: {isEmail}");
        }
    }
#endif
}