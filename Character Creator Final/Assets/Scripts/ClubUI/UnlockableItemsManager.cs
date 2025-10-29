using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages unlocked items and integrates with Firebase save system
/// Now syncs directly with FirebaseDataManager for persistence
/// </summary>
public class UnlockableItemsManager : MonoBehaviour
{
    public static UnlockableItemsManager Instance { get; private set; }

    // HashSet for fast lookup of unlocked items
    private HashSet<string> unlockedItems = new HashSet<string>();
    private bool isDataLoaded = false; // Track if Firebase data has been loaded

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("UnlockableItemsManager: Instance created and ready");
        }
        else
        {
            Debug.LogWarning("UnlockableItemsManager: Duplicate instance destroyed");
            Destroy(gameObject);
            return;
        }
    }

    /// <summary>
    /// Load unlocked items from Firebase (called by FirebaseDataManager)
    /// </summary>
    public void LoadUnlockedItemsFromFirebase(string[] unlockableIDs)
    {
        Debug.Log($"UnlockableItemsManager: LoadUnlockedItemsFromFirebase CALLED with {(unlockableIDs != null ? unlockableIDs.Length : 0)} items");

        unlockedItems.Clear();

        if (unlockableIDs != null)
        {
            foreach (string id in unlockableIDs)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    // 🔑 CRITICAL FIX: Trim the leading and trailing double quotes ("") from the string.
                    // This ensures that improperly saved IDs like "\"a3280f45\"" are correctly loaded 
                    // as "a3280f45" for the client-side check.
                    string cleanedId = id.TrimStart('"').TrimEnd('"');
                    unlockedItems.Add(cleanedId);
                }
            }
            Debug.Log($"UnlockableItemsManager: Loaded {unlockedItems.Count} unlocked items from Firebase");
        }
        else
        {
            Debug.Log("UnlockableItemsManager: No unlocked items to load (new user or empty list)");
        }

        isDataLoaded = true; // Mark that data has been loaded
        Debug.Log($"UnlockableItemsManager: isDataLoaded set to TRUE. IsFirebaseDataLoaded() now returns: {IsFirebaseDataLoaded()}");

        // Log all loaded items for debugging
        if (unlockedItems.Count > 0)
        {
            // Note: unlockedItems now contains the clean IDs
            Debug.Log($"UnlockableItemsManager: Loaded items: {string.Join(", ", unlockedItems)}");
        }
    }

    /// <summary>
    /// Check if Firebase data has been loaded
    /// </summary>
    public bool IsFirebaseDataLoaded()
    {
        return isDataLoaded;
    }

    /// <summary>
    /// Check if an item is unlocked
    /// </summary>
    public bool IsItemUnlocked(string unlockableID)
    {
        if (string.IsNullOrEmpty(unlockableID))
        {
            // Base items (no unlockable ID) are always unlocked
            return true;
        }

        bool unlocked = unlockedItems.Contains(unlockableID);

        // Debug logging for troubleshooting
        if (!unlocked)
        {
            Debug.Log($"UnlockableItemsManager: Checking unlock status for '{unlockableID}' - LOCKED (not in unlocked set)");
        }

        return unlocked;
    }

    /// <summary>
    /// Unlock an item and save to Firebase
    /// </summary>
    public void UnlockItem(string unlockableID)
    {
        if (string.IsNullOrEmpty(unlockableID))
        {
            Debug.LogWarning("UnlockableItemsManager: Attempted to unlock item with empty ID");
            return;
        }

        if (unlockedItems.Add(unlockableID))
        {
            Debug.Log($"UnlockableItemsManager: Unlocked item {unlockableID}");

            // Save to Firebase via FirebaseDataManager
            if (FirebaseDataManager.Instance != null)
            {
                FirebaseDataManager.Instance.UnlockItem(unlockableID);
            }

            // Trigger event for UI updates
            OnItemUnlocked?.Invoke(unlockableID);
        }
    }

    /// <summary>
    /// Unlock multiple items at once
    /// </summary>
    public void UnlockItems(string[] unlockableIDs)
    {
        bool anyUnlocked = false;

        foreach (string id in unlockableIDs)
        {
            if (!string.IsNullOrEmpty(id) && unlockedItems.Add(id))
            {
                Debug.Log($"UnlockableItemsManager: Unlocked item {id}");
                anyUnlocked = true;

                // Save each to Firebase
                if (FirebaseDataManager.Instance != null)
                {
                    FirebaseDataManager.Instance.UnlockItem(id);
                }

                OnItemUnlocked?.Invoke(id);
            }
        }

        if (anyUnlocked)
        {
            // Refresh body parts display
            BodyPartsSelector selector = FindObjectOfType<BodyPartsSelector>();
            if (selector != null)
            {
                selector.RefreshAvailableBodyParts();
            }
        }
    }

    /// <summary>
    /// Get all unlocked item IDs
    /// </summary>
    public string[] GetAllUnlockedItems()
    {
        return unlockedItems.ToArray();
    }

    /// <summary>
    /// Get count of unlocked items
    /// </summary>
    public int GetUnlockedItemCount()
    {
        return unlockedItems.Count;
    }

    /// <summary>
    /// Clear all unlocked items (for testing or reset purposes)
    /// WARNING: This will clear from Firebase too!
    /// </summary>
    public void ClearAllUnlockedItems()
    {
        unlockedItems.Clear();

        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            UserProfileData profile = FirebaseDataManager.Instance.GetCurrentProfile();
            if (profile != null)
            {
                profile.unlockedItems.Clear();
                FirebaseDataManager.Instance.ForceSave();
            }
        }

        Debug.Log("UnlockableItemsManager: Cleared all unlocked items");
    }

    // Event for when an item is unlocked (optional, for UI updates)
    public event System.Action<string> OnItemUnlocked;

#if UNITY_EDITOR
    [ContextMenu("Debug: Print All Unlocked Items")]
    private void DebugPrintUnlockedItems()
    {
        Debug.Log($"Total Unlocked Items: {unlockedItems.Count}");
        foreach (string id in unlockedItems)
        {
            Debug.Log($"  - {id}");
        }
    }

    [ContextMenu("Debug: Unlock Test Item")]
    private void DebugUnlockTestItem()
    {
        UnlockItem("unlock_test_001");
    }

    [ContextMenu("Debug: Clear All Unlocked Items")]
    private void DebugClearAllUnlockedItems()
    {
        if (UnityEditor.EditorUtility.DisplayDialog(
            "Clear All Unlocked Items",
            "This will clear all unlocked items from Firebase too! Are you sure?",
            "Yes, Clear",
            "Cancel"))
        {
            ClearAllUnlockedItems();
        }
    }
#endif
}