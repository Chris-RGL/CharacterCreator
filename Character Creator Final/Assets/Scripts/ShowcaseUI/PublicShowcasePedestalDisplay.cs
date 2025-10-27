using UnityEngine;
using UnityEngine.UI;

public class PublicShowcasePedestalDisplay : MonoBehaviour
{
    [Header("Outfit Display - Layered Images")]
    [SerializeField] private Image bodyImage;
    [SerializeField] private Image hairImage;
    [SerializeField] private Image torsoImage;
    [SerializeField] private Image legsImage;

    [Header("UI Elements")]
    [SerializeField] private Text outfitNameText;
    [SerializeField] private Text outfitDescriptionText;
    [SerializeField] private GameObject emptyStateIndicator;

    [Header("Visual Settings")]
    [SerializeField] private Color filledColor = new Color(1f, 1f, 1f, 1f);

    public void DisplayOutfit(SavedOutfitData outfitData)
    {
        if (outfitData == null)
        {
            ShowEmpty();
            return;
        }

        // Hide empty state
        if (emptyStateIndicator != null)
        {
            emptyStateIndicator.SetActive(false);
        }

        // Set outfit name
        if (outfitNameText != null)
        {
            outfitNameText.text = outfitData.outfitName;
        }

        // Find and display body parts
        SO_BodyPart bodyPart = FindBodyPartById(0, outfitData.bodyPartId);
        SO_BodyPart hairPart = FindBodyPartById(1, outfitData.hairPartId);
        SO_BodyPart torsoPart = FindBodyPartById(2, outfitData.torsoPartId);
        SO_BodyPart legsPart = FindBodyPartById(3, outfitData.legsPartId);

        // Set layered sprite images
        SetSpriteDisplay(bodyImage, bodyPart);
        SetSpriteDisplay(hairImage, hairPart);
        SetSpriteDisplay(torsoImage, torsoPart);
        SetSpriteDisplay(legsImage, legsPart);

        // Set combined description
        if (outfitDescriptionText != null)
        {
            outfitDescriptionText.text = GetCombinedDescription(bodyPart, hairPart, torsoPart, legsPart);
        }
    }

    public void ShowEmpty()
    {
        // Show empty state
        if (emptyStateIndicator != null)
        {
            emptyStateIndicator.SetActive(true);
        }

        // Clear text
        if (outfitNameText != null)
        {
            outfitNameText.text = "Empty";
        }

        if (outfitDescriptionText != null)
        {
            outfitDescriptionText.text = "";
        }

        // Hide all images
        if (bodyImage != null) bodyImage.enabled = false;
        if (hairImage != null) hairImage.enabled = false;
        if (torsoImage != null) torsoImage.enabled = false;
        if (legsImage != null) legsImage.enabled = false;
    }

    private void SetSpriteDisplay(Image targetImage, SO_BodyPart bodyPart)
    {
        if (targetImage == null) return;

        if (bodyPart != null)
        {
            Sprite sprite = bodyPart.GetInventorySprite();
            if (sprite != null)
            {
                targetImage.sprite = sprite;
                targetImage.enabled = true;
                targetImage.color = filledColor;
            }
            else
            {
                targetImage.enabled = false;
            }
        }
        else
        {
            targetImage.enabled = false;
        }
    }

    private SO_BodyPart FindBodyPartById(int partIndex, int animationId)
    {
        BodyPartsSelector selector = FindObjectOfType<BodyPartsSelector>();
        if (selector == null)
        {
            Debug.LogWarning("BodyPartsSelector not found in scene");
            return null;
        }

        BodyPartSelection selection = selector.GetBodyPartSelection(partIndex);
        if (selection == null || selection.bodyPartOptions == null)
        {
            return null;
        }

        foreach (SO_BodyPart part in selection.bodyPartOptions)
        {
            if (part != null && part.bodyPartAnimationID == animationId)
            {
                return part;
            }
        }

        return null;
    }

    private string GetCombinedDescription(SO_BodyPart body, SO_BodyPart hair, SO_BodyPart torso, SO_BodyPart legs)
    {
        string description = "";

        if (body != null && !string.IsNullOrEmpty(body.bodyPartDescription))
            description = body.bodyPartDescription + " ";

        if (hair != null && !string.IsNullOrEmpty(hair.bodyPartDescription))
            description += hair.bodyPartDescription + " ";

        if (torso != null && !string.IsNullOrEmpty(torso.bodyPartDescription))
            description += torso.bodyPartDescription + " ";

        if (legs != null && !string.IsNullOrEmpty(legs.bodyPartDescription))
            description += legs.bodyPartDescription;

        return description.Trim();
    }
}