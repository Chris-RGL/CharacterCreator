using UnityEngine;
using FirebaseWebGL.Scripts.FirebaseBridge;
using System.Collections.Generic;

public class FirebaseDataManager : MonoBehaviour
{
    public static FirebaseDataManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField] private float autoSaveDelay = 2f; // Delay before auto-saving
    [SerializeField] private float sceneLoadDelay = 0.5f; // NEW: Delay before applying data after scene load

    private string currentUserId = "";
    private string currentUserEmail = ""; // NEW: Store user email
    private UserProfileData currentUserProfile;
    private bool isDataLoaded = false;
    private float autoSaveTimer = 0f;
    private bool needsSave = false;

    private const string COLLECTION_PATH = "userProfiles";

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

    private void Update()
    {
        // Auto-save timer
        if (needsSave)
        {
            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer >= autoSaveDelay)
            {
                SaveUserData();
                needsSave = false;
                autoSaveTimer = 0f;
            }
        }
    }

    /// <summary>
    /// Initialize user data after login - Called by FirebaseAuthManager
    /// </summary>
    public void InitializeUserData(string userId, string userEmail = "")
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        currentUserId = userId;
        currentUserEmail = userEmail; // NEW
        if (showDebugLogs) Debug.Log($"Initializing data for user: {userId} ({userEmail})");
        LoadUserData();
#else
        if (showDebugLogs) Debug.LogWarning("Firebase only works in WebGL builds");
        // Create default profile for editor testing
        currentUserId = "editor_test_user";
        currentUserEmail = "test@example.com";
        currentUserProfile = new UserProfileData();
        currentUserProfile.userEmail = currentUserEmail;
        isDataLoaded = true;
#endif
    }

    /// <summary>
    /// Load user data from Firestore
    /// </summary>
    private void LoadUserData()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrEmpty(currentUserId))
        {
            Debug.LogError("Cannot load data: User ID is empty");
            return;
        }

        FirebaseFirestore.GetDocument(
            COLLECTION_PATH,
            currentUserId,
            gameObject.name,
            "OnLoadSuccess",
            "OnLoadFailed"
        );

        if (showDebugLogs) Debug.Log($"Loading user data from: {COLLECTION_PATH}/{currentUserId}");
#endif
    }

    /// <summary>
    /// Save user data to Firestore
    /// </summary>
    public void SaveUserData()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrEmpty(currentUserId))
        {
            Debug.LogError("Cannot save data: User ID is empty");
            return;
        }

        if (!isDataLoaded)
        {
            Debug.LogWarning("Data not loaded yet, skipping save");
            return;
        }

        // Update timestamp and email
        currentUserProfile.lastSavedTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        currentUserProfile.userEmail = currentUserEmail;

        // Convert to JSON
        string jsonData = JsonUtility.ToJson(currentUserProfile);

        FirebaseFirestore.SetDocument(
            COLLECTION_PATH,
            currentUserId,
            jsonData,
            gameObject.name,
            "OnSaveSuccess",
            "OnSaveFailed"
        );

        if (showDebugLogs) Debug.Log($"Saving user data to: {COLLECTION_PATH}/{currentUserId}");
#else
        if (showDebugLogs) Debug.Log("[Editor] Simulating save: " + JsonUtility.ToJson(currentUserProfile, true));
#endif
    }

    /// <summary>
    /// Mark that data needs to be saved (triggers auto-save after delay)
    /// </summary>
    public void MarkDataDirty()
    {
        needsSave = true;
        autoSaveTimer = 0f;
    }

    /// <summary>
    /// Force immediate save (bypasses auto-save delay)
    /// </summary>
    public void ForceSave()
    {
        SaveUserData();
        needsSave = false;
        autoSaveTimer = 0f;
    }

    // ===== CALLBACKS FROM JAVASCRIPT =====

    private void OnLoadSuccess(string jsonData)
    {
        if (showDebugLogs) Debug.Log($"Load success: {jsonData}");

        try
        {
            // Check if document exists
            if (string.IsNullOrEmpty(jsonData) || jsonData == "{}")
            {
                // New user - create default profile
                if (showDebugLogs) Debug.Log("No existing data found. Creating new profile.");
                currentUserProfile = new UserProfileData();
                currentUserProfile.userEmail = currentUserEmail;
                isDataLoaded = true;
                SaveUserData(); // Create initial save
            }
            else
            {
                // Existing user - load their data
                currentUserProfile = JsonUtility.FromJson<UserProfileData>(jsonData);

                // Initialize unlocked items list if null (for backwards compatibility)
                if (currentUserProfile.unlockedItems == null)
                {
                    currentUserProfile.unlockedItems = new List<string>();
                }

                // Update email if it changed
                if (currentUserProfile.userEmail != currentUserEmail)
                {
                    currentUserProfile.userEmail = currentUserEmail;
                    MarkDataDirty();
                }

                isDataLoaded = true;
                if (showDebugLogs) Debug.Log("User profile loaded successfully");

                // Sync unlocked items to UnlockableItemsManager
                SyncUnlockedItemsToManager();

                // CRITICAL FIX: Use delayed invoke to apply data after scene is ready
                // This prevents the crash from trying to update body parts too early
                Invoke(nameof(ApplyLoadedDataDelayed), sceneLoadDelay);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error parsing user data: {e.Message}");
            currentUserProfile = new UserProfileData();
            currentUserProfile.userEmail = currentUserEmail;
            isDataLoaded = true;
        }
    }

    private void OnLoadFailed(string error)
    {
        Debug.LogError($"Failed to load user data: {error}");

        // Create default profile on load failure
        currentUserProfile = new UserProfileData();
        currentUserProfile.userEmail = currentUserEmail;
        isDataLoaded = true;
    }

    private void OnSaveSuccess(string result)
    {
        if (showDebugLogs) Debug.Log("User data saved successfully");
    }

    private void OnSaveFailed(string error)
    {
        Debug.LogError($"Failed to save user data: {error}");
    }

    // ===== DATA APPLICATION =====

    /// <summary>
    /// Delayed data application - called after short delay to ensure scene is ready
    /// </summary>
    private void ApplyLoadedDataDelayed()
    {
        if (showDebugLogs) Debug.Log("FirebaseDataManager: Applying loaded data (delayed)");
        ApplyLoadedData();
    }

    private void ApplyLoadedData()
    {
        Debug.Log("ApplyLoadedData called - attempting to apply user profile data");

        // Apply current character appearance
        BodyPartsSelector selector = FindObjectOfType<BodyPartsSelector>();
        if (selector != null)
        {
            Debug.Log("Found BodyPartsSelector, filtering and applying body parts...");

            // CRITICAL FIX: Don't call FilterBodyPartsByUnlockStatus here!
            // BodyPartsSelector already does this in its Start() method
            // Calling it again causes the crash

            Debug.Log($"Applying: Body={currentUserProfile.currentBodyPartId}, Hair={currentUserProfile.currentHairPartId}, Torso={currentUserProfile.currentTorsoPartId}, Legs={currentUserProfile.currentLegsPartId}");

            // Find and apply body parts by their animation IDs
            ApplyBodyPartById(0, currentUserProfile.currentBodyPartId, selector);
            ApplyBodyPartById(1, currentUserProfile.currentHairPartId, selector);
            ApplyBodyPartById(2, currentUserProfile.currentTorsoPartId, selector);
            ApplyBodyPartById(3, currentUserProfile.currentLegsPartId, selector);

            // Update visual - BodyPartsManager should be ready now
            BodyPartsManager manager = FindObjectOfType<BodyPartsManager>();
            if (manager != null)
            {
                Debug.Log("Updating BodyPartsManager visuals");
                manager.UpdateBodyParts();
            }
            else
            {
                Debug.LogWarning("BodyPartsManager not found in scene!");
            }
        }
        else
        {
            Debug.LogWarning("BodyPartsSelector not found in scene! Data will be applied when character scene loads.");
        }

        // Apply saved outfits to OutfitManager
        if (OutfitManager.Instance != null)
        {
            Debug.Log("Loading outfits to OutfitManager...");
            OutfitManager.Instance.LoadFromProfileData(currentUserProfile.savedOutfits);
        }
        else
        {
            Debug.LogWarning("OutfitManager not found in scene!");
        }

        // Apply showcase pedestals (AFTER outfits are loaded)
        // Use FindObjectOfType with includeInactive=true to find disabled GameObjects
        ShowcaseManager showcaseManager = FindObjectOfType<ShowcaseManager>(true);
        if (showcaseManager != null)
        {
            Debug.Log("Loading showcase pedestal data...");
            showcaseManager.LoadPedestalData(
                currentUserProfile.leftPedestal,
                currentUserProfile.centerPedestal,
                currentUserProfile.rightPedestal
            );
        }
        else
        {
            Debug.LogWarning("ShowcaseManager not found in scene!");
        }
    }

    private void ApplyBodyPartById(int partIndex, int animationId, BodyPartsSelector selector)
    {
        BodyPartSelection selection = selector.GetBodyPartSelection(partIndex);
        if (selection == null)
        {
            Debug.LogError($"ApplyBodyPartById: Could not get BodyPartSelection for index {partIndex}");
            return;
        }

        Debug.Log($"ApplyBodyPartById: Looking for animation ID {animationId} in part index {partIndex}");
        Debug.Log($"Available options: {selection.bodyPartOptions.Length}");

        // Find the option with matching animation ID
        for (int i = 0; i < selection.bodyPartOptions.Length; i++)
        {
            if (selection.bodyPartOptions[i].bodyPartAnimationID == animationId)
            {
                Debug.Log($"Found matching body part at option index {i} with animation ID {animationId}");
                selector.SelectBodyPart(partIndex, i);
                return;
            }
        }

        Debug.LogWarning($"Could not find body part with animation ID {animationId} at part index {partIndex}. Using first available option.");

        // FALLBACK: If we can't find the saved part (maybe it's locked now?), use first available
        if (selection.bodyPartOptions.Length > 0)
        {
            selector.SelectBodyPart(partIndex, 0);
        }
    }

    // ===== UNLOCKED ITEMS MANAGEMENT =====

    /// <summary>
    /// Sync unlocked items from Firebase to UnlockableItemsManager
    /// </summary>
    private void SyncUnlockedItemsToManager()
    {
        if (UnlockableItemsManager.Instance != null && currentUserProfile.unlockedItems != null)
        {
            UnlockableItemsManager.Instance.LoadUnlockedItemsFromFirebase(currentUserProfile.unlockedItems.ToArray());
            Debug.Log($"Synced {currentUserProfile.unlockedItems.Count} unlocked items to UnlockableItemsManager");
        }
    }

    /// <summary>
    /// Unlock an item for the current user
    /// </summary>
    public void UnlockItem(string unlockableID)
    {
        if (!isDataLoaded)
        {
            Debug.LogWarning("Cannot unlock item: Data not loaded yet");
            return;
        }

        if (string.IsNullOrEmpty(unlockableID))
        {
            Debug.LogWarning("Cannot unlock item: Unlockable ID is empty");
            return;
        }

        if (currentUserProfile.unlockedItems == null)
        {
            currentUserProfile.unlockedItems = new List<string>();
        }

        if (!currentUserProfile.unlockedItems.Contains(unlockableID))
        {
            currentUserProfile.unlockedItems.Add(unlockableID);
            Debug.Log($"Unlocked item: {unlockableID}");

            // Sync to UnlockableItemsManager
            if (UnlockableItemsManager.Instance != null)
            {
                UnlockableItemsManager.Instance.UnlockItem(unlockableID);
            }

            // Refresh body parts selector to show newly unlocked items
            BodyPartsSelector selector = FindObjectOfType<BodyPartsSelector>();
            if (selector != null)
            {
                selector.RefreshAvailableBodyParts();
            }

            // Save immediately
            ForceSave();
        }
        else
        {
            Debug.Log($"Item {unlockableID} already unlocked");
        }
    }

    /// <summary>
    /// Check if an item is unlocked
    /// </summary>
    public bool IsItemUnlocked(string unlockableID)
    {
        if (string.IsNullOrEmpty(unlockableID))
            return true; // Base items are always unlocked

        if (!isDataLoaded || currentUserProfile == null || currentUserProfile.unlockedItems == null)
            return false;

        return currentUserProfile.unlockedItems.Contains(unlockableID);
    }

    /// <summary>
    /// Get all unlocked item IDs
    /// </summary>
    public string[] GetUnlockedItems()
    {
        if (!isDataLoaded || currentUserProfile == null || currentUserProfile.unlockedItems == null)
            return new string[0];

        return currentUserProfile.unlockedItems.ToArray();
    }

    // ===== PUBLIC UPDATE METHODS =====

    public void UpdateCurrentCharacter(int bodyId, int hairId, int torsoId, int legsId)
    {
        if (!isDataLoaded) return;

        currentUserProfile.currentBodyPartId = bodyId;
        currentUserProfile.currentHairPartId = hairId;
        currentUserProfile.currentTorsoPartId = torsoId;
        currentUserProfile.currentLegsPartId = legsId;

        MarkDataDirty();
    }

    public void UpdateSavedOutfits(List<SavedOutfitData> outfits)
    {
        if (!isDataLoaded) return;

        currentUserProfile.savedOutfits = outfits;
        MarkDataDirty();
    }

    public void UpdateShowcasePedestals(ShowcasePedestalData left, ShowcasePedestalData center, ShowcasePedestalData right)
    {
        if (!isDataLoaded) return;

        currentUserProfile.leftPedestal = left;
        currentUserProfile.centerPedestal = center;
        currentUserProfile.rightPedestal = right;

        MarkDataDirty();
    }

    // ===== GETTERS =====

    public bool IsDataLoaded()
    {
        return isDataLoaded;
    }

    public UserProfileData GetCurrentProfile()
    {
        return currentUserProfile;
    }

    public string GetCurrentUserId()
    {
        return currentUserId;
    }

    public string GetCurrentUserEmail()
    {
        return currentUserEmail;
    }

    /// <summary>
    /// Manually trigger applying loaded data (useful if scene loads before data)
    /// </summary>
    public void ReapplyLoadedData()
    {
        if (isDataLoaded && currentUserProfile != null)
        {
            Debug.Log("Manually reapplying loaded data...");

            // Use delayed invoke to ensure scene components are ready
            Invoke(nameof(ApplyLoadedDataDelayed), sceneLoadDelay);
        }
        else
        {
            Debug.LogWarning("Cannot reapply data - data not loaded yet or profile is null");
        }
    }
}