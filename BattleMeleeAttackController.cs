using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BattleMeleeAttackController : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private BattleMoveController moveController;
    [SerializeField] private BattleSelectionController selectionController;

    [Header("Attack Settings")]
    [SerializeField] private float attackPointTolerance = 0.18f;

    [Header("Animation Fallback")]
    [SerializeField] private float meleeAttackAnimationDuration = 0.6f;

    private bool isAttackTargetingActive;
    private bool isAttackAnimationPlaying;

    private BattleUnitBase attacker;
    private BattleUnitBase currentHoveredEnemy;
    private BattleUnitBase currentHighlightedEnemy;

    private List<Vector3> currentAttackMovePath;
    private Vector3 currentAttackPoint;
    private float currentAttackMoveDistance;
    private bool canAttackCurrentEnemy;

    private Action<BattleUnitBase> onAttackStarted;
    private Action<BattleUnitBase, BattleUnitBase, float> onAttackFinished;
    private Action onAttackCanceled;

    public void BeginMeleeAttackTargeting(
        BattleUnitBase activeUnit,
        Action<BattleUnitBase> attackStartedCallback,
        Action<BattleUnitBase, BattleUnitBase, float> attackFinishedCallback,
        Action attackCanceledCallback)
    {
        if (activeUnit == null)
            return;

        if (moveController == null)
            return;

        if (selectionController == null)
            return;

        if (moveController.IsUnitMoving)
            return;

        if (isAttackAnimationPlaying)
            return;

        attacker = activeUnit;

        onAttackStarted = attackStartedCallback;
        onAttackFinished = attackFinishedCallback;
        onAttackCanceled = attackCanceledCallback;

        isAttackTargetingActive = true;

        currentHoveredEnemy = null;
        currentHighlightedEnemy = null;
        currentAttackMovePath = null;
        currentAttackPoint = Vector3.zero;
        currentAttackMoveDistance = 0f;
        canAttackCurrentEnemy = false;

        moveController.CancelMovePathPreview();
        moveController.ClearExternalPathPreview(false);
    }

    public void CancelMeleeAttackTargeting()
    {
        CancelMeleeAttackTargeting(true);
    }

    private void CancelMeleeAttackTargeting(bool invokeCancelCallback)
    {
        if (isAttackAnimationPlaying)
            return;

        bool wasActive = isAttackTargetingActive;

        isAttackTargetingActive = false;

        attacker = null;
        currentHoveredEnemy = null;
        currentAttackMovePath = null;
        currentAttackPoint = Vector3.zero;
        currentAttackMoveDistance = 0f;
        canAttackCurrentEnemy = false;

        HideHoverCircle();

        if (moveController != null)
            moveController.ClearExternalPathPreview(true);

        onAttackStarted = null;
        onAttackFinished = null;

        Action canceledCallback = onAttackCanceled;
        onAttackCanceled = null;

        if (wasActive && invokeCancelCallback)
            canceledCallback?.Invoke();
    }

    private void Update()
    {
        if (!isAttackTargetingActive)
            return;

        if (isAttackAnimationPlaying)
            return;

        if (attacker == null || attacker.IsDead())
        {
            CancelMeleeAttackTargeting(true);
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelMeleeAttackTargeting(true);
            return;
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelMeleeAttackTargeting(true);
            return;
        }

        UpdateHoveredEnemy();

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            TryConfirmAttack();
        }
    }

    private void UpdateHoveredEnemy()
    {
        BattleUnitBase hoveredEnemy = GetEnemyUnderMouse();

        if (hoveredEnemy != currentHoveredEnemy)
        {
            HideHoverCircle();

            currentHoveredEnemy = hoveredEnemy;
            currentAttackMovePath = null;
            currentAttackPoint = Vector3.zero;
            currentAttackMoveDistance = 0f;
            canAttackCurrentEnemy = false;

            if (moveController != null)
                moveController.ClearExternalPathPreview(false);
        }

        if (currentHoveredEnemy == null)
        {
            HideHoverCircle();

            if (moveController != null)
                moveController.ClearExternalPathPreview(false);

            return;
        }

        ShowHoverCircle(currentHoveredEnemy);

        canAttackCurrentEnemy = BuildAttackPlan(
            attacker,
            currentHoveredEnemy,
            out currentAttackMovePath,
            out currentAttackPoint,
            out currentAttackMoveDistance
        );

        if (currentAttackMovePath != null && currentAttackMovePath.Count >= 2)
        {
            moveController.ShowExternalPathPreview(
                attacker,
                currentAttackMovePath,
                canAttackCurrentEnemy
            );
        }
        else
        {
            moveController.ClearExternalPathPreview(false);
        }
    }

    private BattleUnitBase GetEnemyUnderMouse()
    {
        if (selectionController == null)
            return null;

        BattleUnitBase unit = selectionController.GetUnitUnderMouse();

        if (unit == null)
            return null;

        if (unit == attacker)
            return null;

        if (attacker != null && unit.IsPlayerUnit == attacker.IsPlayerUnit)
            return null;

        if (unit.IsDead())
            return null;

        return unit;
    }

    private bool BuildAttackPlan(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetEnemy,
        out List<Vector3> movePath,
        out Vector3 selectedAttackPoint,
        out float moveDistance)
    {
        movePath = null;
        selectedAttackPoint = Vector3.zero;
        moveDistance = 0f;

        if (attackerUnit == null || targetEnemy == null)
            return false;

        if (!TryGetTargetAttackPoints(
                targetEnemy,
                out Vector3 leftPoint,
                out Vector3 rightPoint))
        {
            return false;
        }

        if (IsUnitAtAttackPoint(attackerUnit, leftPoint))
        {
            selectedAttackPoint = leftPoint;
            movePath = null;
            moveDistance = 0f;
            return true;
        }

        if (IsUnitAtAttackPoint(attackerUnit, rightPoint))
        {
            selectedAttackPoint = rightPoint;
            movePath = null;
            moveDistance = 0f;
            return true;
        }

        if (attackerUnit.RemainingMoveDistance <= 0.05f)
            return false;

        bool leftPreviewExists = TryBuildPathPreviewToAttackPoint(
            attackerUnit,
            leftPoint,
            attackerUnit.RemainingMoveDistance,
            true,
            out List<Vector3> leftPreviewPath,
            out float leftFullDistance,
            out bool leftReachable
        );

        bool rightPreviewExists = TryBuildPathPreviewToAttackPoint(
            attackerUnit,
            rightPoint,
            attackerUnit.RemainingMoveDistance,
            false,
            out List<Vector3> rightPreviewPath,
            out float rightFullDistance,
            out bool rightReachable
        );

        if (!leftPreviewExists && !rightPreviewExists)
            return false;

        if (leftReachable && rightReachable)
        {
            if (leftFullDistance <= rightFullDistance)
            {
                movePath = leftPreviewPath;
                selectedAttackPoint = leftPoint;
                moveDistance = leftFullDistance;
            }
            else
            {
                movePath = rightPreviewPath;
                selectedAttackPoint = rightPoint;
                moveDistance = rightFullDistance;
            }

            return true;
        }

        if (leftReachable)
        {
            movePath = leftPreviewPath;
            selectedAttackPoint = leftPoint;
            moveDistance = leftFullDistance;
            return true;
        }

        if (rightReachable)
        {
            movePath = rightPreviewPath;
            selectedAttackPoint = rightPoint;
            moveDistance = rightFullDistance;
            return true;
        }

        if (leftPreviewExists && rightPreviewExists)
        {
            if (leftFullDistance <= rightFullDistance)
            {
                movePath = leftPreviewPath;
                selectedAttackPoint = leftPoint;
                moveDistance = leftFullDistance;
            }
            else
            {
                movePath = rightPreviewPath;
                selectedAttackPoint = rightPoint;
                moveDistance = rightFullDistance;
            }

            return false;
        }

        if (leftPreviewExists)
        {
            movePath = leftPreviewPath;
            selectedAttackPoint = leftPoint;
            moveDistance = leftFullDistance;
            return false;
        }

        movePath = rightPreviewPath;
        selectedAttackPoint = rightPoint;
        moveDistance = rightFullDistance;
        return false;
    }

    private bool TryBuildPathPreviewToAttackPoint(
        BattleUnitBase attackerUnit,
        Vector3 attackPoint,
        float maxMoveDistance,
        bool rebuildNavMesh,
        out List<Vector3> path,
        out float fullDistance,
        out bool canReach)
    {
        path = null;
        fullDistance = 0f;
        canReach = false;

        bool previewOk = moveController.TryBuildPathPreviewForExternalTarget(
            attackerUnit,
            attackPoint,
            maxMoveDistance,
            out List<Vector3> previewPath,
            out float previewFullDistance,
            out bool previewCanReach,
            rebuildNavMesh
        );

        if (!previewOk)
            return false;

        if (previewPath == null || previewPath.Count < 2)
            return false;

        path = previewPath;
        fullDistance = previewFullDistance;
        canReach = previewCanReach;

        if (!canReach)
            return true;

        Vector3 endPoint = previewPath[previewPath.Count - 1];

        if (Vector3.Distance(endPoint, attackPoint) > attackPointTolerance + 0.2f)
            canReach = false;

        return true;
    }

    private bool IsUnitAtAttackPoint(BattleUnitBase unit, Vector3 attackPoint)
    {
        if (unit == null)
            return false;

        Vector3 unitPosition = unit.transform.position;
        unitPosition.z = 0f;

        attackPoint.z = 0f;

        return Vector3.Distance(unitPosition, attackPoint) <= attackPointTolerance;
    }

    private bool TryGetTargetAttackPoints(
        BattleUnitBase targetEnemy,
        out Vector3 leftPoint,
        out Vector3 rightPoint)
    {
        leftPoint = Vector3.zero;
        rightPoint = Vector3.zero;

        if (targetEnemy == null)
            return false;

        BattleMeleeAttackPoints attackPoints =
            targetEnemy.GetComponentInChildren<BattleMeleeAttackPoints>(true);

        if (attackPoints == null)
            return false;

        return attackPoints.TryGetPoints(out leftPoint, out rightPoint);
    }

    private void TryConfirmAttack()
    {
        if (attacker == null)
            return;

        if (currentHoveredEnemy == null)
            return;

        if (!canAttackCurrentEnemy)
            return;

        BattleUnitBase savedAttacker = attacker;
        BattleUnitBase savedTarget = currentHoveredEnemy;
        Vector3 savedAttackPoint = currentAttackPoint;

        isAttackTargetingActive = false;

        HideHoverCircle();

        onAttackStarted?.Invoke(savedAttacker);

        if (currentAttackMovePath == null || currentAttackMovePath.Count < 2)
        {
            moveController.ClearExternalPathPreview(true);

            StartCoroutine(PlayMeleeAttackAnimationThenFinish(
                savedAttacker,
                savedTarget,
                savedAttackPoint,
                0f
            ));

            return;
        }

        List<Vector3> savedPath = new List<Vector3>(currentAttackMovePath);
        float savedDistance = currentAttackMoveDistance;

        currentHoveredEnemy = null;
        currentAttackMovePath = null;
        currentAttackPoint = Vector3.zero;
        currentAttackMoveDistance = 0f;
        canAttackCurrentEnemy = false;

        moveController.MoveUnitByExternalPath(
            savedAttacker,
            savedPath,
            savedDistance,
            (movedUnit, spentDistance) =>
            {
                StartCoroutine(PlayMeleeAttackAnimationThenFinish(
                    movedUnit,
                    savedTarget,
                    savedAttackPoint,
                    spentDistance
                ));
            }
        );
    }

    private IEnumerator PlayMeleeAttackAnimationThenFinish(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetEnemy,
        Vector3 attackPoint,
        float spentDistance)
    {
        isAttackAnimationPlaying = true;

        if (attackerUnit == null || targetEnemy == null)
        {
            isAttackAnimationPlaying = false;
            FinishAttack(attackerUnit, targetEnemy, spentDistance);
            yield break;
        }

        UnitSideView attackerView = attackerUnit.GetComponent<UnitSideView>();

        if (attackerView != null)
            attackerView.LookAt(targetEnemy.transform.position);

        UnitSideView targetView = targetEnemy.GetComponent<UnitSideView>();

        if (targetView != null)
            targetView.LookAt(attackerUnit.transform.position);

        BattleUnitAnimatorState animatorState =
            attackerUnit.GetComponentInChildren<BattleUnitAnimatorState>(true);

        if (animatorState != null)
        {
            yield return animatorState.PlayAttackAndWait();
        }
        else
        {
            if (meleeAttackAnimationDuration > 0f)
                yield return new WaitForSeconds(meleeAttackAnimationDuration);
            else
                yield return null;
        }

        ExecuteMeleeAttack(attackerUnit, targetEnemy, attackPoint);

        isAttackAnimationPlaying = false;

        FinishAttack(attackerUnit, targetEnemy, spentDistance);
    }

    private void ExecuteMeleeAttack(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetEnemy,
        Vector3 attackPoint)
    {
        if (attackerUnit == null || targetEnemy == null)
            return;

        if (targetEnemy.IsDead())
            return;

        if (!IsUnitAtAttackPoint(attackerUnit, attackPoint))
            return;

        UnitSideView attackerView = attackerUnit.GetComponent<UnitSideView>();

        if (attackerView != null)
            attackerView.LookAt(targetEnemy.transform.position);

        UnitSideView targetView = targetEnemy.GetComponent<UnitSideView>();

        if (targetView != null)
            targetView.LookAt(attackerUnit.transform.position);

        int damage = BattleDamageCalculator.CalculateDamage(
            attackerUnit,
            targetEnemy,
            BattleDamageKind.Melee
        );

        targetEnemy.TakeDamage(damage);
    }

    public void BeginAutoMeleeAttack(
        BattleUnitBase activeUnit,
        BattleUnitBase targetUnit,
        Action<BattleUnitBase, BattleUnitBase, float, bool> finishedCallback)
    {
        if (activeUnit == null || targetUnit == null)
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, 0f, false);
            return;
        }

        if (moveController == null)
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, 0f, false);
            return;
        }

        if (moveController.IsUnitMoving)
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, 0f, false);
            return;
        }

        if (isAttackAnimationPlaying)
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, 0f, false);
            return;
        }

        StartCoroutine(AutoMeleeAttackRoutine(activeUnit, targetUnit, finishedCallback));
    }

    private IEnumerator AutoMeleeAttackRoutine(
        BattleUnitBase activeUnit,
        BattleUnitBase targetUnit,
        Action<BattleUnitBase, BattleUnitBase, float, bool> finishedCallback)
    {
        if (activeUnit == null || targetUnit == null || targetUnit.IsDead())
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, 0f, false);
            yield break;
        }

        if (activeUnit.RemainingMoveDistance <= 0.05f && activeUnit.Stats != null)
            activeUnit.SetRemainingMoveDistance(activeUnit.Stats.Movement);

        bool planFound = BuildAttackPlan(
            activeUnit,
            targetUnit,
            out List<Vector3> movePath,
            out Vector3 attackPoint,
            out float moveDistance
        );

        if (!planFound && (movePath == null || movePath.Count < 2))
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, 0f, false);
            yield break;
        }

        float spentDistance = 0f;

        if (movePath != null && movePath.Count >= 2)
        {
            bool moveFinished = false;

            moveController.MoveUnitByExternalPath(
                activeUnit,
                movePath,
                moveDistance,
                (movedUnit, spent) =>
                {
                    spentDistance = spent;
                    moveFinished = true;
                }
            );

            float timer = 0f;
            float timeout = 6f;

            while (!moveFinished)
            {
                timer += Time.deltaTime;

                if (activeUnit == null)
                    break;

                if (timer >= timeout)
                {
                    moveController.StopMovement();
                    break;
                }

                yield return null;
            }
        }

        if (activeUnit == null || targetUnit == null || targetUnit.IsDead())
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, spentDistance, false);
            yield break;
        }

        if (!planFound || !IsUnitAtAttackPoint(activeUnit, attackPoint))
        {
            finishedCallback?.Invoke(activeUnit, targetUnit, spentDistance, false);
            yield break;
        }

        yield return AutoPlayMeleeAttackAnimation(activeUnit, targetUnit, attackPoint);

        finishedCallback?.Invoke(activeUnit, targetUnit, spentDistance, true);
    }

    private IEnumerator AutoPlayMeleeAttackAnimation(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetEnemy,
        Vector3 attackPoint)
    {
        isAttackAnimationPlaying = true;

        if (attackerUnit == null || targetEnemy == null)
        {
            isAttackAnimationPlaying = false;
            yield break;
        }

        UnitSideView attackerView = attackerUnit.GetComponent<UnitSideView>();

        if (attackerView != null)
            attackerView.LookAt(targetEnemy.transform.position);

        UnitSideView targetView = targetEnemy.GetComponent<UnitSideView>();

        if (targetView != null)
            targetView.LookAt(attackerUnit.transform.position);

        BattleUnitAnimatorState animatorState =
            attackerUnit.GetComponentInChildren<BattleUnitAnimatorState>(true);

        if (animatorState != null)
        {
            yield return animatorState.PlayAttackAndWait();
        }
        else
        {
            if (meleeAttackAnimationDuration > 0f)
                yield return new WaitForSeconds(meleeAttackAnimationDuration);
            else
                yield return null;
        }

        ExecuteMeleeAttack(attackerUnit, targetEnemy, attackPoint);

        isAttackAnimationPlaying = false;
    }

    private void FinishAttack(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetEnemy,
        float spentDistance)
    {
        Action<BattleUnitBase, BattleUnitBase, float> finishedCallback = onAttackFinished;

        attacker = null;
        currentHoveredEnemy = null;
        currentAttackMovePath = null;
        currentAttackPoint = Vector3.zero;
        currentAttackMoveDistance = 0f;
        canAttackCurrentEnemy = false;

        onAttackStarted = null;
        onAttackFinished = null;
        onAttackCanceled = null;

        finishedCallback?.Invoke(attackerUnit, targetEnemy, spentDistance);
    }

    private void ShowHoverCircle(BattleUnitBase enemy)
    {
        if (enemy == null)
            return;

        if (currentHighlightedEnemy != null && currentHighlightedEnemy != enemy)
            currentHighlightedEnemy.SetTurnCircleVisible(false);

        currentHighlightedEnemy = enemy;
        currentHighlightedEnemy.SetTurnCircleVisible(true);
    }

    private void HideHoverCircle()
    {
        if (currentHighlightedEnemy != null)
            currentHighlightedEnemy.SetTurnCircleVisible(false);

        currentHighlightedEnemy = null;
    }
}