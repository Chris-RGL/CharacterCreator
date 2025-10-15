using UnityEngine;
using UnityEngine.UI;
using System;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class InventoryCell : MonoBehaviour
{
    // ~~ Individual inventory grid cell for body part selection

    [SerializeField] private Image spriteDisplay;
    [SerializeField] private Image selectionHighlight;
    [SerializeField] private Button cellButton;
    [SerializeField] private Text bodyPartNameText; // Add this for displaying name

    [Header("Highlight Settings")]
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color normalColor = Color.white;

    private SO_BodyPart bodyPart;
    private int bodyPartIndex;
    private int optionIndex;

    public event Action<int, int> OnCellSelected;

    private void OnEnable()
    {
        if (cellButton != null)
            cellButton.onClick.AddListener(HandleClick);
    }

    private void OnDisable()
    {
        if (cellButton != null)
            cellButton.onClick.RemoveListener(HandleClick);
    }

    public void Initialize(SO_BodyPart part, int partIndex, int index, bool isSelected)
    {
        bodyPart = part;
        bodyPartIndex = partIndex;
        optionIndex = index;

        // Set sprite - adjust this if your sprite is stored differently
        if (spriteDisplay != null && bodyPart != null)
        {
            Sprite sprite = GetSpriteFromBodyPart(bodyPart);
            spriteDisplay.sprite = sprite;

            if (sprite == null)
            {
                Debug.LogWarning($"Failed to get sprite for {bodyPart.bodyPartName}");
            }
            else
            {
                Debug.Log($"Successfully assigned sprite for {bodyPart.bodyPartName}");
            }
        }
        else
        {
            Debug.LogError($"spriteDisplay is null or bodyPart is null");
        }

        // Set body part name text
        if (bodyPartNameText != null && bodyPart != null)
        {
            bodyPartNameText.text = bodyPart.bodyPartName;
        }

        SetSelected(isSelected);
    }

    private Sprite GetSpriteFromBodyPart(SO_BodyPart part)
    {
#if UNITY_EDITOR
        // Extract sprite from the first animation clip's sprite keyframes
        if (part.allBodyPartAnimations == null || part.allBodyPartAnimations.Count == 0)
        {
            Debug.LogWarning($"No animations found for {part.bodyPartName}");
            return null;
        }

        AnimationClip clip = part.allBodyPartAnimations[0];
        if (clip == null)
        {
            Debug.LogWarning($"Animation clip is null for {part.bodyPartName}");
            return null;
        }

        // Get all the curves in the animation
        EditorCurveBinding[] curvesBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);

        foreach (EditorCurveBinding binding in curvesBindings)
        {
            // Look for the sprite property
            if (binding.propertyName == "m_Sprite")
            {
                ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);

                if (keyframes.Length > 0 && keyframes[0].value is Sprite sprite)
                {
                    return sprite;
                }
            }
        }

        Debug.LogWarning($"Could not extract sprite from {part.bodyPartName}");
#endif

        return null;
    }

    private void HandleClick()
    {
        OnCellSelected?.Invoke(bodyPartIndex, optionIndex);
    }

    public void SetSelected(bool isSelected)
    {
        if (selectionHighlight != null)
        {
            selectionHighlight.color = isSelected ? selectedColor : normalColor;
        }
    }
}