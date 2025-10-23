using UnityEngine;

[CreateAssetMenu(fileName = "New Club", menuName = "Club System/Club")]
public class SO_Club : ScriptableObject
{
    [Header("Basic Information")]
    public string clubID; // Unique identifier (e.g., "club_001")
    public string clubName;

    [TextArea(3, 6)]
    public string clubDescription;

    [Header("Visual")]
    public Sprite clubLogo;

    [Header("Location")] // NEW
    public string building;
    public string floor;
    public string room;

    [Header("Contact Information")]
    [TextArea(2, 4)]
    public string contactInfo; // For internal use only

    [Header("Status")]
    public bool isActive = true; // Toggle to hide/show club without deleting

    [Header("Additional Data (for future expansion)")]
    public string websiteURL;
    public Color clubThemeColor = Color.white;

    // Future: Add unlockable items, rewards, etc.
    // public SO_UnlockableItem[] unlockableItems;

    /// <summary>
    /// Validates that required fields are filled
    /// </summary>
    public bool IsValid()
    {
        return !string.IsNullOrEmpty(clubID) &&
               !string.IsNullOrEmpty(clubName) &&
               clubLogo != null;
    }

    /// <summary>
    /// Get formatted location string
    /// </summary>
    public string GetFormattedLocation()
    {
        if (string.IsNullOrEmpty(building))
            return "Location not specified";

        string location = building;

        if (!string.IsNullOrEmpty(floor))
            location += $", Floor {floor}";

        if (!string.IsNullOrEmpty(room))
            location += $", Room {room}";

        return location;
    }
}