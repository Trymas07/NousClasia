using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class BattleDefeatUI : MonoBehaviour
{
    public static BattleDefeatUI Instance { get; private set; }

    public GameObject defeatPanel;
    public TextMeshProUGUI defeatTitleText;
    public TextMeshProUGUI loadButtonText;
    public Button loadSaveButton;
    public string overworldSceneName = "OverworldScene";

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

        defeatPanel.SetActive(false);
    }

    public void ShowDefeat()
    {
        defeatPanel.SetActive(true);

        bool hasSave = PlayerDataManager.Instance != null && PlayerDataManager.Instance.HasSaveFile();

        if (loadButtonText != null)
        {
            loadButtonText.text = hasSave ? "Load Last Save" : "Restart";
        }
    }

    public void OnLoadSaveClicked()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.IsReturningFromBattle = false;
        }

        if (PlayerDataManager.Instance != null)
        {
            bool loaded = PlayerDataManager.Instance.LoadSaveFromFile();
            if (!loaded)
            {
                PlayerDataManager.Instance.ResetData();
            }
        }

        SceneManager.LoadScene(overworldSceneName);
    }
}
