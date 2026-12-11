using System.IO;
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
    public float posX;
    public float posY;
    public bool hasSavedPosition;
}

public class PlayerDataManager : MonoBehaviour
{
    public static PlayerDataManager Instance { get; private set; }

    public PlayerStateData SavedData { get; private set; }
    public bool HasInitializedData { get; private set; }
    public bool IsLoadingFromSave { get; set; }

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "savegame.json");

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
        if (SavedData != null && SavedData.hasSavedPosition && !data.hasSavedPosition)
        {
            data.posX = SavedData.posX;
            data.posY = SavedData.posY;
            data.hasSavedPosition = true;
        }

        SavedData = data;
        HasInitializedData = true;
    }

    public void WriteSaveToFile(Vector3 playerPosition)
    {
        if (SavedData == null) return;

        SavedData.posX = playerPosition.x;
        SavedData.posY = playerPosition.y;
        SavedData.hasSavedPosition = true;

        string json = JsonUtility.ToJson(SavedData, true);
        File.WriteAllText(SaveFilePath, json);
    }

    public bool LoadSaveFromFile()
    {
        if (!File.Exists(SaveFilePath)) return false;

        string json = File.ReadAllText(SaveFilePath);
        PlayerStateData loadedData = JsonUtility.FromJson<PlayerStateData>(json);

        if (loadedData == null) return false;

        SavedData = loadedData;
        HasInitializedData = true;
        IsLoadingFromSave = true;
        return true;
    }

    public bool HasSaveFile()
    {
        return File.Exists(SaveFilePath);
    }

    public void ResetData()
    {
        SavedData = null;
        HasInitializedData = false;
        IsLoadingFromSave = false;
    }
}
