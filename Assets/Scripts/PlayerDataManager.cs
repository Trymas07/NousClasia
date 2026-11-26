using UnityEngine;

[System.Serializable]
public class PlayerStateData
{
    public int level;
    public int currentXP;
    public int xpToNextLevel;
    public int unallocatedStatPoints;
    public int maxHP;
    public int currentHP;
    public int maxSanity;
    public int currentSanity;
    public int attack;
    public int defense;
    public int speed;
    public int intelligence;
}

public class PlayerDataManager : MonoBehaviour
{
    public static PlayerDataManager Instance { get; private set; }

    public PlayerStateData SavedData { get; private set; }
    public bool HasInitializedData { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SavePlayerState(PlayerStateData data)
    {
        SavedData = data;
        HasInitializedData = true;
    }

    public void ResetData()
    {
        SavedData = null;
        HasInitializedData = false;
    }
}
