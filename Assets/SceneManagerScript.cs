using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class SceneManagerScript : MonoBehaviour
{
    public static SceneManagerScript Instance { get; private set; }
    public const string GameSessionPayloadPrefsKey = "GAME_SESSION_EXIT_PAYLOAD";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    
    public void LoadSceneFromRN(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[SceneManagerScript] Scene name parameter is null or empty.");
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogError($"[SceneManagerScript] Scene '{sceneName}' was not found. Make sure it is added to Build Settings.");
        }
    }

    /// <summary>
    /// Call this from Unity UI Button OnClick() to switch back to React Native
    /// </summary>
    public void BackToReactNative()
    {
        BackToReactNative("back_button");
    }

    public void BackToReactNative(string exitReason)
    {
        string gameSessionJson = GetGameSessionExitPayload(exitReason);

        #if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        if (UnityMessageManager.Instance != null)
        {
            UnityMessageManager.Instance.SendMessageToRN(gameSessionJson);
            UnityMessageManager.Instance.SendMessageToRN("CLOSE_UNITY");
        }
        else
        {
            Debug.LogWarning("[SceneManagerScript] UnityMessageManager instance is null.");
        }
        #else
        Debug.Log("[SceneManagerScript] BackToReactNative called in Editor/Desktop build.");
        #endif
    }

    private string GetGameSessionExitPayload(string exitReason)
    {
        if (PlayerPrefs.HasKey(GameSessionPayloadPrefsKey))
        {
            string savedPayloadJson = PlayerPrefs.GetString(GameSessionPayloadPrefsKey);
            Debug.Log($"[SceneManagerScript] Saved game session exit payload: {savedPayloadJson}");
            return savedPayloadJson;
        }

        Debug.LogWarning("[SceneManagerScript] No saved game session exit payload found.");
        return BuildGameSessionExitJson(exitReason);
    }

    public void SaveGameSessionExitPayload(string exitReason)
    {
        string payloadJson = BuildGameSessionExitJson(exitReason);
        PlayerPrefs.SetString(GameSessionPayloadPrefsKey, payloadJson);
        PlayerPrefs.Save();
    }

    public static void ClearSavedGameSessionExitPayload()
    {
        PlayerPrefs.DeleteKey(GameSessionPayloadPrefsKey);
        PlayerPrefs.Save();
    }

    private string BuildGameSessionExitJson(string exitReason)
    {
        string activeSceneName = SceneManager.GetActiveScene().name;
        GameManager.GameSessionMetrics metrics = GetSessionMetrics(activeSceneName);

        bool isCompleted = metrics.isCompleted;
        string status = isCompleted ? "completed" : "in_progress";
        string resolvedExitReason = isCompleted ? "completed" : exitReason;

        GameSessionExitPayload payload = new GameSessionExitPayload
        {
            type = "GAME_SESSION_EXIT",
            sceneName = activeSceneName,
            status = status,
            score = metrics.score,
            totalQuestions = metrics.totalQuestions,
            correctAnswers = metrics.correctAnswers,
            wrongAnswers = metrics.wrongAnswers,
            attempts = metrics.attempts,
            progressPercentage = metrics.progressPercentage,
            level = metrics.level,
            durationSeconds = metrics.durationSeconds,
            lastCheckpoint = metrics.lastCheckpoint,
            exitReason = resolvedExitReason
        };

        string payloadJson = JsonUtility.ToJson(payload);
        Debug.Log($"[SceneManagerScript] Game session exit payload: {payloadJson}");
        return payloadJson;
    }

    private GameManager.GameSessionMetrics GetSessionMetrics(string sceneName)
    {
        if (sceneName == "BagGame")
        {
            return BagGameManager.instance != null
                ? BagGameManager.instance.GetSessionMetrics()
                : default;
        }

        return GameManager.instance != null
            ? GameManager.instance.GetSessionMetrics()
            : default;
    }

    [Serializable]
    private class GameSessionExitPayload
    {
        public string type;
        public string sceneName;
        public string status;
        public int score;
        public int totalQuestions;
        public int correctAnswers;
        public int wrongAnswers;
        public int attempts;
        public int progressPercentage;
        public int level;
        public int durationSeconds;
        public int lastCheckpoint;
        public string exitReason;
    }

    
}