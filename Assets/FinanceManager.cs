using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class FinanceManager : MonoBehaviour
{
    public static FinanceManager Instance { get; private set; }
    public GameObject currenyPannel;
    public GameObject[] currencyFocus;
    public TMP_Text[] currencySymbols;
    public string currencySymbolText;
    public Button OnConteinueBtn;

    public TMP_Text[] firstPannelCurrencySymbolText;
    public GameObject[] thirdPannelCurrencySymbol;
    public int currentCurrencyIndex = 0;
    public GameObject firstPanel;
    public GameObject secondPanel;
    public int totalMaxSelectedItems = 4;
    public int totalDepositMoneyValue = 500;
    public Button backButton;
    public int[] fourSelectedItemIndexes = new int[4];
    public TMP_Text[] fourSelectedItemNames = new TMP_Text[4];
    public TMP_Text[] fourSelectedItemPrices = new TMP_Text[4];
    public Image[] fourSelectedItemImages = new Image[4];

    public TMP_Text totalPriceText;
    public TMP_Text totalPayOutText;

    public TMP_Text[] lastSelectedItemNames = new TMP_Text[4];
    public TMP_Text[] lastSelectedItemPrices = new TMP_Text[4];
    public Image[] lastSelectedItemImages = new Image[4];

    public TMP_Text lastTotalPriceText;


    public GameObject[] selectedItemsAry;
    public String[] selectedItemsNameAry;
    public String[] selectedItemsPriceAry;
    public Image[] selectedItemsSpriteAry;

    public TMP_Text lastSpeakingText;
    public Slider lastSlider;
    public TMP_Text lastSliderText;
    public TMP_Text totalDepositMoney;
    public TMP_Text totalChangeText;
    public GameObject changePannel;

    public GameObject greatJobPanel;

    public MobileTTS mobileTTS;
    private int totalTenderedCents;
    private int levelCorrectAnswers;
    private int levelWrongAnswers;
    private bool levelCompleted;
    private bool levelProgressDirty;
    private float sessionStartTime;

    private void Awake()
    {
        Instance = this;
    }

    public void Start()
    {
        levelCorrectAnswers = 0;
        levelWrongAnswers = 0;
        levelCompleted = false;
        levelProgressDirty = false;
        sessionStartTime = Time.realtimeSinceStartup;
        SyncSelectedItemSprites();
        changePannel.SetActive(false);
        greatJobPanel.SetActive(false);
        if (OnConteinueBtn != null)
        {
            OnConteinueBtn.interactable = false;
        }
        AllCurrencyFocusOff();
        //thirdPannelCurrencySymbol[currentCurrencyIndex].SetActive(true);
    }

    public void SyncSelectedItemSprites()
    {
        if (selectedItemsAry == null)
        {
            Debug.LogError("Selected item GameObjects are not assigned.", this);
            selectedItemsSpriteAry = null;
            return;
        }

        if (selectedItemsSpriteAry == null || selectedItemsSpriteAry.Length != selectedItemsAry.Length)
        {
            selectedItemsSpriteAry = new Image[selectedItemsAry.Length];
        }

        for (int i = 0; i < selectedItemsAry.Length; i++)
        {
            if (selectedItemsAry[i] == null)
            {
                Debug.LogError($"Selected item GameObject at index {i} is not assigned.", this);
                continue;
            }

            if (selectedItemsSpriteAry[i] != null)
            {
                continue;
            }

            selectedItemsSpriteAry[i] = selectedItemsAry[i].GetComponent<Image>();
            if (selectedItemsSpriteAry[i] == null)
            {
                selectedItemsSpriteAry[i] = selectedItemsAry[i].GetComponentInChildren<Image>(true);
            }

            if (selectedItemsSpriteAry[i] == null)
            {
                Debug.LogError($"Selected item GameObject at index {i} has no Image component.", this);
            }
        }
    }

    public void AllCurrencyFocusOff()
    {
        for (int i = 0; i < currencyFocus.Length; i++)
        {
            currencyFocus[i].SetActive(false);
        }
        for (int i = 0; i < thirdPannelCurrencySymbol.Length; i++)
        {
            thirdPannelCurrencySymbol[i].SetActive(false);
        }
    }

    public void SetCurrencyFocus(int index)
    {
        AllCurrencyFocusOff();
        if (index >= 0 && index < currencyFocus.Length)
        {
            currencyFocus[index].SetActive(true);
            currentCurrencyIndex = index;
        }
        else
        {
            Debug.LogError("Invalid currency index: " + index);
        }
        currencySymbolText = currencySymbols[currentCurrencyIndex].text;

    }

    public void OnCurrencyContineBtnClick()
    {
        currenyPannel.SetActive(false);
        firstPanel.SetActive(true);
        for (int i = 0; i < firstPannelCurrencySymbolText.Length; i++)
        {
            firstPannelCurrencySymbolText[i].text = currencySymbolText;
        }
        thirdPannelCurrencySymbol[currentCurrencyIndex].SetActive(true);
    }
    public void OnItemSelectedUnSelected(GameObject focusItem)
    {
        if (focusItem == null)
        {
            Debug.LogError("Focus item is null.");
            return;
        }

        bool isSelected = focusItem.activeSelf;
        focusItem.SetActive(!isSelected);
        CheckTotalSelectedItems();
    }
    public void OnContinueBtnClick()
    {
        int totalSelectedItems = 0;
        bool shouldSpeakTotal = false;
        for (int i = 0; i < fourSelectedItemIndexes.Length; i++)
        {
            fourSelectedItemIndexes[i] = -1;
        }

        for (int i = 0; i < selectedItemsAry.Length; i++)
        {
            if (selectedItemsAry[i] != null && selectedItemsAry[i].activeSelf)
            {
                if (totalSelectedItems < fourSelectedItemIndexes.Length)
                {
                    fourSelectedItemIndexes[totalSelectedItems] = i;
                }

                totalSelectedItems++;
                if (totalSelectedItems == totalMaxSelectedItems)
                {
                    break;
                }
            }
        }

        Debug.Log("Total Selected Items: " + totalSelectedItems);
        if (totalSelectedItems == 0)
        {
            return;
        }

        shouldSpeakTotal = !secondPanel.activeSelf;
        secondPanel.SetActive(true);
        firstPanel.SetActive(false);

        for (int i = 0; i < fourSelectedItemIndexes.Length; i++)
        {
            if (fourSelectedItemIndexes[i] != -1)
            {
                int index = fourSelectedItemIndexes[i];
                fourSelectedItemNames[i].text = selectedItemsNameAry[index];
                fourSelectedItemPrices[i].text = selectedItemsPriceAry[index];
                lastSelectedItemPrices[i].text = selectedItemsPriceAry[index];
                lastSelectedItemNames[i].text = selectedItemsNameAry[index];
                if (fourSelectedItemImages[i] == null)
                {
                    Debug.LogError($"Selected item image reference at slot {i} is not assigned.", this);
                    continue;
                }

                if (selectedItemsSpriteAry == null || index >= selectedItemsSpriteAry.Length)
                {
                    Debug.LogError($"Source sprite reference at index {index} is not assigned.", this);
                    fourSelectedItemImages[i].enabled = false;
                    if (lastSelectedItemImages[i] != null)
                    {
                        lastSelectedItemImages[i].enabled = false;
                    }
                    continue;
                }

                Image sourceSprite = selectedItemsSpriteAry[index];
                if (sourceSprite == null || sourceSprite.sprite == null)
                {
                    Debug.LogError($"Source sprite for selected item at index {index} is not assigned.", this);
                    fourSelectedItemImages[i].enabled = false;
                    if (lastSelectedItemImages[i] != null)
                    {
                        lastSelectedItemImages[i].enabled = false;
                    }
                    continue;
                }

                fourSelectedItemImages[i].sprite = sourceSprite.sprite;
                fourSelectedItemImages[i].enabled = true;
                if (lastSelectedItemImages[i] != null)
                {
                    lastSelectedItemImages[i].sprite = sourceSprite.sprite;
                    lastSelectedItemImages[i].enabled = true;
                }
            }
            else
            {
                fourSelectedItemNames[i].text = "";
                fourSelectedItemPrices[i].text = "";
                lastSelectedItemPrices[i].text = "";
                lastSelectedItemNames[i].text = "";
                if (fourSelectedItemImages[i] != null)
                {
                    fourSelectedItemImages[i].sprite = null;
                    fourSelectedItemImages[i].enabled = false;
                }
                if (lastSelectedItemImages[i] != null)
                {
                    lastSelectedItemImages[i].sprite = null;
                    lastSelectedItemImages[i].enabled = false;
                }
            }
        }
        totalPriceText.text = CalculateTotalPrice().ToString("F2");
        totalPayOutText.text = CalculateTotalPrice().ToString("F2");
        lastTotalPriceText.text = CalculateTotalPrice().ToString("F2");
        if (lastSlider != null)
        {
            lastSlider.maxValue = float.Parse(totalPayOutText.text);
        }
        totalDepositMoney.text = totalDepositMoneyValue.ToString("F2");
        totalChangeText.text = "0.00";
        lastSliderText.text = 0.ToString("F2");
        lastSlider.value = 0;
        lastSpeakingText.text = "0.00 " + currencySymbolText;
        totalTenderedCents = 0;

        if (shouldSpeakTotal)
        {
            // StartCoroutine(SpeakTotalAfterDelay());
            if (secondPanel.activeInHierarchy)
            {
                mobileTTS.SpeakTxt("The  total  is " + totalPriceText.text +" "+currencySymbolText+",  can  you  pay  the  cashier?");
            }
        }
    }

    public void CheckTotalSelectedItems()
    {
        int totalSelectedItems = 0;
        bool shouldSpeakTotal = false;

        for (int i = 0; i < fourSelectedItemIndexes.Length; i++)
        {
            fourSelectedItemIndexes[i] = -1;
        }

        for (int i = 0; i < selectedItemsAry.Length; i++)
        {
            if (selectedItemsAry[i] != null && selectedItemsAry[i].activeSelf)
            {
                if (totalSelectedItems < fourSelectedItemIndexes.Length)
                {
                    fourSelectedItemIndexes[totalSelectedItems] = i;
                }

                totalSelectedItems++;
                if (totalSelectedItems == totalMaxSelectedItems)
                {
                    Debug.Log("You have exceeded the maximum number of selected items!" + totalPriceText.text);
                    shouldSpeakTotal = !secondPanel.activeSelf;
                    secondPanel.SetActive(true);
                    firstPanel.SetActive(false);
                    break;
                }
            }
        }

        if (OnConteinueBtn != null)
        {
            OnConteinueBtn.interactable = totalSelectedItems > 0;
        }

        Debug.Log("Total Selected Items: " + totalSelectedItems);
        for (int i = 0; i < fourSelectedItemIndexes.Length; i++)
        {
            if (fourSelectedItemIndexes[i] != -1)
            {
                int index = fourSelectedItemIndexes[i];
                fourSelectedItemNames[i].text = selectedItemsNameAry[index];
                fourSelectedItemPrices[i].text = selectedItemsPriceAry[index];
                lastSelectedItemPrices[i].text = selectedItemsPriceAry[index];
                lastSelectedItemNames[i].text = selectedItemsNameAry[index];
                if (fourSelectedItemImages[i] == null)
                {
                    Debug.LogError($"Selected item image reference at slot {i} is not assigned.", this);
                    continue;
                }

                if (selectedItemsSpriteAry == null || index >= selectedItemsSpriteAry.Length)
                {
                    Debug.LogError($"Source sprite reference at index {index} is not assigned.", this);
                    fourSelectedItemImages[i].enabled = false;
                    if (lastSelectedItemImages[i] != null)
                    {
                        lastSelectedItemImages[i].enabled = false;
                    }
                    continue;
                }

                Image sourceSprite = selectedItemsSpriteAry[index];
                if (sourceSprite == null || sourceSprite.sprite == null)
                {
                    Debug.LogError($"Source sprite for selected item at index {index} is not assigned.", this);
                    fourSelectedItemImages[i].enabled = false;
                    if (lastSelectedItemImages[i] != null)
                    {
                        lastSelectedItemImages[i].enabled = false;
                    }
                    continue;
                }

                fourSelectedItemImages[i].sprite = sourceSprite.sprite;
                fourSelectedItemImages[i].enabled = true;
                if (lastSelectedItemImages[i] != null)
                {
                    lastSelectedItemImages[i].sprite = sourceSprite.sprite;
                    lastSelectedItemImages[i].enabled = true;
                }
            }
            else
            {
                fourSelectedItemNames[i].text = "";
                fourSelectedItemPrices[i].text = "";
                lastSelectedItemPrices[i].text = "";
                lastSelectedItemNames[i].text = "";
                if (fourSelectedItemImages[i] != null)
                {
                    fourSelectedItemImages[i].sprite = null;
                    fourSelectedItemImages[i].enabled = false;
                }
                if (lastSelectedItemImages[i] != null)
                {
                    lastSelectedItemImages[i].sprite = null;
                    lastSelectedItemImages[i].enabled = false;
                }
            }
        }
        totalPriceText.text = CalculateTotalPrice().ToString("F2");
        totalPayOutText.text = CalculateTotalPrice().ToString("F2");
        lastTotalPriceText.text = CalculateTotalPrice().ToString("F2");
        if (lastSlider != null)
        {
            lastSlider.maxValue = float.Parse(totalPayOutText.text);
        }
        totalDepositMoney.text = totalDepositMoneyValue.ToString("F2");
        totalChangeText.text = "0.00";
        lastSliderText.text = 0.ToString("F2");
        lastSlider.value = 0;
        lastSpeakingText.text = "0.00 " + currencySymbolText;
        totalTenderedCents = 0;

        if (shouldSpeakTotal)
        {
            // StartCoroutine(SpeakTotalAfterDelay());
            if (secondPanel.activeInHierarchy)
            {
                mobileTTS.SpeakTxt("The  total  is " + totalPriceText.text +" "+currencySymbolText+ ",  can  you  pay  the  cashier?");
            }
        }
    }

    public void  OnBackBtnClick()
    {
       SaveCurrentLevelResult();
       SceneManager.LoadScene("Finance");

    }

    public int GetCurrentLevelScore()
    {
        return levelCompleted ? 25 : 0;
    }

    public void SaveCurrentLevelResult()
    {
        if (SceneManagerScript.Instance != null)
        {
            SceneManagerScript.Instance.SaveFinanceLevelResult(
                1,
                GetCurrentLevelScore(),
                levelCorrectAnswers,
                levelWrongAnswers,
                levelCorrectAnswers + levelWrongAnswers);
            levelProgressDirty = false;
            Debug.Log($"[FinanceManager] Saved Finance level 1: score={GetCurrentLevelScore()}, correct={levelCorrectAnswers}, wrong={levelWrongAnswers}");
        }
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
        int progress = levelCompleted ? 100 : 0;
        return new GameManager.GameSessionMetrics
        {
            correctAnswers = levelCorrectAnswers,
            wrongAnswers = levelWrongAnswers,
            attempts = levelCorrectAnswers + levelWrongAnswers,
            score = progress,
            totalQuestions = 1,
            progressPercentage = progress,
            level = 1,
            durationSeconds = Mathf.Max(0, Mathf.FloorToInt(Time.realtimeSinceStartup - sessionStartTime)),
            lastCheckpoint = levelCorrectAnswers,
            isCompleted = levelCompleted
        };
    }

    public void OnBackToNativeClicked()
    {
        SaveCurrentLevelResult();
        Debug.Log("[FinanceManager] Back to native clicked - Finance data saved.");
        if (SceneManagerScript.Instance != null)
        {
            SceneManagerScript.Instance.BackToReactNative();
        }
    }

    private float CalculateTotalPrice()
    {
        float total = 0;
        for (int i = 0; i < fourSelectedItemIndexes.Length; i++)
        {
            if (fourSelectedItemIndexes[i] != -1)
            {
                int index = fourSelectedItemIndexes[i];
                float price = 0;
                if (selectedItemsPriceAry != null && index >= 0 && index < selectedItemsPriceAry.Length)
                {
                    string priceStr = selectedItemsPriceAry[index];
                    if (!string.IsNullOrEmpty(priceStr))
                    {
                        // Clean currency symbols or spaces if any
                        priceStr = priceStr.Replace("€", "").Replace("$", "").Replace("£", "").Trim();
                        if (float.TryParse(priceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out price))
                        {
                            total += price;
                        }
                        else if (float.TryParse(priceStr, NumberStyles.Any, CultureInfo.CurrentCulture, out price))
                        {
                            total += price;
                        }
                        else
                        {
                            Debug.LogWarning($"[FinanceManager] Failed to parse price string '{selectedItemsPriceAry[index]}' at index {index}");
                        }
                    }
                }
            }
        }
        Debug.Log("[FinanceManager] CalculateTotalPrice result: " + total);
        return total;
    }

    public void OnLastSpeakBtn()
    {
        mobileTTS.SpeakTxt(lastSpeakingText.text);
    }

    public void OnEuroBtnClick(float value)
    {
        int payoutCents = Mathf.RoundToInt(lastSlider.maxValue * 100f);
        int selectedCents = Mathf.RoundToInt(value * 100f);
        int previousTenderedCents = totalTenderedCents;
        totalTenderedCents += selectedCents;
        int paidCents = Mathf.Min(totalTenderedCents, payoutCents);
        int changeCents = Mathf.Max(0, totalTenderedCents - payoutCents);

        lastSlider.value = paidCents / 100f;
        lastSliderText.text = lastSlider.value.ToString("F2");
        lastSpeakingText.text = lastSlider.value.ToString("F2");
        totalDepositMoney.text = (totalDepositMoneyValue - lastSlider.value).ToString("F2");
        totalChangeText.text = (changeCents / 100f).ToString("F2");

        if (totalTenderedCents >= payoutCents)
        {
            lastSlider.fillRect.GetComponent<Image>().color = Color.green;
            levelCompleted = true;
            levelCorrectAnswers = 1;
            levelProgressDirty = true;
            SaveCurrentLevelResult();
            //greatJobPanel.SetActive(true);
            StartCoroutine(ShowGreatJobPanelAfterDelay());

            if (previousTenderedCents < payoutCents)
            {
                if (changeCents == 0)
                {
                    Debug.Log("You have selected the full payout amount.");
                    mobileTTS.SpeakTxt("Well  done!  You  paid  the  exact  amount,  that's  great!");
                }
                else
                {
                    changePannel.SetActive(true);
                    Debug.Log("You have selected more than the payout amount. Your change is: " + totalChangeText.text);
                    mobileTTS.SpeakTxt("Well  done!  Your  change  is  " + totalChangeText.text + "  " + currencySymbolText + ".");
                }
            }
        }
        else
        {
            lastSlider.fillRect.GetComponent<Image>().color = Color.orange;
        }

    }

    private IEnumerator ShowGreatJobPanelAfterDelay()
    {
        yield return new WaitForSeconds(1f);

       //s mobileTTS.SpeakTxt("You succeeded, try it without the tablet.");
        greatJobPanel.SetActive(true);
        StopCoroutine(ShowGreatJobPanelAfterDelay());
    }
}
