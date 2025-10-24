// Code written by tutmo (youtube.com/tutmo)
// Modified to support inventory system, Firebase auto-save, and unlockable items filtering
// FIXED: Resolved WebGL crash caused by premature BodyPartsManager calls during scene load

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

        // Get All Current Body Parts
        for (int i = 0; i < bodyPartSelections.Length; i++)
        {
            GetCurrentBodyParts(i);
        }

        isInitialized = true;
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
                Debug.LogError($"BodyPartsSelector: Error updating body parts: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("BodyPartsSelector: Cannot update body parts - BodyPartsManager is null");
        }
    }

    /// <summary>
    /// Check if an item is unlocked
    /// </summary>
    private bool IsItemUnlocked(string unlockableID)
    {
        // Base items (no unlock ID) are always available
        if (string.IsNullOrEmpty(unlockableID))
            return true;

        // Check with FirebaseDataManager
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            UserProfileData profile = FirebaseDataManager.Instance.GetCurrentProfile();
            if (profile != null && profile.unlockedItems != null)
            {
                return profile.unlockedItems.Contains(unlockableID);
            }
        }

        // Fallback to UnlockableItemsManager
        if (UnlockableItemsManager.Instance != null)
        {
            return UnlockableItemsManager.Instance.IsItemUnlocked(unlockableID);
        }

        // If we can't check, assume locked
        return false;
    }

    public void NextBodyPart(int partIndex)
    {
        if (ValidateIndexValue(partIndex))
        {
            if (bodyPartSelections[partIndex].bodyPartCurrentIndex < bodyPartSelections[partIndex].bodyPartOptions.Length - 1)
            {
                bodyPartSelections[partIndex].bodyPartCurrentIndex++;
            }
            else
            {
                bodyPartSelections[partIndex].bodyPartCurrentIndex = 0;
            }

            UpdateCurrentPart(partIndex);
            SaveCurrentCharacterToFirebase();
        }
    }

    public void PreviousBody(int partIndex)
    {
        if (ValidateIndexValue(partIndex))
        {
            if (bodyPartSelections[partIndex].bodyPartCurrentIndex > 0)
            {
                bodyPartSelections[partIndex].bodyPartCurrentIndex--;
            }
            else
            {
                bodyPartSelections[partIndex].bodyPartCurrentIndex = bodyPartSelections[partIndex].bodyPartOptions.Length - 1;
            }

            UpdateCurrentPart(partIndex);
            SaveCurrentCharacterToFirebase();
        }
    }

    public void SelectBodyPart(int partIndex, int optionIndex)
    {
        if (ValidateIndexValue(partIndex))
        {
            if (optionIndex >= 0 && optionIndex < bodyPartSelections[partIndex].bodyPartOptions.Length)
            {
                bodyPartSelections[partIndex].bodyPartCurrentIndex = optionIndex;
                UpdateCurrentPart(partIndex);

                // Trigger the character visual update - SAFE NULL CHECK
                SafeUpdateBodyParts();

                SaveCurrentCharacterToFirebase();
            }
            else
            {
                Debug.LogError($"Option index {optionIndex} out of range for body part {partIndex}");
            }
        }
    }

    public BodyPartSelection GetBodyPartSelection(int partIndex)
    {
        if (ValidateIndexValue(partIndex) && partIndex < bodyPartSelections.Length)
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

    private void GetCurrentBodyParts(int partIndex)
    {
        // Get Current Body Part Name (only if text component exists)
        if (bodyPartSelections[partIndex].bodyPartNameTextComponent != null)
        {
            bodyPartSelections[partIndex].bodyPartNameTextComponent.text = characterBody.characterBodyParts[partIndex].bodyPart.bodyPartName;
        }
        // Get Current Body Part Animation ID
        bodyPartSelections[partIndex].bodyPartCurrentIndex = characterBody.characterBodyParts[partIndex].bodyPart.bodyPartAnimationID;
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
}

[System.Serializable]
public class BodyPartSelection
{
    public string bodyPartName;
    public SO_BodyPart[] bodyPartOptions;
    public Text bodyPartNameTextComponent;
    [HideInInspector] public int bodyPartCurrentIndex;
}