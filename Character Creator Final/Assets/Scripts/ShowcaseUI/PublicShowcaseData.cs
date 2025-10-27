using System;
using System.Collections.Generic;

[Serializable]
public class PublicShowcaseData
{
    public string userId;
    public string userEmail;
    public ShowcasePedestalData leftPedestal;
    public ShowcasePedestalData centerPedestal;
    public ShowcasePedestalData rightPedestal;
    public List<SavedOutfitData> savedOutfits;

    public PublicShowcaseData()
    {
        userId = "";
        userEmail = "";
        leftPedestal = new ShowcasePedestalData();
        centerPedestal = new ShowcasePedestalData();
        rightPedestal = new ShowcasePedestalData();
        savedOutfits = new List<SavedOutfitData>();
    }

    /// <summary>
    /// Check if this showcase has at least one outfit displayed
    /// </summary>
    public bool HasAnyOutfit()
    {
        return (leftPedestal != null && leftPedestal.hasOutfit) ||
               (centerPedestal != null && centerPedestal.hasOutfit) ||
               (rightPedestal != null && rightPedestal.hasOutfit);
    }

    /// <summary>
    /// Get the outfit data for the center pedestal
    /// </summary>
    public SavedOutfitData GetCenterPedestalOutfit()
    {
        if (centerPedestal == null || !centerPedestal.hasOutfit)
            return null;

        return GetOutfitByIndex(centerPedestal.assignedOutfitIndex);
    }

    /// <summary>
    /// Get an outfit by its index in the savedOutfits list
    /// </summary>
    public SavedOutfitData GetOutfitByIndex(int index)
    {
        if (savedOutfits == null || index < 0 || index >= savedOutfits.Count)
            return null;

        return savedOutfits[index];
    }

    /// <summary>
    /// Create PublicShowcaseData from a UserProfileData
    /// </summary>
    public static PublicShowcaseData FromUserProfile(UserProfileData profile, string userId, string userEmail)
    {
        if (profile == null)
            return null;

        PublicShowcaseData data = new PublicShowcaseData();
        data.userId = userId;
        data.userEmail = userEmail;
        data.leftPedestal = profile.leftPedestal ?? new ShowcasePedestalData();
        data.centerPedestal = profile.centerPedestal ?? new ShowcasePedestalData();
        data.rightPedestal = profile.rightPedestal ?? new ShowcasePedestalData();
        data.savedOutfits = profile.savedOutfits ?? new List<SavedOutfitData>();

        return data;
    }
}