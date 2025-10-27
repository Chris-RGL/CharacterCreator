using UnityEngine;
using FirebaseWebGL.Scripts.FirebaseBridge;
using System.Collections.Generic;

public class FirebaseDataManager : MonoBehaviour
{
    public static FirebaseDataManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField] private float autoSaveDelay = 2f; // Delay before auto-saving
    [SerializeField] private float sceneLoadDelay = 0.5f; // Delay before applying data after scene load

    private string currentUserId = "";
    private string currentUserEmail = "";
    private UserProfileData currentUserProfile;
    private bool isDataLoaded = false;
    private bool isLoadingData = false; // ✨ NEW: Flag to prevent autosave during loading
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
        if (needsSave && !isLoadingData) // ✨ Don't autosave while loading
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
        currentUserEmail = userEmail;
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

        // ✨ NEW: Don't save while we're loading data
        if (isLoadingData)
        {
            if (showDebugLogs) Debug.Log("Currently loading data, skipping save to prevent overwrite");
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
        // ✨ NEW: Don't mark dirty while loading
        if (isLoadingData)
        {
            if (showDebugLogs) Debug.Log("Currently loading data, ignoring MarkDataDirty call");
            return;
        }

        needsSave = true;
        autoSaveTimer = 0f;
    }

    /// <summary>
    /// Force immediate save (bypasses auto-save delay)
    /// </summary>
    public void ForceSave()
    {
        // ✨ NEW: Don't save while loading
        if (isLoadingData)
        {
            if (showDebugLogs) Debug.Log("Currently loading data, ignoring ForceSave call");
            return;
        }

        SaveUserData();
        needsSave = false;
        autoSaveTimer = 0f;
    }

    // ===== CALLBACKS FROM JAVASCRIPT =====

    private void OnLoadSuccess(string jsonData)
    {
        if (showDebugLogs) Debug.Log($"Load success: {jsonData}");

        // ✨ SET LOADING FLAG
        isLoadingData = true;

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

                SyncUnlockedItemsToManager();

                // ✨ CLEAR LOADING FLAG before saving
                isLoadingData = false;
                SaveUserData(); // Create initial save
            }
            else
            {
                // Existing user - load their data
                currentUserProfile = JsonUtility.FromJson<UserProfileData>(jsonData);

                // ✨ FIX: JsonUtility doesn't always initialize lists properly
                // Ensure all lists are initialized (fixes the "Loaded 0 outfits" bug)
                if (currentUserProfile.savedOutfits == null)
                {
                    Debug.LogWarning("savedOutfits was null after deserialization, initializing empty list");
                    currentUserProfile.savedOutfits = new List<SavedOutfitData>();
                }

                // Initialize unlocked items list if null (for backwards compatibility)
                if (currentUserProfile.unlockedItems == null)
                {
                    currentUserProfile.unlockedItems = new List<string>();
                }

                // ✨ FIX: Ensure pedestals are initialized
                if (currentUserProfile.leftPedestal == null)
                {
                    currentUserProfile.leftPedestal = new ShowcasePedestalData();
                }
                if (currentUserProfile.centerPedestal == null)
                {
                    currentUserProfile.centerPedestal = new ShowcasePedestalData();
                }
                if (currentUserProfile.rightPedestal == null)
                {
                    currentUserProfile.rightPedestal = new ShowcasePedestalData();
                }

                // Update email if it changed
                if (currentUserProfile.userEmail != currentUserEmail)
                {
                    currentUserProfile.userEmail = currentUserEmail;
                    // Don't mark dirty here - we'll save after loading is complete
                }

                isDataLoaded = true;
                if (showDebugLogs) Debug.Log($"User profile loaded successfully - {currentUserProfile.savedOutfits.Count} outfits, {currentUserProfile.unlockedItems.Count} unlocked items");

                // Sync unlocked items to UnlockableItemsManager
                SyncUnlockedItemsToManager();

                // Apply data with delay to ensure scene is ready
                Invoke(nameof(ApplyLoadedDataDelayed), sceneLoadDelay);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error parsing user data: {e.Message}");
            currentUserProfile = new UserProfileData();
            currentUserProfile.userEmail = currentUserEmail;
            isDataLoaded = true;

            SyncUnlockedItemsToManager();

            // ✨ CLEAR LOADING FLAG on error
            isLoadingData = false;
        }
    }

    private void OnLoadFailed(string error)
    {
        Debug.LogError($"Failed to load user data: {error}");

        // Create default profile on load failure
        currentUserProfile = new UserProfileData();
        currentUserProfile.userEmail = currentUserEmail;
        isDataLoaded = true;

        SyncUnlockedItemsToManager();

        // ✨ CLEAR LOADING FLAG on failure
        isLoadingData = false;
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
    /// Delayed version to ensure scene is ready
    /// </summary>
    private void ApplyLoadedDataDelayed()
    {
        if (showDebugLogs) Debug.Log("Applying loaded data to character (delayed)...");
        ApplyLoadedDataToCharacter(currentUserProfile);
    }

    /// <summary>
    /// Apply loaded data to character and outfits
    /// </summary>
    private void ApplyLoadedDataToCharacter(UserProfileData data)
    {
        if (data == null)
        {
            Debug.LogError("Cannot apply data: UserProfileData is null");
            // ✨ CLEAR LOADING FLAG
            isLoadingData = false;
            return;
        }

        // ✨ ENSURE LOADING FLAG IS SET
        isLoadingData = true;

        try
        {
            if (showDebugLogs) Debug.Log("Applying character appearance...");

            // Find the BodyPartsSelector in the scene
            BodyPartsSelector bodyPartsSelector = FindObjectOfType<BodyPartsSelector>();

            if (bodyPartsSelector == null)
            {
                Debug.LogWarning("BodyPartsSelector not found in scene! Character appearance not applied.");
            }
            else
            {
                // Apply each body part by its animation ID
                ApplyBodyPartById(0, data.currentBodyPartId, bodyPartsSelector);  // Body
                ApplyBodyPartById(1, data.currentHairPartId, bodyPartsSelector);   // Hair
                ApplyBodyPartById(2, data.currentTorsoPartId, bodyPartsSelector);  // Torso
                ApplyBodyPartById(3, data.currentLegsPartId, bodyPartsSelector);   // Legs

                if (showDebugLogs) Debug.Log("Character appearance applied successfully");
            }

            // Load saved outfits
            if (OutfitManager.Instance != null)
            {
                if (showDebugLogs) Debug.Log("Loading saved outfits...");
                OutfitManager.Instance.LoadFromProfileData(data.savedOutfits);
            }
            else
            {
                Debug.LogWarning("OutfitManager not found in scene!");
            }

            // Load showcase pedestals
            LoadShowcasePedestals();
        }
        finally
        {
            // ✨ ALWAYS CLEAR LOADING FLAG when done
            isLoadingData = false;
            if (showDebugLogs) Debug.Log("✅ Loading complete - autosave re-enabled");
        }
    }

    private void LoadShowcasePedestals()
    {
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

    private void SyncUnlockedItemsToManager()
    {
        if (UnlockableItemsManager.Instance != null)
        {
            string[] itemsToSync = currentUserProfile.unlockedItems != null
                ? currentUserProfile.unlockedItems.ToArray()
                : new string[0];

            UnlockableItemsManager.Instance.LoadUnlockedItemsFromFirebase(itemsToSync);

            int count = currentUserProfile.unlockedItems != null ? currentUserProfile.unlockedItems.Count : 0;
            Debug.Log($"FirebaseDataManager: Synced {count} unlocked items to UnlockableItemsManager");
        }
        else
        {
            Debug.LogWarning("FirebaseDataManager: UnlockableItemsManager.Instance is null, retrying in 0.5 seconds...");
            Invoke(nameof(RetrySyncUnlockedItems), 0.5f);
        }
    }

    private void RetrySyncUnlockedItems()
    {
        if (UnlockableItemsManager.Instance != null)
        {
            string[] itemsToSync = currentUserProfile.unlockedItems != null
                ? currentUserProfile.unlockedItems.ToArray()
                : new string[0];

            UnlockableItemsManager.Instance.LoadUnlockedItemsFromFirebase(itemsToSync);

            int count = currentUserProfile.unlockedItems != null ? currentUserProfile.unlockedItems.Count : 0;
            Debug.Log($"FirebaseDataManager: Synced {count} unlocked items to UnlockableItemsManager (retry succeeded)");
        }
        else
        {
            Debug.LogError("FirebaseDataManager: UnlockableItemsManager.Instance still null after retry!");
        }
    }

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

            if (UnlockableItemsManager.Instance != null)
            {
                UnlockableItemsManager.Instance.UnlockItem(unlockableID);
            }

            BodyPartsSelector selector = FindObjectOfType<BodyPartsSelector>();
            if (selector != null)
            {
                selector.RefreshAvailableBodyParts();
            }

            ForceSave();
        }
        else
        {
            Debug.Log($"Item {unlockableID} already unlocked");
        }
    }

    public bool IsItemUnlocked(string unlockableID)
    {
        if (string.IsNullOrEmpty(unlockableID))
            return true;

        if (!isDataLoaded || currentUserProfile == null || currentUserProfile.unlockedItems == null)
            return false;

        return currentUserProfile.unlockedItems.Contains(unlockableID);
    }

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

    // ✨ NEW: Public getter to check if currently loading
    public bool IsLoadingData()
    {
        return isLoadingData;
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

    public void ReapplyLoadedData()
    {
        if (isDataLoaded && currentUserProfile != null)
        {
            Debug.Log("Manually reapplying loaded data...");
            Invoke(nameof(ApplyLoadedDataDelayed), sceneLoadDelay);
        }
        else
        {
            Debug.LogWarning("Cannot reapply data - data not loaded yet or profile is null");
        }
    }
}