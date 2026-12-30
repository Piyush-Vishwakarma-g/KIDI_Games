using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class SceneManagerScript : MonoBehaviour
{
    public static SceneManagerScript Instance { get; private set; }
    public const string GameSessionPayloadPrefsKey = "GAME_SESSION_EXIT_PAYLOAD";
    private const string CubeLevelResultPrefsPrefix = "CUBE_LEVEL_RESULT_";
    private const string BagLevelResultPrefsPrefix = "BAG_LEVEL_RESULT_";
    private const string TrainLevelResultPrefsPrefix = "TRAIN_LEVEL_RESULT_";
    private const string AvatarLevelResultPrefsPrefix = "AVATAR_LEVEL_RESULT_";
    private const string RobotLevelResultPrefsPrefix = "ROBOT_LEVEL_RESULT_";
    private const string MazeLevelResultPrefsPrefix = "MAZE_LEVEL_RESULT_";
    private const string FinanceLevelResultPrefsPrefix = "FINANCE_LEVEL_RESULT_";
    private const string ChemistryLab1LevelResultPrefsPrefix = "CHEMISTRY_LAB1_LEVEL_RESULT_";
    public const string Lab4LevelResultPrefsPrefix = "CHEMISTRY_LAB4_LEVEL_RESULT_";
    private const int CubeLevelCount = 5;
    private const int BagLevelCount = 1;
    private const int TrainLevelCount = 5;
    private const int AvatarLevelCount = 1;
    private const int RobotLevelCount = 1;
    private const int MazeLevelCount = 1;
    private const int FinanceLevelCount = 1;
    private const int Lab4LevelCount = 1;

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
        // BackToReactNative must send live/session-calculated data rather than an old saved payload.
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
        for (int level = 1; level <= CubeLevelCount; level++)
        {
            PlayerPrefs.DeleteKey(CubeLevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= TrainLevelCount; level++)
        {
            PlayerPrefs.DeleteKey(TrainLevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= BagLevelCount; level++)
        {
            PlayerPrefs.DeleteKey(BagLevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= AvatarLevelCount; level++)
        {
            PlayerPrefs.DeleteKey(AvatarLevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= RobotLevelCount; level++)
        {
            PlayerPrefs.DeleteKey(RobotLevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= MazeLevelCount; level++)
        {
            PlayerPrefs.DeleteKey(MazeLevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= FinanceLevelCount; level++)
        {
            PlayerPrefs.DeleteKey(FinanceLevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= 1; level++)
        {
            PlayerPrefs.DeleteKey(ChemistryLab1LevelResultPrefsPrefix + level);
        }
        for (int level = 1; level <= Lab4LevelCount; level++)
        {
            PlayerPrefs.DeleteKey(Lab4LevelResultPrefsPrefix + level);
        }
        PlayerPrefs.Save();
    }

    public void SaveChemistryLab4LevelResult(
        int level,
        int score,
        int correctAnswers,
        int wrongAnswers,
        int attempts)
    {
        SaveSingleLevelResult(
            Lab4LevelResultPrefsPrefix,
            Lab4LevelCount,
            "Chemistry Lab4 1",
            level,
            score,
            correctAnswers,
            wrongAnswers,
            attempts);
    }

    public void SaveChemistryLab1LevelResult(
        int level,
        int score,
        int correctAnswers,
        int wrongAnswers,
        int attempts)
    {
        if (level < 1 || level > 1)
        {
            Debug.LogWarning($"[SceneManagerScript] Invalid Chemistry Lab1 level {level}.");
            return;
        }

        CubeLevelResult result = new CubeLevelResult
        {
            level = level,
            score = Mathf.Clamp(score, 0, 25),
            correctAnswers = Mathf.Max(0, correctAnswers),
            wrongAnswers = Mathf.Max(0, wrongAnswers),
            attempts = Mathf.Max(0, attempts)
        };

        string json = JsonUtility.ToJson(result);
        PlayerPrefs.SetString(ChemistryLab1LevelResultPrefsPrefix + level, json);
        PlayerPrefs.Save();
        Debug.Log($"[SceneManagerScript] Saved Chemistry Lab1 level result: key={ChemistryLab1LevelResultPrefsPrefix + level}, json={json}");
    }

    public void SaveRobotLevelResult(int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        SaveSingleLevelResult(RobotLevelResultPrefsPrefix, RobotLevelCount, "Robot", level, score, correctAnswers, wrongAnswers, attempts);
    }

    public void SaveMazeLevelResult(int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        SaveSingleLevelResult(MazeLevelResultPrefsPrefix, MazeLevelCount, "Maze", level, score, correctAnswers, wrongAnswers, attempts);
    }

    public void SaveFinanceLevelResult(int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        SaveSingleLevelResult(FinanceLevelResultPrefsPrefix, FinanceLevelCount, "Finance", level, score, correctAnswers, wrongAnswers, attempts);
    }

    private void SaveSingleLevelResult(string prefix, int levelCount, string sceneLabel, int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        if (level < 1 || level > levelCount)
        {
            Debug.LogWarning($"[SceneManagerScript] Invalid {sceneLabel} level {level}; save ignored.");
            return;
        }

        CubeLevelResult result = new CubeLevelResult
        {
            level = level,
            score = Mathf.Clamp(score, 0, 25),
            correctAnswers = Mathf.Max(0, correctAnswers),
            wrongAnswers = Mathf.Max(0, wrongAnswers),
            attempts = Mathf.Max(0, attempts)
        };
        string json = JsonUtility.ToJson(result);
        PlayerPrefs.SetString(prefix + level, json);
        PlayerPrefs.Save();
        Debug.Log($"[SceneManagerScript] Saved {sceneLabel} level result: key={prefix + level}, json={json}");
    }

    public void SaveAvatarLevelResult(int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        if (level < 1 || level > AvatarLevelCount)
        {
            Debug.LogWarning($"[SceneManagerScript] Invalid Avatar level {level}; save ignored.");
            return;
        }

        CubeLevelResult result = new CubeLevelResult
        {
            level = level,
            score = Mathf.Clamp(score, 0, 25),
            correctAnswers = Mathf.Max(0, correctAnswers),
            wrongAnswers = Mathf.Max(0, wrongAnswers),
            attempts = Mathf.Max(0, attempts)
        };

        string json = JsonUtility.ToJson(result);
        PlayerPrefs.SetString(AvatarLevelResultPrefsPrefix + level, json);
        PlayerPrefs.Save();
        Debug.Log($"[SceneManagerScript] Saved Avatar level result: key={AvatarLevelResultPrefsPrefix + level}, json={json}");
    }

    public void SaveTrainLevelResult(int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        if (level < 1 || level > TrainLevelCount)
        {
            Debug.LogWarning($"[SceneManagerScript] Invalid Train level {level}; save ignored.");
            return;
        }

        CubeLevelResult result = new CubeLevelResult
        {
            level = level,
            score = Mathf.Clamp(score, 0, 20),
            correctAnswers = Mathf.Max(0, correctAnswers),
            wrongAnswers = Mathf.Max(0, wrongAnswers),
            attempts = Mathf.Max(0, attempts)
        };

        string json = JsonUtility.ToJson(result);
        PlayerPrefs.SetString(TrainLevelResultPrefsPrefix + level, json);
        PlayerPrefs.Save();
        Debug.Log($"[SceneManagerScript] Saved Train level result: key={TrainLevelResultPrefsPrefix + level}, json={json}");
    }

    public void SaveBagLevelResult(int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        if (level < 1 || level > BagLevelCount)
        {
            Debug.LogWarning($"[SceneManagerScript] Invalid Bag level {level}; save ignored.");
            return;
        }

        CubeLevelResult result = new CubeLevelResult
        {
            level = level,
            score = Mathf.Clamp(score, 0, 25),
            correctAnswers = Mathf.Max(0, correctAnswers),
            wrongAnswers = Mathf.Max(0, wrongAnswers),
            attempts = Mathf.Max(0, attempts)
        };

        string json = JsonUtility.ToJson(result);
        PlayerPrefs.SetString(BagLevelResultPrefsPrefix + level, json);
        PlayerPrefs.Save();
        Debug.Log($"[SceneManagerScript] Saved Bag level result: key={BagLevelResultPrefsPrefix + level}, json={json}");
    }

    public void SaveCubeLevelResult(int level, int score, int correctAnswers, int wrongAnswers, int attempts)
    {
        if (level < 1 || level > CubeLevelCount)
        {
            return;
        }

        CubeLevelResult result = new CubeLevelResult
        {
            level = level,
            score = Mathf.Clamp(score, 0, 25),
            correctAnswers = Mathf.Max(0, correctAnswers),
            wrongAnswers = Mathf.Max(0, wrongAnswers),
            attempts = Mathf.Max(0, attempts)
        };

        PlayerPrefs.SetString(CubeLevelResultPrefsPrefix + level, JsonUtility.ToJson(result));
        PlayerPrefs.Save();
    }

    private CubeLevelResult GetCubeLevelResult(int level)
    {
        string key = CubeLevelResultPrefsPrefix + level;
        if (!PlayerPrefs.HasKey(key))
        {
            return null;
        }

        return JsonUtility.FromJson<CubeLevelResult>(PlayerPrefs.GetString(key));
    }

    private CubeLevelResult GetBagLevelResult(int level)
    {
        string key = BagLevelResultPrefsPrefix + level;
        if (!PlayerPrefs.HasKey(key))
        {
            return null;
        }

        return JsonUtility.FromJson<CubeLevelResult>(PlayerPrefs.GetString(key));
    }

    private CubeLevelResult GetChemistryLab1LevelResult(int level)
    {
        string key = ChemistryLab1LevelResultPrefsPrefix + level;
        return PlayerPrefs.HasKey(key)
            ? JsonUtility.FromJson<CubeLevelResult>(PlayerPrefs.GetString(key))
            : null;
    }

    private CubeLevelResult GetChemistryLab4LevelResult(int level)
    {
        return GetSingleLevelResult(Lab4LevelResultPrefsPrefix, level);
    }

    private CubeLevelResult GetTrainLevelResult(int level)
    {
        string key = TrainLevelResultPrefsPrefix + level;
        if (!PlayerPrefs.HasKey(key))
        {
            return null;
        }

        return JsonUtility.FromJson<CubeLevelResult>(PlayerPrefs.GetString(key));
    }

    private CubeLevelResult GetAvatarLevelResult(int level)
    {
        string key = AvatarLevelResultPrefsPrefix + level;
        if (!PlayerPrefs.HasKey(key))
        {
            return null;
        }

        return JsonUtility.FromJson<CubeLevelResult>(PlayerPrefs.GetString(key));
    }

    private CubeLevelResult GetSingleLevelResult(string prefix, int level)
    {
        string key = prefix + level;
        return PlayerPrefs.HasKey(key)
            ? JsonUtility.FromJson<CubeLevelResult>(PlayerPrefs.GetString(key))
            : null;
    }

    private string BuildGameSessionExitJson(string exitReason)
    {
        string activeSceneName = SceneManager.GetActiveScene().name;
        GameManager.GameSessionMetrics metrics = GetSessionMetrics(activeSceneName);

        bool isCompleted = metrics.isCompleted;
        string status = isCompleted ? "completed" : "in_progress";
        string resolvedExitReason = isCompleted ? "completed" : exitReason;

        CubeLevelResult[] levelData = null;
        int[] playedLevels = null;
        int levelsPlayed = 0;
        int cubeAggregateScore = metrics.score;
        int payloadCorrectAnswers = metrics.correctAnswers;
        int payloadWrongAnswers = metrics.wrongAnswers;
        int payloadAttempts = metrics.attempts;
        int payloadLastCheckpoint = metrics.lastCheckpoint;

        if (activeSceneName == "CubeGame")
        {
            System.Collections.Generic.List<CubeLevelResult> savedLevels =
                new System.Collections.Generic.List<CubeLevelResult>();
            System.Collections.Generic.List<int> playedLevelNumbers =
                new System.Collections.Generic.List<int>();
            cubeAggregateScore = 0;

            for (int level = 1; level <= CubeLevelCount; level++)
            {
                CubeLevelResult result = GetCubeLevelResult(level);
                if (result != null)
                {
                    savedLevels.Add(result);
                    playedLevelNumbers.Add(level);
                }
            }

            int currentLevel = Mathf.Clamp(metrics.level, 1, CubeLevelCount);
            CubeLevelResult currentSavedResult = GetCubeLevelResult(currentLevel);
            bool currentNeedsLiveResult =
                GameManager.instance != null && GameManager.instance.IsLevelProgressDirty();

            if (currentNeedsLiveResult || currentSavedResult == null)
            {
                if (!playedLevelNumbers.Contains(currentLevel))
                {
                    playedLevelNumbers.Add(currentLevel);
                }

                if (GameManager.instance != null)
                {
                    int levelCorrectAnswers;
                    int levelWrongAnswers;
                    int levelAttempts;
                    GameManager.instance.GetCurrentLevelMetrics(
                        out levelCorrectAnswers,
                        out levelWrongAnswers,
                        out levelAttempts);
                    CubeLevelResult liveResult = new CubeLevelResult
                    {
                        level = currentLevel,
                        score = GameManager.instance.GetCurrentLevelScore(),
                        correctAnswers = levelCorrectAnswers,
                        wrongAnswers = levelWrongAnswers,
                        attempts = levelAttempts
                    };

                    savedLevels.RemoveAll(result => result.level == currentLevel);
                    savedLevels.Add(liveResult);
                }
            }

            playedLevelNumbers.Sort();
            savedLevels.Sort((left, right) => left.level.CompareTo(right.level));
            levelData = savedLevels.ToArray();
            playedLevels = playedLevelNumbers.ToArray();
            levelsPlayed = playedLevels.Length;
            cubeAggregateScore = 0;
            payloadCorrectAnswers = 0;
            payloadWrongAnswers = 0;
            payloadAttempts = 0;
            payloadLastCheckpoint = 0;

            foreach (CubeLevelResult result in levelData)
            {
                cubeAggregateScore += result.score;
                payloadCorrectAnswers += result.correctAnswers;
                payloadWrongAnswers += result.wrongAnswers;
                payloadAttempts += result.attempts;
                payloadLastCheckpoint += result.correctAnswers;
            }
        }
        else if (activeSceneName == "TrainGame")
        {
            System.Collections.Generic.List<CubeLevelResult> savedLevels =
                new System.Collections.Generic.List<CubeLevelResult>();
            System.Collections.Generic.List<int> playedLevelNumbers =
                new System.Collections.Generic.List<int>();
            cubeAggregateScore = 0;

            for (int level = 1; level <= TrainLevelCount; level++)
            {
                CubeLevelResult result = GetTrainLevelResult(level);
                if (result != null)
                {
                    savedLevels.Add(result);
                    playedLevelNumbers.Add(level);
                }
            }

            int currentLevel = Mathf.Clamp(metrics.level, 1, TrainLevelCount);
            CubeLevelResult currentSavedResult = GetTrainLevelResult(currentLevel);
            bool currentNeedsLiveResult =
                TrainGameManager.instance != null && TrainGameManager.instance.IsLevelProgressDirty();

            if (currentNeedsLiveResult || currentSavedResult == null)
            {
                if (!playedLevelNumbers.Contains(currentLevel))
                {
                    playedLevelNumbers.Add(currentLevel);
                }

                if (TrainGameManager.instance != null)
                {
                    int levelCorrectAnswers;
                    int levelWrongAnswers;
                    int levelAttempts;
                    TrainGameManager.instance.GetCurrentLevelMetrics(
                        out levelCorrectAnswers,
                        out levelWrongAnswers,
                        out levelAttempts);
                    CubeLevelResult liveResult = new CubeLevelResult
                    {
                        level = currentLevel,
                        score = TrainGameManager.instance.GetCurrentLevelScore(),
                        correctAnswers = levelCorrectAnswers,
                        wrongAnswers = levelWrongAnswers,
                        attempts = levelAttempts
                    };
                    savedLevels.RemoveAll(result => result.level == currentLevel);
                    savedLevels.Add(liveResult);
                }
            }

            playedLevelNumbers.Sort();
            savedLevels.Sort((left, right) => left.level.CompareTo(right.level));
            levelData = savedLevels.ToArray();
            playedLevels = playedLevelNumbers.ToArray();
            levelsPlayed = playedLevels.Length;
            cubeAggregateScore = 0;
            payloadCorrectAnswers = 0;
            payloadWrongAnswers = 0;
            payloadAttempts = 0;
            payloadLastCheckpoint = 0;

            foreach (CubeLevelResult result in levelData)
            {
                cubeAggregateScore += result.score;
                payloadCorrectAnswers += result.correctAnswers;
                payloadWrongAnswers += result.wrongAnswers;
                payloadAttempts += result.attempts;
                payloadLastCheckpoint += result.correctAnswers;
            }
        }
        else if (activeSceneName == "AvatarGame")
        {
            System.Collections.Generic.List<CubeLevelResult> savedLevels =
                new System.Collections.Generic.List<CubeLevelResult>();
            CubeLevelResult savedResult = GetAvatarLevelResult(1);
            bool needsLiveResult =
                AvatarGameManager.Instance != null && AvatarGameManager.Instance.IsLevelProgressDirty();

            if (savedResult != null)
            {
                savedLevels.Add(savedResult);
            }

            if (needsLiveResult || savedResult == null)
            {
                if (AvatarGameManager.Instance != null)
                {
                    int levelCorrectAnswers;
                    int levelWrongAnswers;
                    int levelAttempts;
                    AvatarGameManager.Instance.GetCurrentLevelMetrics(
                        out levelCorrectAnswers,
                        out levelWrongAnswers,
                        out levelAttempts);
                    CubeLevelResult liveResult = new CubeLevelResult
                    {
                        level = 1,
                        score = AvatarGameManager.Instance.GetCurrentLevelScore(),
                        correctAnswers = levelCorrectAnswers,
                        wrongAnswers = levelWrongAnswers,
                        attempts = levelAttempts
                    };
                    savedLevels.RemoveAll(result => result.level == 1);
                    savedLevels.Add(liveResult);
                }
            }

            savedLevels.Sort((left, right) => left.level.CompareTo(right.level));
            levelData = savedLevels.ToArray();
            playedLevels = levelData.Length > 0 ? new int[] { 1 } : null;
            levelsPlayed = playedLevels != null ? playedLevels.Length : 0;
            cubeAggregateScore = 0;
            payloadCorrectAnswers = 0;
            payloadWrongAnswers = 0;
            payloadAttempts = 0;
            payloadLastCheckpoint = 0;

            foreach (CubeLevelResult result in levelData)
            {
                cubeAggregateScore += result.score;
                payloadCorrectAnswers += result.correctAnswers;
                payloadWrongAnswers += result.wrongAnswers;
                payloadAttempts += result.attempts;
                payloadLastCheckpoint += result.correctAnswers;
            }
        }
        else if (activeSceneName == "Robot")
        {
            AddSingleSceneLevelResult(
                savedLevels: ref levelData,
                playedLevelsOut: ref playedLevels,
                levelsPlayedOut: ref levelsPlayed,
                aggregateScoreOut: ref cubeAggregateScore,
                correctOut: ref payloadCorrectAnswers,
                wrongOut: ref payloadWrongAnswers,
                attemptsOut: ref payloadAttempts,
                checkpointOut: ref payloadLastCheckpoint,
                savedResult: GetSingleLevelResult(RobotLevelResultPrefsPrefix, 1),
                managerLiveAvailable: RectTransformLerp.Instance != null,
                liveCorrect: RectTransformLerp.Instance != null ? GetRobotCorrect() : 0,
                liveWrong: 0,
                liveAttempts: RectTransformLerp.Instance != null ? GetRobotCorrect() : 0,
                liveScore: RectTransformLerp.Instance != null ? RectTransformLerp.Instance.GetCurrentLevelScore() : 0);
        }
        else if (activeSceneName == "MazeTraverse")
        {
            AddSingleSceneLevelResult(
                savedLevels: ref levelData,
                playedLevelsOut: ref playedLevels,
                levelsPlayedOut: ref levelsPlayed,
                aggregateScoreOut: ref cubeAggregateScore,
                correctOut: ref payloadCorrectAnswers,
                wrongOut: ref payloadWrongAnswers,
                attemptsOut: ref payloadAttempts,
                checkpointOut: ref payloadLastCheckpoint,
                savedResult: GetSingleLevelResult(MazeLevelResultPrefsPrefix, 1),
                managerLiveAvailable: MazeTraverseManager.instance != null,
                liveCorrect: MazeTraverseManager.instance != null ? MazeTraverseManager.instance.GetCompletedCount() : 0,
                liveWrong: 0,
                liveAttempts: MazeTraverseManager.instance != null ? MazeTraverseManager.instance.GetCompletedCount() : 0,
                liveScore: MazeTraverseManager.instance != null ? MazeTraverseManager.instance.GetCurrentLevelScore() : 0);
        }
        else if (activeSceneName == "Finance")
        {
            CubeLevelResult savedResult = GetSingleLevelResult(FinanceLevelResultPrefsPrefix, 1);
            bool liveAvailable = FinanceManager.Instance != null;
            int liveCorrect = 0;
            int liveWrong = 0;
            int liveAttempts = 0;
            if (liveAvailable)
            {
                FinanceManager.Instance.GetCurrentLevelMetrics(out liveCorrect, out liveWrong, out liveAttempts);
            }
            AddSingleSceneLevelResult(
                savedLevels: ref levelData,
                playedLevelsOut: ref playedLevels,
                levelsPlayedOut: ref levelsPlayed,
                aggregateScoreOut: ref cubeAggregateScore,
                correctOut: ref payloadCorrectAnswers,
                wrongOut: ref payloadWrongAnswers,
                attemptsOut: ref payloadAttempts,
                checkpointOut: ref payloadLastCheckpoint,
                savedResult: savedResult,
                managerLiveAvailable: liveAvailable,
                liveCorrect: liveCorrect,
                liveWrong: liveWrong,
                liveAttempts: liveAttempts,
                liveScore: liveAvailable ? FinanceManager.Instance.GetCurrentLevelScore() : 0);
        }
        else if (activeSceneName == "Lab1")
        {
            System.Collections.Generic.List<CubeLevelResult> savedLevels =
                new System.Collections.Generic.List<CubeLevelResult>();
            CubeLevelResult savedResult = GetChemistryLab1LevelResult(1);
            bool needsLiveResult =
                ChemistryLab1Manager.instance != null &&
                ChemistryLab1Manager.instance.IsLevelProgressDirty();

            if (savedResult != null)
            {
                savedLevels.Add(savedResult);
            }

            if (needsLiveResult || savedResult == null)
            {
                if (ChemistryLab1Manager.instance != null)
                {
                    int levelCorrectAnswers;
                    int levelWrongAnswers;
                    int levelAttempts;
                    ChemistryLab1Manager.instance.GetCurrentLevelMetrics(
                        out levelCorrectAnswers,
                        out levelWrongAnswers,
                        out levelAttempts);
                    CubeLevelResult liveResult = new CubeLevelResult
                    {
                        level = 1,
                        score = ChemistryLab1Manager.instance.GetCurrentLevelScore(),
                        correctAnswers = levelCorrectAnswers,
                        wrongAnswers = levelWrongAnswers,
                        attempts = levelAttempts
                    };

                    savedLevels.RemoveAll(result => result.level == 1);
                    savedLevels.Add(liveResult);
                }
            }

            savedLevels.Sort((left, right) => left.level.CompareTo(right.level));
            levelData = savedLevels.ToArray();
            playedLevels = levelData.Length > 0 ? new int[] { 1 } : null;
            levelsPlayed = playedLevels != null ? playedLevels.Length : 0;
            cubeAggregateScore = 0;
            payloadCorrectAnswers = 0;
            payloadWrongAnswers = 0;
            payloadAttempts = 0;
            payloadLastCheckpoint = 0;

            foreach (CubeLevelResult result in levelData)
            {
                cubeAggregateScore += result.score;
                payloadCorrectAnswers += result.correctAnswers;
                payloadWrongAnswers += result.wrongAnswers;
                payloadAttempts += result.attempts;
                payloadLastCheckpoint += result.correctAnswers;
            }
        }
        else if (activeSceneName == "Lab4 1")
        {
            System.Collections.Generic.List<CubeLevelResult> savedLevels =
                new System.Collections.Generic.List<CubeLevelResult>();
            System.Collections.Generic.List<int> playedLevelNumbers =
                new System.Collections.Generic.List<int>();

            for (int level = 1; level <= Lab4LevelCount; level++)
            {
                CubeLevelResult result = GetChemistryLab4LevelResult(level);
                if (result != null)
                {
                    savedLevels.Add(result);
                    playedLevelNumbers.Add(level);
                }
            }

            int currentLevel = Mathf.Clamp(metrics.level > 0 ? metrics.level : 1, 1, Lab4LevelCount);
            CubeLevelResult currentSavedResult = GetChemistryLab4LevelResult(currentLevel);
            bool currentNeedsLiveResult =
                Lab4TitleDataManager.instance != null &&
                Lab4TitleDataManager.instance.IsLevelProgressDirty();

            if (currentNeedsLiveResult || currentSavedResult == null)
            {
                if (Lab4TitleDataManager.instance != null)
                {
                    if (!playedLevelNumbers.Contains(currentLevel))
                    {
                        playedLevelNumbers.Add(currentLevel);
                    }

                    int levelCorrectAnswers;
                    int levelWrongAnswers;
                    int levelAttempts;
                    Lab4TitleDataManager.instance.GetCurrentLevelMetrics(
                        out levelCorrectAnswers,
                        out levelWrongAnswers,
                        out levelAttempts);
                    CubeLevelResult liveResult = new CubeLevelResult
                    {
                        level = currentLevel,
                        score = Lab4TitleDataManager.instance.GetCurrentLevelScore(),
                        correctAnswers = levelCorrectAnswers,
                        wrongAnswers = levelWrongAnswers,
                        attempts = levelAttempts
                    };

                    savedLevels.RemoveAll(result => result.level == currentLevel);
                    savedLevels.Add(liveResult);
                }
            }

            if (savedLevels.Count == 0)
            {
                CubeLevelResult defaultResult = new CubeLevelResult
                {
                    level = 1,
                    score = 0,
                    correctAnswers = 0,
                    wrongAnswers = 0,
                    attempts = 0
                };
                SaveChemistryLab4LevelResult(1, 0, 0, 0, 0);
                savedLevels.Add(defaultResult);
                if (!playedLevelNumbers.Contains(1))
                {
                    playedLevelNumbers.Add(1);
                }
                Debug.Log("[SceneManagerScript] No saved Lab4 1 level found; defaulted and saved level 1 in PlayerPrefs.");
            }

            playedLevelNumbers.Sort();
            savedLevels.Sort((left, right) => left.level.CompareTo(right.level));
            levelData = savedLevels.ToArray();
            playedLevels = playedLevelNumbers.Count > 0 ? playedLevelNumbers.ToArray() : new int[] { 1 };
            levelsPlayed = playedLevels.Length;
            cubeAggregateScore = 0;
            payloadCorrectAnswers = 0;
            payloadWrongAnswers = 0;
            payloadAttempts = 0;
            payloadLastCheckpoint = 0;

            foreach (CubeLevelResult result in levelData)
            {
                cubeAggregateScore += result.score;
                payloadCorrectAnswers += result.correctAnswers;
                payloadWrongAnswers += result.wrongAnswers;
                payloadAttempts += result.attempts;
                payloadLastCheckpoint += result.correctAnswers;
            }
        }
        else if (activeSceneName == "BagGame")
        {
            System.Collections.Generic.List<CubeLevelResult> savedLevels =
                new System.Collections.Generic.List<CubeLevelResult>();
            CubeLevelResult savedResult = GetBagLevelResult(1);
            bool needsLiveResult =
                BagGameManager.instance != null && BagGameManager.instance.IsLevelProgressDirty();

            if (savedResult != null)
            {
                savedLevels.Add(savedResult);
            }

            if (needsLiveResult || savedResult == null)
            {
                if (BagGameManager.instance != null)
                {
                    int levelCorrectAnswers;
                    int levelWrongAnswers;
                    int levelAttempts;
                    BagGameManager.instance.GetCurrentLevelMetrics(
                        out levelCorrectAnswers,
                        out levelWrongAnswers,
                        out levelAttempts);
                    CubeLevelResult liveResult = new CubeLevelResult
                    {
                        level = 1,
                        score = BagGameManager.instance.GetCurrentLevelScore(),
                        correctAnswers = levelCorrectAnswers,
                        wrongAnswers = levelWrongAnswers,
                        attempts = levelAttempts
                    };

                    savedLevels.RemoveAll(result => result.level == 1);
                    savedLevels.Add(liveResult);
                }
            }

            savedLevels.Sort((left, right) => left.level.CompareTo(right.level));
            levelData = savedLevels.ToArray();
            playedLevels = levelData.Length > 0 ? new int[] { 1 } : null;
            levelsPlayed = playedLevels != null ? playedLevels.Length : 0;
            cubeAggregateScore = 0;
            payloadCorrectAnswers = 0;
            payloadWrongAnswers = 0;
            payloadAttempts = 0;
            payloadLastCheckpoint = 0;

            foreach (CubeLevelResult result in levelData)
            {
                cubeAggregateScore += result.score;
                payloadCorrectAnswers += result.correctAnswers;
                payloadWrongAnswers += result.wrongAnswers;
                payloadAttempts += result.attempts;
                payloadLastCheckpoint += result.correctAnswers;
            }
        }

        if (activeSceneName == "AvatarGame" && payloadCorrectAnswers > 0)
        {
            isCompleted = true;
            status = "completed";
            resolvedExitReason = "completed";
        }

        GameSessionExitPayload payload = new GameSessionExitPayload
        {
            type = "GAME_SESSION_EXIT",
            sceneName = activeSceneName,
            status = status,
            score = activeSceneName == "CubeGame" || activeSceneName == "TrainGame" || activeSceneName == "BagGame" || activeSceneName == "AvatarGame" || activeSceneName == "Robot" || activeSceneName == "MazeTraverse" || activeSceneName == "Finance" || activeSceneName == "Lab1" || activeSceneName == "Lab4 1"
                ? Mathf.Clamp(cubeAggregateScore, 0, 100)
                : metrics.score,
            totalQuestions = activeSceneName == "Lab4 1"
                ? Mathf.Max(1, metrics.totalQuestions)
                : metrics.totalQuestions,
            correctAnswers = payloadCorrectAnswers,
            wrongAnswers = payloadWrongAnswers,
            attempts = payloadAttempts,
            progressPercentage = activeSceneName == "CubeGame" || activeSceneName == "TrainGame"
                ? Mathf.Clamp(cubeAggregateScore, 0, 100)
                : activeSceneName == "BagGame"
                    ? Mathf.Clamp(metrics.progressPercentage, 0, 100)
                    : activeSceneName == "AvatarGame"
                        ? (payloadCorrectAnswers > 0 ? 100 : 0)
                        : activeSceneName == "Robot" || activeSceneName == "MazeTraverse" || activeSceneName == "Finance" || activeSceneName == "Lab1"
                            ? Mathf.Clamp(metrics.progressPercentage, 0, 100)
                            : activeSceneName == "Lab4 1"
                                ? Mathf.Clamp(metrics.progressPercentage > 0 ? metrics.progressPercentage : Mathf.RoundToInt(cubeAggregateScore * 100f / (Lab4LevelCount * 25f)), 0, 100)
                                : metrics.progressPercentage,
            level = activeSceneName == "Lab4 1"
                ? Mathf.Max(1, metrics.level)
                : metrics.level,
            durationSeconds = metrics.durationSeconds,
            lastCheckpoint = payloadLastCheckpoint,
            levelsPlayed = levelsPlayed,
            playedLevels = playedLevels,
            levelData = levelData,
            exitReason = resolvedExitReason
        };

        string payloadJson = JsonUtility.ToJson(payload);
        Debug.Log($"[SceneManagerScript] Back/native payload calculated for {activeSceneName}: score={payload.score}, progress={payload.progressPercentage}, correct={payload.correctAnswers}, wrong={payload.wrongAnswers}, attempts={payload.attempts}, levelsPlayed={payload.levelsPlayed}");
        Debug.Log($"[SceneManagerScript] Game session exit payload: {payloadJson}");
        return payloadJson;
    }

    private int GetRobotCorrect()
    {
        int correct;
        RectTransformLerp.Instance.GetCurrentLevelMetrics(out correct, out _, out _);
        return correct;
    }

    private void AddSingleSceneLevelResult(
        ref CubeLevelResult[] savedLevels,
        ref int[] playedLevelsOut,
        ref int levelsPlayedOut,
        ref int aggregateScoreOut,
        ref int correctOut,
        ref int wrongOut,
        ref int attemptsOut,
        ref int checkpointOut,
        CubeLevelResult savedResult,
        bool managerLiveAvailable,
        int liveCorrect,
        int liveWrong,
        int liveAttempts,
        int liveScore)
    {
        System.Collections.Generic.List<CubeLevelResult> results =
            new System.Collections.Generic.List<CubeLevelResult>();
        if (savedResult != null)
        {
            results.Add(savedResult);
        }

        if (managerLiveAvailable && (savedResult == null || liveCorrect > 0))
        {
            results.RemoveAll(result => result.level == 1);
            results.Add(new CubeLevelResult
            {
                level = 1,
                score = liveScore,
                correctAnswers = liveCorrect,
                wrongAnswers = liveWrong,
                attempts = liveAttempts
            });
        }

        results.Sort((left, right) => left.level.CompareTo(right.level));
        savedLevels = results.ToArray();
        playedLevelsOut = savedLevels.Length > 0 ? new int[] { 1 } : null;
        levelsPlayedOut = playedLevelsOut != null ? playedLevelsOut.Length : 0;
        aggregateScoreOut = 0;
        correctOut = 0;
        wrongOut = 0;
        attemptsOut = 0;
        checkpointOut = 0;
        foreach (CubeLevelResult result in savedLevels)
        {
            aggregateScoreOut += result.score;
            correctOut += result.correctAnswers;
            wrongOut += result.wrongAnswers;
            attemptsOut += result.attempts;
            checkpointOut += result.correctAnswers;
        }
    }

    private GameManager.GameSessionMetrics GetSessionMetrics(string sceneName)
    {
        if (sceneName == "Lab4 1")
        {
            return Lab4TitleDataManager.instance != null
                ? Lab4TitleDataManager.instance.GetSessionMetrics()
                : default;
        }
        if (sceneName == "Lab1")
        {
            return ChemistryLab1Manager.instance != null
                ? ChemistryLab1Manager.instance.GetSessionMetrics()
                : default;
        }
        if (sceneName == "BagGame")
        {
            return BagGameManager.instance != null
                ? BagGameManager.instance.GetSessionMetrics()
                : default;
        }
        if (sceneName == "TrainGame")
        {
            return TrainGameManager.instance != null
                ? TrainGameManager.instance.GetSessionMetrics()
                : default;
        }
        if (sceneName == "AvatarGame")
        {
            return AvatarGameManager.Instance != null
                ? AvatarGameManager.Instance.GetSessionMetrics()
                : default;
        }
        if (sceneName == "Robot")
        {
            return RectTransformLerp.Instance != null
                ? RectTransformLerp.Instance.GetSessionMetrics()
                : default;
        }
        if (sceneName == "MazeTraverse")
        {
            return MazeTraverseManager.instance != null
                ? MazeTraverseManager.instance.GetSessionMetrics()
                : default;
        }
        if (sceneName == "Finance")
        {
            return FinanceManager.Instance != null
                ? FinanceManager.Instance.GetSessionMetrics()
                : default;
        }

        return GameManager.instance != null
            ? GameManager.instance.GetSessionMetrics()
            : default;
    }

    [Serializable]
    private class CubeLevelResult
    {
        public int level;
        public int score;
        public int correctAnswers;
        public int wrongAnswers;
        public int attempts;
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
        public int levelsPlayed;
        public int[] playedLevels;
        public CubeLevelResult[] levelData;
        public string exitReason;
    }

    
}