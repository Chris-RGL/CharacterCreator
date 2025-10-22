// Code written by tutmo (youtube.com/tutmo)
// Modified to support inventory system and Firebase auto-save

using UnityEngine;
using UnityEngine.UI;

public class BodyPartsSelector : MonoBehaviour
{
    // ~~ 1. Handles Body Part Selection Updates

    // Full Character Body
    [SerializeField] private SO_CharacterBody characterBody;
    // Body Part Selections
    [SerializeField] private BodyPartSelection[] bodyPartSelections;

    private void Start()
    {
        // Get All Current Body Parts
        for (int i = 0; i < bodyPartSelections.Length; i++)
        {
            GetCurrentBodyParts(i);
        }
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
            SaveCurrentCharacterToFirebase(); // NEW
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
            SaveCurrentCharacterToFirebase(); // NEW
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

                // Trigger the character visual update
                FindObjectOfType<BodyPartsManager>().UpdateBodyParts();

                SaveCurrentCharacterToFirebase(); // NEW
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
    }

    // ===== NEW FIREBASE INTEGRATION =====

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
}

[System.Serializable]
public class BodyPartSelection
{
    public string bodyPartName;
    public SO_BodyPart[] bodyPartOptions;
    public Text bodyPartNameTextComponent;
    [HideInInspector] public int bodyPartCurrentIndex;
}