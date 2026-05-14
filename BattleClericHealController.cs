using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BattleClericHealController : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private BattleSelectionController selectionController;

    [Header("Heal Range")]
    [SerializeField] private float healRange = 4f;

    [Header("Heal Circle")]
    [SerializeField] private Color availableHealCircleColor = new Color(0.1f, 1f, 0.25f, 0.75f);
    [SerializeField] private Color unavailableHealCircleColor = new Color(0.1f, 1f, 0.25f, 0.25f);

    [Header("Heal Effect")]
    [SerializeField] private GameObject healEffectPrefab;
    [SerializeField] private Vector3 healEffectOffset = Vector3.zero;
    [SerializeField] private float healFinishDelay = 0.15f;

    private bool isHealTargetingActive;
    private bool isHealing;

    private BattleUnitBase healer;
    private BattleUnitBase currentHoveredAlly;
    private BattleUnitBase currentHighlightedAlly;

    private bool canHealCurrentAlly;

    private Action<BattleUnitBase> onHealStarted;
    private Action<BattleUnitBase, BattleUnitBase> onHealFinished;
    private Action onHealCanceled;

    private void Update()
    {
        if (!isHealTargetingActive)
            return;

        if (isHealing)
            return;

        if (healer == null || healer.IsDead())
        {
            CancelClericHealTargeting(true);
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelClericHealTargeting(true);
            return;
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelClericHealTargeting(true);
            return;
        }

        UpdateHoveredAlly();

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            TryConfirmHeal();
        }
    }

    public void BeginClericHealTargeting(
        BattleUnitBase activeUnit,
        Action<BattleUnitBase> healStartedCallback,
        Action<BattleUnitBase, BattleUnitBase> healFinishedCallback,
        Action healCanceledCallback)
    {
        if (activeUnit == null)
            return;

        if (selectionController == null)
            return;

        if (isHealing)
            return;

        healer = activeUnit;

        onHealStarted = healStartedCallback;
        onHealFinished = healFinishedCallback;
        onHealCanceled = healCanceledCallback;

        isHealTargetingActive = true;

        currentHoveredAlly = null;
        currentHighlightedAlly = null;
        canHealCurrentAlly = false;

        HideHealCircle();
    }

    public void CancelClericHealTargeting()
    {
        CancelClericHealTargeting(true);
    }

    private void CancelClericHealTargeting(bool invokeCancelCallback)
    {
        if (isHealing)
            return;

        bool wasActive = isHealTargetingActive;

        isHealTargetingActive = false;

        healer = null;
        currentHoveredAlly = null;
        canHealCurrentAlly = false;

        HideHealCircle();

        onHealStarted = null;
        onHealFinished = null;

        Action canceledCallback = onHealCanceled;
        onHealCanceled = null;

        if (wasActive && invokeCancelCallback)
            canceledCallback?.Invoke();
    }

    private void UpdateHoveredAlly()
    {
        BattleUnitBase hoveredAlly = GetAllyUnderMouse();

        if (hoveredAlly != currentHoveredAlly)
        {
            HideHealCircle();

            currentHoveredAlly = hoveredAlly;
            canHealCurrentAlly = false;
        }

        if (currentHoveredAlly == null)
        {
            HideHealCircle();
            return;
        }

        canHealCurrentAlly = CanHealTarget(healer, currentHoveredAlly);

        ShowHealCircle(currentHoveredAlly, canHealCurrentAlly);
    }

    private BattleUnitBase GetAllyUnderMouse()
    {
        if (selectionController == null)
            return null;

        BattleUnitBase unit = selectionController.GetUnitUnderMouse();

        if (unit == null)
            return null;

        if (unit == healer)
            return null;

        if (healer != null && unit.IsPlayerUnit != healer.IsPlayerUnit)
            return null;

        if (unit.IsDead())
            return null;

        return unit;
    }

    private bool CanHealTarget(BattleUnitBase healerUnit, BattleUnitBase targetAlly)
    {
        if (healerUnit == null || targetAlly == null)
            return false;

        if (targetAlly == healerUnit)
            return false;

        if (targetAlly.IsPlayerUnit != healerUnit.IsPlayerUnit)
            return false;

        if (targetAlly.IsDead())
            return false;

        if (!targetAlly.NeedsHealing())
            return false;

        float groundDistance = GetGroundDistance(
            healerUnit.transform.position,
            targetAlly.transform.position
        );

        return groundDistance <= healRange;
    }

    private void TryConfirmHeal()
    {
        if (healer == null)
            return;

        if (currentHoveredAlly == null)
            return;

        if (!canHealCurrentAlly)
            return;

        BattleUnitBase savedHealer = healer;
        BattleUnitBase savedTarget = currentHoveredAlly;

        isHealTargetingActive = false;
        isHealing = true;

        HideHealCircle();

        onHealStarted?.Invoke(savedHealer);

        StartCoroutine(HealThenFinish(savedHealer, savedTarget));
    }

    private IEnumerator HealThenFinish(
        BattleUnitBase healerUnit,
        BattleUnitBase targetAlly)
    {
        if (healerUnit == null || targetAlly == null)
        {
            isHealing = false;
            FinishHeal(healerUnit, targetAlly);
            yield break;
        }

        UnitSideView healerView = healerUnit.GetComponent<UnitSideView>();

        if (healerView != null)
            healerView.LookAt(targetAlly.transform.position);

        UnitSideView targetView = targetAlly.GetComponent<UnitSideView>();

        if (targetView != null)
            targetView.LookAt(healerUnit.transform.position);

        ExecuteHeal(healerUnit, targetAlly);
        SpawnHealEffect(targetAlly);

        if (healFinishDelay > 0f)
            yield return new WaitForSeconds(healFinishDelay);

        isHealing = false;

        FinishHeal(healerUnit, targetAlly);
    }

    private void ExecuteHeal(BattleUnitBase healerUnit, BattleUnitBase targetAlly)
    {
        if (healerUnit == null || targetAlly == null)
            return;

        if (!CanHealTarget(healerUnit, targetAlly))
            return;

        int healAmount = BattleDamageCalculator.CalculateHealAmount(healerUnit);

        targetAlly.Heal(healAmount);
    }

    private void FinishHeal(BattleUnitBase healerUnit, BattleUnitBase targetAlly)
    {
        Action<BattleUnitBase, BattleUnitBase> finishedCallback = onHealFinished;

        healer = null;
        currentHoveredAlly = null;
        currentHighlightedAlly = null;
        canHealCurrentAlly = false;

        onHealStarted = null;
        onHealFinished = null;
        onHealCanceled = null;

        finishedCallback?.Invoke(healerUnit, targetAlly);
    }

    private void ShowHealCircle(BattleUnitBase targetAlly, bool canHeal)
    {
        if (targetAlly == null)
            return;

        if (currentHighlightedAlly != null && currentHighlightedAlly != targetAlly)
            currentHighlightedAlly.SetTurnCircleVisible(false);

        currentHighlightedAlly = targetAlly;

        Color circleColor = canHeal
            ? availableHealCircleColor
            : unavailableHealCircleColor;

        currentHighlightedAlly.SetTurnCircleVisible(true, circleColor);
    }

    private void HideHealCircle()
    {
        if (currentHighlightedAlly != null)
            currentHighlightedAlly.SetTurnCircleVisible(false);

        currentHighlightedAlly = null;
    }

    private void SpawnHealEffect(BattleUnitBase targetAlly)
    {
        if (healEffectPrefab == null)
            return;

        if (targetAlly == null)
            return;

        Vector3 position = targetAlly.transform.position + healEffectOffset;

        Instantiate(healEffectPrefab, position, Quaternion.identity);
    }

    private float GetGroundDistance(Vector3 from, Vector3 to)
    {
        Vector2 from2D = new Vector2(from.x, from.y);
        Vector2 to2D = new Vector2(to.x, to.y);

        return Vector2.Distance(from2D, to2D);
    }

    private void OnDisable()
    {
        CancelClericHealTargeting(false);
    }
}