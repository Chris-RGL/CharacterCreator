using UnityEngine;

/// <summary>
/// Place this script on any GameObject in your Character Creator scene (Scene 1)
/// It ensures user data is applied when the scene loads
/// </summary>
public class SceneLoadHandler : MonoBehaviour
{
    [SerializeField] private float delayBeforeApply = 0.5f; // Small delay to let scene initialize

    private void Start()
    {
        Debug.Log("SceneLoadHandler: Character scene loaded");

        // Wait a moment for all scene objects to initialize
        Invoke(nameof(ApplyUserData), delayBeforeApply);
    }

    private void ApplyUserData()
    {
        if (FirebaseDataManager.Instance != null)
        {
            if (FirebaseDataManager.Instance.IsDataLoaded())
            {
                Debug.Log("SceneLoadHandler: Reapplying user data to scene");
                FirebaseDataManager.Instance.ReapplyLoadedData();

                // Also ensure showcase pedestals load
                if (ShowcaseManager.Instance != null)
                {
                    Debug.Log("SceneLoadHandler: Triggering pedestal reload");
                    UserProfileData profile = FirebaseDataManager.Instance.GetCurrentProfile();
                    if (profile != null)
                    {
                        ShowcaseManager.Instance.LoadPedestalData(
                            profile.leftPedestal,
                            profile.centerPedestal,
                            profile.rightPedestal
                        );
                    }
                }
            }
            else
            {
                Debug.LogWarning("SceneLoadHandler: FirebaseDataManager exists but data not loaded yet. Waiting...");
                // If data hasn't loaded yet, try again in a moment
                Invoke(nameof(ApplyUserData), 1f);
            }
        }
        else
        {
            Debug.LogError("SceneLoadHandler: FirebaseDataManager not found! Make sure it exists in Scene 0 and persists.");
        }
    }
}