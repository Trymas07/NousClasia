using System.Collections.Generic;
using System.Data.Common;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;

public class Unit : MonoBehaviour
{
    [SerializeField] public UnitData unitData;

    public string UnitName {get; private set;}
    public int UnitLevel {get; private set;}

    public int MaxHP {get; private set;}
    public int CurrentHP {get; private set;}

    public int MaxSanity {get; private set;}
    public int CurrentSanity {get; private set;}

    public int Attack {get; private set;}
    public int Defense {get; private set;}
    public int Intelligence { get; private set; } = 10;
    public int Resistance {get; private set;}
    public int Speed {get; private set;}
    public bool IsGuarding {get; private set;} 
    public float MaxEvasionCap {get; private set;}
    
    public int AttackBuffTurns {get; private set;}
    public float AttackBuffMultiplier {get; private set;}

    public bool IsStunned {get; private set;}
    public bool IsCharging {get; private set;}
    public string ChargingSkillName {get; private set;}
    public Unit ChargingTarget {get; private set;}

    public int Level { get; private set; } = 1;
    public int CurrentXP { get; private set; } = 0;
    public int XPToNextLevel { get; private set; } = 100;
    public int UnallocatedStatPoints { get; private set; } = 0;

    public List<string> EquippedSanitySkills {get; private set;} = new List<string>();

    private void Awake()
    {
        InitializeUnit();
    }

    public void InitializeUnit()
    {
        if (unitData == null)
        {
            Debug.LogWarning($"UnitData not assigned on {gameObject.name}");
            return;
        }

        UnitName = unitData.unitName;
        UnitLevel = unitData.unitLevel;

        MaxHP = unitData.maxHP;
        CurrentHP = MaxHP;

        MaxSanity = unitData.maxSanity;
        CurrentSanity = MaxSanity;

        Attack = unitData.attack;
        Defense = unitData.defense;
        Intelligence = unitData.intelligence;
        Resistance = unitData.resistance;
        Speed = unitData.speed;
        IsGuarding = false;
        MaxEvasionCap = 40.0f;

        AttackBuffTurns = 0;
        AttackBuffMultiplier = 1.0f;

        IsStunned = false;
        IsCharging = false;
        ChargingSkillName = "";
        ChargingTarget = null;

        EquippedSanitySkills.Clear();
        EquippedSanitySkills.Add("Heal");
        EquippedSanitySkills.Add("AttackBuff");
        EquippedSanitySkills.Add("Charged Attack");
        EquippedSanitySkills.Add("Stun Attack");

        Inventory.Clear();
        Inventory.Add(new InventoryItem { itemName = "Painkillers", quantity = 3 });
        Inventory.Add(new InventoryItem { itemName = "Sedative", quantity = 2 });

        if (isPlayer && PlayerDataManager.Instance != null)
        {
            if (PlayerDataManager.Instance.HasInitializedData)
            {
                LoadFromManager();
            }
            else
            {
                SaveToManager();
            }
        }
    }

    public void StartGuard()
    {
        IsGuarding = true;
    }

    public void ResetGuard()
    {
        IsGuarding = false;
    }

    public void StartCharging(string skillName, Unit target)
    {
        IsCharging = true;
        ChargingSkillName = skillName;
        ChargingTarget = target;
    }

    public void ConsumeCharge()
    {
        IsCharging = false;
        ChargingSkillName = "";
        ChargingTarget = null;
    }

    public void ApplyStun()
    {
        IsStunned = true;
        if (IsCharging)
        {
            Debug.Log($"{UnitName} was knocked off balance. Charged attack interrupted");
            ConsumeCharge();
        }
    }

    public void ClearStun() => IsStunned = false;

    public void OnTurnStart()
    {
        IsGuarding = false;

        if (AttackBuffTurns > 0)
        {
            AttackBuffTurns--;
            if (AttackBuffTurns == 0)
            {
                AttackBuffMultiplier = 1.0f;
                Debug.Log($"The attack buff on {UnitName} has expired");
            }
        }
    }

    public void SetMaxEvasionCap(float newCap)
    {
        MaxEvasionCap = newCap;
    }

    public bool CheckEvade(Unit attacker)
    {
        if (attacker == null) return false;

        int speedDifference = Speed - attacker.Speed;
        float evasionChance = 5.0f + Mathf.Max(0, speedDifference) * 2.0f;

        evasionChance = Mathf.Clamp(evasionChance, 5.0f, MaxEvasionCap);
        float roll = Random.Range(0.0f, 100.0f);
        return roll < evasionChance;
    }

    // Formułka na obrażenia fizyczne: (ATK * skillMiltiplier - DEF * 0.5) * randomModifier (0.9 to 1.1)
    public int TakePhysicalDamage(Unit attacker, float skillMiltiplier = 1.0f)
    {
        Debug.Log($"[DEBUG] Calculating damage. Current attacker multiplier ({attacker.UnitName}): {attacker.AttackBuffMultiplier}");

        float randomModifier = Random.Range(0.9f, 1.1f);

        float baseDamage = Mathf.Max(1.0f, attacker.Attack * skillMiltiplier - Defense * 0.5f);
        float rawDamage = baseDamage * attacker.AttackBuffMultiplier * randomModifier;

        if (IsGuarding)
        {
            rawDamage *= 0.5f;
        }

        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage));
        CurrentHP = Mathf.Max(0, CurrentHP - finalDamage);
        Debug.Log($"[DEBUG] Final damage dealt: {finalDamage}");
        return finalDamage;
    }

    // Formułka na obrażenia magiczne: (INT * skillMultiplier - RES * 0.5) * randomModifier (0.9 to 1.1)
    public int TakeMagicDamage(Unit attacker, float skillMiltiplier = 1.0f)
    {
        float randomModifier = Random.Range(0.9f, 1.1f);

        float baseDamage = Mathf.Max(1.0f, attacker.Intelligence * skillMiltiplier - Resistance * 0.5f);
        float rawDamage = baseDamage * attacker.AttackBuffMultiplier * randomModifier;

        if (IsGuarding)
        {
            rawDamage *= 0.5f;
        }

        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage));
        CurrentHP = Mathf.Max(0, CurrentHP - finalDamage);
        return finalDamage;
    }

    public void Heal(int amount)
    {
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
    }

    public void ApplyAttackBuff(int turns, float multiplier)
    {
        AttackBuffTurns = turns;
        AttackBuffMultiplier = multiplier;
    }

    public bool ConsumeSanity(int amount)
    {
        if (CurrentSanity < amount)
        {
            int missingSanity = amount - CurrentSanity;
            if (CurrentHP <= missingSanity) return false;

            CurrentSanity = 0;
            CurrentHP -= missingSanity;
            Debug.Log($"{UnitName} burns away their own health ({missingSanity} HP) due to lack of Sanity");
        }
        else
        {
            CurrentSanity -= amount;
        }
        return true;
    }

    public bool IsSkillUnlocked(int requiredInt)
    {
        return Intelligence >= requiredInt;
    }


    public bool IsDead()
    {
        return CurrentHP <= 0;
    }

    public List<InventoryItem> Inventory { get; private set; } = new List<InventoryItem>();

    public void RestoreSanity(int amount)
    {
        CurrentSanity = Mathf.Min(MaxSanity, CurrentSanity + amount);
    }

    public void GainXP(int amount)
    {
        CurrentXP += amount;
        while (CurrentXP >= XPToNextLevel)
        {
            CurrentXP -= XPToNextLevel;
            Level++;
            UnallocatedStatPoints += 3;
            XPToNextLevel = Mathf.RoundToInt(XPToNextLevel * 1.5f);
        }

        if (isPlayer) SaveToManager();
    }

    public void UpdateStats(int newHP, int newSanity, int newAttack, int newDefense, int newSpeed, int newIntelligence, int remainingPoints)
    {
        MaxHP = newHP;
        MaxSanity = newSanity;
        Attack = newAttack;
        Defense = newDefense;
        Speed = newSpeed;
        Intelligence = newIntelligence;
        UnallocatedStatPoints = remainingPoints;
        
        Heal(MaxHP);
        RestoreSanity(MaxSanity);

        if (isPlayer) SaveToManager();
    }

    public bool isPlayer;

    public void SaveToManager()
    {
        if (!isPlayer || PlayerDataManager.Instance == null) return;

        PlayerStateData data = new PlayerStateData
        {
            level = Level,
            currentXP = CurrentXP,
            xpToNextLevel = XPToNextLevel,
            unallocatedStatPoints = UnallocatedStatPoints,
            maxHP = MaxHP,
            currentHP = CurrentHP,
            maxSanity = MaxSanity,
            currentSanity = CurrentSanity,
            attack = Attack,
            defense = Defense,
            speed = Speed,
            intelligence = Intelligence
        };

        PlayerDataManager.Instance.SavePlayerState(data);
    }

    public void LoadFromManager()
    {
        if (!isPlayer || PlayerDataManager.Instance == null || !PlayerDataManager.Instance.HasInitializedData) return;

        PlayerStateData data = PlayerDataManager.Instance.SavedData;

        Level = data.level;
        CurrentXP = data.currentXP;
        XPToNextLevel = data.xpToNextLevel;
        UnallocatedStatPoints = data.unallocatedStatPoints;
        MaxHP = data.maxHP;
        CurrentHP = data.currentHP;
        MaxSanity = data.maxSanity;
        CurrentSanity = data.currentSanity;
        Attack = data.attack;
        Defense = data.defense;
        Speed = data.speed;
        Intelligence = data.intelligence;

        if (PlayerDataManager.Instance.IsLoadingFromSave && data.hasSavedPosition)
        {
            transform.position = new Vector3(data.posX, data.posY, transform.position.z);
            PlayerDataManager.Instance.IsLoadingFromSave = false;
        }
    }

}



[System.Serializable]
public class InventoryItem
{
    public string itemName;
    public int quantity;
}
