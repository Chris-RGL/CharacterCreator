using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

#if UNITY_EDITOR
/// <summary>
/// Editor utility for managing unlockable item IDs
/// Helps generate unique IDs and validate configuration
/// </summary>
public class UnlockableIDManager : EditorWindow
{
    private Vector2 scrollPosition;
    private SO_ClubDatabase clubDatabase;
    private Dictionary<string, List<SO_BodyPart>> itemsByClub = new Dictionary<string, List<SO_BodyPart>>();

    [MenuItem("Tools/Unlockable ID Manager")]
    public static void ShowWindow()
    {
        UnlockableIDManager window = GetWindow<UnlockableIDManager>("Unlockable ID Manager");
        window.minSize = new Vector2(500, 600);
    }

    private void OnGUI()
    {
        GUILayout.Label("Unlockable Item ID Manager", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // Database selection
        clubDatabase = (SO_ClubDatabase)EditorGUILayout.ObjectField(
            "Club Database",
            clubDatabase,
            typeof(SO_ClubDatabase),
            false
        );

        EditorGUILayout.Space();

        // Action buttons
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Scan All Body Parts", GUILayout.Height(30)))
        {
            ScanAllBodyParts();
        }

        if (GUILayout.Button("Generate Missing IDs", GUILayout.Height(30)))
        {
            GenerateMissingIDs();
        }

        if (GUILayout.Button("Validate IDs", GUILayout.Height(30)))
        {
            ValidateAllIDs();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        if (GUILayout.Button("Export ID List (CSV)", GUILayout.Height(25)))
        {
            ExportIDList();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();

        // Display items
        if (itemsByClub.Count > 0)
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            DisplayItemsByClub();
            EditorGUILayout.EndScrollView();
        }
        else
        {
            EditorGUILayout.HelpBox("Click 'Scan All Body Parts' to see unlockable items", MessageType.Info);
        }
    }

    private void ScanAllBodyParts()
    {
        itemsByClub.Clear();

        string[] guids = AssetDatabase.FindAssets("t:SO_BodyPart");
        int totalFound = 0;
        int unlockableFound = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SO_BodyPart bodyPart = AssetDatabase.LoadAssetAtPath<SO_BodyPart>(path);

            if (bodyPart != null)
            {
                totalFound++;

                if (bodyPart.isUnlockable)
                {
                    unlockableFound++;
                    string clubId = string.IsNullOrEmpty(bodyPart.clubID) ? "NO_CLUB" : bodyPart.clubID;

                    if (!itemsByClub.ContainsKey(clubId))
                    {
                        itemsByClub[clubId] = new List<SO_BodyPart>();
                    }

                    itemsByClub[clubId].Add(bodyPart);
                }
            }
        }

        Debug.Log($"Scan complete: Found {totalFound} body parts, {unlockableFound} are unlockable");
        Repaint();
    }

    private void DisplayItemsByClub()
    {
        foreach (var kvp in itemsByClub)
        {
            string clubId = kvp.Key;
            List<SO_BodyPart> items = kvp.Value;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // Club header
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Club: {GetClubName(clubId)}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"({items.Count} items)", GUILayout.Width(80));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField($"Club ID: {clubId}", EditorStyles.miniLabel);
            EditorGUILayout.Space(5);

            // Items
            foreach (SO_BodyPart item in items)
            {
                EditorGUILayout.BeginHorizontal();

                // Item info
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(item.bodyPartName, EditorStyles.boldLabel);

                if (string.IsNullOrEmpty(item.unlockableID))
                {
                    EditorGUILayout.LabelField("⚠️ NO UNLOCKABLE ID", EditorStyles.miniLabel);
                }
                else
                {
                    EditorGUILayout.LabelField($"ID: {item.unlockableID}", EditorStyles.miniLabel);
                }
                EditorGUILayout.EndVertical();

                GUILayout.FlexibleSpace();

                // Action buttons
                if (string.IsNullOrEmpty(item.unlockableID))
                {
                    if (GUILayout.Button("Generate ID", GUILayout.Width(100)))
                    {
                        GenerateIDForItem(item);
                    }
                }

                if (GUILayout.Button("Copy ID", GUILayout.Width(70)))
                {
                    if (!string.IsNullOrEmpty(item.unlockableID))
                    {
                        EditorGUIUtility.systemCopyBuffer = item.unlockableID;
                        Debug.Log($"Copied ID: {item.unlockableID}");
                    }
                }

                if (GUILayout.Button("Select", GUILayout.Width(60)))
                {
                    Selection.activeObject = item;
                    EditorGUIUtility.PingObject(item);
                }

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space(3);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(10);
        }
    }

    private string GetClubName(string clubId)
    {
        if (clubId == "NO_CLUB")
            return "⚠️ No Club Assigned";

        if (clubDatabase != null)
        {
            SO_Club club = clubDatabase.GetClubByID(clubId);
            if (club != null)
                return club.clubName;
        }

        return clubId;
    }

    private void GenerateMissingIDs()
    {
        string[] guids = AssetDatabase.FindAssets("t:SO_BodyPart");
        int generated = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SO_BodyPart bodyPart = AssetDatabase.LoadAssetAtPath<SO_BodyPart>(path);

            if (bodyPart != null && bodyPart.isUnlockable && string.IsNullOrEmpty(bodyPart.unlockableID))
            {
                GenerateIDForItem(bodyPart);
                generated++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Generated {generated} unlockable IDs");
        ScanAllBodyParts(); // Refresh display
    }

    private void GenerateIDForItem(SO_BodyPart bodyPart)
    {
        // Generate a unique ID based on club ID and a random component
        string clubPrefix = string.IsNullOrEmpty(bodyPart.clubID) ? "item" : bodyPart.clubID.Replace("club_", "");
        string uniquePart = System.Guid.NewGuid().ToString().Substring(0, 8);

        bodyPart.unlockableID = $"{clubPrefix}_{uniquePart}";

        EditorUtility.SetDirty(bodyPart);
        Debug.Log($"Generated ID for {bodyPart.bodyPartName}: {bodyPart.unlockableID}");
    }

    private void ValidateAllIDs()
    {
        string[] guids = AssetDatabase.FindAssets("t:SO_BodyPart");
        List<string> issues = new List<string>();
        HashSet<string> seenIds = new HashSet<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SO_BodyPart bodyPart = AssetDatabase.LoadAssetAtPath<SO_BodyPart>(path);

            if (bodyPart != null && bodyPart.isUnlockable)
            {
                // Check for missing ID
                if (string.IsNullOrEmpty(bodyPart.unlockableID))
                {
                    issues.Add($"❌ {bodyPart.bodyPartName}: Missing unlockable ID");
                }
                // Check for duplicate ID
                else if (seenIds.Contains(bodyPart.unlockableID))
                {
                    issues.Add($"❌ {bodyPart.bodyPartName}: Duplicate ID '{bodyPart.unlockableID}'");
                }
                else
                {
                    seenIds.Add(bodyPart.unlockableID);
                }

                // Check for missing club ID
                if (string.IsNullOrEmpty(bodyPart.clubID))
                {
                    issues.Add($"⚠️ {bodyPart.bodyPartName}: Missing club ID");
                }
            }
        }

        if (issues.Count == 0)
        {
            EditorUtility.DisplayDialog("Validation Complete",
                "✅ All unlockable items are properly configured!",
                "OK");
        }
        else
        {
            string message = "Found the following issues:\n\n" + string.Join("\n", issues);
            EditorUtility.DisplayDialog("Validation Issues", message, "OK");
            Debug.LogWarning("Validation Issues:\n" + string.Join("\n", issues));
        }
    }

    private void ExportIDList()
    {
        string path = EditorUtility.SaveFilePanel(
            "Export Unlockable Item IDs",
            Application.dataPath,
            "unlockable_items.csv",
            "csv"
        );

        if (string.IsNullOrEmpty(path))
            return;

        string[] guids = AssetDatabase.FindAssets("t:SO_BodyPart");
        List<string> csvLines = new List<string>();

        // Header
        csvLines.Add("Item Name,Unlockable ID,Club ID,Club Name,Animation ID,Description");

        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            SO_BodyPart bodyPart = AssetDatabase.LoadAssetAtPath<SO_BodyPart>(assetPath);

            if (bodyPart != null && bodyPart.isUnlockable)
            {
                string clubName = GetClubName(bodyPart.clubID);
                string description = bodyPart.bodyPartDescription.Replace(",", ";").Replace("\n", " ");

                csvLines.Add($"{bodyPart.bodyPartName},{bodyPart.unlockableID},{bodyPart.clubID},{clubName},{bodyPart.bodyPartAnimationID},\"{description}\"");
            }
        }

        System.IO.File.WriteAllLines(path, csvLines);
        Debug.Log($"Exported {csvLines.Count - 1} items to {path}");

        EditorUtility.DisplayDialog("Export Complete",
            $"Exported {csvLines.Count - 1} unlockable items to CSV",
            "OK");
    }
}
#endif