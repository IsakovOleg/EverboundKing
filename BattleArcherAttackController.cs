using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BattleArcherAttackController : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private BattleSelectionController selectionController;

    [Header("Aim Line")]
    [SerializeField] private LineRenderer aimLine;
    [SerializeField] private Material aimLineMaterial;
    [SerializeField] private float aimLineWidth = 0.04f;
    [SerializeField] private float aimLineZ = -1.1f;
    [SerializeField] private Vector3 aimLineStartOffset = Vector3.zero;
    [SerializeField] private Vector3 aimLineEndOffset = Vector3.zero;
    [SerializeField] private LineTextureMode aimLineTextureMode = LineTextureMode.Stretch;

    [Header("Aim End Sprites")]
    [SerializeField] private GameObject reachableArrowEndPointPrefab;
    [SerializeField] private GameObject unreachableArrowEndPointPrefab;
    [SerializeField] private GameObject secondUnreachableArrowEndPointPrefab;
    [SerializeField] private Vector3 arrowEndPointOffset = Vector3.zero;
    [SerializeField] private Vector3 secondUnreachableArrowEndPointOffset = Vector3.zero;
    [SerializeField] private float arrowEndPointZ = -1.15f;
    [SerializeField] private float arrowEndPointAngleOffset = 0f;

    [Header("Arrow Arc")]
    [SerializeField] private int arcPointCount = 20;
    [SerializeField] private float arcHeightPerWorldUnit = 0.12f;
    [SerializeField] private float minArcHeight = 0.12f;
    [SerializeField] private float maxArcHeight = 1.2f;

    [SerializeField]
    private AnimationCurve arcByScreenDirection = new AnimationCurve(
        new Keyframe(0f, 0.15f),
        new Keyframe(0.5f, 0.55f),
        new Keyframe(1f, 1.1f)
    );

    [Header("Range")]
    [SerializeField] private float archerRange = 6f;
    [SerializeField] private bool drawPreviewToMaxRangeIfTooFar = true;
    [SerializeField] private float outOfRangePreviewBackDistance = 0.45f;
    [SerializeField] private float minOutOfRangePreviewDistance = 0.25f;

    [Header("Projectile")]
    [SerializeField] private GameObject arrowProjectilePrefab;
    [SerializeField] private float arrowFlightDuration = 0.6f;
    [SerializeField] private bool scaleArrowFlightDurationByDistance = true;
    [SerializeField] private float arrowReferenceDistance = 25f;
    [SerializeField] private float minArrowFlightDuration = 0.12f;
    [SerializeField] private float maxArrowFlightDuration = 0.6f;
    [SerializeField] private float arrowProjectileZ = -1.2f;
    [SerializeField] private float arrowProjectileAngleOffset = 0f;
    [SerializeField] private bool rotateArrowProjectileToPath = true;

    [Header("Damage")]
    [SerializeField] private bool dealDamageOnHit = true;

    private bool isArcherTargetingActive;
    private bool isArrowFlying;

    private BattleUnitBase attacker;
    private BattleUnitBase currentHoveredEnemy;
    private BattleUnitBase currentHighlightedEnemy;

    private bool canAttackCurrentEnemy;

    private Action<BattleUnitBase> onAttackStarted;
    private Action<BattleUnitBase, BattleUnitBase> onAttackFinished;
    private Action onAttackCanceled;

    private GameObject reachableArrowEndPointInstance;
    private GameObject unreachableArrowEndPointInstance;
    private GameObject secondUnreachableArrowEndPointInstance;

    private void Start()
    {
        PrepareAimLine();
        ClearAimLine();
    }

    private void Update()
    {
        if (!isArcherTargetingActive)
            return;

        if (isArrowFlying)
            return;

        if (attacker == null || attacker.IsDead())
        {
            CancelArcherAttackTargeting(true);
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelArcherAttackTargeting(true);
            return;
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelArcherAttackTargeting(true);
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

    public void BeginArcherAttackTargeting(
        BattleUnitBase activeUnit,
        Action<BattleUnitBase> attackStartedCallback,
        Action<BattleUnitBase, BattleUnitBase> attackFinishedCallback,
        Action attackCanceledCallback)
    {
        if (activeUnit == null)
            return;

        if (selectionController == null)
            return;

        if (isArrowFlying)
            return;

        attacker = activeUnit;

        onAttackStarted = attackStartedCallback;
        onAttackFinished = attackFinishedCallback;
        onAttackCanceled = attackCanceledCallback;

        isArcherTargetingActive = true;

        currentHoveredEnemy = null;
        currentHighlightedEnemy = null;
        canAttackCurrentEnemy = false;

        SetAttackBool(attacker, true);

        ClearAimLine();
    }

    public void CancelArcherAttackTargeting()
    {
        CancelArcherAttackTargeting(true);
    }

    private void CancelArcherAttackTargeting(bool invokeCancelCallback)
    {
        if (isArrowFlying)
            return;

        bool wasActive = isArcherTargetingActive;

        isArcherTargetingActive = false;

        if (attacker != null)
            SetAttackBool(attacker, false);

        attacker = null;
        currentHoveredEnemy = null;
        canAttackCurrentEnemy = false;

        HideHoverCircle();
        ClearAimLine();

        onAttackStarted = null;
        onAttackFinished = null;

        Action canceledCallback = onAttackCanceled;
        onAttackCanceled = null;

        if (wasActive && invokeCancelCallback)
            canceledCallback?.Invoke();
    }

    private void PrepareAimLine()
    {
        if (aimLine == null)
            return;

        aimLine.useWorldSpace = true;
        aimLine.textureMode = aimLineTextureMode;
        aimLine.alignment = LineAlignment.View;

        if (aimLineMaterial != null)
            aimLine.material = aimLineMaterial;

        aimLine.startColor = Color.white;
        aimLine.endColor = Color.white;

        aimLine.startWidth = aimLineWidth;
        aimLine.endWidth = aimLineWidth;

        aimLine.positionCount = 0;
    }

    private void UpdateHoveredEnemy()
    {
        BattleUnitBase hoveredEnemy = GetEnemyUnderMouse();

        if (hoveredEnemy != currentHoveredEnemy)
        {
            HideHoverCircle();

            currentHoveredEnemy = hoveredEnemy;
            canAttackCurrentEnemy = false;

            ClearAimLine();
        }

        if (currentHoveredEnemy == null)
        {
            HideHoverCircle();
            ClearAimLine();
            return;
        }

        ShowHoverCircle(currentHoveredEnemy);

        canAttackCurrentEnemy = CanAttackTarget(attacker, currentHoveredEnemy);

        DrawArrowPreview(attacker, currentHoveredEnemy, canAttackCurrentEnemy);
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

    private bool CanAttackTarget(BattleUnitBase attackerUnit, BattleUnitBase targetEnemy)
    {
        if (attackerUnit == null || targetEnemy == null)
            return false;

        float groundDistance = GetGroundDistance(
            attackerUnit.transform.position,
            targetEnemy.transform.position
        );

        return groundDistance <= archerRange;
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

        isArcherTargetingActive = false;
        isArrowFlying = true;

        SetAttackBool(savedAttacker, false);

        HideHoverCircle();
        ClearAimLine();

        onAttackStarted?.Invoke(savedAttacker);

        StartCoroutine(ShootArrowThenFinish(savedAttacker, savedTarget));
    }

    private IEnumerator ShootArrowThenFinish(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetEnemy)
    {
        if (attackerUnit == null || targetEnemy == null)
        {
            isArrowFlying = false;
            FinishAttack(attackerUnit, targetEnemy);
            yield break;
        }

        UnitSideView attackerView = attackerUnit.GetComponent<UnitSideView>();

        if (attackerView != null)
            attackerView.LookAt(targetEnemy.transform.position);

        UnitSideView targetView = targetEnemy.GetComponent<UnitSideView>();

        if (targetView != null)
            targetView.LookAt(attackerUnit.transform.position);

        List<Vector3> shotArc = BuildArrowArc(
            GetAimStart(attackerUnit),
            GetAimEnd(attackerUnit, targetEnemy)
        );

        float finalFlightDuration = CalculateArrowFlightDuration(shotArc);

        yield return SpawnArrowAndWait(shotArc, finalFlightDuration);

        if (dealDamageOnHit)
            ExecuteArcherAttack(attackerUnit, targetEnemy);

        isArrowFlying = false;

        FinishAttack(attackerUnit, targetEnemy);
    }

    private IEnumerator SpawnArrowAndWait(List<Vector3> shotArc, float flightDuration)
    {
        if (arrowProjectilePrefab == null)
            yield break;

        if (shotArc == null || shotArc.Count < 2)
            yield break;

        bool arrived = false;

        GameObject arrowObject = Instantiate(arrowProjectilePrefab);

        BattleArrowProjectile projectile =
            arrowObject.GetComponent<BattleArrowProjectile>();

        if (projectile == null)
            projectile = arrowObject.AddComponent<BattleArrowProjectile>();

        projectile.Play(
            shotArc,
            flightDuration,
            arrowProjectileZ,
            arrowProjectileAngleOffset,
            rotateArrowProjectileToPath,
            () => arrived = true
        );

        while (!arrived)
            yield return null;
    }

    private void ExecuteArcherAttack(BattleUnitBase attackerUnit, BattleUnitBase targetEnemy)
    {
        if (attackerUnit == null || targetEnemy == null)
            return;

        if (targetEnemy.IsDead())
            return;

        int damage = BattleDamageCalculator.CalculateDamage(
            attackerUnit,
            targetEnemy,
            BattleDamageKind.Ranged
        );

        targetEnemy.TakeDamage(damage);
    }

    private void FinishAttack(BattleUnitBase attackerUnit, BattleUnitBase targetEnemy)
    {
        Action<BattleUnitBase, BattleUnitBase> finishedCallback = onAttackFinished;

        attacker = null;
        currentHoveredEnemy = null;
        canAttackCurrentEnemy = false;

        onAttackStarted = null;
        onAttackFinished = null;
        onAttackCanceled = null;

        finishedCallback?.Invoke(attackerUnit, targetEnemy);
    }

    private void DrawArrowPreview(
        BattleUnitBase attackerUnit,
        BattleUnitBase targetEnemy,
        bool targetInRange)
    {
        if (aimLine == null)
            return;

        if (attackerUnit == null || targetEnemy == null)
        {
            ClearAimLine();
            return;
        }

        if (aimLineMaterial != null)
            aimLine.material = aimLineMaterial;

        aimLine.textureMode = aimLineTextureMode;

        aimLine.startColor = Color.white;
        aimLine.endColor = Color.white;

        aimLine.startWidth = aimLineWidth;
        aimLine.endWidth = aimLineWidth;

        Vector3 start = GetAimStart(attackerUnit);
        Vector3 realTargetEnd = GetAimEnd(attackerUnit, targetEnemy);
        Vector3 previewEnd = GetPreviewEndPoint(start, realTargetEnd, targetInRange);

        List<Vector3> arcPoints = BuildArrowArc(start, previewEnd);

        if (arcPoints == null || arcPoints.Count < 2)
        {
            ClearAimLine();
            return;
        }

        aimLine.positionCount = arcPoints.Count;

        for (int i = 0; i < arcPoints.Count; i++)
        {
            Vector3 point = arcPoints[i];
            point.z = aimLineZ;
            aimLine.SetPosition(i, point);
        }

        ShowArrowEndPoint(arcPoints, targetInRange);
    }

    private Vector3 GetAimStart(BattleUnitBase attackerUnit)
    {
        if (attackerUnit == null)
            return Vector3.zero;

        BattleShotOrigin shotOrigin =
            attackerUnit.GetComponentInChildren<BattleShotOrigin>(true);

        Vector3 start;

        if (shotOrigin != null)
            start = shotOrigin.GetPosition();
        else
            start = attackerUnit.transform.position + aimLineStartOffset;

        start.z = attackerUnit.transform.position.z;

        return start;
    }

    private Vector3 GetAimEnd(BattleUnitBase attackerUnit, BattleUnitBase targetEnemy)
    {
        Vector3 end = targetEnemy.transform.position + aimLineEndOffset;
        end.z = attackerUnit.transform.position.z;

        return end;
    }

    private Vector3 GetPreviewEndPoint(
        Vector3 start,
        Vector3 realTargetEnd,
        bool targetInRange)
    {
        if (targetInRange)
            return realTargetEnd;

        if (!drawPreviewToMaxRangeIfTooFar)
            return realTargetEnd;

        Vector3 direction = GetGroundDirection(start, realTargetEnd);

        if (direction.sqrMagnitude < 0.0001f)
            return realTargetEnd;

        float previewDistance = archerRange - outOfRangePreviewBackDistance;
        previewDistance = Mathf.Max(minOutOfRangePreviewDistance, previewDistance);

        Vector3 previewEnd = start + direction * previewDistance;
        previewEnd.z = start.z;

        return previewEnd;
    }

    private List<Vector3> BuildArrowArc(Vector3 start, Vector3 end)
    {
        List<Vector3> points = new();

        int pointCount = Mathf.Max(2, arcPointCount);

        float groundDistance = GetGroundDistance(start, end);

        float baseArcHeight = Mathf.Clamp(
            groundDistance * arcHeightPerWorldUnit,
            minArcHeight,
            maxArcHeight
        );

        float directionMultiplier = GetArcDirectionMultiplier(start, end);
        float finalArcHeight = baseArcHeight * directionMultiplier;

        for (int i = 0; i < pointCount; i++)
        {
            float t = i / (float)(pointCount - 1);

            Vector3 point = Vector3.Lerp(start, end, t);

            float arc = 4f * t * (1f - t);
            point.y += finalArcHeight * arc;

            points.Add(point);
        }

        return points;
    }

    private float GetArcDirectionMultiplier(Vector3 start, Vector3 end)
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null)
            return 1f;

        Vector3 screenStart = mainCamera.WorldToScreenPoint(start);
        Vector3 screenEnd = mainCamera.WorldToScreenPoint(end);

        Vector2 direction = screenEnd - screenStart;

        if (direction.sqrMagnitude < 0.0001f)
            return 1f;

        direction.Normalize();

        float normalized = (direction.y + 1f) * 0.5f;

        return arcByScreenDirection.Evaluate(normalized);
    }

    private float CalculateArrowFlightDuration(List<Vector3> shotArc)
    {
        if (!scaleArrowFlightDurationByDistance)
            return arrowFlightDuration;

        if (shotArc == null || shotArc.Count < 2)
            return arrowFlightDuration;

        Vector3 start = shotArc[0];
        Vector3 end = shotArc[shotArc.Count - 1];

        float distance = GetGroundDistance(start, end);
        float safeReferenceDistance = Mathf.Max(0.01f, arrowReferenceDistance);
        float distanceRatio = distance / safeReferenceDistance;
        float duration = arrowFlightDuration * distanceRatio;

        return Mathf.Clamp(
            duration,
            minArrowFlightDuration,
            maxArrowFlightDuration
        );
    }

    private void ShowArrowEndPoint(List<Vector3> arcPoints, bool targetInRange)
    {
        if (arcPoints == null || arcPoints.Count < 2)
            return;

        HideArrowEndPoints();

        Vector3 endPoint = arcPoints[arcPoints.Count - 1];
        Vector3 direction = GetEndDirection(arcPoints);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        Quaternion lineRotation = Quaternion.Euler(
            0f,
            0f,
            angle + arrowEndPointAngleOffset
        );

        if (targetInRange)
        {
            ShowReachableArrowEndPoint(endPoint, lineRotation);
        }
        else
        {
            ShowUnreachableArrowEndPoint(endPoint, lineRotation);
            ShowSecondUnreachableArrowEndPoint(endPoint);
        }
    }

    private void ShowReachableArrowEndPoint(Vector3 endPoint, Quaternion rotation)
    {
        if (reachableArrowEndPointPrefab == null)
            return;

        if (reachableArrowEndPointInstance == null)
            reachableArrowEndPointInstance = Instantiate(reachableArrowEndPointPrefab);

        Vector3 finalPosition = endPoint + arrowEndPointOffset;
        finalPosition.z = arrowEndPointZ;

        reachableArrowEndPointInstance.transform.position = finalPosition;
        reachableArrowEndPointInstance.transform.rotation = rotation;

        if (!reachableArrowEndPointInstance.activeSelf)
            reachableArrowEndPointInstance.SetActive(true);
    }

    private void ShowUnreachableArrowEndPoint(Vector3 endPoint, Quaternion rotation)
    {
        if (unreachableArrowEndPointPrefab == null)
            return;

        if (unreachableArrowEndPointInstance == null)
            unreachableArrowEndPointInstance = Instantiate(unreachableArrowEndPointPrefab);

        Vector3 finalPosition = endPoint + arrowEndPointOffset;
        finalPosition.z = arrowEndPointZ;

        unreachableArrowEndPointInstance.transform.position = finalPosition;
        unreachableArrowEndPointInstance.transform.rotation = rotation;

        if (!unreachableArrowEndPointInstance.activeSelf)
            unreachableArrowEndPointInstance.SetActive(true);
    }

    private void ShowSecondUnreachableArrowEndPoint(Vector3 endPoint)
    {
        if (secondUnreachableArrowEndPointPrefab == null)
            return;

        if (secondUnreachableArrowEndPointInstance == null)
            secondUnreachableArrowEndPointInstance = Instantiate(secondUnreachableArrowEndPointPrefab);

        Vector3 finalPosition = endPoint + secondUnreachableArrowEndPointOffset;
        finalPosition.z = arrowEndPointZ;

        secondUnreachableArrowEndPointInstance.transform.position = finalPosition;

        if (!secondUnreachableArrowEndPointInstance.activeSelf)
            secondUnreachableArrowEndPointInstance.SetActive(true);
    }

    private Vector3 GetEndDirection(List<Vector3> arcPoints)
    {
        if (arcPoints == null || arcPoints.Count < 2)
            return Vector3.right;

        Vector3 endPoint = arcPoints[arcPoints.Count - 1];

        for (int i = arcPoints.Count - 2; i >= 0; i--)
        {
            Vector3 direction = endPoint - arcPoints[i];
            direction.z = 0f;

            if (direction.sqrMagnitude > 0.0001f)
                return direction.normalized;
        }

        return Vector3.right;
    }

    private void HideArrowEndPoints()
    {
        if (reachableArrowEndPointInstance != null)
            reachableArrowEndPointInstance.SetActive(false);

        if (unreachableArrowEndPointInstance != null)
            unreachableArrowEndPointInstance.SetActive(false);

        if (secondUnreachableArrowEndPointInstance != null)
            secondUnreachableArrowEndPointInstance.SetActive(false);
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

    private void SetAttackBool(BattleUnitBase unit, bool value)
    {
        if (unit == null)
            return;

        BattleUnitAnimatorState animatorState =
            unit.GetComponentInChildren<BattleUnitAnimatorState>(true);

        if (animatorState != null)
            animatorState.SetAttacking(value);
    }

    private float GetGroundDistance(Vector3 from, Vector3 to)
    {
        Vector2 from2D = new Vector2(from.x, from.y);
        Vector2 to2D = new Vector2(to.x, to.y);

        return Vector2.Distance(from2D, to2D);
    }

    private Vector3 GetGroundDirection(Vector3 from, Vector3 to)
    {
        Vector3 direction = new Vector3(
            to.x - from.x,
            to.y - from.y,
            0f
        );

        if (direction.sqrMagnitude < 0.0001f)
            return Vector3.zero;

        return direction.normalized;
    }

    private void ClearAimLine()
    {
        if (aimLine != null)
            aimLine.positionCount = 0;

        HideArrowEndPoints();
    }
}