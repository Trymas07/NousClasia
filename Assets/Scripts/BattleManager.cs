using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum BattleState { START, PLAYERTURN_MAIN, PLAYERTURN_SUBMENU, ENEMYTURN, BUSY, WON, LOST }

public class BattleManager : MonoBehaviour
{
    [SerializeField] private string overworldSceneName = "OverworldScene";

    [SerializeField] private GameObject mainActionsPanel;
    [SerializeField] private GameObject attackSubPanel;
    [SerializeField] private GameObject itemSubPanel;

    public BattleState State { get; private set; }

    void Start()
    {
        State = BattleState.START;
        StartCoroutine(SetupBattle());
    }

    private IEnumerator SetupBattle()
    {
        ShowPanel(null);

        Debug.Log("Loading battle stats...");
        yield return new WaitForSeconds(1f);

        OpenMainActionsMenu();
    }

    public void OpenMainActionsMenu()
    {
        State = BattleState.PLAYERTURN_MAIN;
        ShowPanel(mainActionsPanel);
        Debug.Log("Player Turn: Choose your action");
    }

    public void OnMainAttackButton()
    {
        if (State != BattleState.PLAYERTURN_MAIN) return;

        State = BattleState.PLAYERTURN_SUBMENU;
        ShowPanel(attackSubPanel);
        Debug.Log("Select your attack");
    }

    public void OnMainItemButton()
    {
        if (State != BattleState.PLAYERTURN_MAIN) return;

        State = BattleState.PLAYERTURN_SUBMENU;
        ShowPanel(itemSubPanel);
        Debug.Log("Opening inventory");
    }

    public void OnBackButton()
    {
        if (State != BattleState.PLAYERTURN_SUBMENU) return;

        OpenMainActionsMenu();
    }

    private void ShowPanel(GameObject panelToShow)
    {
        if (mainActionsPanel != null) mainActionsPanel.SetActive(mainActionsPanel == panelToShow);
        if (attackSubPanel != null) attackSubPanel.SetActive(attackSubPanel == panelToShow);
        if (itemSubPanel != null) itemSubPanel.SetActive(itemSubPanel == panelToShow);
    }

    public void OnExecuteBasicAttack()
    {
        if (State != BattleState.PLAYERTURN_SUBMENU) return;

        StartCoroutine(PlayerAttackSequence("Basic Attack"));
    }

    private IEnumerator PlayerAttackSequence(string attackName)
    {
        State = BattleState.BUSY;
        ShowPanel(null);

        Debug.Log($"Player performs: {attackName}");
        yield return new WaitForSeconds(1.5f);

        bool enemyIsDead = true;

        if (enemyIsDead)
        {
            State = BattleState.WON;
            EndBattle();
        }
        else
        {
            State = BattleState.ENEMYTURN;
            StartCoroutine(EnemyTurn());
        }
    }

    private IEnumerator EnemyTurn()
    {
        Debug.Log("Enemy Turn");
        yield return new WaitForSeconds(1.5f);

        Debug.Log("Enemy attacked the player");
        yield return new WaitForSeconds(1f);

        OpenMainActionsMenu();
    }

    public void OnMainRunButton()
    {
        if (State != BattleState.PLAYERTURN_MAIN) return;

        State = BattleState.BUSY;
        ShowPanel(null);
        Debug.Log("Escaped from battle");

        State = BattleState.WON;
        EndBattle();
    }

    private void EndBattle()
    {
        if (State == BattleState.WON)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.IsReturningFromBattle = true;
            }

            SceneManager.LoadScene(overworldSceneName);
        }
        else if (State == BattleState.LOST)
        {
            Debug.Log("Defeat");
        }

    }
}
