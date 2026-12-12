using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemyAttackData
{
    public string attackName = "Basic Attack";
    public float damageMultiplier = 1.0f;
    public int sanityDamage = 0;
    public int sanityCost = 0;
    public bool isChargedAttack = false;

    [Header("Status Effects")]
    public bool canStun = false;
    [Range(0f, 100f)] public float stunChance = 30f;

    public bool canPoison = false;
    [Range(0f, 100f)] public float poisonChance = 40f;

    public bool canBurn = false;
    [Range(0f, 100f)] public float burnChance = 40f;

    public string animationTrigger;
}

[CreateAssetMenu(fileName = "NewUnitData", menuName = "RPG/UnitData")]
public class UnitData : ScriptableObject
{
    public string unitName = "Hero";
    public int unitLevel = 1;
    public Sprite unitSprite;
    public RuntimeAnimatorController animatorController;

    public int maxHP = 100;
    public int maxSanity = 100;

    public int attack = 20;
    public int defense = 10;
    public int intelligence = 15;
    public int resistance = 8;
    public int speed = 12;
    public int xpReward = 50;

    public List<EnemyAttackData> enemyAttacks = new List<EnemyAttackData>();
}


