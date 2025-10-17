using UnityEngine;
using UnityEngine.UI;
using System;

public class OutfitCell : MonoBehaviour
{
    [SerializeField] private InputField outfitNameInputField;
    [SerializeField] private Button loadButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Image backgroundImage;

    [Header("Outfit Preview - Layered Images")]
    [SerializeField] private Image bodyPreviewImage;
    [SerializeField] private Image hairPreviewImage;
    [SerializeField] private Image torsoPreviewImage;
    [SerializeField] private Image legsPreviewImage;

    [Header("Highlight Settings")]
    [SerializeField] private Color normalColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color hoverColor = new Color(0.3f, 0.3f, 0.3f, 1f);

    private OutfitData outfitData;
    private int outfitIndex;

    public event Action<int> OnLoadOutfit;
    public event Action<int, string> OnRenameOutfit;
    public event Action<int> OnDeleteOutfit;

    private void OnEnable()
    {
        if (loadButton != null)
            loadButton.onClick.AddListener(HandleLoad);

        if (deleteButton != null)
            deleteButton.onClick.AddListener(HandleDelete);

        if (outfitNameInputField != null)
            outfitNameInputField.onEndEdit.AddListener(HandleRename);
    }

    private void OnDisable()
    {
        if (loadButton != null)
            loadButton.onClick.RemoveListener(HandleLoad);

        if (deleteButton != null)
            deleteButton.onClick.RemoveListener(HandleDelete);

        if (outfitNameInputField != null)
            outfitNameInputField.onEndEdit.RemoveListener(HandleRename);
    }

    public void Initialize(OutfitData data, int index)
    {
        outfitData = data;
        outfitIndex = index;

        if (outfitNameInputField != null)
        {
            outfitNameInputField.text = data.outfitName;
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = normalColor;
        }

        // Set all 4 layered preview sprites
        SetPreviewSprite(bodyPreviewImage, data.bodyPart);
        SetPreviewSprite(hairPreviewImage, data.hairPart);
        SetPreviewSprite(torsoPreviewImage, data.torsoPart);
        SetPreviewSprite(legsPreviewImage, data.legsPart);

        // Update button text based on mode
        UpdateLoadButtonText();
    }

    private void UpdateLoadButtonText()
    {
        if (loadButton != null)
        {
            Text buttonText = loadButton.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                // Check if we're in showcase mode
                if (ShowcaseManager.Instance != null && ShowcaseManager.Instance.IsShowcaseMode())
                {
                    buttonText.text = "Select";
                }
                else
                {
                    buttonText.text = "Load";
                }
            }
        }
    }

    private void SetPreviewSprite(Image targetImage, SO_BodyPart bodyPart)
    {
        if (targetImage == null) return;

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
                Debug.LogWarning($"No sprite found for body part: {bodyPart.bodyPartName}");
            }
        }
        else
        {
            targetImage.enabled = false;
        }
    }

    private void HandleLoad()
    {
        // Check if we're in showcase mode
        if (ShowcaseManager.Instance != null && ShowcaseManager.Instance.IsShowcaseMode())
        {
            // Send to showcase manager instead of loading
            ShowcaseManager.Instance.HandleOutfitSelectedForShowcase(outfitIndex);
        }
        else
        {
            // Normal load behavior
            OnLoadOutfit?.Invoke(outfitIndex);
        }
    }

    private void HandleRename(string newName)
    {
        // Only trigger rename if the name actually changed
        if (!string.IsNullOrEmpty(newName) && newName != outfitData.outfitName)
        {
            OnRenameOutfit?.Invoke(outfitIndex, newName);
        }
        else if (string.IsNullOrEmpty(newName))
        {
            // If user clears the field, revert to original name
            outfitNameInputField.text = outfitData.outfitName;
        }
    }

    private void HandleDelete()
    {
        OnDeleteOutfit?.Invoke(outfitIndex);
    }

    public void UpdateName(string newName)
    {
        if (outfitNameInputField != null)
        {
            outfitNameInputField.text = newName;
        }
    }
}