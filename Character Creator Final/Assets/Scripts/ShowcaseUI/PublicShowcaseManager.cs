using UnityEngine;
using System.Collections.Generic;
using System;
using FirebaseWebGL.Scripts.FirebaseBridge;

public class PublicShowcaseManager : MonoBehaviour
{
    public static PublicShowcaseManager Instance;

    [Header("Settings")]
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField] private int maxBrowseResults = 50; // Limit for browse all

    private const string COLLECTION_PATH = "userProfiles";

    // Callbacks for search results
    private Action<List<PublicShowcaseData>> currentSearchCallback;
    private Action<List<PublicShowcaseData>> currentBrowseCallback;

    // Temporary storage for fetched data during browse
    private List<PublicShowcaseData> browseResults = new List<PublicShowcaseData>();
    private int expectedDocumentCount = 0;
    private int receivedDocumentCount = 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Search for a user's showcase by email or userId
    /// </summary>
    public void SearchUserShowcase(string query, Action<List<PublicShowcaseData>> callback)
    {
        if (string.IsNullOrEmpty(query))
        {
            if (showDebugLogs) Debug.LogWarning("Search query is empty");
            callback?.Invoke(new List<PublicShowcaseData>());
            return;
        }

        currentSearchCallback = callback;

#if UNITY_WEBGL && !UNITY_EDITOR
        // Try to search by email first
        if (showDebugLogs) Debug.Log($"Searching for user with email: {query}");
        
        FirebaseFirestore.GetDocumentsQuery(
            COLLECTION_PATH,
            "userEmail",
            query,
            gameObject.name,
            "OnSearchByEmailSuccess",
            "OnSearchByEmailFailed"
        );
#else
        // Editor testing - return empty results
        if (showDebugLogs) Debug.Log("[Editor] Search simulation - returning empty results");
        callback?.Invoke(new List<PublicShowcaseData>());
#endif
    }

    /// <summary>
    /// Browse all showcases (with limit)
    /// </summary>
    public void BrowseAllShowcases(Action<List<PublicShowcaseData>> callback)
    {
        currentBrowseCallback = callback;
        browseResults.Clear();
        expectedDocumentCount = 0;
        receivedDocumentCount = 0;

#if UNITY_WEBGL && !UNITY_EDITOR
        if (showDebugLogs) Debug.Log("Fetching all showcases...");
        
        FirebaseFirestore.GetDocumentsLimit(
            COLLECTION_PATH,
            maxBrowseResults,
            gameObject.name,
            "OnBrowseAllSuccess",
            "OnBrowseAllFailed"
        );
#else
        // Editor testing - return empty results
        if (showDebugLogs) Debug.Log("[Editor] Browse all simulation - returning empty results");
        callback?.Invoke(new List<PublicShowcaseData>());
#endif
    }

    // ===== FIREBASE CALLBACKS =====

    /// <summary>
    /// Callback for search by email success
    /// </summary>
    private void OnSearchByEmailSuccess(string jsonData)
    {
        if (showDebugLogs) Debug.Log($"Search by email success: {jsonData}");

        List<PublicShowcaseData> results = new List<PublicShowcaseData>();

        try
        {
            if (!string.IsNullOrEmpty(jsonData) && jsonData != "{}" && jsonData != "[]")
            {
                // Parse the array of documents
                FirebaseDocumentArray docArray = JsonUtility.FromJson<FirebaseDocumentArray>(jsonData);

                if (docArray != null && docArray.documents != null)
                {
                    foreach (FirebaseDocument doc in docArray.documents)
                    {
                        PublicShowcaseData data = ParseFirebaseDocument(doc);
                        if (data != null)
                        {
                            results.Add(data);
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error parsing search results: {e.Message}");
        }

        // Return results
        if (showDebugLogs) Debug.Log($"Search completed: {results.Count} results found");
        currentSearchCallback?.Invoke(results);
        currentSearchCallback = null;
    }

    /// <summary>
    /// Callback for search by email failure - try userId instead
    /// </summary>
    private void OnSearchByEmailFailed(string error)
    {
        if (showDebugLogs) Debug.LogWarning($"Search by email failed: {error}");

        // Return empty results
        currentSearchCallback?.Invoke(new List<PublicShowcaseData>());
        currentSearchCallback = null;
    }

    /// <summary>
    /// Callback for browse all success
    /// </summary>
    private void OnBrowseAllSuccess(string jsonData)
    {
        if (showDebugLogs) Debug.Log($"Browse all success: {jsonData}");

        List<PublicShowcaseData> results = new List<PublicShowcaseData>();

        try
        {
            if (!string.IsNullOrEmpty(jsonData) && jsonData != "{}" && jsonData != "[]")
            {
                // Parse the array of documents
                FirebaseDocumentArray docArray = JsonUtility.FromJson<FirebaseDocumentArray>(jsonData);

                if (docArray != null && docArray.documents != null)
                {
                    foreach (FirebaseDocument doc in docArray.documents)
                    {
                        PublicShowcaseData data = ParseFirebaseDocument(doc);
                        if (data != null)
                        {
                            results.Add(data);
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error parsing browse results: {e.Message}");
        }

        // Return results
        if (showDebugLogs) Debug.Log($"Browse completed: {results.Count} showcases found");
        currentBrowseCallback?.Invoke(results);
        currentBrowseCallback = null;
    }

    /// <summary>
    /// Callback for browse all failure
    /// </summary>
    private void OnBrowseAllFailed(string error)
    {
        if (showDebugLogs) Debug.LogError($"Browse all failed: {error}");

        currentBrowseCallback?.Invoke(new List<PublicShowcaseData>());
        currentBrowseCallback = null;
    }

    // ===== HELPER METHODS =====

    /// <summary>
    /// Parse a Firebase document into PublicShowcaseData
    /// </summary>
    private PublicShowcaseData ParseFirebaseDocument(FirebaseDocument doc)
    {
        try
        {
            if (string.IsNullOrEmpty(doc.data))
                return null;

            // Parse the user profile
            UserProfileData profile = JsonUtility.FromJson<UserProfileData>(doc.data);

            if (profile == null)
                return null;

            // Create public showcase data
            PublicShowcaseData data = PublicShowcaseData.FromUserProfile(profile, doc.id, profile.userEmail);

            return data;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error parsing document {doc.id}: {e.Message}");
            return null;
        }
    }
}

// Helper classes for parsing Firebase responses
[Serializable]
public class FirebaseDocumentArray
{
    public FirebaseDocument[] documents;
}

[Serializable]
public class FirebaseDocument
{
    public string id;
    public string data;
}