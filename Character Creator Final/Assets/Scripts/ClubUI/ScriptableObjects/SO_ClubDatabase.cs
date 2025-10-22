using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "ClubDatabase", menuName = "Club System/Club Database")]
public class SO_ClubDatabase : ScriptableObject
{
    [Header("All Clubs")]
    public SO_Club[] allClubs;

    /// <summary>
    /// Get all active clubs (filtered by isActive flag)
    /// </summary>
    public SO_Club[] GetActiveClubs()
    {
        return allClubs.Where(club => club != null && club.isActive).ToArray();
    }

    /// <summary>
    /// Get club by ID
    /// </summary>
    public SO_Club GetClubByID(string clubID)
    {
        return allClubs.FirstOrDefault(club => club != null && club.clubID == clubID);
    }

    /// <summary>
    /// Search clubs by name (case-insensitive)
    /// </summary>
    public SO_Club[] SearchClubsByName(string searchTerm)
    {
        if (string.IsNullOrEmpty(searchTerm))
            return GetActiveClubs();

        searchTerm = searchTerm.ToLower();
        return allClubs.Where(club =>
            club != null &&
            club.isActive &&
            club.clubName.ToLower().Contains(searchTerm)
        ).ToArray();
    }

    /// <summary>
    /// Validate all clubs in the database
    /// </summary>
    public void ValidateDatabase()
    {
        List<string> issues = new List<string>();

        for (int i = 0; i < allClubs.Length; i++)
        {
            if (allClubs[i] == null)
            {
                issues.Add($"Club at index {i} is null");
                continue;
            }

            if (!allClubs[i].IsValid())
            {
                issues.Add($"Club '{allClubs[i].name}' has missing required fields");
            }

            // Check for duplicate IDs
            for (int j = i + 1; j < allClubs.Length; j++)
            {
                if (allClubs[j] != null && allClubs[i].clubID == allClubs[j].clubID)
                {
                    issues.Add($"Duplicate club ID: {allClubs[i].clubID}");
                }
            }
        }

        if (issues.Count > 0)
        {
            Debug.LogWarning("Club Database Issues:\n" + string.Join("\n", issues));
        }
        else
        {
            Debug.Log("Club Database validated successfully!");
        }
    }
}