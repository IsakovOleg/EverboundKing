using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TurnQueueController : MonoBehaviour
{
    private class TurnQueueEntry
    {
        public BattleUnitBase unit;
        public int initiative;
        public int dexterity;
        public int level;
        public float randomTieBreaker;
    }

    [Header("Scene Loading")]
    [SerializeField] private LevelLoader levelLoader;
    [SerializeField] private string newGameSceneName = "Menu";
    [SerializeField] private string newGameSceneName1 = "City";

    [Header("UI")]
    [SerializeField] private TurnQueueVisual turnQueueVisual;
    [SerializeField] private PlayerTurnPanelUI playerTurnPanel;

    [Header("Player Action Panel")]
    [SerializeField] private GameObject playerActionsPanel;

    [Header("Selection Info")]
    [SerializeField] private BattleSelectionController selectionController;

    [Header("Battle Result UI")]
    [SerializeField] private Image winScreenImage;
    [SerializeField] private Image loseScreenImage;
    [SerializeField] private float battleResultScreenDuration = 2f;

    [Header("Victory Rewards")]
    [SerializeField] private int victoryGoldReward = 25;
    [SerializeField] private int victoryMaterialReward = 10;
    [SerializeField] private int victoryFoodReward = 5;

    [SerializeField] private TMP_Text victoryGoldRewardText;
    [SerializeField] private TMP_Text victoryMaterialRewardText;
    [SerializeField] private TMP_Text victoryFoodRewardText;

    [Header("Movement")]
    [SerializeField] private BattleMoveController battleMoveController;
    [SerializeField] private float moveDistanceEpsilon = 0.05f;

    [Header("Attack")]
    [SerializeField] private BattleMeleeAttackController meleeAttackController;
    [SerializeField] private BattleArcherAttackController archerAttackController;
    [SerializeField] private BattleClericHealController clericHealController;

    [Header("Monster AI")]
    [SerializeField] private BattleMonsterAIController monsterAIController;

    [Header("Camera Focus")]
    [SerializeField] private Ortho2DZoomAnchor cameraController;
    [SerializeField] private Vector3 queueFocusOffset = Vector3.zero;
    [SerializeField] private float queueFocusOrthoSize = 6f;

    [Header("Start Delay")]
    [SerializeField] private int startDelayFrames = 1;

    private readonly List<TurnQueueEntry> turnQueue = new();
    private readonly List<BattleUnitBase> currentPlayerTurnGroup = new();
    private readonly HashSet<BattleUnitBase> unitsThatUsedAttackThisTurn = new();

    private bool isActive;
    private bool waitingForPlayerAction;
    private bool visualQueueBuilt;
    private bool battleFinished;

    private BattleUnitBase activePlayerUnit;
    private BattleUnitBase currentCircleUnit;

    private Coroutine startTurnCoroutine;
    private Coroutine battleResultCoroutine;

    private void Start()
    {
        HidePlayerActions();

        if (playerTurnPanel != null)
            playerTurnPanel.Hide();

        SetUnitInfoBlocked(false);
        HideBattleResultScreens();
    }

    public void BuildQueue(IEnumerable<BattleUnitBase> units)
    {
        StopStartTurnCoroutine();
        StopBattleResultCoroutine();

        battleFinished = false;

        HideBattleResultScreens();
        SetUnitInfoBlocked(false);
        StopMovement();
        ClearCurrentTurnCircle();

        if (turnQueueVisual != null)
            turnQueueVisual.SetSelectedUnit(null);

        turnQueue.Clear();
        currentPlayerTurnGroup.Clear();
        unitsThatUsedAttackThisTurn.Clear();

        if (monsterAIController != null)
            monsterAIController.ClearTargetReservations();

        activePlayerUnit = null;
        waitingForPlayerAction = false;
        visualQueueBuilt = false;

        if (turnQueueVisual != null)
            turnQueueVisual.Clear();

        foreach (BattleUnitBase unit in units)
        {
            if (unit == null)
                continue;

            if (unit.Stats == null)
                continue;

            if (unit.IsDead())
                continue;

            unit.ClearRemainingMoveDistance();

            TurnQueueEntry entry = new TurnQueueEntry
            {
                unit = unit,
                initiative = unit.GetInitiative(),
                dexterity = unit.Stats.Dexterity,
                level = unit.Stats.Level,
                randomTieBreaker = UnityEngine.Random.value
            };

            turnQueue.Add(entry);
        }

        turnQueue.Sort(CompareEntries);

        isActive = true;

        SkipStunnedUnits();
        UpdateVisualOrderOnly();
        HidePlayerActions();

        if (playerTurnPanel != null)
            playerTurnPanel.Hide();

        if (TryFinishBattleIfNeeded())
            return;

        startTurnCoroutine = StartCoroutine(StartFirstTurnAfterInitialBuild());
    }

    private IEnumerator StartFirstTurnAfterInitialBuild()
    {
        int frames = Mathf.Max(1, startDelayFrames);

        for (int i = 0; i < frames; i++)
            yield return null;

        startTurnCoroutine = null;

        StartCurrentTurn();
    }

    private void StopStartTurnCoroutine()
    {
        if (startTurnCoroutine != null)
        {
            StopCoroutine(startTurnCoroutine);
            startTurnCoroutine = null;
        }
    }

    private int CompareEntries(TurnQueueEntry a, TurnQueueEntry b)
    {
        int initiativeCompare = b.initiative.CompareTo(a.initiative);

        if (initiativeCompare != 0)
            return initiativeCompare;

        int dexterityCompare = b.dexterity.CompareTo(a.dexterity);

        if (dexterityCompare != 0)
            return dexterityCompare;

        int levelCompare = b.level.CompareTo(a.level);

        if (levelCompare != 0)
            return levelCompare;

        return b.randomTieBreaker.CompareTo(a.randomTieBreaker);
    }

    private void StartCurrentTurn()
    {
        if (battleFinished)
            return;

        RemoveDeadUnits();
        SkipStunnedUnits();

        if (TryFinishBattleIfNeeded())
            return;

        if (turnQueue.Count == 0)
        {
            activePlayerUnit = null;
            waitingForPlayerAction = false;
            currentPlayerTurnGroup.Clear();

            StopMovement();
            ClearCurrentTurnCircle();
            UnlockCameraInput();
            SetUnitInfoBlocked(false);

            if (turnQueueVisual != null)
                turnQueueVisual.SetSelectedUnit(null);

            UpdateVisualOrderOnly();
            HidePlayerActions();

            if (playerTurnPanel != null)
                playerTurnPanel.Hide();

            return;
        }

        BattleUnitBase firstUnit = turnQueue[0].unit;

        if (firstUnit == null)
        {
            EndFrontUnitTurn();
            StartCurrentTurn();
            return;
        }

        if (firstUnit.IsPlayerUnit)
            StartPlayerTurnGroup();
        else
            StartMonsterTurn(firstUnit);

        UpdateVisualOrderOnly();
    }

    private void StartPlayerTurnGroup()
    {
        if (battleFinished)
            return;

        BuildCurrentPlayerTurnGroup();

        if (currentPlayerTurnGroup.Count == 0)
        {
            EndFrontUnitTurn();
            StartCurrentTurn();
            return;
        }

        InitializeMovementForCurrentPlayerGroup();

        if (activePlayerUnit == null || !currentPlayerTurnGroup.Contains(activePlayerUnit))
            activePlayerUnit = currentPlayerTurnGroup[0];

        StartPlayerTurn(activePlayerUnit);
    }

    private void BuildCurrentPlayerTurnGroup()
    {
        currentPlayerTurnGroup.Clear();

        for (int i = 0; i < turnQueue.Count; i++)
        {
            BattleUnitBase unit = turnQueue[i].unit;

            if (unit == null)
                continue;

            if (!unit.IsPlayerUnit)
                break;

            if (unit.IsDead())
                continue;

            if (unit.IsStunned())
                continue;

            currentPlayerTurnGroup.Add(unit);
        }
    }

    private void InitializeMovementForCurrentPlayerGroup()
    {
        for (int i = 0; i < currentPlayerTurnGroup.Count; i++)
        {
            BattleUnitBase unit = currentPlayerTurnGroup[i];

            if (unit == null)
                continue;

            if (unit.RemainingMoveDistance > moveDistanceEpsilon)
                continue;

            float fullDistance = GetFullMoveDistance(unit);
            unit.SetRemainingMoveDistance(fullDistance);
        }
    }

    private float GetFullMoveDistance(BattleUnitBase unit)
    {
        if (battleMoveController == null)
            return 0f;

        return battleMoveController.GetFullMoveDistance(unit);
    }

    private void StartPlayerTurn(BattleUnitBase unit)
    {
        if (battleFinished)
            return;

        if (unit == null)
            return;

        activePlayerUnit = unit;
        waitingForPlayerAction = true;

        SetUnitInfoBlocked(false);
        UnlockCameraInput();
        SetCurrentTurnCircle(unit);
        ShowPlayerActions();

        UpdatePlayerTurnPanelFromQueuePortrait();
        UpdateQueueSelectedSprite();
        FocusCameraOnUnit(unit);
    }

    private void StartMonsterTurn(BattleUnitBase unit)
    {
        if (battleFinished)
            return;

        CancelMovePreview();
        CancelAllAttackTargeting();

        SetUnitInfoBlocked(false);

        activePlayerUnit = null;
        waitingForPlayerAction = false;
        currentPlayerTurnGroup.Clear();

        HidePlayerActions();

        if (playerTurnPanel != null)
            playerTurnPanel.Hide();

        SetCurrentTurnCircle(unit);

        if (turnQueueVisual != null)
            turnQueueVisual.SetSelectedUnit(unit);

        FocusCameraOnUnit(unit);
        LockCameraInput();

        if (monsterAIController != null)
        {
            monsterAIController.TakeTurn(unit, EndCurrentTurn);
            return;
        }

        EndCurrentTurn();
    }

    public void OnQueueItemClicked(BattleUnitBase unit)
    {
        if (battleFinished)
            return;

        if (unit == null)
            return;

        bool canSwitchToThisPlayer =
            unit.IsPlayerUnit &&
            currentPlayerTurnGroup.Contains(unit);

        if (canSwitchToThisPlayer)
        {
            SetActivePlayerUnit(unit);
            FocusCameraOnUnit(unit);
            return;
        }

        FocusCameraOnUnit(unit);
    }

    private void SetActivePlayerUnit(BattleUnitBase unit)
    {
        if (battleFinished)
            return;

        if (unit == null)
            return;

        if (!currentPlayerTurnGroup.Contains(unit))
            return;

        if (activePlayerUnit == unit)
            return;

        if (IsUnitMoving())
            return;

        CancelMovePreview();
        CancelAllAttackTargeting();

        SetUnitInfoBlocked(false);

        activePlayerUnit = unit;
        waitingForPlayerAction = true;

        ShowPlayerActions();
        SetCurrentTurnCircle(unit);

        UpdatePlayerTurnPanelFromQueuePortrait();
        UpdateQueueSelectedSprite();
    }

    private void FocusCameraOnUnit(BattleUnitBase unit)
    {
        if (unit == null)
            return;

        if (cameraController == null)
            return;

        cameraController.FocusOnWorldPosition(
            unit.transform.position + queueFocusOffset,
            queueFocusOrthoSize
        );
    }

    public void EndCurrentTurn()
    {
        if (!isActive)
            return;

        if (battleFinished)
            return;

        SetUnitInfoBlocked(false);

        StopMovement();
        CancelAllAttackTargeting();
        RemoveDeadUnits();

        if (TryFinishBattleIfNeeded())
            return;

        ClearCurrentTurnCircle();

        if (turnQueueVisual != null)
            turnQueueVisual.SetSelectedUnit(null);

        if (turnQueue.Count == 0)
        {
            UpdateVisualOrderOnly();
            HidePlayerActions();
            UnlockCameraInput();

            if (playerTurnPanel != null)
                playerTurnPanel.Hide();

            return;
        }

        if (waitingForPlayerAction && activePlayerUnit != null && currentPlayerTurnGroup.Contains(activePlayerUnit))
            EndSelectedPlayerUnitTurn(activePlayerUnit);
        else
            EndFrontUnitTurn();

        activePlayerUnit = null;
        waitingForPlayerAction = false;
        currentPlayerTurnGroup.Clear();

        HidePlayerActions();

        if (playerTurnPanel != null)
            playerTurnPanel.Hide();

        StartCurrentTurn();
    }

    private void EndSelectedPlayerUnitTurn(BattleUnitBase unit)
    {
        int index = FindUnitIndex(unit);

        if (index == -1)
            return;

        BattleUnitBase endedUnit = turnQueue[index].unit;

        if (endedUnit != null)
        {
            endedUnit.TickStatusesAfterTurn();
            endedUnit.ClearRemainingMoveDistance();
            unitsThatUsedAttackThisTurn.Remove(endedUnit);
        }

        MoveEntryToEnd(index);
    }

    private void EndFrontUnitTurn()
    {
        if (turnQueue.Count == 0)
            return;

        BattleUnitBase currentUnit = turnQueue[0].unit;

        if (currentUnit != null)
        {
            currentUnit.TickStatusesAfterTurn();
            currentUnit.ClearRemainingMoveDistance();
            unitsThatUsedAttackThisTurn.Remove(currentUnit);
        }

        MoveEntryToEnd(0);
    }

    private int FindUnitIndex(BattleUnitBase unit)
    {
        for (int i = 0; i < turnQueue.Count; i++)
        {
            if (turnQueue[i].unit == unit)
                return i;
        }

        return -1;
    }

    private void MoveEntryToEnd(int index)
    {
        if (index < 0 || index >= turnQueue.Count)
            return;

        TurnQueueEntry entry = turnQueue[index];

        turnQueue.RemoveAt(index);
        turnQueue.Add(entry);
    }

    private void SkipStunnedUnits()
    {
        int safeCounter = 0;

        while (turnQueue.Count > 0 && safeCounter < 100)
        {
            safeCounter++;

            TurnQueueEntry current = turnQueue[0];

            if (current.unit == null)
            {
                turnQueue.RemoveAt(0);
                ForceRebuildQueueVisual();
                continue;
            }

            if (current.unit.IsDead())
            {
                RemoveUnitFromBattle(current.unit);
                turnQueue.RemoveAt(0);
                ForceRebuildQueueVisual();
                continue;
            }

            if (!current.unit.IsStunned())
                break;

            current.unit.TickStatusesAfterTurn();
            current.unit.ClearRemainingMoveDistance();
            unitsThatUsedAttackThisTurn.Remove(current.unit);

            MoveEntryToEnd(0);
        }
    }

    private void RemoveDeadUnits()
    {
        bool removedAnyUnit = false;

        for (int i = turnQueue.Count - 1; i >= 0; i--)
        {
            BattleUnitBase unit = turnQueue[i].unit;

            if (unit == null)
            {
                turnQueue.RemoveAt(i);
                removedAnyUnit = true;
                continue;
            }

            if (!unit.IsDead())
                continue;

            RemoveUnitFromBattle(unit);
            turnQueue.RemoveAt(i);
            removedAnyUnit = true;
        }

        for (int i = currentPlayerTurnGroup.Count - 1; i >= 0; i--)
        {
            BattleUnitBase unit = currentPlayerTurnGroup[i];

            if (unit == null || unit.IsDead())
                currentPlayerTurnGroup.RemoveAt(i);
        }

        if (removedAnyUnit)
            ForceRebuildQueueVisual();
    }

    private void RemoveUnitFromBattle(BattleUnitBase unit)
    {
        if (unit == null)
            return;

        RemoveDeadPlayerCharacterFromGameSession(unit);

        unitsThatUsedAttackThisTurn.Remove(unit);
        currentPlayerTurnGroup.Remove(unit);

        unit.ClearRemainingMoveDistance();
        unit.SetTurnCircleVisible(false);

        if (currentCircleUnit == unit)
            currentCircleUnit = null;

        if (activePlayerUnit == unit)
        {
            activePlayerUnit = null;
            waitingForPlayerAction = false;

            HidePlayerActions();

            if (playerTurnPanel != null)
                playerTurnPanel.Hide();
        }

        if (turnQueueVisual != null)
            turnQueueVisual.SetSelectedUnit(null);

        unit.gameObject.SetActive(false);
        Destroy(unit.gameObject);
    }

    private void RemoveDeadPlayerCharacterFromGameSession(BattleUnitBase unit)
    {
        if (unit == null)
            return;

        if (!unit.IsPlayerUnit)
            return;

        if (GameSession.Instance == null)
            return;

        if (unit is CharacterBattleUnit characterUnit)
        {
            if (characterUnit.Data != null)
                GameSession.Instance.RemoveHiredCharacter(characterUnit.Data);
        }
    }

    private bool TryFinishBattleIfNeeded()
    {
        if (battleFinished)
            return true;

        int alivePlayers = 0;
        int aliveEnemies = 0;

        for (int i = 0; i < turnQueue.Count; i++)
        {
            BattleUnitBase unit = turnQueue[i].unit;

            if (unit == null)
                continue;

            if (unit.IsDead())
                continue;

            if (unit.IsPlayerUnit)
                alivePlayers++;
            else
                aliveEnemies++;
        }

        if (alivePlayers <= 0)
        {
            FinishBattle(false);
            return true;
        }

        if (aliveEnemies <= 0)
        {
            FinishBattle(true);
            return true;
        }

        return false;
    }

    private void FinishBattle(bool playerWon)
    {
        if (battleFinished)
            return;

        battleFinished = true;
        isActive = false;
        waitingForPlayerAction = false;

        StopStartTurnCoroutine();
        StopMovement();
        CancelAllAttackTargeting();

        SetUnitInfoBlocked(false);
        HidePlayerActions();

        if (playerTurnPanel != null)
            playerTurnPanel.Hide();

        ClearCurrentTurnCircle();

        if (turnQueueVisual != null)
            turnQueueVisual.SetSelectedUnit(null);

        UnlockCameraInput();

        if (playerWon)
            ApplyVictoryRewardsToGameSession();
        else
            ResetGameSessionAfterDefeat();

        battleResultCoroutine = StartCoroutine(ShowBattleResultScreen(playerWon));
    }

    private IEnumerator ShowBattleResultScreen(bool playerWon)
    {
        HideBattleResultScreens();

        if (playerWon)
        {
            if (winScreenImage != null)
                winScreenImage.gameObject.SetActive(true);

            ShowVictoryRewardTexts();
        }
        else
        {
            if (loseScreenImage != null)
                loseScreenImage.gameObject.SetActive(true);

            HideVictoryRewardTexts();
        }

        yield return new WaitForSeconds(battleResultScreenDuration);

        if (playerWon)
            OnVictoryScreenFinished();
        else
            OnDefeatScreenFinished();

        battleResultCoroutine = null;
    }

    private void OnVictoryScreenFinished()
    {
        if (levelLoader != null)
            levelLoader.LoadLevel(newGameSceneName1);
    }

    private void OnDefeatScreenFinished()
    {
        if (levelLoader != null)
            levelLoader.LoadLevel(newGameSceneName);
    }

    private void HideBattleResultScreens()
    {
        if (winScreenImage != null)
            winScreenImage.gameObject.SetActive(false);

        if (loseScreenImage != null)
            loseScreenImage.gameObject.SetActive(false);

        HideVictoryRewardTexts();
    }

    private void ShowVictoryRewardTexts()
    {
        SetRewardText(victoryGoldRewardText, victoryGoldReward);
        SetRewardText(victoryMaterialRewardText, victoryMaterialReward);
        SetRewardText(victoryFoodRewardText, victoryFoodReward);
    }

    private void HideVictoryRewardTexts()
    {
        if (victoryGoldRewardText != null)
            victoryGoldRewardText.gameObject.SetActive(false);

        if (victoryMaterialRewardText != null)
            victoryMaterialRewardText.gameObject.SetActive(false);

        if (victoryFoodRewardText != null)
            victoryFoodRewardText.gameObject.SetActive(false);
    }

    private void SetRewardText(TMP_Text rewardText, int amount)
    {
        if (rewardText == null)
            return;

        rewardText.gameObject.SetActive(true);

        if (amount >= 0)
            rewardText.text = "+" + amount;
        else
            rewardText.text = amount.ToString();
    }

    private void ApplyVictoryRewardsToGameSession()
    {
        if (GameSession.Instance == null)
            return;

        GameSession.Instance.AddResources(
            victoryGoldReward,
            victoryFoodReward,
            victoryMaterialReward
        );

        GameSession.Instance.month += 1;
    }

    private void ResetGameSessionAfterDefeat()
    {
        if (GameSession.Instance == null)
            return;

        GameSession.Instance.ResetSession();
    }

    private void StopBattleResultCoroutine()
    {
        if (battleResultCoroutine != null)
        {
            StopCoroutine(battleResultCoroutine);
            battleResultCoroutine = null;
        }
    }

    private void ForceRebuildQueueVisual()
    {
        if (turnQueueVisual == null)
            return;

        List<BattleUnitBase> units = GetCurrentQueueUnits();

        turnQueueVisual.Clear();
        turnQueueVisual.BuildQueueOnce(units, OnQueueItemClicked);

        visualQueueBuilt = true;

        if (activePlayerUnit != null)
            turnQueueVisual.SetSelectedUnit(activePlayerUnit);
        else
            turnQueueVisual.SetSelectedUnit(null);
    }

    private void UpdateVisualOrderOnly()
    {
        if (turnQueueVisual == null)
            return;

        List<BattleUnitBase> units = GetCurrentQueueUnits();

        if (!visualQueueBuilt)
        {
            turnQueueVisual.BuildQueueOnce(units, OnQueueItemClicked);
            visualQueueBuilt = true;
        }
        else
        {
            turnQueueVisual.ApplyOrder(units);
        }
    }

    private List<BattleUnitBase> GetCurrentQueueUnits()
    {
        List<BattleUnitBase> units = new();

        for (int i = 0; i < turnQueue.Count; i++)
        {
            if (turnQueue[i].unit != null)
                units.Add(turnQueue[i].unit);
        }

        return units;
    }

    private void UpdatePlayerTurnPanelFromQueuePortrait()
    {
        if (playerTurnPanel == null)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
        {
            playerTurnPanel.Hide();
            return;
        }

        Texture portraitTexture = null;

        if (turnQueueVisual != null)
            portraitTexture = turnQueueVisual.GetPortraitTexture(activePlayerUnit);

        playerTurnPanel.ShowForUnit(
            activePlayerUnit,
            OnMoveAction,
            OnAttackAction,
            EndCurrentTurn,
            OnPlayerPortraitFocusClicked,
            portraitTexture
        );
    }

    private void OnPlayerPortraitFocusClicked()
    {
        if (battleFinished)
            return;

        if (!waitingForPlayerAction)
            return;

        if (activePlayerUnit == null)
            return;

        FocusCameraOnUnit(activePlayerUnit);
        SetCurrentTurnCircle(activePlayerUnit);
        UpdateQueueSelectedSprite();
    }

    private void UpdateQueueSelectedSprite()
    {
        if (turnQueueVisual == null)
            return;

        turnQueueVisual.SetSelectedUnit(activePlayerUnit);
    }

    private void ShowPlayerActions()
    {
        if (battleFinished)
            return;

        if (playerActionsPanel != null && !playerActionsPanel.activeSelf)
            playerActionsPanel.SetActive(true);

        UpdatePlayerTurnPanelFromQueuePortrait();
    }

    private void HidePlayerActions()
    {
        if (playerActionsPanel != null && playerActionsPanel.activeSelf)
            playerActionsPanel.SetActive(false);
    }

    private bool IsUnitMoving()
    {
        return battleMoveController != null && battleMoveController.IsUnitMoving;
    }

    private void CancelMovePreview()
    {
        if (battleMoveController != null)
            battleMoveController.CancelMovePathPreview();
    }

    private void StopMovement()
    {
        if (battleMoveController != null)
            battleMoveController.StopMovement();
    }

    private void CancelAllAttackTargeting()
    {
        if (meleeAttackController != null)
            meleeAttackController.CancelMeleeAttackTargeting();

        if (archerAttackController != null)
            archerAttackController.CancelArcherAttackTargeting();

        if (clericHealController != null)
            clericHealController.CancelClericHealTargeting();
    }

    private void SetUnitInfoBlocked(bool blocked)
    {
        if (selectionController != null)
            selectionController.SetUnitInfoInputBlocked(blocked);
    }

    private void LockCameraInput()
    {
        if (cameraController != null)
            cameraController.SetManualInputEnabled(false);
    }

    private void UnlockCameraInput()
    {
        if (cameraController != null)
            cameraController.SetManualInputEnabled(true);
    }

    private void SetCurrentTurnCircle(BattleUnitBase unit)
    {
        if (currentCircleUnit != null && currentCircleUnit != unit)
            currentCircleUnit.SetTurnCircleVisible(false);

        currentCircleUnit = unit;

        if (currentCircleUnit != null)
            currentCircleUnit.SetTurnCircleVisible(true);
    }

    private void ClearCurrentTurnCircle()
    {
        if (currentCircleUnit != null)
            currentCircleUnit.SetTurnCircleVisible(false);

        currentCircleUnit = null;
    }

    private bool HasUnitUsedAttack(BattleUnitBase unit)
    {
        if (unit == null)
            return true;

        return unitsThatUsedAttackThisTurn.Contains(unit);
    }

    private void MarkUnitAttackUsed(BattleUnitBase unit)
    {
        if (unit == null)
            return;

        unitsThatUsedAttackThisTurn.Add(unit);
    }

    private void ReturnToPlayerControlAfterAction(BattleUnitBase unit)
    {
        if (battleFinished)
            return;

        SetUnitInfoBlocked(false);

        RemoveDeadUnits();

        if (TryFinishBattleIfNeeded())
            return;

        UpdateVisualOrderOnly();

        if (!waitingForPlayerAction)
            return;

        if (activePlayerUnit == null)
            return;

        if (activePlayerUnit.IsDead())
        {
            RemoveDeadUnits();

            if (TryFinishBattleIfNeeded())
                return;

            UpdateVisualOrderOnly();
            HidePlayerActions();

            if (playerTurnPanel != null)
                playerTurnPanel.Hide();

            return;
        }

        ShowPlayerActions();
        SetCurrentTurnCircle(activePlayerUnit);

        UpdatePlayerTurnPanelFromQueuePortrait();
        UpdateQueueSelectedSprite();
    }

    public void OnMoveAction()
    {
        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        if (battleMoveController == null)
            return;

        if (!activePlayerUnit.HasMoveDistanceLeft(moveDistanceEpsilon))
            return;

        SetUnitInfoBlocked(false);
        CancelAllAttackTargeting();

        battleMoveController.BeginMovePathPreview(
            activePlayerUnit,
            activePlayerUnit.RemainingMoveDistance,
            OnUnitMoveStarted,
            OnUnitMoveFinished
        );
    }

    private void OnUnitMoveStarted(BattleUnitBase unit)
    {
        HidePlayerActions();

        if (unit != null)
            unit.SetTurnCircleVisible(false);
    }

    private void OnUnitMoveFinished(BattleUnitBase unit, float spentDistance)
    {
        if (battleFinished)
            return;

        if (unit != null)
            unit.SpendMoveDistance(spentDistance);

        if (battleMoveController != null && battleMoveController.EndTurnAfterMove)
        {
            EndCurrentTurn();
            return;
        }

        if (waitingForPlayerAction && activePlayerUnit != null)
            ShowPlayerActions();

        if (unit != null && unit == activePlayerUnit)
            SetCurrentTurnCircle(unit);

        UpdatePlayerTurnPanelFromQueuePortrait();
    }

    public void OnAttackAction()
    {
        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        if (HasUnitUsedAttack(activePlayerUnit))
            return;

        CancelMovePreview();
        CancelAllAttackTargeting();

        SetUnitInfoBlocked(true);
        HidePlayerActions();

        BattleBasicActionType actionType =
            BattleBasicActionResolver.GetBasicActionType(activePlayerUnit);

        switch (actionType)
        {
            case BattleBasicActionType.MeleeAttack:
                if (meleeAttackController == null)
                {
                    SetUnitInfoBlocked(false);
                    ShowPlayerActions();
                    return;
                }

                meleeAttackController.BeginMeleeAttackTargeting(
                    activePlayerUnit,
                    OnMeleeAttackStarted,
                    OnMeleeAttackFinished,
                    OnMeleeAttackCanceled
                );
                break;

            case BattleBasicActionType.ArcherAttack:
                if (archerAttackController == null)
                {
                    SetUnitInfoBlocked(false);
                    ShowPlayerActions();
                    return;
                }

                archerAttackController.BeginArcherAttackTargeting(
                    activePlayerUnit,
                    OnArcherAttackStarted,
                    OnArcherAttackFinished,
                    OnArcherAttackCanceled
                );
                break;

            case BattleBasicActionType.MagicAttack:
                SetUnitInfoBlocked(false);
                ShowPlayerActions();
                break;

            case BattleBasicActionType.HealAlly:
                if (clericHealController == null)
                {
                    SetUnitInfoBlocked(false);
                    ShowPlayerActions();
                    return;
                }

                clericHealController.BeginClericHealTargeting(
                    activePlayerUnit,
                    OnClericHealStarted,
                    OnClericHealFinished,
                    OnClericHealCanceled
                );
                break;
        }
    }

    private void OnArcherAttackStarted(BattleUnitBase unit)
    {
        HidePlayerActions();

        if (unit != null)
            unit.SetTurnCircleVisible(false);
    }

    private void OnArcherAttackFinished(BattleUnitBase attackerUnit, BattleUnitBase targetUnit)
    {
        SetUnitInfoBlocked(false);

        MarkUnitAttackUsed(attackerUnit);
        ReturnToPlayerControlAfterAction(attackerUnit);
    }

    private void OnArcherAttackCanceled()
    {
        SetUnitInfoBlocked(false);

        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        ShowPlayerActions();
        SetCurrentTurnCircle(activePlayerUnit);
        UpdatePlayerTurnPanelFromQueuePortrait();
    }

    private void OnClericHealStarted(BattleUnitBase unit)
    {
        HidePlayerActions();

        if (unit != null)
            unit.SetTurnCircleVisible(false);
    }

    private void OnClericHealFinished(BattleUnitBase healerUnit, BattleUnitBase targetUnit)
    {
        SetUnitInfoBlocked(false);

        MarkUnitAttackUsed(healerUnit);
        ReturnToPlayerControlAfterAction(healerUnit);
    }

    private void OnClericHealCanceled()
    {
        SetUnitInfoBlocked(false);

        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        ShowPlayerActions();
        SetCurrentTurnCircle(activePlayerUnit);
        UpdatePlayerTurnPanelFromQueuePortrait();
    }

    private void OnMeleeAttackStarted(BattleUnitBase unit)
    {
        HidePlayerActions();

        if (unit != null)
            unit.SetTurnCircleVisible(false);
    }

    private void OnMeleeAttackFinished(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetUnit,
        float spentMoveDistance)
    {
        SetUnitInfoBlocked(false);

        if (attackerUnit != null)
        {
            attackerUnit.SpendMoveDistance(spentMoveDistance);
            MarkUnitAttackUsed(attackerUnit);
        }

        ReturnToPlayerControlAfterAction(attackerUnit);
    }

    private void OnMeleeAttackCanceled()
    {
        SetUnitInfoBlocked(false);

        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        ShowPlayerActions();
        SetCurrentTurnCircle(activePlayerUnit);
        UpdatePlayerTurnPanelFromQueuePortrait();
    }

    public void OnSkillAction()
    {
        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        SetUnitInfoBlocked(false);
        CancelMovePreview();
        CancelAllAttackTargeting();
    }

    public void OnDefendAction()
    {
        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        SetUnitInfoBlocked(false);
        CancelMovePreview();
        CancelAllAttackTargeting();

        EndCurrentTurn();
    }

    public void OnSkipTurnAction()
    {
        if (battleFinished)
            return;

        if (!waitingForPlayerAction || activePlayerUnit == null)
            return;

        if (IsUnitMoving())
            return;

        SetUnitInfoBlocked(false);
        CancelMovePreview();
        CancelAllAttackTargeting();

        EndCurrentTurn();
    }
}