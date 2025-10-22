using System;
using System.Collections.Generic;

[Serializable]
public class UserProfileData
{
    // Current character appearance (body part animation IDs)
    public int currentBodyPartId;
    public int currentHairPartId;
    public int currentTorsoPartId;
    public int currentLegsPartId;

    // Saved outfits
    public List<SavedOutfitData> savedOutfits;

    // Showcase pedestals
    public ShowcasePedestalData leftPedestal;
    public ShowcasePedestalData centerPedestal;
    public ShowcasePedestalData rightPedestal;

    // Metadata
    public long lastSavedTimestamp;

    public UserProfileData()
    {
        savedOutfits = new List<SavedOutfitData>();
        leftPedestal = new ShowcasePedestalData();
        centerPedestal = new ShowcasePedestalData();
        rightPedestal = new ShowcasePedestalData();
        lastSavedTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}

[Serializable]
public class SavedOutfitData
{
    public string outfitName;
    public int bodyPartId;
    public int hairPartId;
    public int torsoPartId;
    public int legsPartId;

    public SavedOutfitData() { }

    public SavedOutfitData(string name, int body, int hair, int torso, int legs)
    {
        outfitName = name;
        bodyPartId = body;
        hairPartId = hair;
        torsoPartId = torso;
        legsPartId = legs;
    }
}

[Serializable]
public class ShowcasePedestalData
{
    public int assignedOutfitIndex = -1;
    public bool hasOutfit = false;

    public ShowcasePedestalData() { }

    public ShowcasePedestalData(int outfitIndex, bool hasAssignment)
    {
        assignedOutfitIndex = outfitIndex;
        hasOutfit = hasAssignment;
    }
}