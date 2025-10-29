// Code written by tutmo (youtube.com/tutmo)
// Modified to support inventory system, Firebase auto-save, and unlockable items filtering
// FIXED: Resolved animation ID vs array index bug that caused wrong clothing on load
// ✨ FIXED: Added loading flag check to prevent autosave during Firebase data loading

using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class BodyPartsSelector : MonoBehaviour
{
    // ~~ 1. Handles Body Part Selection Updates with Unlock Filtering

    // Full Character Body
    [SerializeField] private SO_CharacterBody characterBody;
    // Body Part Selections
    [SerializeField] private BodyPartSelection[] bodyPartSelections;

    // Store ORIGINAL unfiltered options (for admin validation)
    private Dictionary<int, SO_BodyPart[]> originalBodyPartOptions = new Dictionary<int, SO_BodyPart[]>();

    // Cached filtered options for each body part category
    private Dictionary<int, SO_BodyPart[]> filteredBodyPartOptions = new Dictionary<int, SO_BodyPart[]>();

    // Cache the BodyPartsManager reference
    private BodyPartsManager bodyPartsManager;

    // NEW: Track initialization state
    private bool isInitialized = false;
    private bool isFilteringInProgress = false;

    private void Awake()
    {
        // Store original options before filtering
        for (int i = 0; i < bodyPartSelections.Length; i++)
        {
            if (bodyPartSelections[i] != null && bodyPartSelections[i].bodyPartOptions != null)
            {
                originalBodyPartOptions[i] = (SO_BodyPart[])bodyPartSelections[i].bodyPartOptions.Clone();
            }
        }
    }

    private void Start()
    {
        // IMPORTANT: Cache BodyPartsManager AFTER scene is fully loaded
        bodyPartsManager = FindObjectOfType<BodyPartsManager>();

        if (bodyPartsManager == null)
        {
            Debug.LogError("BodyPartsSelector: BodyPartsManager not found in scene! Body part visuals will not update.");
        }

        // Filter body part options based on unlock status
        FilterBodyPartsByUnlockStatus();

        // 🔧 CRITICAL FIX: Don't call GetCurrentBodyParts here!
        // Firebase will apply the correct data shortly after Start()
        // Calling GetCurrentBodyParts now would read stale data from SO_CharacterBody
        // and overwrite the correct Firebase data

        // Instead, just initialize the text displays if they exist
        for (int i = 0; i < bodyPartSelections.Length; i++)
        {
            if (bodyPartSelections[i].bodyPartNameTextComponent != null)
            {
                // Show the name from whatever is currently set (will be updated by Firebase soon)
                bodyPartSelections[i].bodyPartNameTextComponent.text =
                    characterBody.characterBodyParts[i].bodyPart.bodyPartName;
            }
        }

        isInitialized = true;

        Debug.Log("BodyPartsSelector: Initialized. Waiting for Firebase data to be applied.");
    }

    /// <summary>
    /// Filter body parts to only show unlocked items
    /// Called on Start and when items are unlocked
    /// </summary>
    public void FilterBodyPartsByUnlockStatus()
    {
        // Prevent recursive filtering calls
        if (isFilteringInProgress)
        {
            Debug.LogWarning("BodyPartsSelector: Filtering already in progress, skipping duplicate call");
            return;
        }

        isFilteringInProgress = true;

        try
        {
            filteredBodyPartOptions.Clear();

            for (int partIndex = 0; partIndex < bodyPartSelections.Length; partIndex++)
            {
                if (bodyPartSelections[partIndex] == null || bodyPartSelections[partIndex].bodyPartOptions == null)
                    continue;

                List<SO_BodyPart> availableParts = new List<SO_BodyPart>();

                // Use ORIGINAL options, not filtered ones
                SO_BodyPart[] optionsToCheck = originalBodyPartOptions.ContainsKey(partIndex)
                    ? originalBodyPartOptions[partIndex]
                    : bodyPartSelections[partIndex].bodyPartOptions;

                foreach (SO_BodyPart bodyPart in optionsToCheck)
                {
                    if (bodyPart == null)
                        continue;

                    // Include if:
                    // 1. Not unlockable (base item), OR
                    // 2. User has unlocked it
                    if (!bodyPart.isUnlockable || IsItemUnlocked(bodyPart.unlockableID))
                    {
                        availableParts.Add(bodyPart);
                    }
                }

                // Cache filtered options
                filteredBodyPartOptions[partIndex] = availableParts.ToArray();

                // Replace the body part selection's options with filtered list
                bodyPartSelections[partIndex].bodyPartOptions = filteredBodyPartOptions[partIndex];

                Debug.Log($"BodyPartsSelector: Category {partIndex} - {availableParts.Count} available parts (filtered)");
            }

            // Validate current selections are still available
            // CRITICAL FIX: Only call this if we're initialized and have bodyPartsManager
            if (isInitialized)
            {
                ValidateCurrentSelections();
            }
        }
        finally
        {
            isFilteringInProgress = false;
        }
    }

    /// <summary>
    /// Check if current selections are still valid after filtering
    /// If not, reset to first available option
    /// </summary>
    private void ValidateCurrentSelections()
    {
        for (int partIndex = 0; partIndex < bodyPartSelections.Length; partIndex++)
        {
            if (bodyPartSelections[partIndex].bodyPartOptions.Length == 0)
            {
                Debug.LogWarning($"BodyPartsSelector: No available body parts in category {partIndex}!");
                continue;
            }

            // Check if current body part is still in the filtered list
            SO_BodyPart currentPart = characterBody.characterBodyParts[partIndex].bodyPart;
            bool currentPartAvailable = false;

            foreach (SO_BodyPart part in bodyPartSelections[partIndex].bodyPartOptions)
            {
                if (part.bodyPartAnimationID == currentPart.bodyPartAnimationID)
                {
                    currentPartAvailable = true;
                    break;
                }
            }

            // If current part is locked, switch to first available part
            if (!currentPartAvailable)
            {
                Debug.Log($"BodyPartsSelector: Current part locked in category {partIndex}, switching to first available");
                bodyPartSelections[partIndex].bodyPartCurrentIndex = 0;

                // CRITICAL FIX: Don't call UpdateCurrentPart here during filtering
                // Just update the character body part directly
                characterBody.characterBodyParts[partIndex].bodyPart = bodyPartSelections[partIndex].bodyPartOptions[0];

                // Update the text if it exists
                if (bodyPartSelections[partIndex].bodyPartNameTextComponent != null)
                {
                    bodyPartSelections[partIndex].bodyPartNameTextComponent.text =
                        bodyPartSelections[partIndex].bodyPartOptions[0].bodyPartName;
                }
            }
        }

        // Update visuals ONCE after all validations - SAFE NULL CHECK
        SafeUpdateBodyParts();
    }

    /// <summary>
    /// Safely update body parts with proper null checking
    /// </summary>
    private void SafeUpdateBodyParts()
    {
        if (bodyPartsManager != null)
        {
            try
            {
                bodyPartsManager.UpdateBodyParts();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"BodyPartsSelector: Error updating body parts - {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("BodyPartsSelector: Cannot update body parts - BodyPartsManager is null");
        }
    }

    private bool IsItemUnlocked(string unlockableID)
    {
        // Base items (empty unlockableID) are always available
        if (string.IsNullOrEmpty(unlockableID))
            return true;

        // Check UnlockableItemsManager first (client-side cache)
        if (UnlockableItemsManager.Instance != null && UnlockableItemsManager.Instance.IsItemUnlocked(unlockableID))
            return true;

        // Fallback to FirebaseDataManager (server-side source of truth)
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsItemUnlocked(unlockableID))
            return true;

        return false;
    }

    // ===== BODY PART SELECTION METHODS =====

    public void NextBodyPart(int bodyPartIndex)
    {
        if (!ValidateIndexValue(bodyPartIndex))
            return;

        bodyPartSelections[bodyPartIndex].bodyPartCurrentIndex++;

        // Wrap around
        if (bodyPartSelections[bodyPartIndex].bodyPartCurrentIndex >= bodyPartSelections[bodyPartIndex].bodyPartOptions.Length)
        {
            bodyPartSelections[bodyPartIndex].bodyPartCurrentIndex = 0;
        }

        UpdateCurrentPart(bodyPartIndex);

        // ✨ FIXED: Only autosave if NOT loading data
        if (FirebaseDataManager.Instance != null && !FirebaseDataManager.Instance.IsLoadingData())
        {
            SaveCurrentCharacterToFirebase();
        }
    }

    public void PreviousBodyPart(int bodyPartIndex)
    {
        if (!ValidateIndexValue(bodyPartIndex))
            return;

        bodyPartSelections[bodyPartIndex].bodyPartCurrentIndex--;

        // Wrap around
        if (bodyPartSelections[bodyPartIndex].bodyPartCurrentIndex < 0)
        {
            bodyPartSelections[bodyPartIndex].bodyPartCurrentIndex = bodyPartSelections[bodyPartIndex].bodyPartOptions.Length - 1;
        }

        UpdateCurrentPart(bodyPartIndex);

        // ✨ FIXED: Only autosave if NOT loading data
        if (FirebaseDataManager.Instance != null && !FirebaseDataManager.Instance.IsLoadingData())
        {
            SaveCurrentCharacterToFirebase();
        }
    }

    /// <summary>
    /// Select a specific body part by option index
    /// Called by OutfitManager and FirebaseDataManager when loading outfits
    /// </summary>
    public void SelectBodyPart(int bodyPartIndex, int optionIndex)
    {
        if (!ValidateIndexValue(bodyPartIndex))
            return;

        if (optionIndex < 0 || optionIndex >= bodyPartSelections[bodyPartIndex].bodyPartOptions.Length)
        {
            Debug.LogError($"Invalid option index {optionIndex} for body part {bodyPartIndex}");
            return;
        }

        bodyPartSelections[bodyPartIndex].bodyPartCurrentIndex = optionIndex;
        UpdateCurrentPart(bodyPartIndex);

        // ✨ FIXED: Only autosave if NOT loading data from Firebase
        if (FirebaseDataManager.Instance != null && !FirebaseDataManager.Instance.IsLoadingData())
        {
            SaveCurrentCharacterToFirebase();
        }
        else
        {
            Debug.Log("BodyPartsSelector: Skipping autosave - currently loading character data from Firebase");
        }
    }

    // ===== GETTERS =====

    public BodyPartSelection GetBodyPartSelection(int partIndex)
    {
        if (partIndex >= 0 && partIndex < bodyPartSelections.Length)
        {
            return bodyPartSelections[partIndex];
        }
        return null;
    }

    public BodyPartSelection[] GetAllBodyPartSelections()
    {
        return bodyPartSelections;
    }

    /// <summary>
    /// Get ALL body part selections with UNFILTERED options (including locked items)
    /// Used by ClubDetailPanel to show all items regardless of unlock status
    /// Returns a copy of the original selections with unfiltered body part options
    /// </summary>
    public BodyPartSelection[] GetAllBodyPartSelectionsUnfiltered()
    {
        BodyPartSelection[] unfilteredSelections = new BodyPartSelection[bodyPartSelections.Length];

        for (int i = 0; i < bodyPartSelections.Length; i++)
        {
            unfilteredSelections[i] = new BodyPartSelection
            {
                bodyPartName = bodyPartSelections[i].bodyPartName,
                bodyPartNameTextComponent = bodyPartSelections[i].bodyPartNameTextComponent,
                bodyPartCurrentIndex = bodyPartSelections[i].bodyPartCurrentIndex,
                // Use ORIGINAL unfiltered options
                bodyPartOptions = originalBodyPartOptions.ContainsKey(i)
                    ? originalBodyPartOptions[i]
                    : bodyPartSelections[i].bodyPartOptions
            };
        }

        return unfilteredSelections;
    }

    /// <summary>
    /// Get ALL body parts (including locked ones) for a specific category
    /// Used by admin panel to validate item IDs
    /// </summary>
    public SO_BodyPart[] GetAllBodyPartsInCategory(int partIndex)
    {
        if (partIndex < 0 || partIndex >= bodyPartSelections.Length)
            return new SO_BodyPart[0];

        // Return the ORIGINAL unfiltered list
        return originalBodyPartOptions.ContainsKey(partIndex)
            ? originalBodyPartOptions[partIndex]
            : bodyPartSelections[partIndex].bodyPartOptions;
    }

    /// <summary>
    /// Get ALL body parts across ALL categories (including locked ones)
    /// Used by admin panel to validate item IDs
    /// </summary>
    public SO_BodyPart[] GetAllBodyPartsAcrossAllCategories()
    {
        List<SO_BodyPart> allParts = new List<SO_BodyPart>();

        foreach (var kvp in originalBodyPartOptions)
        {
            allParts.AddRange(kvp.Value);
        }

        return allParts.ToArray();
    }

    /// <summary>
    /// Find a body part by animation ID in a specific category (UNFILTERED - includes locked items)
    /// Used by showcase viewing to display other users' items regardless of viewer's unlock status
    /// </summary>
    /// <param name="partIndex">Body part category (0=body, 1=hair, 2=torso, 3=legs)</param>
    /// <param name="animationId">The bodyPartAnimationID to search for</param>
    /// <returns>The body part if found, null otherwise</returns>
    public SO_BodyPart FindBodyPartByIdUnfiltered(int partIndex, int animationId)
    {
        if (partIndex < 0 || partIndex >= bodyPartSelections.Length)
            return null;

        // Search in ORIGINAL unfiltered list
        SO_BodyPart[] unfilteredOptions = originalBodyPartOptions.ContainsKey(partIndex)
            ? originalBodyPartOptions[partIndex]
            : bodyPartSelections[partIndex].bodyPartOptions;

        foreach (SO_BodyPart part in unfilteredOptions)
        {
            if (part != null && part.bodyPartAnimationID == animationId)
            {
                return part;
            }
        }

        return null;
    }

    private bool ValidateIndexValue(int partIndex)
    {
        if (partIndex > bodyPartSelections.Length || partIndex < 0)
        {
            Debug.Log("Index value does not match any body parts!");
            return false;
        }
        else
        {
            return true;
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // 🔧 CRITICAL BUG FIX: Animation ID vs Array Index
    // ═══════════════════════════════════════════════════════════════════
    // BEFORE (BUG): Set bodyPartCurrentIndex = animationID (could be any number)
    // AFTER (FIX): Find the correct array index for the body part
    // ═══════════════════════════════════════════════════════════════════
    private void GetCurrentBodyParts(int partIndex)
    {
        // Get Current Body Part Name (only if text component exists)
        if (bodyPartSelections[partIndex].bodyPartNameTextComponent != null)
        {
            bodyPartSelections[partIndex].bodyPartNameTextComponent.text = characterBody.characterBodyParts[partIndex].bodyPart.bodyPartName;
        }

        // 🐛 BUG WAS HERE - THIS LINE WAS WRONG:
        // bodyPartSelections[partIndex].bodyPartCurrentIndex = characterBody.characterBodyParts[partIndex].bodyPart.bodyPartAnimationID;

        // ✅ FIXED: Find the array index that contains this body part
        SO_BodyPart currentPart = characterBody.characterBodyParts[partIndex].bodyPart;
        int foundIndex = -1;

        for (int i = 0; i < bodyPartSelections[partIndex].bodyPartOptions.Length; i++)
        {
            if (bodyPartSelections[partIndex].bodyPartOptions[i].bodyPartAnimationID == currentPart.bodyPartAnimationID)
            {
                foundIndex = i;
                break;
            }
        }

        if (foundIndex >= 0)
        {
            bodyPartSelections[partIndex].bodyPartCurrentIndex = foundIndex;
            Debug.Log($"GetCurrentBodyParts: Part {partIndex} - Found at array index {foundIndex} (animation ID: {currentPart.bodyPartAnimationID})");
        }
        else
        {
            // If not found in filtered list, default to first option
            Debug.LogWarning($"GetCurrentBodyParts: Part {partIndex} - Animation ID {currentPart.bodyPartAnimationID} not found in filtered options. Defaulting to index 0.");
            bodyPartSelections[partIndex].bodyPartCurrentIndex = 0;

            // Also update the character body to match the default
            if (bodyPartSelections[partIndex].bodyPartOptions.Length > 0)
            {
                characterBody.characterBodyParts[partIndex].bodyPart = bodyPartSelections[partIndex].bodyPartOptions[0];
            }
        }
    }

    private void UpdateCurrentPart(int partIndex)
    {
        // Update Selection Name Text (only if text component exists)
        if (bodyPartSelections[partIndex].bodyPartNameTextComponent != null)
        {
            bodyPartSelections[partIndex].bodyPartNameTextComponent.text = bodyPartSelections[partIndex].bodyPartOptions[bodyPartSelections[partIndex].bodyPartCurrentIndex].bodyPartName;
        }
        // Update Character Body Part
        characterBody.characterBodyParts[partIndex].bodyPart = bodyPartSelections[partIndex].bodyPartOptions[bodyPartSelections[partIndex].bodyPartCurrentIndex];

        // Update visuals - SAFE NULL CHECK
        SafeUpdateBodyParts();
    }

    // ===== FIREBASE INTEGRATION =====

    private void SaveCurrentCharacterToFirebase()
    {
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            // Get current animation IDs
            int bodyId = characterBody.characterBodyParts[0].bodyPart.bodyPartAnimationID;
            int hairId = characterBody.characterBodyParts[1].bodyPart.bodyPartAnimationID;
            int torsoId = characterBody.characterBodyParts[2].bodyPart.bodyPartAnimationID;
            int legsId = characterBody.characterBodyParts[3].bodyPart.bodyPartAnimationID;

            FirebaseDataManager.Instance.UpdateCurrentCharacter(bodyId, hairId, torsoId, legsId);
        }
    }

    /// <summary>
    /// Refresh available body parts when items are unlocked
    /// Call this after unlocking new items
    /// </summary>
    public void RefreshAvailableBodyParts()
    {
        Debug.Log("BodyPartsSelector: Refreshing available body parts...");

        // Only refresh if we're fully initialized
        if (isInitialized)
        {
            FilterBodyPartsByUnlockStatus();
        }
        else
        {
            Debug.LogWarning("BodyPartsSelector: Cannot refresh - not yet initialized");
        }
    }

    /// <summary>
    /// Sync UI indices with current body parts from SO_CharacterBody
    /// Called by FirebaseDataManager AFTER applying loaded data
    /// </summary>
    public void SyncUIWithCharacterBody()
    {
        Debug.Log("BodyPartsSelector: Syncing UI with SO_CharacterBody...");

        for (int i = 0; i < bodyPartSelections.Length; i++)
        {
            GetCurrentBodyParts(i);
        }

        Debug.Log("BodyPartsSelector: UI sync complete");
    }
}

[System.Serializable]
public class BodyPartSelection
{
    public string bodyPartName;
    public SO_BodyPart[] bodyPartOptions;
    public Text bodyPartNameTextComponent;
    [HideInInspector] public int bodyPartCurrentIndex;
}