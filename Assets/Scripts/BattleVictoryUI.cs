using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class BattleVictoryUI : MonoBehaviour
{
    public static BattleVictoryUI Instance { get; private set; }

    public GameObject victoryPanel;
    public TextMeshProUGUI xpGainedText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI xpProgressText;
    public TextMeshProUGUI levelUpAlertText;
    public Slider xpSlider;
    public Button continueButton;

    public float fillSpeed = 1.2f;
    public string overworldSceneName = "OverworldScene";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        victoryPanel.SetActive(false);
        if (levelUpAlertText != null)
        {
            levelUpAlertText.gameObject.SetActive(false);
        }
    }

    public void ShowVictory(int xpGained, int startLevel, int startXP, int startMaxXP)
    {
        victoryPanel.SetActive(true);
        continueButton.interactable = false;

        if (levelUpAlertText != null)
        {
            levelUpAlertText.gameObject.SetActive(false);
        }

        xpGainedText.text = $"Experience Gained: +{xpGained} XP";
        levelText.text = $"Level {startLevel}";
        xpProgressText.text = $"{startXP} / {startMaxXP}";

        xpSlider.maxValue = startMaxXP;
        xpSlider.value = startXP;

        StartCoroutine(AnimateXPBar(xpGained, startLevel, startXP, startMaxXP));
    }

    private IEnumerator AnimateXPBar(int xpGained, int currentLevel, int currentXP, int currentMaxXP)
    {
        yield return new WaitForSeconds(0.4f);

        int remainingXP = xpGained;
        int levelsGained = 0;

        while (remainingXP > 0)
        {
            int xpToNext = currentMaxXP - currentXP;

            if (remainingXP >= xpToNext)
            {
                yield return StartCoroutine(FillSliderSmoothly(currentXP, currentMaxXP, currentMaxXP));

                remainingXP -= xpToNext;
                currentLevel++;
                levelsGained++;
                currentXP = 0;
                currentMaxXP = Mathf.RoundToInt(currentMaxXP * 1.5f);

                levelText.text = $"Level {currentLevel}";
                xpSlider.maxValue = currentMaxXP;
                xpSlider.value = 0;
                xpProgressText.text = $"0 / {currentMaxXP}";

                if (levelUpAlertText != null)
                {
                    levelUpAlertText.gameObject.SetActive(true);
                    levelUpAlertText.text = $"LEVEL UP! (+{levelsGained * 3} Stat Points)";
                }

                yield return new WaitForSeconds(0.3f);
            }
            else
            {
                int targetXP = currentXP + remainingXP;
                yield return StartCoroutine(FillSliderSmoothly(currentXP, targetXP, currentMaxXP));
                currentXP = targetXP;
                remainingXP = 0;
            }
        }

        continueButton.interactable = true;
    }

    private IEnumerator FillSliderSmoothly(int fromXP, int toXP, int maxXP)
    {
        float elapsed = 0f;
        float duration = Mathf.Clamp((float)(toXP - fromXP) / maxXP / fillSpeed, 0.35f, 1.5f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float currentVal = Mathf.Lerp(fromXP, toXP, t);

            xpSlider.value = currentVal;
            xpProgressText.text = $"{Mathf.RoundToInt(currentVal)} / {maxXP}";
            yield return null;
        }

        xpSlider.value = toXP;
        xpProgressText.text = $"{toXP} / {maxXP}";
    }

    public void OnContinueClicked()
    {
        SceneManager.LoadScene(overworldSceneName);
    }
}
