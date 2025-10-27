using UnityEngine;
using UnityEngine.UI;
using System;

public class ShowcaseSearchResultCell : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Text userEmailText;
    [SerializeField] private Button cellButton;

    [Header("Center Pedestal Preview - Layered Images")]
    [SerializeField] private Image bodyImage;
    [SerializeField] private Image hairImage;
    [SerializeField] private Image torsoImage;
    [SerializeField] private Image legsImage;

    [Header("Empty State")]
    [SerializeField] private GameObject emptyStateIndicator;
    [SerializeField] private Text emptyStateText;

    private PublicShowcaseData showcaseData;

    public event Action<PublicShowcaseData> OnCellClicked;

    private void OnEnable()
    {
        if (cellButton != null)
        {
            cellButton.onClick.AddListener(HandleCellClick);
        }
    }

    private void OnDisable()
    {
        if (cellButton != null)
        {
            cellButton.onClick.RemoveListener(HandleCellClick);
        }
    }

    public void Initialize(PublicShowcaseData data)
    {
        showcaseData = data;

        // Display user email
        if (userEmailText != null)
        {
            string displayEmail = string.IsNullOrEmpty(data.userEmail) ? "Unknown User" : data.userEmail;
            userEmailText.text = displayEmail;
        }

        // Display center pedestal outfit (or show empty state)
        if (data.centerPedestal != null && data.centerPedestal.hasOutfit)
        {
            DisplayCenterPedestal();
        }
        else
        {
            ShowEmptyState();
        }
    }

    private void DisplayCenterPedestal()
    {
        // Hide empty state
        if (emptyStateIndicator != null)
        {
            emptyStateIndicator.SetActive(false);
        }

        // Get the center pedestal outfit
        SavedOutfitData centerOutfit = showcaseData.GetCenterPedestalOutfit();

        if (centerOutfit == null)
        {
            ShowEmptyState();
            return;
        }

        // Find and display body parts by their IDs
        DisplayBodyPartById(bodyImage, 0, centerOutfit.bodyPartId);
        DisplayBodyPartById(hairImage, 1, centerOutfit.hairPartId);
        DisplayBodyPartById(torsoImage, 2, centerOutfit.torsoPartId);
        DisplayBodyPartById(legsImage, 3, centerOutfit.legsPartId);
    }

    private void DisplayBodyPartById(Image targetImage, int partIndex, int animationId)
    {
        if (targetImage == null) return;

        SO_BodyPart bodyPart = FindBodyPartById(partIndex, animationId);

        if (bodyPart != null)
        {
            Sprite sprite = bodyPart.GetInventorySprite();
            if (sprite != null)
            {
                targetImage.sprite = sprite;
                targetImage.enabled = true;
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
        // Find BodyPartsSelector in the scene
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

        // Search for matching animation ID
        foreach (SO_BodyPart part in selection.bodyPartOptions)
        {
            if (part != null && part.bodyPartAnimationID == animationId)
            {
                return part;
            }
        }

        return null;
    }

    private void ShowEmptyState()
    {
        // Show empty state indicator
        if (emptyStateIndicator != null)
        {
            emptyStateIndicator.SetActive(true);
        }

        if (emptyStateText != null)
        {
            emptyStateText.text = "No Showcase";
        }

        // Hide all images
        if (bodyImage != null) bodyImage.enabled = false;
        if (hairImage != null) hairImage.enabled = false;
        if (torsoImage != null) torsoImage.enabled = false;
        if (legsImage != null) legsImage.enabled = false;
    }

    private void HandleCellClick()
    {
        OnCellClicked?.Invoke(showcaseData);
    }
}