using UnityEngine;

public class FirebaseTest : MonoBehaviour
{
    void Start()
    {
        Debug.Log("=== Firebase Test Script Started ===");
        Debug.Log("Press keys to test Firebase:");
        Debug.Log("1 = Create Account (test@example.com)");
        Debug.Log("2 = Sign In (test@example.com)");
        Debug.Log("3 = Sign In Anonymously");
        Debug.Log("4 = Check Auth Status");
    }

    void Update()
    {
        // Press 1 to create account
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            Debug.Log("Testing: Create Account");
            FirebaseAuthManager.Instance.CreateAccount("test@example.com", "password123");
        }

        // Press 2 to sign in
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            Debug.Log("Testing: Sign In");
            FirebaseAuthManager.Instance.SignIn("test@example.com", "password123");
        }

        // Press 3 to sign in anonymously
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            Debug.Log("Testing: Anonymous Sign In");
            FirebaseAuthManager.Instance.SignInAnonymously();
        }

        // Press 4 to check status
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            Debug.Log("=== Auth Status ===");
            Debug.Log($"Is Signed In: {FirebaseAuthManager.Instance.isSignedIn}");
            Debug.Log($"Current Email: {FirebaseAuthManager.Instance.currentUserEmail}");
            Debug.Log($"User Data: {FirebaseAuthManager.Instance.currentUserData}");
        }
    }
}