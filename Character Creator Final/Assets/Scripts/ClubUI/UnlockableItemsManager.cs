using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages unlocked items and integrates with user save system
/// This can be extended to work with your existing Firebase save system
/// </summary>
public class UnlockableItemsManager : MonoBehaviour
{
    public static UnlockableItemsManager Instance { get; private set; }

    // HashSet for fast lookup of unlocked items
    private HashSet<string> unlockedItems = new HashSet<string>();

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Load unlocked items from save system
        LoadUnlockedItems();
    }

    /// <summary>
    /// Check if an item is unlocked
    /// </summary>
    public bool IsItemUnlocked(string unlockableID)
    {
        if (string.IsNullOrEmpty(unlockableID))
            return true; // Base items (no unlockable ID) are always unlocked

        return unlockedItems.Contains(unlockableID);
    }

    /// <summary>
    /// Unlock an item and save to user data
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
            SaveUnlockedItems();

            // Optionally trigger an event for UI updates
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
                OnItemUnlocked?.Invoke(id);
            }
        }

        if (anyUnlocked)
        {
            SaveUnlockedItems();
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
    /// Load unlocked items from save system
    /// </summary>
    private void LoadUnlockedItems()
    {
        unlockedItems.Clear();

        // METHOD 1: PlayerPrefs (simple, but limited)
        string unlockedItemsJson = PlayerPrefs.GetString("UnlockedItems", "");

        if (!string.IsNullOrEmpty(unlockedItemsJson))
        {
            try
            {
                UnlockedItemsData data = JsonUtility.FromJson<UnlockedItemsData>(unlockedItemsJson);
                if (data != null && data.unlockableIDs != null)
                {
                    foreach (string id in data.unlockableIDs)
                    {
                        unlockedItems.Add(id);
                    }
                    Debug.Log($"UnlockableItemsManager: Loaded {unlockedItems.Count} unlocked items from PlayerPrefs");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"UnlockableItemsManager: Failed to load unlocked items - {e.Message}");
            }
        }

        // METHOD 2: Firebase Integration (if using FirebaseDataManager)
        // Uncomment and modify if you want to integrate with Firebase
        /*
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            string[] firebaseUnlockedItems = FirebaseDataManager.Instance.GetUnlockedItems();
            if (firebaseUnlockedItems != null)
            {
                foreach (string id in firebaseUnlockedItems)
                {
                    unlockedItems.Add(id);
                }
                Debug.Log($"UnlockableItemsManager: Loaded {unlockedItems.Count} unlocked items from Firebase");
            }
        }
        */
    }

    /// <summary>
    /// Save unlocked items to save system
    /// </summary>
    private void SaveUnlockedItems()
    {
        // METHOD 1: PlayerPrefs
        UnlockedItemsData data = new UnlockedItemsData
        {
            unlockableIDs = unlockedItems.ToArray()
        };

        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString("UnlockedItems", json);
        PlayerPrefs.Save();

        Debug.Log($"UnlockableItemsManager: Saved {unlockedItems.Count} unlocked items to PlayerPrefs");

        // METHOD 2: Firebase Integration (if using FirebaseDataManager)
        // Uncomment and modify if you want to integrate with Firebase
        /*
        if (FirebaseDataManager.Instance != null)
        {
            FirebaseDataManager.Instance.UpdateUnlockedItems(unlockedItems.ToArray());
        }
        */
    }

    /// <summary>
    /// Clear all unlocked items (for testing or reset purposes)
    /// </summary>
    public void ClearAllUnlockedItems()
    {
        unlockedItems.Clear();
        PlayerPrefs.DeleteKey("UnlockedItems");
        PlayerPrefs.Save();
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
        ClearAllUnlockedItems();
    }
#endif
}

/// <summary>
/// Data structure for serializing unlocked items
/// </summary>
[System.Serializable]
public class UnlockedItemsData
{
    public string[] unlockableIDs;
}