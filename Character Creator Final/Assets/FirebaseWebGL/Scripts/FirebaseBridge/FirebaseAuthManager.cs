using UnityEngine;
using FirebaseWebGL.Scripts.Objects;

public class FirebaseAuthManager : MonoBehaviour
{
    public static FirebaseAuthManager Instance { get; private set; }

    [Header("Auth Status")]
    public bool isSignedIn = false;
    public string currentUserEmail = "";
    public string currentUserId = ""; // NEW: Store UID
    public string currentUserData = "";

    [Header("Scene Management")]
    [SerializeField] private ChangeScene sceneChanger;
    [SerializeField] private int characterSceneIndex = 1;
    [SerializeField] private float sceneTransitionDelay = 1f;

    [Header("Debug")]
    public bool showDebugLogs = true;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SetupAuthListener();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void SetupAuthListener()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseWebGL.Scripts.FirebaseBridge.FirebaseAuth.OnAuthStateChanged(
            gameObject.name,
            "OnUserSignedIn",
            "OnUserSignedOut"
        );
        if (showDebugLogs) Debug.Log("Firebase Auth listener setup complete");
#else
        if (showDebugLogs) Debug.LogWarning("Firebase only works in WebGL builds");
#endif
    }

    // === PUBLIC METHODS TO CALL FROM YOUR CODE ===

    public void SignInAnonymously()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseWebGL.Scripts.FirebaseBridge.FirebaseAuth.SignInAnonymously(
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log("Attempting anonymous sign in...");
#else
        if (showDebugLogs) Debug.LogWarning("SignInAnonymously only works in WebGL build");
#endif
    }

    public void CreateAccount(string email, string password)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseWebGL.Scripts.FirebaseBridge.FirebaseAuth.CreateUserWithEmailAndPassword(
            email,
            password,
            gameObject.name,
            "OnSignUpSuccess",
            "OnSignUpFailed"
        );
        if (showDebugLogs) Debug.Log($"Attempting to create account for: {email}");
#else
        if (showDebugLogs) Debug.LogWarning("CreateAccount only works in WebGL build");
        ShowMessage("Account creation only works in WebGL build");
#endif
    }

    public void SignIn(string email, string password)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseWebGL.Scripts.FirebaseBridge.FirebaseAuth.SignInWithEmailAndPassword(
            email,
            password,
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log($"Attempting to sign in: {email}");
#else
        if (showDebugLogs) Debug.LogWarning("SignIn only works in WebGL build");
        ShowMessage("Sign in only works in WebGL build");
#endif
    }

    public void SignInWithGoogle()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseWebGL.Scripts.FirebaseBridge.FirebaseAuth.SignInWithGoogle(
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log("Attempting Google sign in...");
#else
        if (showDebugLogs) Debug.LogWarning("SignInWithGoogle only works in WebGL build");
#endif
    }

    public void SignInWithFacebook()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseWebGL.Scripts.FirebaseBridge.FirebaseAuth.SignInWithFacebook(
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log("Attempting Facebook sign in...");
#else
        if (showDebugLogs) Debug.LogWarning("SignInWithFacebook only works in WebGL build");
#endif
    }

    // === CALLBACKS FROM JAVASCRIPT (DO NOT CALL DIRECTLY) ===

    void OnSignInSuccess(string result)
    {
        if (showDebugLogs) Debug.Log($"Sign in success: {result}");

        // Extract email from result string
        if (result.Contains("Success: signed in for "))
        {
            currentUserEmail = result.Replace("Success: signed in for ", "");
        }
        else if (result.Contains("Success: signed up for "))
        {
            currentUserEmail = result.Replace("Success: signed up for ", "");
        }

        ShowMessage("Login successful!");

        // Load character creator scene after successful login
        Invoke(nameof(LoadCharacterScene), sceneTransitionDelay);
    }

    private void LoadCharacterScene()
    {
        if (showDebugLogs) Debug.Log($"Loading scene index: {characterSceneIndex}");

        if (sceneChanger != null)
        {
            sceneChanger.SelectScene(characterSceneIndex);
        }
        else
        {
            Debug.LogError("ChangeScene script not assigned in FirebaseAuthManager!");
        }
    }

    void OnSignInFailed(string error)
    {
        Debug.LogError($"Sign in failed: {error}");

        string userMessage = "Login failed. Please try again.";

        // Parse error for user-friendly messages
        if (error.Contains("auth/wrong-password"))
        {
            userMessage = "Incorrect password";
        }
        else if (error.Contains("auth/user-not-found"))
        {
            userMessage = "No account found with this email";
        }
        else if (error.Contains("auth/invalid-email"))
        {
            userMessage = "Invalid email format";
        }
        else if (error.Contains("auth/invalid-credential"))
        {
            userMessage = "Invalid email or password";
        }
        else if (error.Contains("auth/too-many-requests"))
        {
            userMessage = "Too many attempts. Please try again later";
        }

        ShowMessage(userMessage);
    }

    void OnSignUpSuccess(string result)
    {
        if (showDebugLogs) Debug.Log($"Sign up success: {result}");

        if (result.Contains("Success: signed up for "))
        {
            currentUserEmail = result.Replace("Success: signed up for ", "");
        }

        ShowMessage("Account created successfully! Setting up your profile...");

        // ✨ FIX: Don't switch to login panel - Firebase keeps the user signed in after signup
        // OnUserSignedIn will fire automatically, which will:
        // 1. Initialize user data in Firestore (creating the profile document)
        // 2. Load the character scene

        if (showDebugLogs) Debug.Log("Waiting for OnUserSignedIn callback to initialize user data...");
    }

    void OnSignUpFailed(string error)
    {
        Debug.LogError($"Sign up failed: {error}");

        string userMessage = "Registration failed. Please try again.";

        // Parse error for user-friendly messages
        if (error.Contains("auth/email-already-in-use"))
        {
            userMessage = "This email is already registered";
        }
        else if (error.Contains("auth/weak-password"))
        {
            userMessage = "Password must be at least 6 characters";
        }
        else if (error.Contains("auth/invalid-email"))
        {
            userMessage = "Invalid email format";
        }

        ShowMessage(userMessage);
    }

    void OnUserSignedIn(string userJson)
    {
        if (showDebugLogs) Debug.Log($"User signed in: {userJson}");

        try
        {
            // Parse the Firebase user data
            FirebaseUser user = JsonUtility.FromJson<FirebaseUser>(userJson);

            // Store user info
            isSignedIn = true;
            currentUserId = user.uid;  // ← Store the UID
            currentUserEmail = user.email;  // ← Store the email
            currentUserData = userJson;

            if (showDebugLogs)
            {
                Debug.Log($"User ID: {currentUserId}");
                Debug.Log($"Email: {currentUserEmail}");
            }

            // ✨ NEW: Initialize FirebaseDataManager with both userId and email
            if (FirebaseDataManager.Instance != null)
            {
                FirebaseDataManager.Instance.InitializeUserData(currentUserId, currentUserEmail);
            }
            else
            {
                Debug.LogError("FirebaseDataManager not found! Make sure it's in the scene.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error parsing user data: {e.Message}");
        }
    }

    void OnUserSignedOut(string message)
    {
        isSignedIn = false;
        currentUserEmail = "";
        currentUserId = ""; // NEW: Clear UID
        currentUserData = "";

        if (showDebugLogs) Debug.Log($"User signed out: {message}");

        // Return to login screen
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OpenLoginPanel();
        }
    }

    // === UTILITY METHOD ===

    private void ShowMessage(string message)
    {
        if (LogManager.Instance != null)
        {
            LogManager.Instance.ShowWarningText(message);
        }
    }
}