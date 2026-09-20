using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum BattleState { START, PLAYERTURN_MAIN, PLAYERTURN_SUBMENU, ENEMYTURN, BUSY, WON, LOST }

public class BattleManager : MonoBehaviour
{
    [SerializeField] private string overworldSceneName = "OverworldScene";

    [SerializeField] private GameObject mainActionsPanel;
    [SerializeField] private GameObject attackSubPanel;
    [SerializeField] private GameObject itemSubPanel;

    [SerializeField] private Unit playerUnit;
    [SerializeField] private List<Unit> enemyUnits = new List<Unit>();

    [SerializeField] private BattleHUD playerHUD;
    [SerializeField] private List<BattleHUD> enemyHUDList = new List<BattleHUD>();

    public BattleState State { get; private set; }

    void Start()
    {
        State = BattleState.START;
        StartCoroutine(SetupBattle());
    }

    private IEnumerator SetupBattle()
    {
        ShowPanel(null);

        if (playerUnit != null) playerUnit.InitializeUnit();
        if (playerHUD != null && playerUnit != null) playerHUD.SetHUD(playerUnit);

        int enemiesToSpawn = Random.Range(1, enemyUnits.Count + 1);

        for (int i = 0; i < enemyUnits.Count; i++)
        {
            bool shouldBeActive = i < enemiesToSpawn;

            if (enemyUnits[i] != null)
            {
                enemyUnits[i].gameObject.SetActive(shouldBeActive);

                if (shouldBeActive)
                {
                    enemyUnits[i].InitializeUnit();
                }
            }

            if (i < enemyHUDList.Count && enemyHUDList[i] != null)
            {
                enemyHUDList[i].gameObject.SetActive(shouldBeActive);

                if (shouldBeActive)
                {
                    enemyHUDList[i].SetHUD(enemyUnits[i]);
                }
            }
        }

        Debug.Log($"Loading battle stats... Enountered {enemiesToSpawn} enemy/enemies.");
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

        int targetIndex = GetFirstAliveEnemyIndex();

        if (targetIndex != -1)
        {
            Unit targetEnemy = enemyUnits[targetIndex];
            BattleHUD targetHUD = (targetIndex < enemyHUDList.Count) ? enemyHUDList[targetIndex] : null;

            int damageDealt = targetEnemy.TakePhysicalDamage(playerUnit, skillMiltiplier: 1.0f);

            if (targetHUD != null)
            {
                targetHUD.SetHP(targetEnemy.CurrentHP, targetEnemy.MaxHP);
            }

            Debug.Log($"Player performs: {attackName} on {targetEnemy.UnitName} dealing {damageDealt} damage");
        }

        yield return new WaitForSeconds(1.5f);

        if (AreAllEnemiesDead())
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
        yield return new WaitForSeconds(1f);

        for (int i = 0; i < enemyUnits.Count; i++)
        {
            Unit enemy = enemyUnits[i];

            if (enemy == null || !enemy.gameObject.activeSelf || enemy.IsDead()) continue;

            int damageDealt = playerUnit.TakePhysicalDamage(enemy, skillMiltiplier: 1.0f);

            if (playerHUD != null)
            {
                playerHUD.SetHP(playerUnit.CurrentHP, playerUnit.MaxHP);
            }

            Debug.Log($"{enemy.UnitName} (#{i + 1}) attacked dealing {damageDealt} damage");
            yield return new WaitForSeconds(0.8f);

            if (playerUnit.IsDead())
            {
                State = BattleState.LOST;
                EndBattle();
                yield break;
            }
        }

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

    private int GetFirstAliveEnemyIndex()
    {
        for (int i = 0; i < enemyUnits.Count; i++)
        {
            if (enemyUnits[i] != null && enemyUnits[i].gameObject.activeSelf && !enemyUnits[i].IsDead())
            {
                return i;
            }
        }
        return -1;
    }

    private bool AreAllEnemiesDead()
    {
        foreach (var enemy in enemyUnits)
        {
            if (enemy != null && enemy.gameObject.activeSelf && !enemy.IsDead())
            {
                return false;
            }
        }
        return true;
    }
}
