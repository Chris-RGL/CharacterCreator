using UnityEngine;
using FirebaseWebGL.Scripts.FirebaseBridge;
using System;
using System.Collections.Generic;

/// <summary>
/// Backend manager for admin unlock operations
/// Handles Firebase operations for unlocking items for users by email
/// </summary>
public class AdminUnlockManager : MonoBehaviour
{
    public static AdminUnlockManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private bool showDebugLogs = true;

    private const string COLLECTION_PATH = "userProfiles";
    private const string ADMIN_LOG_COLLECTION = "adminUnlockLogs"; // For audit trail

    // Callbacks for current operation
    private Action<string, string> currentSuccessCallback;
    private Action<string> currentFailureCallback;
    private string currentUserEmail;
    private string currentItemID;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Unlock an item for a specific user by their userId (NOT email)
    /// Note: Admin should input userId directly, not email
    /// </summary>
    public void UnlockItemForUser(string userId, string itemID, Action<string, string> onSuccess, Action<string> onFailure)
    {
        if (string.IsNullOrEmpty(userId))
        {
            onFailure?.Invoke("User ID is empty");
            return;
        }

        if (string.IsNullOrEmpty(itemID))
        {
            onFailure?.Invoke("Item ID is empty");
            return;
        }

        currentUserEmail = userId; // Store userId for tracking
        currentItemID = itemID;
        currentSuccessCallback = onSuccess;
        currentFailureCallback = onFailure;

        if (showDebugLogs)
            Debug.Log($"AdminUnlockManager: Starting unlock for user {userId}, item {itemID}");

#if UNITY_WEBGL && !UNITY_EDITOR
        // Directly unlock using the userId
        UnlockItemByUserId(userId);
#else
        // Editor testing mode
        if (showDebugLogs)
            Debug.Log("[Editor Mode] Simulating unlock operation");

        SimulateEditorUnlock(userId, itemID);
#endif
    }

    /// <summary>
    /// Unlock item for user by their Firebase user ID using AddElementInArrayField
    /// </summary>
    private void UnlockItemByUserId(string userId)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (showDebugLogs)
            Debug.Log($"Unlocking item {currentItemID} for user: {userId}");

        // Use AddElementInArrayField - perfect for adding to unlockedItems array!
        // This method won't add duplicates, which is exactly what we want
        // IMPORTANT: The value must be JSON-encoded (wrapped in quotes for strings)
        string jsonValue = $"\"{currentItemID}\"";  // Wrap in quotes for JSON string
        
        FirebaseFirestore.AddElementInArrayField(
            COLLECTION_PATH,
            userId,
            "unlockedItems",
            jsonValue,  // Pass JSON-encoded value
            gameObject.name,
            "OnUnlockSuccess",
            "OnUnlockFailed"
        );
#endif
    }

    /// <summary>
    /// Callback when unlock succeeds
    /// </summary>
    private void OnUnlockSuccess(string result)
    {
        if (showDebugLogs)
            Debug.Log($"Successfully unlocked item {currentItemID} for user {currentUserEmail}");

        // Log this admin action for audit trail
        LogAdminAction();

        currentSuccessCallback?.Invoke(currentUserEmail, currentItemID);
    }

    /// <summary>
    /// Callback when unlock fails
    /// </summary>
    private void OnUnlockFailed(string error)
    {
        Debug.LogError($"Failed to unlock item: {error}");
        currentFailureCallback?.Invoke($"Failed to unlock: {error}");
    }

    /// <summary>
    /// Log admin unlock action for audit trail
    /// </summary>
    private void LogAdminAction()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        AdminUnlockLog log = new AdminUnlockLog
        {
            userId = currentUserEmail, // This is actually userId now
            itemID = currentItemID,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            adminId = FirebaseDataManager.Instance?.GetCurrentUserId() ?? "unknown"
        };

        string logJson = JsonUtility.ToJson(log);
        string logDocId = $"{currentUserEmail}_{currentItemID}_{log.timestamp}";

        FirebaseFirestore.AddDocument(
            ADMIN_LOG_COLLECTION,
            logJson,
            gameObject.name,
            "OnLogSuccess",
            "OnLogFailed"
        );

        if (showDebugLogs)
            Debug.Log($"Logging admin action to audit trail");
#endif
    }

    private void OnLogSuccess(string result)
    {
        if (showDebugLogs)
            Debug.Log("Admin action logged successfully");
    }

    private void OnLogFailed(string error)
    {
        Debug.LogWarning($"Failed to log admin action: {error}");
    }

    /// <summary>
    /// Editor simulation for testing
    /// </summary>
    private void SimulateEditorUnlock(string userId, string itemID)
    {
        Debug.Log($"[EDITOR SIMULATION] Unlocking {itemID} for {userId}");

        // Simulate a short delay
        Invoke(nameof(SimulateEditorSuccess), 0.5f);
    }

    private void SimulateEditorSuccess()
    {
        currentSuccessCallback?.Invoke(currentUserEmail, currentItemID);
    }
}

/// <summary>
/// Admin unlock log entry for audit trail
/// </summary>
[Serializable]
public class AdminUnlockLog
{
    public string userId;
    public string itemID;
    public long timestamp;
    public string adminId;
}