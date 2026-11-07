using System.Collections.Generic;
using System.Data.Common;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;

public class Unit : MonoBehaviour
{
    [SerializeField] private UnitData unitData;

    public string UnitName {get; private set;}
    public int UnitLevel {get; private set;}

    public int MaxHP {get; private set;}
    public int CurrentHP {get; private set;}

    public int MaxSanity {get; private set;}
    public int CurrentSanity {get; private set;}

    public int Attack {get; private set;}
    public int Defense {get; private set;}
    public int Intelligence { get; private set;}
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
}

[System.Serializable]
public class InventoryItem
{
    public string itemName;
    public int quantity;
}
