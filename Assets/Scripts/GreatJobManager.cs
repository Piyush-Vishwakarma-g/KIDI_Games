using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GreatJobManager : MonoBehaviour
{
    private Coroutine disableCoroutine;

    private void OnEnable()
    {
        if (disableCoroutine != null)
        {
            StopCoroutine(disableCoroutine);
        }
        disableCoroutine = StartCoroutine(DisTryAgainRoutine());
    }

    private IEnumerator DisTryAgainRoutine()
    {
        yield return new WaitForSeconds(2f);
        
        
        if (LevelData.instance.targetIndex < GameManager.instance.targetName.Length - 1)
        {
           LevelData.instance.targetIndex = LevelData.instance.targetIndex + 1;
            gameObject.SetActive(false);
            GameManager.instance.SetTargetName();
            GameManager.instance.SetLevelObject();
        }
        else
        {
            gameObject.SetActive(false);
            if (GameManager.instance.levelUp != null)
            {
                if (SceneManagerScript.Instance != null)
                {
                    SceneManagerScript.Instance.SaveGameSessionExitPayload("level_up");
                }
                GameManager.instance.levelUp.SetActive(true);
            }
        }

        if(LevelData.instance.targetIndex==2)
        {
            GameManager.instance.PlaygreatAudio();
        } 
        else if(LevelData.instance.targetIndex==3) 
           {
             GameManager.instance.PlayGoodJobAudio();
        } 
        else if(LevelData.instance.targetIndex==4)
        {
            GameManager.instance.PlayExcellentAudio();
        } 
       
        
    }

    private void OnDisable()
    {
        if (disableCoroutine != null)
        {
            StopCoroutine(disableCoroutine);
            disableCoroutine = null;
        }
    }
}