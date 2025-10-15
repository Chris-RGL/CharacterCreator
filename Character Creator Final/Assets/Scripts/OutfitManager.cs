using System.Collections.Generic;
using UnityEngine;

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
}