using UnityEngine;

/// <summary>
/// Diagnostic script to identify scene initialization issues
/// Add this to your character scene to debug startup problems
/// </summary>
public class SceneDiagnostics : MonoBehaviour
{
    [Header("Scene Components to Check")]
    [SerializeField] private bool checkOnAwake = true;
    [SerializeField] private bool checkOnStart = true;

    private void Awake()
    {
        if (checkOnAwake)
        {
            Debug.Log("=== SCENE DIAGNOSTICS: AWAKE ===");
            CheckSceneComponents();
        }
    }

    private void Start()
    {
        if (checkOnStart)
        {
            Debug.Log("=== SCENE DIAGNOSTICS: START ===");
            CheckSceneComponents();
        }
    }

    private void CheckSceneComponents()
    {
        // Check all critical managers
        CheckComponent<BodyPartsSelector>("BodyPartsSelector");
        CheckComponent<BodyPartsManager>("BodyPartsManager");
        CheckComponent<FirebaseDataManager>("FirebaseDataManager");
        CheckComponent<OutfitManager>("OutfitManager");
        CheckComponent<ShowcaseManager>("ShowcaseManager");
        CheckComponent<AdminUnlockManager>("AdminUnlockManager");
        CheckComponent<UnlockableItemsManager>("UnlockableItemsManager");

        Debug.Log("=== END DIAGNOSTICS ===\n");
    }

    private void CheckComponent<T>(string componentName) where T : Component
    {
        T component = FindObjectOfType<T>();

        if (component != null)
        {
            Debug.Log($"✓ {componentName} found in scene: {component.gameObject.name}");
        }
        else
        {
            Debug.LogWarning($"✗ {componentName} NOT FOUND in scene!");
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Check Scene Now")]
    private void CheckNow()
    {
        Debug.Log("=== MANUAL SCENE CHECK ===");
        CheckSceneComponents();
    }
#endif
}