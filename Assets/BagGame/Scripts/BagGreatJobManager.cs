using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BagGreatJobManager : MonoBehaviour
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
        
         BagGameManager.instance.dummyObjects[BagLevelData.instance.targetIndex].SetActive(true);
        if (BagLevelData.instance.targetIndex < BagGameManager.instance.targetName.Length - 1)
        {
           BagLevelData.instance.targetIndex = BagLevelData.instance.targetIndex + 1;
            gameObject.SetActive(false);
            BagGameManager.instance.SetTargetName();
            BagGameManager.instance.SetLevelObject();
           
        }
        else
        {
            gameObject.SetActive(false);
            if (BagGameManager.instance != null)
            {
                if (BagGameManager.instance.levelUp != null)
                {
                    BagGameManager.instance.levelUp.SetActive(true);
                }
                else
                {
                    Debug.LogWarning("[BagGreatJobManager] levelUp reference is null.");
                }
                BagGameManager.instance.MarkLevelCompleted();
                BagGameManager.instance.SaveCurrentLevelResult();
            }
        }

          if(BagLevelData.instance.targetIndex==3)
        {
            BagGameManager.instance.PlaygreatAudio();
        } 
        else if(BagLevelData.instance.targetIndex==4) 
           {
             BagGameManager.instance.PlayGoodJobAudio();
        } 
        else if(BagLevelData.instance.targetIndex==5)
        {
            BagGameManager.instance.PlayExcellentAudio();
        } 
        else if(BagLevelData.instance.targetIndex==6)
        {
            BagGameManager.instance.PlaySuccessAudio();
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