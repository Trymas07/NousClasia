using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Linq;

public enum BattleState { START, PLAYERTURN_MAIN, PLAYERTURN_SUBMENU, PLAYERTURN_SANITY_SUBMENU, PLAYERTURN_ITEM_SUBMENU, PLAYERTURN_TARGETING, ENEMYTURN, BUSY, WON, LOST, ESCAPED }

public class BattleManager : MonoBehaviour
{
    [SerializeField] private string overworldSceneName = "OverworldScene";

    [SerializeField] private GameObject mainActionsPanel;
    [SerializeField] private GameObject attackSubPanel;
    [SerializeField] private GameObject sanitySubPanel;
    [SerializeField] private GameObject itemSubPanel;

    [SerializeField] private Unit playerUnit;
    [SerializeField] private List<Unit> enemyUnits = new List<Unit>();

    [SerializeField] private BattleHUD playerHUD;
    [SerializeField] private List<BattleHUD> enemyHUDList = new List<BattleHUD>();

    [SerializeField] private GameObject targetIndicator;
    [SerializeField] private float indicatorOffset = 2.0f;
    [SerializeField] private List<UnitData> enemyPool = new List<UnitData>();
    private int currentTargetIndex = 0;
    private string pendingAttackName = "";

    private List<Unit> turnQueue = new List<Unit>();

    public BattleState State { get; private set; }

    void Start()
    {
        State = BattleState.START;
        StartCoroutine(SetupBattle());
    }

    private void Update()
    {
        if (State == BattleState.PLAYERTURN_TARGETING)
        {
            HandleTargetingInput();
        }
    }

    private IEnumerator SetupBattle()
    {
        ShowPanel(null);

        if (playerUnit != null) playerUnit.InitializeUnit();
        if (playerHUD != null && playerUnit != null) playerHUD.SetHUD(playerUnit);

        int currentPlayerLevel = playerUnit != null ? playerUnit.Level : 1;
        int enemiesToSpawn = Random.Range(1, enemyUnits.Count + 1);

        for (int i = 0; i < enemyUnits.Count; i++)
        {
            bool shouldBeActive = i < enemiesToSpawn;

            if (enemyUnits[i] != null)
            {
                enemyUnits[i].gameObject.SetActive(shouldBeActive);

                if (shouldBeActive)
                {
                    if (enemyPool != null && enemyPool.Count > 0)
                    {
                        enemyUnits[i].unitData = enemyPool[Random.Range(0, enemyPool.Count)];
                    }
                    enemyUnits[i].InitializeUnit(currentPlayerLevel);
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

        NextTurn();
    }

    private void NextTurn()
    {
        if (playerUnit.IsDead())
        {
            State = BattleState.LOST;
            EndBattle();
            return;
        }
        if (AreAllEnemiesDead())
        {
            State = BattleState.WON;
            EndBattle();
            return;
        }

        turnQueue.RemoveAll(u => u == null || !u.gameObject.activeSelf || u.IsDead());

        if (turnQueue.Count == 0)
        {
            Debug.Log("---New Round Starting---");

            int minEnemySpeed = enemyUnits
                .Where(e => e != null && e.gameObject.activeSelf && !e.IsDead())
                .Select(e => e.Speed)
                .DefaultIfEmpty(1)
                .Min();

            int playerTurns = (minEnemySpeed > 0 && playerUnit.Speed >= minEnemySpeed * 2) ? 2 : 1;

            for (int i = 0; i < playerTurns; i++)
            {
                turnQueue.Add(playerUnit);
            }

            foreach (var enemy in enemyUnits)
            {
                if (enemy != null && enemy.gameObject.activeSelf && !enemy.IsDead())
                {
                    int enemyTurns = (enemy.Speed >= playerUnit.Speed * 2) ? 2 : 1;

                    for (int i = 0; i < enemyTurns; i++)
                    {
                        turnQueue.Add(enemy);
                    }
                }
            }

            turnQueue = turnQueue.OrderByDescending(u => u.Speed).ToList();

            string queueLog = "Order in this round: ";
            foreach (var u in turnQueue) queueLog += $"{u.UnitName} (SPD:{u.Speed}) ->";
            Debug.Log(queueLog);
        }

        Unit currentActor = turnQueue[0];
        turnQueue.RemoveAt(0);

        currentActor.OnTurnStart();

        if (playerHUD != null) playerHUD.SetHUD(playerUnit);
        for (int i = 0; i < enemyUnits.Count; i++)
        {
            if (enemyHUDList.Count > i && enemyHUDList[i] != null && enemyUnits[i] != null && enemyUnits[i].gameObject.activeSelf)
            {
                enemyHUDList[i].SetHUD(enemyUnits[i]);
            }
        }

        if (playerUnit.IsDead())
        {
            State = BattleState.LOST;
            EndBattle();
            return;
        }
        if (AreAllEnemiesDead())
        {
            State = BattleState.WON;
            EndBattle();
            return;
        }
        if (currentActor.IsDead())
        {
            NextTurn();
            return;
        }

        if (currentActor.IsStunned)
        {
            Debug.Log($"{currentActor.UnitName} is stunned and loses its turn");
            currentActor.ClearStun();
            NextTurn();
            return;
        }

        if (currentActor.IsCharging)
        {
            StartCoroutine(ExecuteChargedAttack(currentActor));
            return;
        }

        if (currentActor == playerUnit)
        {
            OpenMainActionsMenu();
        }
        else
        {
            StartCoroutine(SingleEnemyTurn(currentActor));
        }
    }

    private IEnumerator ExecuteChargedAttack(Unit actor)
    {
        State = BattleState.BUSY;
        string skillName = actor.ChargingSkillName;
        Unit target = actor.ChargingTarget;

        actor.ConsumeCharge();

        if (target == null || target.IsDead())
        {
            if (actor == playerUnit) target = enemyUnits.FirstOrDefault(e => e != null && e.gameObject.activeSelf && !e.IsDead());
            else target = playerUnit;
        }

        Debug.Log($"{actor.UnitName} is realising its charged attack: {skillName}");
        yield return new WaitForSeconds(0.5f);

        if (target != null)
        {
            if (target.CheckEvade(actor))
            {
                Debug.Log($"but {target.UnitName} evades the attack");
            }
            else
            {
                EnemyAttackData chargedAttack = (actor != playerUnit && actor.unitData != null)
                    ? actor.unitData.enemyAttacks.FirstOrDefault(a => a.attackName == skillName)
                    : null;

                if (chargedAttack != null)
                {
                    actor.PlayAnimationTrigger(chargedAttack.animationTrigger);
                    if (chargedAttack.damageMultiplier > 0f)
                    {
                        int dmg = target.TakePhysicalDamage(actor, chargedAttack.damageMultiplier);
                        Debug.Log($"Deals massive {dmg} damage");
                    }
                    if (chargedAttack.sanityDamage > 0)
                    {
                        target.TakeSanityDamage(chargedAttack.sanityDamage);
                        Debug.Log($"Drains {chargedAttack.sanityDamage} Sanity");
                    }
                    ApplyAttackStatusEffects(chargedAttack, target);
                }
                else
                {
                    float multiplier = skillName == "Charged Attack" ? 2.5f : 2.0f;
                    int dmg = target.TakePhysicalDamage(actor, multiplier);
                    Debug.Log($"Deals massive {dmg} damage");
                }
            }
        }

        if (playerHUD != null) playerHUD.SetHUD(playerUnit);
        for (int i = 0; i < enemyUnits.Count; i++)
        {
            if (enemyHUDList.Count > i && enemyHUDList[i] != null && enemyUnits[i] != null)
                enemyHUDList[i].SetHUD(enemyUnits[i]);
        }

        yield return new WaitForSeconds(1.0f);
        NextTurn();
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

    public void OnMainSanityButton()
    {
        if (State != BattleState.PLAYERTURN_MAIN) return;

        State = BattleState.PLAYERTURN_SANITY_SUBMENU;
        ShowPanel(sanitySubPanel);
        Debug.Log("Select your Sanity skill");
    }

    public void OnMainItemButton()
    {
        if (State != BattleState.PLAYERTURN_MAIN) return;

        State = BattleState.PLAYERTURN_ITEM_SUBMENU;
        ShowPanel(itemSubPanel);
        Debug.Log("Opening inventory");
    }

    public void OnMainDefendButton()
    {
        if (State != BattleState.PLAYERTURN_MAIN) return;
        StartCoroutine(PlayerDefendSequence());
    }

    private IEnumerator PlayerDefendSequence()
    {
        State = BattleState.BUSY;
        ShowPanel(null);

        playerUnit.StartGuard();
        Debug.Log($"{playerUnit.UnitName} is in Defensive Stance (-50% damage until next turn)");
        yield return new WaitForSeconds(0.8f);

        NextTurn();
    }

    public void OnBackButton()
    {
        if (State != BattleState.PLAYERTURN_SUBMENU &&
            State != BattleState.PLAYERTURN_SANITY_SUBMENU &&
            State != BattleState.PLAYERTURN_ITEM_SUBMENU) return;

        OpenMainActionsMenu();
    }

    private void ShowPanel(GameObject panelToShow)
    {
        if (mainActionsPanel != null) mainActionsPanel.SetActive(mainActionsPanel == panelToShow);
        if (attackSubPanel != null) attackSubPanel.SetActive(attackSubPanel == panelToShow);
        if (sanitySubPanel != null) sanitySubPanel.SetActive(sanitySubPanel == panelToShow);
        if (itemSubPanel != null) itemSubPanel.SetActive(itemSubPanel == panelToShow);
    }

    public void OnExecuteBasicAttack()
    {
        if (State != BattleState.PLAYERTURN_SUBMENU) return;

        pendingAttackName = "Basic Attack";
        StartTargeting();
    }

    public void OnSkillSlot1() => ExecuteEquippedSkill(0);
    public void OnSkillSlot2() => ExecuteEquippedSkill(1);
    public void OnSkillSlot3() => ExecuteEquippedSkill(2);
    public void OnSkillSlot4() => ExecuteEquippedSkill(3);

    private void ExecuteEquippedSkill(int slotIndex)
    {
        if (State != BattleState.PLAYERTURN_SANITY_SUBMENU) return;

        if (slotIndex >= playerUnit.EquippedSanitySkills.Count)
        {
            Debug.Log("This skill slot is empty");
            return;
        }

        string skillName = playerUnit.EquippedSanitySkills[slotIndex];

        if (skillName == "Heal" || skillName == "AttackBuff")
        {
            StartCoroutine(PlayerSkillSequence(skillName, -1));
        }
        else
        {
            pendingAttackName = skillName;
            StartTargeting();
        }
    }

    private void StartTargeting()
    {
        State = BattleState.PLAYERTURN_TARGETING;
        ShowPanel(null);

        currentTargetIndex = GetFirstAliveEnemyIndex();

        if (currentTargetIndex != -1 && targetIndicator != null)
        {
            targetIndicator.SetActive(true);
            UpdateTargetIndicatorPosition();
        }
        else if (currentTargetIndex == -1)
        {
            CancelTargeting();
        }
    }

    private void HandleTargetingInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
        {
            CycleTarget(-1);
        }
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
        {
            CycleTarget(1);
        }
        else if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            if (currentTargetIndex >= 0 && currentTargetIndex < enemyUnits.Count)
            {
                if (targetIndicator != null) targetIndicator.SetActive(false);
                StartCoroutine(PlayerAttackSequence(pendingAttackName, currentTargetIndex));
            }
        }
        else if (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame)
        {
            if (targetIndicator != null) targetIndicator.SetActive(false);
            CancelTargeting();
        }
    }

    private void CancelTargeting()
    {
        if (playerUnit.EquippedSanitySkills.Contains(pendingAttackName))
        {
            State = BattleState.PLAYERTURN_SANITY_SUBMENU;
            ShowPanel(sanitySubPanel);
        }
        else
        {
            State = BattleState.PLAYERTURN_SUBMENU;
            ShowPanel(attackSubPanel);
        }
    }

    private void CycleTarget(int direction)
    {
        if (enemyUnits == null || enemyUnits.Count == 0) return;

        int count = enemyUnits.Count;
        int checkIndex = currentTargetIndex;

        for (int i = 0; i < count; i++)
        {
            checkIndex += direction;

            if (checkIndex >= count) checkIndex = 0;
            if (checkIndex < 0) checkIndex = count - 1;
            Unit potentialTarget = enemyUnits[checkIndex];

            if (potentialTarget != null && potentialTarget.gameObject.activeSelf && !potentialTarget.IsDead())
            {
                currentTargetIndex = checkIndex;
                UpdateTargetIndicatorPosition();
                return;
            }
        }
    }

    private void UpdateTargetIndicatorPosition()
    {
        if (targetIndicator != null && currentTargetIndex >= 0 && currentTargetIndex < enemyUnits.Count)
        {
            Unit target = enemyUnits[currentTargetIndex];
            if (target != null)
            {
                targetIndicator.transform.position = target.transform.position + new Vector3(0, indicatorOffset, 0);
            }
        }
    }

    private IEnumerator PlayerAttackSequence(string attackName, int targetIndex)
    {
        if (playerUnit.EquippedSanitySkills.Contains(attackName))
        {
            yield return StartCoroutine(PlayerSkillSequence(attackName, targetIndex));
            yield break;
        }

        State = BattleState.BUSY;

        if (targetIndex < 0 || targetIndex >= enemyUnits.Count)
        {
            Debug.LogError($"Invalid target index: {targetIndex}");
            OpenMainActionsMenu();
            yield break;
        }

        Unit targetEnemy = enemyUnits[targetIndex];
        BattleHUD targetHUD = (targetIndex >= 0 && targetIndex < enemyHUDList.Count) ? enemyHUDList[targetIndex] : null;

        if (targetEnemy != null)
        {
            if (targetEnemy.CheckEvade(playerUnit))
            {
                Debug.Log($"Player performs {attackName} on {targetEnemy.UnitName}, but the attack missed");
            }
            else
            {
                int damageDealt = targetEnemy.TakePhysicalDamage(playerUnit, skillMiltiplier: 1.0f);
                if (targetHUD != null) targetHUD.SetHP(targetEnemy.CurrentHP, targetEnemy.MaxHP);
                Debug.Log($"Player performs {attackName} on {targetEnemy.UnitName} dealing {damageDealt} damage");
            }
        }

        yield return new WaitForSeconds(1.0f);
        NextTurn();
    }

    private IEnumerator PlayerSkillSequence(string skillName, int targetIndex)
    {
        State = BattleState.BUSY;
        ShowPanel(null);

        Unit targetEnemy = null;
        BattleHUD targetHUD = null;

        if (targetIndex >= 0 && targetIndex < enemyUnits.Count)
        {
            targetEnemy = enemyUnits[targetIndex];
            if (targetIndex < enemyHUDList.Count)
            {
                targetHUD = enemyHUDList[targetIndex];
            }
        }

        bool costPaid = true;
        if (skillName == "Heal") costPaid = playerUnit.ConsumeSanity(20);
        else if (skillName == "AttackBuff") costPaid = playerUnit.ConsumeSanity(35);
        else if (skillName == "Stun Attack") costPaid = playerUnit.ConsumeSanity(25);

        if (!costPaid)
        {
            Debug.Log("Not enough strenght to bear the burden of mind (Insufficient Sanity)");
            OpenMainActionsMenu();
            yield break;
        }

        if (skillName == "Heal")
        {
            int healAmount = 25;
            playerUnit.Heal(healAmount);
            Debug.Log($"{playerUnit.UnitName} discards thoughts for 20 Sanity (+ {healAmount} HP)");
        }
        else if (skillName == "AttackBuff")
        {
            playerUnit.ApplyAttackBuff(turns: 4, multiplier: 1.30f);
            Debug.Log($"{playerUnit.UnitName} feeds on madness (35 Sanity). Attacks are 30% stronger for 3 turns");
        }
        else if (skillName == "Charged Attack")
        {
            if (targetEnemy != null)
            {
                Debug.Log($"{playerUnit.UnitName} is charging a powerful strike (it will hit in the next turn)");
                playerUnit.StartCharging(skillName, targetEnemy);
            }
            else
            {
                Debug.Log("No valid target for an attack");
            }
        }
        else if (skillName == "Stun Attack")
        {
            if (targetEnemy != null)
            {
                if (!targetEnemy.CheckEvade(playerUnit))
                {
                    int dmg = targetEnemy.TakePhysicalDamage(playerUnit, 0.8f);
                    Debug.Log($"Stun attack deals {dmg} damage to {targetEnemy.UnitName}!");

                    if (Random.value <= 0.6f)
                    {
                        targetEnemy.ApplyStun();
                        Debug.Log($">>> {targetEnemy.UnitName} is stunned <<<");
                    }
                }
                else
                {
                    Debug.Log("Attack missed");
                }
            }
        }
        else
        {
            Debug.Log($"Offensive skill used: {skillName}");
        }

        if (playerHUD != null) playerHUD.SetHUD(playerUnit);
        if (targetHUD != null && targetEnemy != null) targetHUD.SetHUD(targetEnemy);

        yield return new WaitForSeconds(1.0f);
        NextTurn();
    }

    private EnemyAttackData ChooseBestEnemyAttack(Unit enemyActor, Unit target, List<EnemyAttackData> availableAttacks)
    {
        EnemyAttackData bestAttack = availableAttacks[0];
        float bestScore = float.MinValue;

        foreach (EnemyAttackData attack in availableAttacks)
        {
            float score = EvaluateAttackUtility(enemyActor, target, attack);
            if (score > bestScore)
            {
                bestScore = score;
                bestAttack = attack;
            }
        }

        return bestAttack;
    }

    private float EvaluateAttackUtility(Unit enemyActor, Unit target, EnemyAttackData attack)
    {
        float score = 10f;
        score += attack.damageMultiplier * 25f;
        score += attack.sanityDamage * 1.2f;

        if (attack.canStun)
        {
            float chanceFactor = attack.stunChance / 100f;
            if (target.IsCharging)
            {
                score += 60f * chanceFactor;
            }
            else if (!target.IsStunned)
            {
                score += 25f * chanceFactor;
            }
            else
            {
                score -= 30f;
            }
        }

        if (attack.canPoison)
        {
            float chanceFactor = attack.poisonChance / 100f;
            if (!target.IsPoisoned)
            {
                score += 35f * chanceFactor;
            }
            else
            {
                score -= 20f;
            }
        }

        if (attack.canBurn)
        {
            float chanceFactor = attack.burnChance / 100f;
            if (!target.IsBurned)
            {
                score += 35f * chanceFactor;
            }
            else
            {
                score -= 20f;
            }
        }

        if (target.CurrentHP <= target.MaxHP * 0.35f && attack.damageMultiplier >= 1.0f)
        {
            score += 30f * attack.damageMultiplier;
        }

        if (attack.sanityDamage > 0 && target.CurrentSanity > 20)
        {
            score += 15f;
        }

        if (attack.isChargedAttack)
        {
            if (enemyActor.CurrentHP < enemyActor.MaxHP * 0.3f)
            {
                score -= 35f;
            }
            else
            {
                score += 20f;
            }
        }

        if (attack.sanityCost > 0)
        {
            score -= attack.sanityCost * 0.2f;
        }

        score += Random.Range(0f, 15f);
        return score;
    }

    private void ApplyAttackStatusEffects(EnemyAttackData attack, Unit target)
    {
        if (attack.canStun && attack.stunChance > 0f && Random.Range(0f, 100f) <= attack.stunChance)
        {
            target.ApplyStun();
            Debug.Log($"{target.UnitName} is stunned");
        }

        if (attack.canPoison && attack.poisonChance > 0f && Random.Range(0f, 100f) <= attack.poisonChance)
        {
            target.ApplyPoison(3, 0.20f);
            Debug.Log($"{target.UnitName} is poisoned (-20% attack for 3 turns)");
        }

        if (attack.canBurn && attack.burnChance > 0f && Random.Range(0f, 100f) <= attack.burnChance)
        {
            target.ApplyBurn(3, 0.05f);
            Debug.Log($"{target.UnitName} is burned (5% Max HP damage per turn for 3 turns)");
        }
    }

    private IEnumerator SingleEnemyTurn(Unit enemyActor)
    {
        State = BattleState.ENEMYTURN;

        List<EnemyAttackData> allAttacks = enemyActor.unitData != null ? enemyActor.unitData.enemyAttacks : null;
        List<EnemyAttackData> availableAttacks = allAttacks != null
            ? allAttacks.Where(a => enemyActor.CurrentSanity >= a.sanityCost).ToList()
            : null;

        if (availableAttacks == null || availableAttacks.Count == 0)
        {
            enemyActor.PlayAnimationTrigger("Attack");
            yield return new WaitForSeconds(0.5f);

            if (playerUnit.CheckEvade(enemyActor))
            {
                Debug.Log($"{playerUnit.UnitName} evaded {enemyActor.UnitName} attack");
            }
            else
            {
                int damageDealt = playerUnit.TakePhysicalDamage(enemyActor, 1.0f);
                Debug.Log($"{enemyActor.UnitName} dealt {damageDealt} damage to the Player");
            }
        }
        else
        {
            EnemyAttackData chosenAttack = ChooseBestEnemyAttack(enemyActor, playerUnit, availableAttacks);
            enemyActor.TrySpendSanity(chosenAttack.sanityCost);

            int enemyIndex = enemyUnits.IndexOf(enemyActor);
            if (enemyIndex >= 0 && enemyIndex < enemyHUDList.Count && enemyHUDList[enemyIndex] != null)
            {
                enemyHUDList[enemyIndex].SetHUD(enemyActor);
            }

            if (chosenAttack.isChargedAttack)
            {
                Debug.Log($"{enemyActor.UnitName} is preparing {chosenAttack.attackName}");
                enemyActor.StartCharging(chosenAttack.attackName, playerUnit);
            }
            else
            {
                Debug.Log($"{enemyActor.UnitName} uses {chosenAttack.attackName}");
                enemyActor.PlayAnimationTrigger(chosenAttack.animationTrigger);
                yield return new WaitForSeconds(0.5f);

                if (playerUnit.CheckEvade(enemyActor))
                {
                    Debug.Log($"{playerUnit.UnitName} evades {chosenAttack.attackName}");
                }
                else
                {
                    if (chosenAttack.damageMultiplier > 0f)
                    {
                        int damageDealt = playerUnit.TakePhysicalDamage(enemyActor, chosenAttack.damageMultiplier);
                        Debug.Log($"Deals {damageDealt} damage");
                    }

                    if (chosenAttack.sanityDamage > 0)
                    {
                        playerUnit.TakeSanityDamage(chosenAttack.sanityDamage);
                        Debug.Log($"Drains {chosenAttack.sanityDamage} Sanity");
                    }

                    ApplyAttackStatusEffects(chosenAttack, playerUnit);
                }
            }
        }

        if (playerHUD != null) playerHUD.SetHUD(playerUnit);

        yield return new WaitForSeconds(1.0f);
        NextTurn();
    }

    public void OnMainRunButton()
    {
        if (State != BattleState.PLAYERTURN_MAIN) return;

        State = BattleState.BUSY;
        ShowPanel(null);
        Debug.Log("Escaped from battle");

        State = BattleState.ESCAPED;
        EndBattle();
    }

    private void EndBattle()
    {
        ShowPanel(null);

        if (State == BattleState.WON)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.IsReturningFromBattle = true;
            }

            int totalXP = 0;
            foreach (Unit enemy in enemyUnits)
            {
                if (enemy != null && enemy.gameObject.activeSelf)
                {
                    totalXP += enemy.XPReward;
                }
            }

            int startLevel = playerUnit.Level;
            int startXP = playerUnit.CurrentXP;
            int startMaxXP = playerUnit.XPToNextLevel;

            playerUnit.GainXP(totalXP);
            playerUnit.SaveToManager();

            if (BattleVictoryUI.Instance != null)
            {
                BattleVictoryUI.Instance.ShowVictory(totalXP, startLevel, startXP, startMaxXP);
            }
            else
            {
                SceneManager.LoadScene(overworldSceneName);
            }
        }
        else if (State == BattleState.ESCAPED)
        {
            playerUnit.SaveToManager();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.IsReturningFromBattle = true;
            }

            SceneManager.LoadScene(overworldSceneName);
        }
        else if (State == BattleState.LOST)
        {
            if (BattleDefeatUI.Instance != null)
            {
                BattleDefeatUI.Instance.ShowDefeat();
            }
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

    public void OnItemSlot1() => ExecuteItem(0);
    public void OnItemSlot2() => ExecuteItem(1);
    public void OnItemSlot3() => ExecuteItem(2);
    public void OnItemSlot4() => ExecuteItem(3);

    private void ExecuteItem(int slotIndex)
    {
        if (State != BattleState.PLAYERTURN_ITEM_SUBMENU) return;

        if (slotIndex >= playerUnit.Inventory.Count)
        {
            Debug.Log("This inventory slot is empty");
            return;
        }

        InventoryItem item = playerUnit.Inventory[slotIndex];

        if (item.quantity <= 0)
        {
            Debug.Log($"You have run out of {item.itemName}");
            return;
        }

        StartCoroutine(PlayerItemSequence(item));
    }

    private IEnumerator PlayerItemSequence(InventoryItem item)
    {
        State = BattleState.BUSY;
        ShowPanel(null);

        item.quantity--;
        Debug.Log($"{playerUnit.UnitName} consumes {item.itemName}. Remaining: {item.quantity}");

        if (item.itemName == "Painkillers")
        {
            int healAmount = 40;
            playerUnit.Heal(healAmount);
            Debug.Log($"Physical pain subsides. Recovered {healAmount} HP");
        }
        else if (item.itemName == "Sedative")
        {
            int sanityAmount = 30;
            playerUnit.RestoreSanity(sanityAmount);
            Debug.Log($"The voices fade away. Recovered {sanityAmount} Sanity");
        }

        if (playerHUD != null) playerHUD.SetHUD(playerUnit);

        yield return new WaitForSeconds(1.0f);
        NextTurn();
    }
}
