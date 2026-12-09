using UnityEngine;

[CreateAssetMenu(fileName = "NewUnitData", menuName = "RPG/UnitData")]
public class UnitData : ScriptableObject
{
    public string unitName = "Hero";
    public int unitLevel = 1;

    public int maxHP = 100;
    public int maxSanity = 100;

    public int attack = 20;
    public int defense = 10;
    public int intelligence = 15;
    public int resistance = 8;
    public int speed = 12;
    public int xpReward = 50;

}
