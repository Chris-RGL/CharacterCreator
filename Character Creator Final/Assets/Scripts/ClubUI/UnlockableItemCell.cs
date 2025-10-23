using UnityEngine;
using UnityEngine.UI;

public class UnlockableItemCell : MonoBehaviour
{
    // ~~ Individual unlockable item display cell

    [Header("UI References")]
    [SerializeField] private Image itemSprite;
    [SerializeField] private Text itemNameText;
    [SerializeField] private Text unlockDescriptionText;
    [SerializeField] private GameObject lockOverlay; // Contains lock icon and grey overlay
    [SerializeField] private Image greyoutOverlay; // Optional: separate greyed out overlay

    [Header("Lock Visual Settings")]
    [SerializeField] private Color lockedSpriteColor = new Color(0.5f, 0.5f, 0.5f, 1f); // Greyed out
    [SerializeField] private Color unlockedSpriteColor = Color.white;

    private SO_BodyPart bodyPart;
    private bool isUnlocked = false;

    /// <summary>
    /// Initialize the unlockable item cell
    /// </summary>
    public void Initialize(SO_BodyPart bodyPartData, bool unlocked)
    {
        bodyPart = bodyPartData;
        isUnlocked = unlocked;

        if (bodyPart == null)
        {
            Debug.LogError("UnlockableItemCell: Attempted to initialize with null body part data");
            return;
        }

        // Set item sprite
        if (itemSprite != null)
        {
            Sprite sprite = bodyPart.GetInventorySprite();
            if (sprite != null)
            {
                itemSprite.sprite = sprite;
                itemSprite.enabled = true;
            }
            else
            {
                itemSprite.enabled = false;
                Debug.LogWarning($"UnlockableItemCell: Missing sprite for {bodyPart.bodyPartName}");
            }
        }

        // Set item name
        if (itemNameText != null)
        {
            itemNameText.text = bodyPart.bodyPartName;
        }

        // Set unlock description
        if (unlockDescriptionText != null)
        {
            unlockDescriptionText.text = bodyPart.GetUnlockDescription();
        }

        // Update lock state visual
        UpdateLockVisual();
    }

    /// <summary>
    /// Update the visual state based on lock status
    /// </summary>
    private void UpdateLockVisual()
    {
        // Show/hide lock overlay
        if (lockOverlay != null)
        {
            lockOverlay.SetActive(!isUnlocked);
        }

        // Update sprite color (greyed out when locked)
        if (itemSprite != null)
        {
            itemSprite.color = isUnlocked ? unlockedSpriteColor : lockedSpriteColor;
        }

        // Optional: Update separate greyout overlay
        if (greyoutOverlay != null)
        {
            greyoutOverlay.enabled = !isUnlocked;
        }
    }

    /// <summary>
    /// Get the body part this cell represents
    /// </summary>
    public SO_BodyPart GetBodyPart()
    {
        return bodyPart;
    }

    /// <summary>
    /// Check if this item is unlocked
    /// </summary>
    public bool IsUnlocked()
    {
        return isUnlocked;
    }

    /// <summary>
    /// Update unlock status (for future use when user unlocks items)
    /// </summary>
    public void SetUnlocked(bool unlocked)
    {
        isUnlocked = unlocked;
        UpdateLockVisual();

        // Update description to show unlocked status
        if (unlockDescriptionText != null && isUnlocked)
        {
            unlockDescriptionText.text = "Unlocked!";
        }
    }
}