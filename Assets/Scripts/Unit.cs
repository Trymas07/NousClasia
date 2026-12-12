using System.Collections.Generic;
using UnityEngine;

public class Unit : MonoBehaviour
{
    [SerializeField] public UnitData unitData;
    public bool isPlayer;

    private SpriteRenderer spriteRenderer;
    private Animator animator;

    public string UnitName { get; private set; }
    public int UnitLevel { get; private set; }

    public int MaxHP { get; private set; }
    public int CurrentHP { get; private set; }

    public int MaxSanity { get; private set; }
    public int CurrentSanity { get; private set; }

    public int Attack { get; private set; }
    public int Defense { get; private set; }
    public int Intelligence { get; private set; } = 10;
    public int Resistance { get; private set; }
    public int Speed { get; private set; }
    public int XPReward { get; private set; }
    public bool IsGuarding { get; private set; }
    public float MaxEvasionCap { get; private set; }

    public int AttackBuffTurns { get; private set; }
    public float AttackBuffMultiplier { get; private set; }

    public bool IsStunned { get; private set; }
    public int PoisonTurns { get; private set; }
    public float PoisonAttackReduction { get; private set; }
    public bool IsPoisoned => PoisonTurns > 0;

    public int BurnTurns { get; private set; }
    public float BurnMaxHPPercent { get; private set; }
    public bool IsBurned => BurnTurns > 0;

    public bool IsCharging { get; private set; }
    public string ChargingSkillName { get; private set; }
    public Unit ChargingTarget { get; private set; }

    public int Level { get; private set; } = 1;
    public int CurrentXP { get; private set; } = 0;
    public int XPToNextLevel { get; private set; } = 100;
    public int UnallocatedStatPoints { get; private set; } = 0;

    public List<string> EquippedSanitySkills { get; private set; } = new List<string>();
    public List<InventoryItem> Inventory { get; private set; } = new List<InventoryItem>();

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        InitializeUnit();
    }

    public void InitializeUnit(int referencePlayerLevel = 1)
    {
        if (unitData == null)
        {
            Debug.LogWarning($"UnitData not assigned on {gameObject.name}");
            return;
        }

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();

        if (spriteRenderer != null && unitData.unitSprite != null)
        {
            spriteRenderer.sprite = unitData.unitSprite;
        }

        if (animator != null)
        {
            animator.runtimeAnimatorController = unitData.animatorController;
        }

        UnitName = unitData.unitName;

        if (isPlayer)
        {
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
            XPReward = unitData.xpReward;
        }
        else
        {
            int minLevel = Mathf.Max(1, referencePlayerLevel - 3);
            int maxLevel = referencePlayerLevel + 3;
            int scaledLevel = Random.Range(minLevel, maxLevel + 1);

            UnitLevel = scaledLevel;
            Level = scaledLevel;

            float scaleMultiplier = 1.0f + (scaledLevel - 1) * 0.10f;

            MaxHP = Mathf.Max(1, Mathf.RoundToInt(unitData.maxHP * scaleMultiplier));
            CurrentHP = MaxHP;

            MaxSanity = Mathf.Max(0, Mathf.RoundToInt(unitData.maxSanity * scaleMultiplier));
            CurrentSanity = MaxSanity;

            Attack = Mathf.Max(1, Mathf.RoundToInt(unitData.attack * scaleMultiplier));
            Defense = Mathf.Max(0, Mathf.RoundToInt(unitData.defense * scaleMultiplier));
            Intelligence = Mathf.Max(1, Mathf.RoundToInt(unitData.intelligence * scaleMultiplier));
            Resistance = Mathf.Max(0, Mathf.RoundToInt(unitData.resistance * scaleMultiplier));
            Speed = Mathf.Max(1, Mathf.RoundToInt(unitData.speed * scaleMultiplier));
            XPReward = Mathf.Max(1, Mathf.RoundToInt(unitData.xpReward * scaleMultiplier));
        }

        IsGuarding = false;
        MaxEvasionCap = 40.0f;

        AttackBuffTurns = 0;
        AttackBuffMultiplier = 1.0f;

        IsStunned = false;
        PoisonTurns = 0;
        PoisonAttackReduction = 0.20f;
        BurnTurns = 0;
        BurnMaxHPPercent = 0.05f;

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

    public void PlayAnimationTrigger(string triggerName)
    {
        if (animator != null && animator.runtimeAnimatorController != null && !string.IsNullOrEmpty(triggerName))
        {
            animator.SetTrigger(triggerName);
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

    public void ApplyPoison(int turns = 3, float attackReduction = 0.20f)
    {
        PoisonTurns = turns;
        PoisonAttackReduction = attackReduction;
    }

    public void ApplyBurn(int turns = 3, float maxHpPercent = 0.05f)
    {
        BurnTurns = turns;
        BurnMaxHPPercent = maxHpPercent;
    }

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

        if (IsBurned)
        {
            int burnDamage = Mathf.Max(1, Mathf.RoundToInt(MaxHP * BurnMaxHPPercent));
            CurrentHP = Mathf.Max(0, CurrentHP - burnDamage);
            Debug.Log($"{UnitName} suffers {burnDamage} burn damage");
            BurnTurns--;
            if (BurnTurns == 0)
            {
                Debug.Log($"The burn on {UnitName} has faded");
            }
        }

        if (IsPoisoned)
        {
            PoisonTurns--;
            if (PoisonTurns == 0)
            {
                Debug.Log($"The poison on {UnitName} has worn off");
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

    public int TakePhysicalDamage(Unit attacker, float skillMiltiplier = 1.0f)
    {
        float randomModifier = Random.Range(0.9f, 1.1f);
        float effectiveAttack = attacker.Attack * (attacker.IsPoisoned ? (1.0f - attacker.PoisonAttackReduction) : 1.0f);

        float baseDamage = Mathf.Max(1.0f, effectiveAttack * skillMiltiplier - Defense * 0.5f);
        float rawDamage = baseDamage * attacker.AttackBuffMultiplier * randomModifier;

        if (IsGuarding)
        {
            rawDamage *= 0.5f;
        }

        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage));
        CurrentHP = Mathf.Max(0, CurrentHP - finalDamage);
        return finalDamage;
    }

    public int TakeMagicDamage(Unit attacker, float skillMiltiplier = 1.0f)
    {
        float randomModifier = Random.Range(0.9f, 1.1f);
        float effectiveIntelligence = attacker.Intelligence * (attacker.IsPoisoned ? (1.0f - attacker.PoisonAttackReduction) : 1.0f);

        float baseDamage = Mathf.Max(1.0f, effectiveIntelligence * skillMiltiplier - Resistance * 0.5f);
        float rawDamage = baseDamage * attacker.AttackBuffMultiplier * randomModifier;

        if (IsGuarding)
        {
            rawDamage *= 0.5f;
        }

        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage));
        CurrentHP = Mathf.Max(0, CurrentHP - finalDamage);
        return finalDamage;
    }

    public void TakeSanityDamage(int amount)
    {
        if (amount <= 0) return;
        CurrentSanity = Mathf.Clamp(CurrentSanity - amount, 0, MaxSanity);
    }

    public bool TrySpendSanity(int amount)
    {
        if (amount <= 0) return true;
        if (CurrentSanity < amount) return false;

        CurrentSanity -= amount;
        return true;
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