using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleHUD : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private Slider mpSlider;
    [SerializeField] private TextMeshProUGUI mpText;

    public void SetHUD(Unit unit)
    {
        if (nameText != null) nameText.text = unit.UnitName;
        if (levelText != null) levelText.text = "Lvl " + unit.UnitLevel;

        if (hpSlider != null)
        {
            hpSlider.maxValue = unit.MaxHP;
            hpSlider.value = unit.CurrentHP;
        }

        if (mpSlider != null)
        {
            mpSlider.maxValue = unit.MaxSanity;
            mpSlider.value = unit.CurrentSanity;
        }

        UpdateHPText(unit.CurrentHP, unit.MaxHP);
        UpdateMPText(unit.CurrentSanity, unit.MaxSanity);
    }

    public void SetHP(int currentHP, int maxHP)
    {
        if (hpSlider != null)
        {
            hpSlider.value = currentHP;
        }

        UpdateHPText(currentHP, maxHP);
    }
    
    public void SetMP(int currentMP, int maxMP)
    {
        if (mpSlider != null)
        {
            mpSlider.value = currentMP;
        }

        UpdateMPText(currentMP, maxMP);
    }

    private void UpdateHPText(int currentHP, int maxHP)
    {
        if (hpText != null)
        {
            hpText.text = $"{currentHP} / {maxHP} HP";
        }
    }

    private void UpdateMPText(int currentMP, int maxMP)
    {
        if (mpText != null)
        {
            mpText.text = $"{currentMP} / {maxMP} MP";
        }
    }
}
