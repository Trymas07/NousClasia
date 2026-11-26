using UnityEngine;
using TMPro;

public class LevelUpManager : MonoBehaviour
{
    public static LevelUpManager Instance { get; private set; }

    public GameObject levelUpPanel;
    public Unit playerUnit;

    public TextMeshProUGUI levelText;
    public TextMeshProUGUI pointsText;
    public TextMeshProUGUI statsText;

    private int availablePoints;
    
    private int allocHP;
    private int allocSanity;
    private int allocAttack;
    private int allocDefense;
    private int allocSpeed;
    private int allocIntelligence;

    public bool IsMenuOpen { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        
        levelUpPanel.SetActive(false);
        IsMenuOpen = false;
    }

    public void OpenMenu()
    {
        IsMenuOpen = true;
        levelUpPanel.SetActive(true);
        availablePoints = playerUnit.UnallocatedStatPoints;
        allocHP = 0; allocSanity = 0; allocAttack = 0; allocDefense = 0; allocSpeed = 0; allocIntelligence = 0;
        UpdateUI();
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        levelUpPanel.SetActive(false);
    }

    public void ReturnToObeliskMenu()
    {
        CloseMenu();
        if (ObeliskManager.Instance != null)
        {
            ObeliskManager.Instance.OpenMenu();
        }
    }

    public void IncreaseStat(string statName)
    {
        if (availablePoints <= 0) return;
        bool changed = false;
        switch (statName) { case "HP": allocHP++; changed = true; break; case "Sanity": allocSanity++; changed = true; break; case "Attack": allocAttack++; changed = true; break; case "Defense": allocDefense++; changed = true; break; case "Speed": allocSpeed++; changed = true; break; case "Intelligence": allocIntelligence++; changed = true; break; }
        if (changed) { availablePoints--; UpdateUI(); }
    }

    public void DecreaseStat(string statName)
    {
        bool changed = false;
        switch (statName) { case "HP": if (allocHP > 0) { allocHP--; changed = true; } break; case "Sanity": if (allocSanity > 0) { allocSanity--; changed = true; } break; case "Attack": if (allocAttack > 0) { allocAttack--; changed = true; } break; case "Defense": if (allocDefense > 0) { allocDefense--; changed = true; } break; case "Speed": if (allocSpeed > 0) { allocSpeed--; changed = true; } break; case "Intelligence": if (allocIntelligence > 0) { allocIntelligence--; changed = true; } break; }
        if (changed) { availablePoints++; UpdateUI(); }
    }

    public void ConfirmAllocation()
    {
        int finalHP = playerUnit.MaxHP + (allocHP * 10);
        int finalSanity = playerUnit.MaxSanity + (allocSanity * 10);
        int finalAttack = playerUnit.Attack + (allocAttack * 2);
        int finalDefense = playerUnit.Defense + (allocDefense * 2);
        int finalSpeed = playerUnit.Speed + (allocSpeed * 1);
        int finalIntelligence = playerUnit.Intelligence + (allocIntelligence * 1);

        playerUnit.UpdateStats(finalHP, finalSanity, finalAttack, finalDefense, finalSpeed, finalIntelligence, availablePoints);
        
        ReturnToObeliskMenu();
    }

    private void UpdateUI()
    {
        levelText.text = $"Level: {playerUnit.Level}";
        pointsText.text = $"Unallocated Points: {availablePoints}";
        
        string hpStr = FormatStatStr("Max HP", playerUnit.MaxHP, allocHP, 10);
        string sanityStr = FormatStatStr("Max Sanity", playerUnit.MaxSanity, allocSanity, 10);
        string atkStr = FormatStatStr("Attack", playerUnit.Attack, allocAttack, 2);
        string defStr = FormatStatStr("Defense", playerUnit.Defense, allocDefense, 2);
        string spdStr = FormatStatStr("Speed", playerUnit.Speed, allocSpeed, 1);
        string intStr = FormatStatStr("Intelligence", playerUnit.Intelligence, allocIntelligence, 1);

        statsText.text = $"{hpStr}\n{sanityStr}\n{atkStr}\n{defStr}\n{spdStr}\n{intStr}";
    }

    private string FormatStatStr(string statName, int baseValue, int allocated, int multiplier)
    {
        int bonus = allocated * multiplier;
        return bonus > 0 ? $"{statName}: {baseValue} (+{bonus})" : $"{statName}: {baseValue}";
    }
}
