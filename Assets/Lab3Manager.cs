using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Lab3Manager : MonoBehaviour
{
    public static Lab3Manager instance;

    public const string LevelResultPrefsPrefix = "Lab3_LevelResult_";
    private const string PlayedLevelsPrefsKey = "Lab3_PlayedLevels";

    [Header("Buttons")]
    public GameObject backBtnLevelUPObj;
    public Button backBtn;

    [Header("Level Settings")]
    [Min(1)] public int currentLevel = 1;
    [Min(1)] public int totalLevels = 1;
    [Min(1)] public int totalQuestions = 1;
    public bool reloadSceneOnLevelUpBack = false;

    [Header("Current Level Progress")]
    public int score = 0;
    public int correctAnswers = 0;
    public int wrongAnswers = 0;
    public int attempts = 0;
    public int lastCheckpoint = 0;

    private Button levelUpBackButton;
    private float sessionStartTime;

    [Serializable]
    public class LevelResultData
    {
        public int level = 1;
        public int score = 0;
        public int correctAnswers = 0;
        public int wrongAnswers = 0;
        public int attempts = 0;
    }

    [Serializable]
    public class GameSessionExitPayload
    {
        public string type = "GAME_SESSION_EXIT";
        public string sceneName;
        public string status = "in_progress";
        public int score;
        public int totalQuestions = 1;
        public int correctAnswers;
        public int wrongAnswers;
        public int attempts;
        public int progressPercentage;
        public int level = 1;
        public int durationSeconds;
        public int lastCheckpoint;
        public int levelsPlayed = 1;
        public int[] playedLevels;
        public LevelResultData[] levelData;
        public string exitReason = "back_button";
    }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        sessionStartTime = Time.realtimeSinceStartup;
        currentLevel = Mathf.Max(1, currentLevel);
        totalLevels = Mathf.Max(1, totalLevels);
        totalQuestions = Mathf.Max(1, totalQuestions);

        WireButtons();
    }

    private void OnDestroy()
    {
        if (levelUpBackButton != null)
            levelUpBackButton.onClick.RemoveListener(OnLevelUpBackButtonClicked);

        if (backBtn != null)
            backBtn.onClick.RemoveListener(OnBackButtonClicked);

        if (instance == this)
            instance = null;
    }

    private void WireButtons()
    {
        if (backBtnLevelUPObj != null)
        {
            levelUpBackButton = backBtnLevelUPObj.GetComponent<Button>();
            if (levelUpBackButton == null)
                levelUpBackButton = backBtnLevelUPObj.GetComponentInChildren<Button>(true);

            if (levelUpBackButton != null)
            {
                levelUpBackButton.onClick.RemoveListener(OnLevelUpBackButtonClicked);
                levelUpBackButton.onClick.AddListener(OnLevelUpBackButtonClicked);
            }
        }

        if (backBtn != null)
        {
            backBtn.onClick.RemoveListener(OnBackButtonClicked);
            backBtn.onClick.AddListener(OnBackButtonClicked);
        }
    }

    public void OnLevelUpBackButtonClicked()
    {
        SaveCurrentLevelToPlayerPrefs();

        if (reloadSceneOnLevelUpBack)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void OnBackButtonClicked()
    {
        SaveCurrentLevelToPlayerPrefs();

        GameSessionExitPayload payload = BuildExitPayload("back_button");
        string jsonPayload = JsonUtility.ToJson(payload);

        Debug.Log($"[Lab3Manager] GAME_SESSION_EXIT payload: {jsonPayload}");

        SendExitPayloadToNative(jsonPayload);
    }

    public void SaveCurrentLevelToPlayerPrefs()
    {
        int resolvedLevel = Mathf.Max(1, currentLevel);
        int resolvedAttempts = Mathf.Max(attempts, correctAnswers + wrongAnswers);

        LevelResultData data = new LevelResultData
        {
            level = resolvedLevel,
            score = score,
            correctAnswers = correctAnswers,
            wrongAnswers = wrongAnswers,
            attempts = resolvedAttempts
        };

        string key = LevelResultPrefsPrefix + resolvedLevel;
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(key, json);

        RegisterPlayedLevel(resolvedLevel);
        PlayerPrefs.Save();

        Debug.Log($"[Lab3Manager] Saved level {resolvedLevel} to PlayerPrefs: key={key}, json={json}");
    }

    private void RegisterPlayedLevel(int level)
    {
        List<int> played = GetSavedPlayedLevels();
        if (!played.Contains(level))
        {
            played.Add(level);
            played.Sort();
            PlayerPrefs.SetString(PlayedLevelsPrefsKey, string.Join(",", played));
        }
    }

    private List<int> GetSavedPlayedLevels()
    {
        List<int> levels = new List<int>();
        string raw = PlayerPrefs.GetString(PlayedLevelsPrefsKey, string.Empty);

        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(',');
            foreach (string part in parts)
            {
                if (int.TryParse(part.Trim(), out int lvl) && lvl >= 1 && !levels.Contains(lvl))
                    levels.Add(lvl);
            }
        }

        levels.Sort();
        return levels;
    }

    private GameSessionExitPayload BuildExitPayload(string exitReason)
    {
        List<int> playedLevels = GetSavedPlayedLevels();
        List<LevelResultData> levelDataList = new List<LevelResultData>();

        int totalScore = 0;
        int totalCorrect = 0;
        int totalWrong = 0;
        int totalAttempts = 0;

        foreach (int lvl in playedLevels)
        {
            string key = LevelResultPrefsPrefix + lvl;
            LevelResultData entry = null;

            if (PlayerPrefs.HasKey(key))
            {
                string json = PlayerPrefs.GetString(key, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    entry = JsonUtility.FromJson<LevelResultData>(json);
                }
            }

            if (entry == null)
            {
                entry = new LevelResultData { level = lvl };
            }

            entry.level = lvl;
            levelDataList.Add(entry);

            totalScore += entry.score;
            totalCorrect += entry.correctAnswers;
            totalWrong += entry.wrongAnswers;
            totalAttempts += entry.attempts;
        }

        // Default to level 1 if no levels are saved yet
        if (levelDataList.Count == 0)
        {
            playedLevels.Add(1);
            levelDataList.Add(new LevelResultData
            {
                level = 1,
                score = 0,
                correctAnswers = 0,
                wrongAnswers = 0,
                attempts = 0
            });
        }

        int resolvedTotalQuestions = Mathf.Max(1, totalQuestions);
        int progressPercentage = Mathf.Clamp(
            Mathf.RoundToInt(totalCorrect * 100f / resolvedTotalQuestions),
            0,
            100);
        int durationSeconds = Mathf.Max(0, Mathf.FloorToInt(Time.realtimeSinceStartup - sessionStartTime));

        return new GameSessionExitPayload
        {
            type = "GAME_SESSION_EXIT",
            sceneName = SceneManager.GetActiveScene().name,
            status = progressPercentage >= 100 ? "completed" : "in_progress",
            score = totalScore,
            totalQuestions = resolvedTotalQuestions,
            correctAnswers = totalCorrect,
            wrongAnswers = totalWrong,
            attempts = totalAttempts,
            progressPercentage = progressPercentage,
            level = Mathf.Max(1, currentLevel),
            durationSeconds = durationSeconds,
            lastCheckpoint = lastCheckpoint,
            levelsPlayed = levelDataList.Count,
            playedLevels = playedLevels.ToArray(),
            levelData = levelDataList.ToArray(),
            exitReason = exitReason
        };
    }

    private void SendExitPayloadToNative(string jsonPayload)
    {
        if (SceneManagerScript.Instance != null)
        {
            SceneManagerScript.Instance.BackToReactNative();
        }
        else
        {
            Debug.LogWarning("[Lab3Manager] SceneManagerScript.Instance not found; payload logged only.");
        }
    }

    public void ClearSavedLab3Data()
    {
        List<int> played = GetSavedPlayedLevels();
        foreach (int lvl in played)
        {
            PlayerPrefs.DeleteKey(LevelResultPrefsPrefix + lvl);
        }

        PlayerPrefs.DeleteKey(PlayedLevelsPrefsKey);
        PlayerPrefs.Save();
        Debug.Log("[Lab3Manager] Cleared saved Lab3 PlayerPrefs data.");
    }
}
