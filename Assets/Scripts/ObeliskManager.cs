using UnityEngine;

public class ObeliskManager : MonoBehaviour
{
    public static ObeliskManager Instance { get; private set; }
    
    public GameObject obeliskPanel;
    public bool IsMenuOpen { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        
        obeliskPanel.SetActive(false);
        IsMenuOpen = false;
    }

    public void OpenMenu()
    {
        IsMenuOpen = true;
        obeliskPanel.SetActive(true);
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        obeliskPanel.SetActive(false);
    }

    public void OnSaveGameClicked()
    {
        Debug.Log("Game progress saved.");
    }

    public void OnAllocateStatsClicked()
    {
        CloseMenu();
        LevelUpManager.Instance.OpenMenu();
    }
}