using UnityEngine;

public class MazeTraverseManager : MonoBehaviour
{
    public static MazeTraverseManager instance;
    public static MazeTraverseManager Instance => instance;

    public int mazeLevelIndex;
    public bool isblackBall=false;
    public bool istravel=false;
    public bool isheadPhone=false;
    public bool isbedsheet=false;
    private float sessionStartTime;
    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        if(instance==null)
        {
            instance =this;
            DontDestroyOnLoad(this);
        }
        else
        {
            Destroy(this);
        }
        sessionStartTime = Time.realtimeSinceStartup;
    }

    public int GetCompletedCount()
    {
        int completed = 0;
        if (isheadPhone) completed++;
        if (isblackBall) completed++;
        if (isbedsheet) completed++;
        if (istravel) completed++;
        return completed;
    }

    public int GetCurrentLevelScore()
    {
        return Mathf.RoundToInt(GetCompletedCount() * 25f / 4f);
    }

    public int GetProgressPercentage()
    {
        return Mathf.RoundToInt(GetCompletedCount() * 100f / 4f);
    }

    public void SaveCurrentLevelResult()
    {
        int completed = GetCompletedCount();
        if (SceneManagerScript.Instance != null)
        {
            SceneManagerScript.Instance.SaveMazeLevelResult(
                1,
                GetCurrentLevelScore(),
                completed,
                0,
                completed);
            Debug.Log($"[MazeTraverseManager] Saved Maze level 1: score={GetCurrentLevelScore()}, progress={GetProgressPercentage()}, correct={completed}");
        }
    }

    public void GetCurrentLevelMetrics(out int correctAnswers, out int wrongAnswers, out int attempts)
    {
        correctAnswers = GetCompletedCount();
        wrongAnswers = 0;
        attempts = correctAnswers;
    }

    public bool IsLevelProgressDirty()
    {
        return GetCompletedCount() > 0;
    }

    public GameManager.GameSessionMetrics GetSessionMetrics()
    {
        int completed = GetCompletedCount();
        return new GameManager.GameSessionMetrics
        {
            correctAnswers = completed,
            wrongAnswers = 0,
            attempts = completed,
            score = GetProgressPercentage(),
            totalQuestions = 4,
            progressPercentage = GetProgressPercentage(),
            level = 1,
            durationSeconds = Mathf.Max(0, Mathf.FloorToInt(Time.realtimeSinceStartup - sessionStartTime)),
            lastCheckpoint = completed,
            isCompleted = completed >= 4
        };
    }

    public void OnBackToNativeClicked()
    {
        SaveCurrentLevelResult();
        Debug.Log("[MazeTraverseManager] Back to native clicked - Maze data saved.");
        if (SceneManagerScript.Instance != null)
        {
            SceneManagerScript.Instance.BackToReactNative();
        }
    }

    public void OnBackButtonClick()
    {
        SaveCurrentLevelResult();
        UnityEngine.SceneManagement.SceneManager.LoadScene("MazeTraverse");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
