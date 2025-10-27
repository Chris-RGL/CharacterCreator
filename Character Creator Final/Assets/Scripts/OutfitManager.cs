using System.Collections.Generic;
using UnityEngine;
using System;

public class OutfitManager : MonoBehaviour
{
    public static OutfitManager Instance;

    [Header("References")]
    [SerializeField] private SO_CharacterBody characterBody;
    [SerializeField] private BodyPartsSelector bodyPartsSelector;
    [SerializeField] private BodyPartsManager bodyPartsManager;

    [Header("Outfit Settings")]
    [SerializeField] private int maxOutfits = 5;

    private List<OutfitData> savedOutfits = new List<OutfitData>();
    private int outfitCounter = 1;

    // NEW: Event to notify when outfits are loaded
    public event Action OnOutfitsLoaded;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SaveCurrentOutfit()
    {
        if (savedOutfits.Count >= maxOutfits)
        {
            if (LogManager.Instance != null)
            {
                LogManager.Instance.ShowWarningText($"Maximum outfits reached ({maxOutfits})");
            }
            return;
        }

        // Get current body parts from characterBody
        SO_BodyPart currentBody = characterBody.characterBodyParts[0].bodyPart;
        SO_BodyPart currentHair = characterBody.characterBodyParts[1].bodyPart;
        SO_BodyPart currentTorso = characterBody.characterBodyParts[2].bodyPart;
        SO_BodyPart currentLegs = characterBody.characterBodyParts[3].bodyPart;

        // Create new outfit with default name
        string defaultName = "Outfit " + outfitCounter;
        OutfitData newOutfit = new OutfitData(defaultName, currentBody, currentHair, currentTorso, currentLegs);

        savedOutfits.Add(newOutfit);
        outfitCounter++;

        if (LogManager.Instance != null)
        {
            LogManager.Instance.ShowWarningText($"Saved {defaultName}");
        }

        Debug.Log($"Outfit saved: {defaultName}");

        // Save to Firebase
        SyncToFirebase();

        // NEW: Notify that outfits have changed
        OnOutfitsLoaded?.Invoke();
    }

    public void LoadOutfit(int index)
    {
        if (index < 0 || index >= savedOutfits.Count)
        {
            Debug.LogError($"Invalid outfit index: {index}");
            return;
        }

        OutfitData outfit = savedOutfits[index];

        if (!outfit.IsValid())
        {
            Debug.LogError("Outfit data is invalid");
            return;
        }

        // Apply each body part
        ApplyBodyPart(0, outfit.bodyPart); // Body
        ApplyBodyPart(1, outfit.hairPart);  // Hair
        ApplyBodyPart(2, outfit.torsoPart); // Torso
        ApplyBodyPart(3, outfit.legsPart);  // Legs

        // Update the visual representation
        if (bodyPartsManager != null)
        {
            bodyPartsManager.UpdateBodyParts();
        }

        if (LogManager.Instance != null)
        {
            LogManager.Instance.ShowWarningText($"Loaded {outfit.outfitName}");
        }

        Debug.Log($"Outfit loaded: {outfit.outfitName}");
    }

    private void ApplyBodyPart(int partIndex, SO_BodyPart targetPart)
    {
        BodyPartSelection selection = bodyPartsSelector.GetBodyPartSelection(partIndex);

        if (selection == null)
        {
            Debug.LogError($"Could not find BodyPartSelection at index {partIndex}");
            return;
        }

        // Find the index of the target part in the options
        for (int i = 0; i < selection.bodyPartOptions.Length; i++)
        {
            if (selection.bodyPartOptions[i] == targetPart)
            {
                bodyPartsSelector.SelectBodyPart(partIndex, i);
                return;
            }
        }

        Debug.LogWarning($"Could not find matching body part for {targetPart.bodyPartName} at index {partIndex}");
    }

    public void RenameOutfit(int index, string newName)
    {
        if (index < 0 || index >= savedOutfits.Count)
        {
            Debug.LogError($"Invalid outfit index: {index}");
            return;
        }

        if (string.IsNullOrEmpty(newName))
        {
            newName = "Outfit " + (index + 1);
        }

        savedOutfits[index].outfitName = newName;
        Debug.Log($"Outfit renamed to: {newName}");

        // Save to Firebase
        SyncToFirebase();
    }

    public void DeleteOutfit(int index)
    {
        if (index < 0 || index >= savedOutfits.Count)
        {
            Debug.LogError($"Invalid outfit index: {index}");
            return;
        }

        string outfitName = savedOutfits[index].outfitName;
        savedOutfits.RemoveAt(index);

        if (LogManager.Instance != null)
        {
            LogManager.Instance.ShowWarningText($"Deleted {outfitName}");
        }

        Debug.Log($"Outfit deleted: {outfitName}");

        // Save to Firebase
        SyncToFirebase();

        // NEW: Notify that outfits have changed
        OnOutfitsLoaded?.Invoke();
    }

    public List<OutfitData> GetAllOutfits()
    {
        return savedOutfits;
    }

    public int GetOutfitCount()
    {
        return savedOutfits.Count;
    }

    public int GetMaxOutfits()
    {
        return maxOutfits;
    }

    // ===== FIREBASE INTEGRATION =====

    /// <summary>
    /// Convert OutfitData list to SavedOutfitData for Firebase
    /// </summary>
    private List<SavedOutfitData> ConvertToSavedOutfitData()
    {
        List<SavedOutfitData> result = new List<SavedOutfitData>();

        foreach (OutfitData outfit in savedOutfits)
        {
            SavedOutfitData savedData = new SavedOutfitData(
                outfit.outfitName,
                outfit.bodyPart.bodyPartAnimationID,
                outfit.hairPart.bodyPartAnimationID,
                outfit.torsoPart.bodyPartAnimationID,
                outfit.legsPart.bodyPartAnimationID
            );
            result.Add(savedData);
        }

        return result;
    }

    /// <summary>
    /// Sync current outfits to Firebase
    /// </summary>
    private void SyncToFirebase()
    {
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            List<SavedOutfitData> savedData = ConvertToSavedOutfitData();
            FirebaseDataManager.Instance.UpdateSavedOutfits(savedData);
        }
    }

    /// <summary>
    /// Load outfits from Firebase data (called by FirebaseDataManager)
    /// </summary>
    public void LoadFromProfileData(List<SavedOutfitData> savedData)
    {
        // Validate dependencies FIRST
        if (bodyPartsSelector == null)
        {
            Debug.LogError("LoadFromProfileData: bodyPartsSelector is NULL! Cannot load outfits. Make sure it's assigned in the Inspector.");
            OnOutfitsLoaded?.Invoke();
            return;
        }

        if (characterBody == null)
        {
            Debug.LogError("LoadFromProfileData: characterBody is NULL! Cannot load outfits. Make sure it's assigned in the Inspector.");
            OnOutfitsLoaded?.Invoke();
            return;
        }

        // Clear existing outfits first
        savedOutfits.Clear();

        if (savedData == null)
        {
            Debug.LogWarning("LoadFromProfileData: savedData is NULL");
            outfitCounter = 1;
            OnOutfitsLoaded?.Invoke();
            return;
        }

        if (savedData.Count == 0)
        {
            Debug.Log("LoadFromProfileData: savedData list is empty (Count = 0)");
            outfitCounter = 1;
            OnOutfitsLoaded?.Invoke();
            return;
        }

        Debug.Log($"LoadFromProfileData: Attempting to load {savedData.Count} outfits from Firebase");
        Debug.Log($"✓ bodyPartsSelector exists: {bodyPartsSelector != null}");
        Debug.Log($"✓ characterBody exists: {characterBody != null}");

        int successCount = 0;
        foreach (SavedOutfitData data in savedData)
        {
            Debug.Log($"Loading outfit '{data.outfitName}' with IDs: Body={data.bodyPartId}, Hair={data.hairPartId}, Torso={data.torsoPartId}, Legs={data.legsPartId}");

            // Find body parts by their animation IDs
            SO_BodyPart bodyPart = FindBodyPartById(0, data.bodyPartId);
            SO_BodyPart hairPart = FindBodyPartById(1, data.hairPartId);
            SO_BodyPart torsoPart = FindBodyPartById(2, data.torsoPartId);
            SO_BodyPart legsPart = FindBodyPartById(3, data.legsPartId);

            if (bodyPart != null && hairPart != null && torsoPart != null && legsPart != null)
            {
                OutfitData outfit = new OutfitData(data.outfitName, bodyPart, hairPart, torsoPart, legsPart);
                savedOutfits.Add(outfit);
                successCount++;
                Debug.Log($"✓ Successfully loaded outfit '{data.outfitName}'");
            }
            else
            {
                Debug.LogWarning($"✗ Could not load outfit '{data.outfitName}' - Missing body parts: Body={bodyPart != null}, Hair={hairPart != null}, Torso={torsoPart != null}, Legs={legsPart != null}");
            }
        }

        // Update counter to avoid name conflicts
        outfitCounter = savedOutfits.Count + 1;

        Debug.Log($"Loaded {successCount} of {savedData.Count} outfits from Firebase successfully");

        // NEW: Notify that outfits have been loaded
        OnOutfitsLoaded?.Invoke();
    }

    /// <summary>
    /// Find a body part ScriptableObject by its animation ID
    /// </summary>
    private SO_BodyPart FindBodyPartById(int partIndex, int animationId)
    {
        // Check if bodyPartsSelector exists
        if (bodyPartsSelector == null)
        {
            Debug.LogError($"FindBodyPartById: bodyPartsSelector is NULL! Cannot find body part at index {partIndex}");
            return null;
        }

        BodyPartSelection selection = bodyPartsSelector.GetBodyPartSelection(partIndex);

        if (selection == null)
        {
            Debug.LogError($"FindBodyPartById: BodyPartSelection is NULL for index {partIndex}");
            return null;
        }

        if (selection.bodyPartOptions == null)
        {
            Debug.LogError($"FindBodyPartById: bodyPartOptions array is NULL for index {partIndex}");
            return null;
        }

        if (selection.bodyPartOptions.Length == 0)
        {
            Debug.LogError($"FindBodyPartById: bodyPartOptions array is EMPTY for index {partIndex}");
            return null;
        }

        Debug.Log($"FindBodyPartById: Searching for animation ID {animationId} at part index {partIndex} among {selection.bodyPartOptions.Length} options");

        foreach (SO_BodyPart part in selection.bodyPartOptions)
        {
            if (part == null)
            {
                Debug.LogWarning($"FindBodyPartById: Found NULL body part in options at index {partIndex}");
                continue;
            }

            Debug.Log($"  Checking: {part.bodyPartName} (ID: {part.bodyPartAnimationID})");

            if (part.bodyPartAnimationID == animationId)
            {
                Debug.Log($"  ✓ MATCH FOUND: {part.bodyPartName} with ID {animationId}");
                return part;
            }
        }

        Debug.LogWarning($"Could not find body part with animation ID {animationId} at part index {partIndex}. Available IDs:");
        foreach (SO_BodyPart part in selection.bodyPartOptions)
        {
            if (part != null)
            {
                Debug.LogWarning($"  - {part.bodyPartName}: ID {part.bodyPartAnimationID}");
            }
        }

        return null;
    }
}