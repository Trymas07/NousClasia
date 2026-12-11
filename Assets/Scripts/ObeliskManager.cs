using UnityEngine;
using TMPro;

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
        if (saveFeedbackText != null) saveFeedbackText.gameObject.SetActive(false);
        IsMenuOpen = true;
        obeliskPanel.SetActive(true);
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        obeliskPanel.SetActive(false);
    }

    public TextMeshProUGUI saveFeedbackText;

    public void OnSaveGameClicked()
    {
        Unit player = LevelUpManager.Instance != null ? LevelUpManager.Instance.playerUnit : null;

        if (player != null)
        {
            player.Heal(player.MaxHP);
            player.RestoreSanity(player.MaxSanity);
            player.SaveToManager();

            if (PlayerDataManager.Instance != null)
            {
                PlayerDataManager.Instance.WriteSaveToFile(player.transform.position);
            }
        }

        if (saveFeedbackText != null)
        {
            saveFeedbackText.gameObject.SetActive(true);
            saveFeedbackText.text = "Progress Saved";
        }
    }

    public void OnAllocateStatsClicked()
    {
        CloseMenu();
        LevelUpManager.Instance.OpenMenu();
    }
}