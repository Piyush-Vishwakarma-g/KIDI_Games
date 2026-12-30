using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Lab4TitleDataManager : MonoBehaviour
{
    public static Lab4TitleDataManager instance;

    public const int Lab4LevelCount = 1;
    private const int ExperimentStepCount = 4;

    [Header("Optional Overrides (falls back to Lab4Manager.instance)")]
    [SerializeField] private Lab4Manager lab4Manager;
    [SerializeField] private GameObject backBtnLevelUPObj;
    [SerializeField] private Button backBtn;

    [Header("Level Settings")]
    [SerializeField] private int currentLevel = 1;
    [SerializeField] private bool reloadSceneOnLevelUpBack = true;

    private Button levelUpBackButton;
    private Button wiredBackButton;

    private int correctAnswers;
    private int wrongAnswers;
    private int levelCorrectAnswers;
    private int levelWrongAnswers;
    private bool levelProgressDirty;
    private bool levelCompleted;
    private float sessionStartTime;

    private bool[] safetySlotInitialActive;
    private bool[] safetySlotCompleted;
    private bool initialBeakerActive;
    private bool initialFlaskActive;
    private bool initialHotplateFlaskActive;
    private bool initialGreatObjActive;
    private bool lastTryObjActive;

    private bool cubeToBeakerCompleted;
    private bool beakerToFlaskCompleted;
    private bool flaskToHotplateCompleted;
    private bool reactionStepCompleted;
    private bool greatObjHandled;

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
        if (lab4Manager == null)
        {
            lab4Manager = Lab4Manager.instance;
        }

        currentLevel = Mathf.Clamp(currentLevel, 1, Lab4LevelCount);
        correctAnswers = 0;
        wrongAnswers = 0;
        ResetLevelProgress();
        sessionStartTime = Time.realtimeSinceStartup;

        CaptureInitialObjectStates();
        WireButtons();

        Debug.Log(
            $"[Lab4TitleDataManager] Start - Lab4 1 level {currentLevel} state initialized. " +
            $"totalQuestions={GetTotalQuestions()}");
    }

    private void Update()
    {
        if (lab4Manager == null)
        {
            lab4Manager = Lab4Manager.instance;
            if (lab4Manager == null)
            {
                return;
            }
            CaptureInitialObjectStates();
            WireButtons();
        }

        ObserveSafetySteps();
        ObserveExperimentSteps();
        ObserveWrongAttempt();
        ObserveLevelCompletion();
    }

    private void OnDestroy()
    {
        if (levelUpBackButton != null)
        {
            levelUpBackButton.onClick.RemoveListener(OnLevelUpBackButtonClicked);
        }

        if (wiredBackButton != null)
        {
            wiredBackButton.onClick.RemoveListener(OnBackButtonClicked);
        }

        if (instance == this)
        {
            instance = null;
        }
    }

    private void CaptureInitialObjectStates()
    {
        if (lab4Manager == null)
        {
            return;
        }

        if (lab4Manager.targetObject != null)
        {
            int slotCount = lab4Manager.targetObject.transform.childCount;
            safetySlotInitialActive = new bool[slotCount];
            safetySlotCompleted = new bool[slotCount];

            for (int i = 0; i < slotCount; i++)
            {
                Transform slot = lab4Manager.targetObject.transform.GetChild(i);
                bool indicatorActive = slot.childCount > 0 && slot.GetChild(0).gameObject.activeSelf;
                safetySlotInitialActive[i] = indicatorActive;
                safetySlotCompleted[i] = false;
            }
        }
        else
        {
            safetySlotInitialActive = new bool[0];
            safetySlotCompleted = new bool[0];
        }

        initialBeakerActive = lab4Manager.beakerCubeLiquid != null && lab4Manager.beakerCubeLiquid.activeSelf;
        initialFlaskActive = lab4Manager.flaskLiquid != null && lab4Manager.flaskLiquid.activeSelf;
        initialHotplateFlaskActive = lab4Manager.hotplateElementryFlask != null && lab4Manager.hotplateElementryFlask.activeSelf;
        initialGreatObjActive = lab4Manager.greatObj != null && lab4Manager.greatObj.activeSelf;
        lastTryObjActive = lab4Manager.tryObj != null && lab4Manager.tryObj.activeSelf;
    }

    private void WireButtons()
    {
        GameObject levelUpBtnObj = backBtnLevelUPObj != null
            ? backBtnLevelUPObj
            : (lab4Manager != null ? lab4Manager.backBtnLevelUPObj : null);

        if (levelUpBtnObj != null)
        {
            Button btn = levelUpBtnObj.GetComponent<Button>();
            if (btn != null)
            {
                if (levelUpBackButton != null)
                {
                    levelUpBackButton.onClick.RemoveListener(OnLevelUpBackButtonClicked);
                }

                levelUpBackButton = btn;
                levelUpBackButton.onClick.RemoveListener(OnLevelUpBackButtonClicked);
                levelUpBackButton.onClick.AddListener(OnLevelUpBackButtonClicked);
                Debug.Log($"[Lab4TitleDataManager] Wired backBtnLevelUPObj listener on '{levelUpBtnObj.name}'.");
            }
            else
            {
                Debug.LogWarning($"[Lab4TitleDataManager] backBtnLevelUPObj '{levelUpBtnObj.name}' has no Button component.", this);
            }
        }
        else
        {
            Debug.LogWarning("[Lab4TitleDataManager] backBtnLevelUPObj is not assigned on Lab4TitleDataManager or Lab4Manager.", this);
        }

        Button resolvedBackBtn = backBtn != null
            ? backBtn
            : (lab4Manager != null ? lab4Manager.backBtn : null);

        if (resolvedBackBtn != null)
        {
            if (wiredBackButton != null)
            {
                wiredBackButton.onClick.RemoveListener(OnBackButtonClicked);
            }

            wiredBackButton = resolvedBackBtn;
            wiredBackButton.onClick.RemoveListener(OnBackButtonClicked);
            wiredBackButton.onClick.AddListener(OnBackButtonClicked);
            Debug.Log($"[Lab4TitleDataManager] Wired backBtn listener on '{resolvedBackBtn.gameObject.name}'.");
        }
        else
        {
            Debug.LogWarning("[Lab4TitleDataManager] backBtn is not assigned on Lab4TitleDataManager or Lab4Manager.", this);
        }
    }

    private void ObserveSafetySteps()
    {
        if (lab4Manager.targetObject == null || safetySlotCompleted == null)
        {
            return;
        }

        int slotCount = Mathf.Min(
            lab4Manager.targetObject.transform.childCount,
            safetySlotCompleted.Length);

        for (int i = 0; i < slotCount; i++)
        {
            if (safetySlotCompleted[i])
            {
                continue;
            }

            Transform slot = lab4Manager.targetObject.transform.GetChild(i);
            bool indicatorActive = slot.childCount > 0 && slot.GetChild(0).gameObject.activeSelf;

            if (!safetySlotInitialActive[i] && indicatorActive)
            {
                safetySlotCompleted[i] = true;
                RecordAttempt(true);
                Debug.Log($"[Lab4TitleDataManager] Safety item completed: '{slot.name}' (correct={levelCorrectAnswers}/{GetTotalQuestions()}).");
            }
        }
    }

    private void ObserveExperimentSteps()
    {
        if (!cubeToBeakerCompleted &&
            !initialBeakerActive &&
            lab4Manager.beakerCubeLiquid != null &&
            lab4Manager.beakerCubeLiquid.activeSelf)
        {
            cubeToBeakerCompleted = true;
            RecordAttempt(true);
            // Lab4Manager.instance.speakChangeButtonText.text = "";
            //     Lab4Manager.instance.speakChangeButtonText.text = "Put beaker liquid in erlemeyer flask";
                
            // Debug.Log($"[Lab4TitleDataManager] Experiment step completed: cube -> beaker (correct={levelCorrectAnswers}/{GetTotalQuestions()}).");
        }

        if (!beakerToFlaskCompleted &&
            !initialFlaskActive &&
            lab4Manager.flaskLiquid != null &&
            lab4Manager.flaskLiquid.activeSelf)
        {
            beakerToFlaskCompleted = true;
            RecordAttempt(true);
            Debug.Log($"[Lab4TitleDataManager] Experiment step completed: beaker -> flask (correct={levelCorrectAnswers}/{GetTotalQuestions()}).");
        }

        if (!flaskToHotplateCompleted &&
            !initialHotplateFlaskActive &&
            lab4Manager.hotplateElementryFlask != null &&
            lab4Manager.hotplateElementryFlask.activeSelf)
        {
            flaskToHotplateCompleted = true;
            RecordAttempt(true);
            Debug.Log($"[Lab4TitleDataManager] Experiment step completed: flask -> hotplate (correct={levelCorrectAnswers}/{GetTotalQuestions()}).");
        }
    }

    private void ObserveWrongAttempt()
    {
        if (lab4Manager.tryObj == null)
        {
            return;
        }

        bool isTryObjActive = lab4Manager.tryObj.activeSelf;
        if (!lastTryObjActive && isTryObjActive)
        {
            RecordAttempt(false);
            Debug.Log($"[Lab4TitleDataManager] Wrong attempt recorded (tryObj shown). wrong={levelWrongAnswers}, attempts={levelCorrectAnswers + levelWrongAnswers}");
        }

        lastTryObjActive = isTryObjActive;
    }

    private void ObserveLevelCompletion()
    {
        if (greatObjHandled || lab4Manager.greatObj == null)
        {
            return;
        }

        bool isGreatObjActive = lab4Manager.greatObj.activeSelf;
        if (!initialGreatObjActive && isGreatObjActive)
        {
            greatObjHandled = true;

            if (!reactionStepCompleted)
            {
                reactionStepCompleted = true;
                RecordAttempt(true);
            }

            MarkLevelCompleted();
            SaveCurrentLevelResult();
            Debug.Log($"[Lab4TitleDataManager] greatObj activated - Lab4 1 level {currentLevel} completed and auto-saved.");
        }
    }

    public void RecordAttempt(bool isCorrect)
    {
        if (isCorrect)
        {
            correctAnswers++;
            levelCorrectAnswers++;
        }
        else
        {
            wrongAnswers++;
            levelWrongAnswers++;
        }

        levelProgressDirty = true;
    }

    public void ResetLevelProgress()
    {
        levelCorrectAnswers = 0;
        levelWrongAnswers = 0;
        levelProgressDirty = false;
        levelCompleted = false;
        cubeToBeakerCompleted = false;
        beakerToFlaskCompleted = false;
        flaskToHotplateCompleted = false;
        reactionStepCompleted = false;
        greatObjHandled = false;
    }

    public void MarkLevelCompleted()
    {
        levelCompleted = true;
        levelProgressDirty = true;
    }

    public void OnLevelUpBackButtonClicked()
    {
        Debug.Log($"[Lab4TitleDataManager] backBtnLevelUPObj clicked - saving Lab4 1 level {currentLevel} to PlayerPrefs.");
        SaveCurrentLevelResult();

        if (lab4Manager != null && lab4Manager.greatObj != null)
        {
            lab4Manager.greatObj.SetActive(false);
        }

        if (reloadSceneOnLevelUpBack)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning(
                    $"[Lab4TitleDataManager] Scene '{sceneName}' is not in Build Settings, so it was not reloaded. " +
                    "Level data is already saved in PlayerPrefs.");
            }
        }
    }

    public void OnBackButtonClicked()
    {
        Debug.Log("[Lab4TitleDataManager] backBtn clicked - calculating and saving Lab4 1 session data before BackToReactNative.");
        int resolvedLevel = Mathf.Clamp(currentLevel, 1, Lab4LevelCount);
        string savedKey = SceneManagerScript.Lab4LevelResultPrefsPrefix + resolvedLevel;
        if (levelProgressDirty || !PlayerPrefs.HasKey(savedKey))
        {
            SaveCurrentLevelResult();
        }
        else
        {
            Debug.Log($"[Lab4TitleDataManager] Using existing saved PlayerPrefs data for level {resolvedLevel}: key={savedKey}, json={PlayerPrefs.GetString(savedKey)}");
        }

        if (SceneManagerScript.Instance != null)
        {
            GameManager.GameSessionMetrics metrics = GetSessionMetrics();
            Debug.Log(
                $"[Lab4TitleDataManager] BackToReactNative payload values - " +
                $"level={metrics.level}, correct={levelCorrectAnswers}, wrong={levelWrongAnswers}, " +
                $"attempts={levelCorrectAnswers + levelWrongAnswers}, levelScore={GetCurrentLevelScore()}, " +
                $"progress={metrics.progressPercentage}, isCompleted={metrics.isCompleted}.");
            SceneManagerScript.Instance.BackToReactNative();
        }
        else
        {
            Debug.LogWarning("[Lab4TitleDataManager] SceneManagerScript instance not found.");
        }
    }

    public void SaveCurrentLevelResult()
    {
        int resolvedLevel = Mathf.Clamp(currentLevel, 1, Lab4LevelCount);
        int score = GetCurrentLevelScore();
        int attempts = levelCorrectAnswers + levelWrongAnswers;

        if (SceneManagerScript.Instance != null)
        {
            SceneManagerScript.Instance.SaveChemistryLab4LevelResult(
                resolvedLevel,
                score,
                levelCorrectAnswers,
                levelWrongAnswers,
                attempts);

            levelProgressDirty = false;
            string savedKey = SceneManagerScript.Lab4LevelResultPrefsPrefix + resolvedLevel;
            string savedJson = PlayerPrefs.GetString(savedKey, string.Empty);
            Debug.Log(
                $"[Lab4TitleDataManager] Saved Lab4 1 level {resolvedLevel} to PlayerPrefs: " +
                $"key={savedKey}, score={score}, progress={GetSessionMetrics().progressPercentage}%, " +
                $"correct={levelCorrectAnswers}, wrong={levelWrongAnswers}, attempts={attempts}, json={savedJson}");
        }
        else
        {
            Debug.LogWarning("[Lab4TitleDataManager] Cannot save level result because SceneManagerScript instance is null.");
        }
    }

    public int GetCurrentLevelScore()
    {
        int questionCount = GetTotalQuestions();
        return questionCount > 0
            ? Mathf.Clamp(Mathf.RoundToInt(levelCorrectAnswers * 25f / questionCount), 0, 25)
            : 0;
    }

    public void GetCurrentLevelMetrics(out int outCorrectAnswers, out int outWrongAnswers, out int outAttempts)
    {
        outCorrectAnswers = levelCorrectAnswers;
        outWrongAnswers = levelWrongAnswers;
        outAttempts = levelCorrectAnswers + levelWrongAnswers;
    }

    public bool IsLevelProgressDirty()
    {
        return levelProgressDirty;
    }

    public GameManager.GameSessionMetrics GetSessionMetrics()
    {
        int totalQuestions = GetTotalQuestions();
        int completedAnswers = Mathf.Clamp(correctAnswers, 0, totalQuestions);
        int progressPercentage = totalQuestions > 0
            ? Mathf.RoundToInt(completedAnswers * 100f / totalQuestions)
            : 0;

        int resolvedLevel = Mathf.Clamp(currentLevel, 1, Lab4LevelCount);

        return new GameManager.GameSessionMetrics
        {
            correctAnswers = completedAnswers,
            wrongAnswers = wrongAnswers,
            attempts = correctAnswers + wrongAnswers,
            score = progressPercentage,
            totalQuestions = totalQuestions,
            progressPercentage = progressPercentage,
            level = resolvedLevel,
            durationSeconds = Mathf.Max(0, Mathf.FloorToInt(Time.realtimeSinceStartup - sessionStartTime)),
            lastCheckpoint = completedAnswers,
            isCompleted = IsGameCompleted()
        };
    }

    public bool IsGameCompleted()
    {
        return levelCompleted;
    }

    private int GetTotalQuestions()
    {
        int safetySlots = (lab4Manager != null && lab4Manager.targetObject != null)
            ? lab4Manager.targetObject.transform.childCount
            : 4;
        return Mathf.Max(0, safetySlots) + ExperimentStepCount;
    }
}
