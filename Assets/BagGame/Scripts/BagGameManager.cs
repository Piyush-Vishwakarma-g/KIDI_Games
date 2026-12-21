using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;


public class BagGameManager : MonoBehaviour
{
    public static BagGameManager instance;
    public Button backBtn;
    public Button levelUPBackBtn;
     [Header("Audio Settings")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip BravoSound;
    [SerializeField] private AudioClip greatSound;
    [SerializeField] private AudioClip goodJobSound;
    [SerializeField] private AudioClip exelentSound;
    
    public GameObject levelOneUI;
    public GameObject[] leveltwoUIObject;
    public string[] targetName;
    public string[] targetColorName;
    public GameObject[] dummyObjects;

    public string targetTag;
    public TMP_Text title;
    public TMP_Text tasktitle;
    //public int targetIndex=0;
    //public int levelIndex=0;
    public TMP_Text levelText;
    private void Awake()
    {
        
       // Singleton pattern: Ensure only one instance exists across scenes
        
            instance = this;
           
        
    }

    //[SerializeField] public BoxCollider cubeCollider;
    [SerializeField] public BoxCollider[] sidePhasesCollider;

    public GameObject greatJob;
    public GameObject tryAgainJob;
    public GameObject levelUp;
    [HideInInspector] public bool isDraggingUI;
    private int correctAnswers;
    private int wrongAnswers;
    private int levelCorrectAnswers;
    private int levelWrongAnswers;
    private bool levelProgressDirty;
    private bool levelCompleted;
    private float sessionStartTime;

    private const int BagLevelCount = 1;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Start()
    {
        correctAnswers = 0;
        wrongAnswers = 0;
        ResetLevelProgress();
        sessionStartTime = Time.realtimeSinceStartup;
        Debug.Log("[BagGameManager] Start - Bag level state initialized.");

        // FIX 1: Proper Button OnClick listener assignment
        if (backBtn != null)
        {
            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(OnBackButtonClicked);
        }
        SetTargetName();

        if (BagLevelData.instance != null && levelText != null)
        {
            levelText.text = BagLevelData.instance.levelIndex.ToString();
            SetLevelObject();
            
        }
        for(int i=0;i<dummyObjects.Length;i++)
        {
            dummyObjects[i].SetActive(false);
        }
    }
    public void PlaySuccessAudio()
    {
        if (audioSource != null && BravoSound != null)
        {
            audioSource.PlayOneShot(BravoSound);
        }

    }
    public void OnBackButtonClick()
    {
        Debug.Log("[BagGameManager] levelUPBackBtn clicked - saving Bag level before scene reload.");
        SaveCurrentLevelResult();
        SceneManager.LoadScene("BagGame");
    }
    public void PlayGoodJobAudio()
    {
        if (audioSource != null && goodJobSound != null)
        {
            audioSource.PlayOneShot(goodJobSound);
        }

    }
    public void PlayExcellentAudio()
    {
        if (audioSource != null && exelentSound != null)
        {
            audioSource.PlayOneShot(exelentSound);
        }

    }
    public void PlaygreatAudio()
    {
        if (audioSource != null && greatSound != null)
        {
            audioSource.PlayOneShot(greatSound);
        }

    }
    public void SetLevelObject()
    {
        switch (BagLevelData.instance.levelIndex)
            {
                case 1:
                    if (levelOneUI != null) levelOneUI.SetActive(true);
                    
                    if (leveltwoUIObject != null)
                    {
                        for (int i = 0; i < leveltwoUIObject.Length; i++)
                        {
                            if (leveltwoUIObject[i] != null)
                                leveltwoUIObject[i].SetActive(false);
                        }
                    }
                    tasktitle.text="";
                    tasktitle.text="Match the shape to its correct slot!";
                    break;

                default:
                    if (levelOneUI != null) levelOneUI.SetActive(false);

                    if (leveltwoUIObject != null)
                    {
                        for (int i = 0; i < leveltwoUIObject.Length; i++)
                        {
                            if (leveltwoUIObject[i] != null)
                                leveltwoUIObject[i].SetActive(false);
                        }

                        // Bounds check before accessing index
                        int targetIdx = BagLevelData.instance.targetIndex;
                        if (targetIdx >= 0 && targetIdx < leveltwoUIObject.Length && leveltwoUIObject[targetIdx] != null)
                        {
                            // FIX: Added missing semicolon at the end of this line
                            leveltwoUIObject[targetIdx].SetActive(true); 
                        }
                        tasktitle.text="";
                    tasktitle.text="Match the color and shape to its correct slot!";
                    }
                    break;
            }
    }
    public void SetTargetName()
    {
        // FIX 1: Proper Button OnClick listener assignment
        if (backBtn != null)
        {
            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(OnBackButtonClicked);
        }
        if (targetName != null && targetName.Length > 0 && BagLevelData.instance.targetIndex >= 0 && BagLevelData.instance.targetIndex < targetName.Length)
        {
            targetTag = targetName[BagLevelData.instance.targetIndex];
            Debug.Log("target name---" + targetTag+" target index---" + BagLevelData.instance.targetIndex);
            if(BagLevelData.instance.levelIndex==1)
            {
                     title.text = "Put " + targetTag + " into cube";
            }
            else{
                for(int i=0;i<sidePhasesCollider.Length;i++)
                {
                    sidePhasesCollider[i].gameObject.SetActive(false);
                }
                sidePhasesCollider[BagLevelData.instance.targetIndex].gameObject.SetActive(true);
                sidePhasesCollider[BagLevelData.instance.targetIndex].transform.GetChild(0).gameObject.SetActive(false);
                 title.text = "Can you put the <color="+targetColorName[BagLevelData.instance.targetIndex]+">"+targetColorName[BagLevelData.instance.targetIndex]+"</color> " + targetTag + " in my bag?";
                
            }
           
        }

        EndUiDrag();
        if (greatJob != null) greatJob.SetActive(false);
        if (tryAgainJob != null) tryAgainJob.SetActive(false);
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
    }

    public void MarkLevelCompleted()
    {
        levelCompleted = true;
    }

    public void SaveCurrentLevelResult()
    {
        if (SceneManagerScript.Instance != null)
        {
            int score = GetCurrentLevelScore();
            SceneManagerScript.Instance.SaveBagLevelResult(
                1,
                score,
                levelCorrectAnswers,
                levelWrongAnswers,
                levelCorrectAnswers + levelWrongAnswers);
            levelProgressDirty = false;
            Debug.Log($"[BagGameManager] Saved Bag level 1: score={score}, correct={levelCorrectAnswers}, wrong={levelWrongAnswers}, attempts={levelCorrectAnswers + levelWrongAnswers}");
        }
        else
        {
            Debug.LogWarning("[BagGameManager] Cannot save level result because SceneManagerScript instance is null.");
        }
    }

    public int GetCurrentLevelScore()
    {
        int questionCount = targetName != null ? targetName.Length : 0;
        return questionCount > 0
            ? Mathf.Clamp(Mathf.RoundToInt(levelCorrectAnswers * 25f / questionCount), 0, 25)
            : 0;
    }

    public void GetCurrentLevelMetrics(out int correctAnswers, out int wrongAnswers, out int attempts)
    {
        correctAnswers = levelCorrectAnswers;
        wrongAnswers = levelWrongAnswers;
        attempts = levelCorrectAnswers + levelWrongAnswers;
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

        int currentLevel = 1;
        if (BagLevelData.instance != null)
        {
            currentLevel = Mathf.Max(1, BagLevelData.instance.levelIndex);
        }
        currentLevel = Mathf.Clamp(currentLevel, 1, BagLevelCount);

        return new GameManager.GameSessionMetrics
        {
            correctAnswers = completedAnswers,
            wrongAnswers = wrongAnswers,
            attempts = correctAnswers + wrongAnswers,
            score = progressPercentage,
            totalQuestions = totalQuestions,
            progressPercentage = progressPercentage,
            level = currentLevel,
            durationSeconds = Mathf.Max(0, Mathf.FloorToInt(Time.realtimeSinceStartup - sessionStartTime)),
            lastCheckpoint = completedAnswers,
            isCompleted = IsGameCompleted()
        };
    }

    private int GetTotalQuestions()
    {
        return targetName != null
            ? targetName.Length * BagLevelCount
            : 0;
    }

    public bool IsGameCompleted()
    {
        return levelCompleted;
    }

    public void EndUiDrag()
    {
        isDraggingUI = false;

        //if (cubeCollider != null)
          //  cubeCollider.enabled = true;

        if (sidePhasesCollider == null) return;
        foreach (var sidePhase in sidePhasesCollider)
        {
            if (sidePhase != null)
                sidePhase.enabled = false;
        }
    }
     private void OnBackButtonClicked()
    {
        Debug.Log("[BagGameManager] backBtn clicked - calculating and saving Bag session data before BackToReactNative.");
        SaveCurrentLevelResult();
        if (SceneManagerScript.Instance != null)
        {
            Debug.Log($"[BagGameManager] BackToReactNative payload values - correct={levelCorrectAnswers}, wrong={levelWrongAnswers}, attempts={levelCorrectAnswers + levelWrongAnswers}, levelScore={GetCurrentLevelScore()}.");
            SceneManagerScript.Instance.BackToReactNative();
        }
        else
        {
            Debug.LogWarning("[BagGameManager] SceneManagerScript instance not found.");
        }
    }
}
