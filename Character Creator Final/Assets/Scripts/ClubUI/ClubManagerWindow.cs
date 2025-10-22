using UnityEngine;
using UnityEditor;
using System.IO;

#if UNITY_EDITOR
public class ClubManagerWindow : EditorWindow
{
    private SO_ClubDatabase clubDatabase;
    private Vector2 scrollPosition;

    [MenuItem("Tools/Club Manager")]
    public static void ShowWindow()
    {
        ClubManagerWindow window = GetWindow<ClubManagerWindow>("Club Manager");
        window.minSize = new Vector2(400, 500);
    }

    private void OnGUI()
    {
        GUILayout.Label("Club Management Tool", EditorStyles.boldLabel);
        GUILayout.Space(10);

        // Database selection
        EditorGUILayout.BeginHorizontal();
        clubDatabase = (SO_ClubDatabase)EditorGUILayout.ObjectField(
            "Club Database",
            clubDatabase,
            typeof(SO_ClubDatabase),
            false
        );

        if (GUILayout.Button("Create New Database", GUILayout.Width(150)))
        {
            CreateNewDatabase();
        }
        EditorGUILayout.EndHorizontal();

        if (clubDatabase == null)
        {
            EditorGUILayout.HelpBox("Please assign or create a Club Database", MessageType.Info);
            return;
        }

        GUILayout.Space(10);

        // Action buttons
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Create New Club", GUILayout.Height(30)))
        {
            CreateNewClub();
        }

        if (GUILayout.Button("Validate Database", GUILayout.Height(30)))
        {
            clubDatabase.ValidateDatabase();
        }

        EditorGUILayout.EndHorizontal();

        GUILayout.Space(10);

        // Display clubs
        if (clubDatabase.allClubs != null && clubDatabase.allClubs.Length > 0)
        {
            GUILayout.Label($"Clubs in Database: {clubDatabase.allClubs.Length}", EditorStyles.boldLabel);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            for (int i = 0; i < clubDatabase.allClubs.Length; i++)
            {
                if (clubDatabase.allClubs[i] != null)
                {
                    DrawClubItem(clubDatabase.allClubs[i], i);
                }
            }

            EditorGUILayout.EndScrollView();
        }
        else
        {
            EditorGUILayout.HelpBox("No clubs in database. Click 'Create New Club' to add one.", MessageType.Info);
        }

        // Export/Import section
        GUILayout.Space(10);
        GUILayout.Label("Data Management", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Export to JSON"))
        {
            ExportToJSON();
        }

        if (GUILayout.Button("Import from JSON"))
        {
            ImportFromJSON();
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawClubItem(SO_Club club, int index)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.BeginHorizontal();

        // Club info
        EditorGUILayout.BeginVertical();
        EditorGUILayout.LabelField($"{index + 1}. {club.clubName}", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"ID: {club.clubID}");
        EditorGUILayout.LabelField($"Active: {club.isActive}");
        EditorGUILayout.EndVertical();

        GUILayout.FlexibleSpace();

        // Action buttons
        if (GUILayout.Button("Edit", GUILayout.Width(60)))
        {
            Selection.activeObject = club;
            EditorGUIUtility.PingObject(club);
        }

        if (GUILayout.Button("Toggle", GUILayout.Width(60)))
        {
            club.isActive = !club.isActive;
            EditorUtility.SetDirty(club);
        }

        if (GUILayout.Button("Remove", GUILayout.Width(60)))
        {
            if (EditorUtility.DisplayDialog("Remove Club",
                $"Remove {club.clubName} from database?\n\nThis won't delete the asset file.",
                "Remove", "Cancel"))
            {
                RemoveClubFromDatabase(index);
            }
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
        GUILayout.Space(5);
    }

    private void CreateNewDatabase()
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "Create Club Database",
            "ClubDatabase",
            "asset",
            "Create a new Club Database"
        );

        if (!string.IsNullOrEmpty(path))
        {
            SO_ClubDatabase database = CreateInstance<SO_ClubDatabase>();
            database.allClubs = new SO_Club[0];

            AssetDatabase.CreateAsset(database, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            clubDatabase = database;

            Debug.Log($"Created new Club Database at {path}");
        }
    }

    private void CreateNewClub()
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "Create New Club",
            "NewClub",
            "asset",
            "Create a new Club asset"
        );

        if (!string.IsNullOrEmpty(path))
        {
            SO_Club newClub = CreateInstance<SO_Club>();
            newClub.clubName = "New Club";
            newClub.clubID = $"club_{System.Guid.NewGuid().ToString().Substring(0, 8)}";
            newClub.isActive = true;

            AssetDatabase.CreateAsset(newClub, path);
            AssetDatabase.SaveAssets();

            // Add to database
            System.Array.Resize(ref clubDatabase.allClubs, clubDatabase.allClubs.Length + 1);
            clubDatabase.allClubs[clubDatabase.allClubs.Length - 1] = newClub;

            EditorUtility.SetDirty(clubDatabase);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = newClub;

            Debug.Log($"Created new club at {path}");
        }
    }

    private void RemoveClubFromDatabase(int index)
    {
        SO_Club[] newArray = new SO_Club[clubDatabase.allClubs.Length - 1];

        for (int i = 0, j = 0; i < clubDatabase.allClubs.Length; i++)
        {
            if (i != index)
            {
                newArray[j] = clubDatabase.allClubs[i];
                j++;
            }
        }

        clubDatabase.allClubs = newArray;
        EditorUtility.SetDirty(clubDatabase);
        AssetDatabase.SaveAssets();
    }

    private void ExportToJSON()
    {
        string path = EditorUtility.SaveFilePanel(
            "Export Clubs to JSON",
            Application.dataPath,
            "clubs_data.json",
            "json"
        );

        if (!string.IsNullOrEmpty(path))
        {
            ClubDataList dataList = new ClubDataList();
            dataList.clubs = new ClubData[clubDatabase.allClubs.Length];

            for (int i = 0; i < clubDatabase.allClubs.Length; i++)
            {
                if (clubDatabase.allClubs[i] != null)
                {
                    dataList.clubs[i] = new ClubData(clubDatabase.allClubs[i]);
                }
            }

            string json = JsonUtility.ToJson(dataList, true);
            File.WriteAllText(path, json);

            Debug.Log($"Exported {dataList.clubs.Length} clubs to {path}");
            EditorUtility.DisplayDialog("Export Successful",
                $"Exported {dataList.clubs.Length} clubs to JSON", "OK");
        }
    }

    private void ImportFromJSON()
    {
        EditorUtility.DisplayDialog("Import from JSON",
            "JSON import functionality will be used for runtime loading.\n\n" +
            "For editor use, manually create Club assets using 'Create New Club' button.",
            "OK");
    }
}

// Helper classes for JSON serialization
[System.Serializable]
public class ClubDataList
{
    public ClubData[] clubs;
}

[System.Serializable]
public class ClubData
{
    public string clubID;
    public string clubName;
    public string clubDescription;
    public bool isActive;
    public string websiteURL;
    public string logoPath; // Path to sprite resource

    public ClubData(SO_Club club)
    {
        clubID = club.clubID;
        clubName = club.clubName;
        clubDescription = club.clubDescription;
        isActive = club.isActive;
        websiteURL = club.websiteURL;
        // Note: Sprite export would require additional handling
        logoPath = club.clubLogo != null ? club.clubLogo.name : "";
    }
}
#endif