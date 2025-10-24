using UnityEngine;
using FirebaseWebGL.Scripts.FirebaseBridge;
using System;
using System.Collections.Generic;

/// <summary>
/// Backend manager for admin unlock operations
/// Handles Firebase operations for unlocking items for users by email or userId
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
    private Action<string> currentEmailLookupCallback; // NEW: For email lookup
    private string currentUserEmail;
    private string currentItemID;
    private string currentLookupEmail; // NEW: Store email being looked up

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
    /// NEW: Look up a user ID by their email address
    /// Uses Firebase query to find user by email field
    /// </summary>
    public void LookupUserIdByEmail(string email, Action<string> onSuccess, Action<string> onFailure)
    {
        if (string.IsNullOrEmpty(email))
        {
            onFailure?.Invoke("Email is empty");
            return;
        }

        currentLookupEmail = email;
        currentEmailLookupCallback = onSuccess;
        currentFailureCallback = onFailure;

        if (showDebugLogs)
            Debug.Log($"AdminUnlockManager: Looking up user ID for email: {email}");

#if UNITY_WEBGL && !UNITY_EDITOR
        // Use QueryDocumentsByField to search for user by email
        FirebaseFirestore.QueryDocumentsByField(
            COLLECTION_PATH,      // Collection: userProfiles
            "userEmail",          // Field name
            email,                // Field value to match
            gameObject.name,
            "OnEmailLookupSuccess",
            "OnEmailLookupFailed"
        );
#else
        // Editor testing mode
        if (showDebugLogs)
            Debug.Log("[Editor Mode] Simulating email lookup");

        SimulateEditorEmailLookup(email);
#endif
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
    /// NEW: Callback when email lookup succeeds
    /// </summary>
    private void OnEmailLookupSuccess(string result)
    {
        if (showDebugLogs)
            Debug.Log($"Email lookup result: {result}");

        try
        {
            // Check if result is null or empty
            if (string.IsNullOrEmpty(result) || result == "null")
            {
                currentFailureCallback?.Invoke($"No user found with email: {currentLookupEmail}");
                return;
            }

            // Parse the JSON result
            // Expected format: {"found": true, "documentId": "userId123", "data": {...}}
            QueryResult queryResult = JsonUtility.FromJson<QueryResult>(result);

            if (queryResult == null || !queryResult.found || string.IsNullOrEmpty(queryResult.documentId))
            {
                currentFailureCallback?.Invoke($"No user found with email: {currentLookupEmail}");
                return;
            }

            string userId = queryResult.documentId;

            if (showDebugLogs)
                Debug.Log($"Found user ID '{userId}' for email '{currentLookupEmail}'");

            currentEmailLookupCallback?.Invoke(userId);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error parsing email lookup result: {e.Message}");
            currentFailureCallback?.Invoke($"Error parsing lookup result: {e.Message}");
        }
    }

    /// <summary>
    /// NEW: Callback when email lookup fails
    /// </summary>
    private void OnEmailLookupFailed(string error)
    {
        Debug.LogError($"Email lookup failed: {error}");
        currentFailureCallback?.Invoke($"Email lookup failed: {error}");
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

    /// <summary>
    /// NEW: Editor simulation for email lookup
    /// </summary>
    private void SimulateEditorEmailLookup(string email)
    {
        Debug.Log($"[EDITOR SIMULATION] Looking up user ID for email: {email}");

        // Simulate a short delay
        Invoke(nameof(SimulateEditorLookupSuccess), 0.3f);
    }

    private void SimulateEditorLookupSuccess()
    {
        string simulatedUserId = "editor_user_" + currentLookupEmail.GetHashCode().ToString().Replace("-", "");
        currentEmailLookupCallback?.Invoke(simulatedUserId);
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

/// <summary>
/// Query result structure for Firebase query responses
/// </summary>
[Serializable]
public class QueryResult
{
    public bool found;
    public string documentId;
    // data field is present but we don't need to parse it
}