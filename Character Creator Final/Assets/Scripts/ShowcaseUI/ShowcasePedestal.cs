using UnityEngine;
using UnityEngine.UI;
using System;

public class ShowcasePedestal : MonoBehaviour
{
    [Header("Outfit Display - Layered Images")]
    [SerializeField] private Image bodyImage;
    [SerializeField] private Image hairImage;
    [SerializeField] private Image torsoImage;
    [SerializeField] private Image legsImage;

    [Header("UI Elements")]
    [SerializeField] private Text outfitNameText;
    [SerializeField] private Text outfitDescriptionText;
    [SerializeField] private Button pedestalButton;
    [SerializeField] private GameObject emptyStateIndicator; // Optional: Shows when pedestal is empty
    [SerializeField] private Button clearButton; // Optional: Button to clear the pedestal

    [Header("Visual Settings")]
    [SerializeField] private Color emptyColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
    [SerializeField] private Color filledColor = new Color(1f, 1f, 1f, 1f);

    private OutfitData assignedOutfit;
    private int assignedOutfitIndex = -1;
    private int pedestalPosition; // 0=left, 1=center, 2=right

    public event Action<ShowcasePedestal> OnPedestalClicked;
    public event Action<ShowcasePedestal> OnPedestalCleared;

    private void OnEnable()
    {
        if (pedestalButton != null)
        {
            pedestalButton.onClick.AddListener(HandlePedestalClick);
        }

        if (clearButton != null)
        {
            clearButton.onClick.AddListener(ClearPedestal);
        }
    }

    private void OnDisable()
    {
        if (pedestalButton != null)
        {
            pedestalButton.onClick.RemoveListener(HandlePedestalClick);
        }

        if (clearButton != null)
        {
            clearButton.onClick.RemoveListener(ClearPedestal);
        }
    }

    public void Initialize(int position)
    {
        pedestalPosition = position;
        ClearPedestalSilent(); // Use silent clear on init

        // Clear description text on start
        if (outfitDescriptionText != null)
        {
            outfitDescriptionText.text = "";
        }
        if (outfitNameText != null)
        {
            outfitNameText.text = "";
        }
    }

    public void AssignOutfit(OutfitData outfit, int outfitIndex)
    {
        if (outfit == null || !outfit.IsValid())
        {
            Debug.LogError("Cannot assign invalid outfit to pedestal");
            return;
        }

        assignedOutfit = outfit;
        assignedOutfitIndex = outfitIndex;

        // Update the display
        UpdateOutfitDisplay();
        ShowFilledState();
    }

    private void UpdateOutfitDisplay()
    {
        if (assignedOutfit == null) return;

        // Set outfit name
        if (outfitNameText != null)
        {
            outfitNameText.text = assignedOutfit.outfitName;
        }

        // Set outfit description
        if (outfitDescriptionText != null)
        {
            outfitDescriptionText.text = GetCombinedDescription();
        }

        // Set layered sprite images
        SetSpriteDisplay(bodyImage, assignedOutfit.bodyPart);
        SetSpriteDisplay(hairImage, assignedOutfit.hairPart);
        SetSpriteDisplay(torsoImage, assignedOutfit.torsoPart);
        SetSpriteDisplay(legsImage, assignedOutfit.legsPart);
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
                Debug.LogWarning($"No sprite found for body part: {bodyPart.bodyPartName}");
            }
        }
        else
        {
            targetImage.enabled = false;
        }
    }

    private void HandlePedestalClick()
    {
        // Notify the manager that this pedestal was clicked
        OnPedestalClicked?.Invoke(this);
    }

    /// <summary>
    /// Clear pedestal - called by user clicking clear button
    /// This DOES trigger Firebase save
    /// </summary>
    public void ClearPedestal()
    {
        assignedOutfit = null;
        assignedOutfitIndex = -1;
        ShowEmptyState();

        if (outfitDescriptionText != null)
        {
            outfitDescriptionText.text = "";
        }
        if (outfitNameText != null)
        {
            outfitNameText.text = "";
        }

        // Notify the manager that this pedestal was cleared so it can save to Firebase
        OnPedestalCleared?.Invoke(this);
    }

    /// <summary>
    /// ✨ NEW: Clear pedestal silently - used during refresh/validation
    /// This does NOT trigger Firebase save (prevents infinite loop)
    /// </summary>
    public void ClearPedestalSilent()
    {
        assignedOutfit = null;
        assignedOutfitIndex = -1;
        ShowEmptyState();

        if (outfitDescriptionText != null)
        {
            outfitDescriptionText.text = "";
        }
        if (outfitNameText != null)
        {
            outfitNameText.text = "";
        }

        // NO event invocation - this is a silent clear
    }

    private void ShowEmptyState()
    {
        // Clear name
        if (outfitNameText != null)
        {
            outfitNameText.text = "Empty";
        }

        // Clear description
        if (outfitDescriptionText != null)
        {
            outfitDescriptionText.text = "Empty";
        }

        // Hide all sprite images
        if (bodyImage != null)
        {
            bodyImage.enabled = false;
        }
        if (hairImage != null)
        {
            hairImage.enabled = false;
        }
        if (torsoImage != null)
        {
            torsoImage.enabled = false;
        }
        if (legsImage != null)
        {
            legsImage.enabled = false;
        }

        // Show empty state indicator
        if (emptyStateIndicator != null)
        {
            emptyStateIndicator.SetActive(true);
        }

        // Hide clear button when empty
        if (clearButton != null)
        {
            clearButton.gameObject.SetActive(false);
        }
    }

    private void ShowFilledState()
    {
        // Hide empty state indicator
        if (emptyStateIndicator != null)
        {
            emptyStateIndicator.SetActive(false);
        }

        // Show clear button when filled
        if (clearButton != null)
        {
            clearButton.gameObject.SetActive(true);
        }
    }

    private string GetCombinedDescription()
    {
        string description = "";

        if (assignedOutfit.bodyPart != null && !string.IsNullOrEmpty(assignedOutfit.bodyPart.bodyPartDescription))
            description = assignedOutfit.bodyPart.bodyPartDescription + " ";

        if (assignedOutfit.hairPart != null && !string.IsNullOrEmpty(assignedOutfit.hairPart.bodyPartDescription))
            description += assignedOutfit.hairPart.bodyPartDescription + " ";

        if (assignedOutfit.torsoPart != null && !string.IsNullOrEmpty(assignedOutfit.torsoPart.bodyPartDescription))
            description += assignedOutfit.torsoPart.bodyPartDescription + " ";

        if (assignedOutfit.legsPart != null && !string.IsNullOrEmpty(assignedOutfit.legsPart.bodyPartDescription))
            description += assignedOutfit.legsPart.bodyPartDescription;

        return description.Trim();
    }

    public bool HasOutfit()
    {
        return assignedOutfit != null;
    }

    public OutfitData GetAssignedOutfit()
    {
        return assignedOutfit;
    }

    public int GetAssignedOutfitIndex()
    {
        return assignedOutfitIndex;
    }

    public int GetPedestalPosition()
    {
        return pedestalPosition;
    }
}