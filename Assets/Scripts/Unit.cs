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

    public int MaxMP {get; private set;}
    public int CurrentMP {get; private set;}

    public int Attack {get; private set;}
    public int Defense {get; private set;}
    public int Intelligence { get; private set;}
    public int Resistance {get; private set;}
    public int Speed {get; private set;}
    public bool IsGuarding {get; private set;} 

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

        MaxMP = unitData.maxMP;
        CurrentMP = MaxMP;

        Attack = unitData.attack;
        Defense = unitData.defense;
        Intelligence = unitData.intelligence;
        Resistance = unitData.resistance;
        Speed = unitData.speed;
        IsGuarding = false;
    }

    public void StartGuard()
    {
        IsGuarding = true;
    }

    public void ResetGuard()
    {
        IsGuarding = false;
    }

    // Formułka na obrażenia fizyczne: (ATK * skillMiltiplier - DEF * 0.5) * randomModifier (0.9 to 1.1)
    public int TakePhysicalDamage(Unit attacker, float skillMiltiplier = 1.0f)
    {
        float randomModifier = Random.Range(0.9f, 1.1f);
        float rawDamage = (attacker.Attack * skillMiltiplier - Defense * 0.5f) * randomModifier;

        if (IsGuarding)
        {
            rawDamage *= 0.5f;
        }

        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage));
        CurrentHP = Mathf.Max(0, CurrentHP - finalDamage);
        return finalDamage;
    }

    // Formułka na obrażenia magiczne: (INT * skillMultiplier - RES * 0.5) * randomModifier (0.9 to 1.1)
    public int TakeMagicDamage(Unit attacker, float skillMiltiplier = 1.0f)
    {
        float randomModifier = Random.Range(0.9f, 1.1f);
        float rawDamage = (attacker.Intelligence * skillMiltiplier - Resistance * 0.5f) * randomModifier;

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

    public bool ConsumeMP(int amount)
    {
        if (CurrentMP >= amount)
        {
            CurrentMP -= amount;
            return true;
        }
        return false;
    }

    public bool IsDead()
    {
        return CurrentHP <= 0;
    }
}
