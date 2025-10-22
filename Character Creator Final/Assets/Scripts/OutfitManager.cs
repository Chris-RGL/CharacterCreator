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
        if (savedData == null || savedData.Count == 0)
        {
            Debug.Log("No saved outfits to load");
            // NEW: Still invoke the event even if there are no outfits
            OnOutfitsLoaded?.Invoke();
            return;
        }

        savedOutfits.Clear();

        foreach (SavedOutfitData data in savedData)
        {
            // Find body parts by their animation IDs
            SO_BodyPart bodyPart = FindBodyPartById(0, data.bodyPartId);
            SO_BodyPart hairPart = FindBodyPartById(1, data.hairPartId);
            SO_BodyPart torsoPart = FindBodyPartById(2, data.torsoPartId);
            SO_BodyPart legsPart = FindBodyPartById(3, data.legsPartId);

            if (bodyPart != null && hairPart != null && torsoPart != null && legsPart != null)
            {
                OutfitData outfit = new OutfitData(data.outfitName, bodyPart, hairPart, torsoPart, legsPart);
                savedOutfits.Add(outfit);
            }
            else
            {
                Debug.LogWarning($"Could not load outfit '{data.outfitName}' - missing body parts");
            }
        }

        // Update counter to avoid name conflicts
        outfitCounter = savedOutfits.Count + 1;

        Debug.Log($"Loaded {savedOutfits.Count} outfits from Firebase");

        // NEW: Notify that outfits have been loaded
        OnOutfitsLoaded?.Invoke();
    }

    /// <summary>
    /// Find a body part ScriptableObject by its animation ID
    /// </summary>
    private SO_BodyPart FindBodyPartById(int partIndex, int animationId)
    {
        BodyPartSelection selection = bodyPartsSelector.GetBodyPartSelection(partIndex);
        if (selection == null) return null;

        foreach (SO_BodyPart part in selection.bodyPartOptions)
        {
            if (part.bodyPartAnimationID == animationId)
            {
                return part;
            }
        }

        Debug.LogWarning($"Could not find body part with ID {animationId} at index {partIndex}");
        return null;
    }
}