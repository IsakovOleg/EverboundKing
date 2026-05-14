using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class BattleMonsterAIController : MonoBehaviour
{
    [Header("NavMesh")]
    [SerializeField] private BattleNavMeshRuntimeRebuilder navMeshRuntimeRebuilder;
    [SerializeField] private float navMeshSampleRadius = 2f;
    [SerializeField] private bool allowDirectFallbackIfNoNavMeshPath = false;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float movePointTolerance = 0.05f;

    [Header("Melee Target Spread")]
    [SerializeField] private bool spreadMeleeTargets = true;
    [SerializeField] private float reservedTargetPenalty = 100f;
    [SerializeField] private float engagedTargetPenalty = 50f;
    [SerializeField] private float meleeEngagedDistance = 1.35f;

    [Header("Melee")]
    [SerializeField] private float attackPointTolerance = 0.2f;
    [SerializeField] private float fallbackMeleeDistance = 1.05f;
    [SerializeField] private float meleeAttackDelay = 0.45f;
    [SerializeField] private float meleeFinishDelay = 0.15f;

    [Header("Lancer")]
    [SerializeField] private float lancerRange = 5f;
    [SerializeField] private float lancerRangeSafetyPadding = 0f;
    [SerializeField] private float attackRangeTolerance = 0.08f;
    [SerializeField] private GameObject spearProjectilePrefab;
    [SerializeField] private float spearFlightDuration = 0.45f;
    [SerializeField] private float spearProjectileZ = -1.2f;
    [SerializeField] private float spearProjectileAngleOffset = 0f;
    [SerializeField] private bool rotateSpearProjectileToPath = true;

    [Header("Spear Offsets")]
    [SerializeField] private Vector3 spearStartOffset = Vector3.zero;
    [SerializeField] private Vector3 spearEndOffset = Vector3.zero;

    [Header("Spear Arc")]
    [SerializeField] private int arcPointCount = 18;
    [SerializeField] private float arcHeightPerWorldUnit = 0.1f;
    [SerializeField] private float minArcHeight = 0.1f;
    [SerializeField] private float maxArcHeight = 0.9f;

    [Header("Animation Bools")]
    [SerializeField] private string walkBoolName = "Walk";
    [SerializeField] private string attackBoolName = "Attack";
    [SerializeField] private string warriorBoolName = "Warrior";
    [SerializeField] private string lancerBoolName = "Lancer";

    private readonly Dictionary<BattleUnitBase, int> meleeTargetReservations = new();

    private bool isActing;

    public bool IsActing => isActing;

    public void TakeTurn(BattleUnitBase monster, Action onFinished)
    {
        if (isActing)
            return;

        StartCoroutine(TakeTurnRoutine(monster, onFinished));
    }

    private IEnumerator TakeTurnRoutine(BattleUnitBase monster, Action onFinished)
    {
        isActing = true;

        if (monster == null || monster.IsDead())
        {
            Finish(monster, onFinished);
            yield break;
        }

        DisableNavMeshAgentForManualMove(monster);
        DisableAnimatorRootMotion(monster);

        if (monster.Stats != null)
            monster.SetRemainingMoveDistance(monster.Stats.Movement);

        if (navMeshRuntimeRebuilder != null)
            navMeshRuntimeRebuilder.RebuildForMovingUnit(monster);

        yield return null;

        MonsterClass monsterClass = GetMonsterClass(monster);

        BattleUnitBase target;

        if (monsterClass == MonsterClass.Warrior)
        {
            target = FindBestMeleePlayerTarget(monster);

            if (target != null)
                ReserveMeleeTarget(target);
        }
        else
        {
            target = FindNearestAlivePlayer(monster);
        }

        if (target == null)
        {
            Finish(monster, onFinished);
            yield break;
        }

        switch (monsterClass)
        {
            case MonsterClass.Lancer:
                yield return HandleLancerTurn(monster, target);
                break;

            case MonsterClass.Warrior:
            default:
                yield return HandleWarriorTurn(monster, target);
                break;
        }

        Finish(monster, onFinished);
    }

    private IEnumerator HandleWarriorTurn(BattleUnitBase monster, BattleUnitBase target)
    {
        SetMonsterMode(monster, true, false);

        if (monster == null || target == null)
            yield break;

        Vector3 attackPoint = GetBestAttackPoint(monster, target);

        if (IsUnitAtPoint(monster, attackPoint, attackPointTolerance))
        {
            yield return DoMeleeAttack(monster, target);
            yield break;
        }

        float moveDistance = GetMoveDistance(monster);

        bool pathFound = TryBuildPath(
            monster.transform.position,
            attackPoint,
            out List<Vector3> path,
            out float pathLength
        );

        if (pathFound)
        {
            yield return MoveAlongPath(monster, path, moveDistance);
        }
        else if (allowDirectFallbackIfNoNavMeshPath)
        {
            yield return MoveDirectly(monster, attackPoint, moveDistance);
        }

        if (monster == null || target == null || target.IsDead())
            yield break;

        if (IsUnitAtPoint(monster, attackPoint, attackPointTolerance))
            yield return DoMeleeAttack(monster, target);
    }

    private IEnumerator HandleLancerTurn(BattleUnitBase monster, BattleUnitBase target)
    {
        SetMonsterMode(monster, false, true);

        if (monster == null || target == null)
            yield break;

        if (IsTargetInRange(monster, target, lancerRange))
        {
            yield return DoSpearAttack(monster, target);
            yield break;
        }

        float moveDistance = GetMoveDistance(monster);
        Vector3 throwPoint = GetThrowPoint(monster, target);

        bool pathFound = TryBuildPath(
            monster.transform.position,
            throwPoint,
            out List<Vector3> path,
            out float pathLength
        );

        if (pathFound)
        {
            yield return MoveAlongPath(monster, path, moveDistance);
        }
        else if (allowDirectFallbackIfNoNavMeshPath)
        {
            yield return MoveDirectly(monster, throwPoint, moveDistance);
        }

        if (monster == null || target == null || target.IsDead())
            yield break;

        if (IsTargetInRange(monster, target, lancerRange))
            yield return DoSpearAttack(monster, target);
    }

    private BattleUnitBase FindBestMeleePlayerTarget(BattleUnitBase monster)
    {
        if (!spreadMeleeTargets)
            return FindNearestAlivePlayer(monster);

        CleanupMeleeTargetReservations();

        int alivePlayerCount = CountAlivePlayerUnits();

        if (alivePlayerCount > 0 && meleeTargetReservations.Count >= alivePlayerCount)
            meleeTargetReservations.Clear();

        BattleUnitBase[] allUnits = FindObjectsByType<BattleUnitBase>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );

        BattleUnitBase bestTarget = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < allUnits.Length; i++)
        {
            BattleUnitBase unit = allUnits[i];

            if (unit == null)
                continue;

            if (!unit.IsPlayerUnit)
                continue;

            if (unit.IsDead())
                continue;

            float distanceScore = GetMeleeApproachDistance(monster, unit);

            int reservationCount = GetMeleeReservationCount(unit);
            int engagedCount = CountMeleeMonstersEngagedWithTarget(monster, unit);

            float score =
                distanceScore +
                reservationCount * reservedTargetPenalty +
                engagedCount * engagedTargetPenalty;

            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = unit;
            }
        }

        return bestTarget;
    }

    private float GetMeleeApproachDistance(BattleUnitBase monster, BattleUnitBase target)
    {
        if (monster == null || target == null)
            return float.MaxValue;

        if (TryGetTargetAttackPoints(target, out Vector3 leftPoint, out Vector3 rightPoint))
        {
            float leftDistance = GetGroundDistance(monster.transform.position, leftPoint);
            float rightDistance = GetGroundDistance(monster.transform.position, rightPoint);

            return Mathf.Min(leftDistance, rightDistance);
        }

        return GetGroundDistance(monster.transform.position, target.transform.position);
    }

    private void ReserveMeleeTarget(BattleUnitBase target)
    {
        if (target == null)
            return;

        if (!meleeTargetReservations.ContainsKey(target))
            meleeTargetReservations[target] = 0;

        meleeTargetReservations[target]++;
    }

    private int GetMeleeReservationCount(BattleUnitBase target)
    {
        if (target == null)
            return 0;

        if (!meleeTargetReservations.TryGetValue(target, out int count))
            return 0;

        return count;
    }

    private void CleanupMeleeTargetReservations()
    {
        List<BattleUnitBase> unitsToRemove = new();

        foreach (KeyValuePair<BattleUnitBase, int> pair in meleeTargetReservations)
        {
            BattleUnitBase unit = pair.Key;

            if (unit == null || unit.IsDead() || !unit.IsPlayerUnit)
                unitsToRemove.Add(unit);
        }

        for (int i = 0; i < unitsToRemove.Count; i++)
            meleeTargetReservations.Remove(unitsToRemove[i]);
    }

    private int CountAlivePlayerUnits()
    {
        BattleUnitBase[] allUnits = FindObjectsByType<BattleUnitBase>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );

        int count = 0;

        for (int i = 0; i < allUnits.Length; i++)
        {
            BattleUnitBase unit = allUnits[i];

            if (unit == null)
                continue;

            if (!unit.IsPlayerUnit)
                continue;

            if (unit.IsDead())
                continue;

            count++;
        }

        return count;
    }

    private int CountMeleeMonstersEngagedWithTarget(
        BattleUnitBase currentMonster,
        BattleUnitBase target)
    {
        if (target == null)
            return 0;

        BattleUnitBase[] allUnits = FindObjectsByType<BattleUnitBase>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );

        int count = 0;

        for (int i = 0; i < allUnits.Length; i++)
        {
            BattleUnitBase unit = allUnits[i];

            if (unit == null)
                continue;

            if (unit == currentMonster)
                continue;

            if (unit.IsPlayerUnit)
                continue;

            if (unit.IsDead())
                continue;

            if (!IsMeleeMonster(unit))
                continue;

            if (IsMonsterNearTargetAttackPoints(unit, target))
            {
                count++;
                continue;
            }

            float distanceToTarget = GetGroundDistance(
                unit.transform.position,
                target.transform.position
            );

            if (distanceToTarget <= meleeEngagedDistance)
                count++;
        }

        return count;
    }

    private bool IsMeleeMonster(BattleUnitBase unit)
    {
        if (unit is MonsterBattleUnit monsterUnit && monsterUnit.Data != null)
            return monsterUnit.Data.monsterClass == MonsterClass.Warrior;

        return false;
    }

    private bool IsMonsterNearTargetAttackPoints(
        BattleUnitBase monster,
        BattleUnitBase target)
    {
        if (monster == null || target == null)
            return false;

        if (!TryGetTargetAttackPoints(target, out Vector3 leftPoint, out Vector3 rightPoint))
            return false;

        float leftDistance = GetGroundDistance(monster.transform.position, leftPoint);
        float rightDistance = GetGroundDistance(monster.transform.position, rightPoint);

        float checkDistance = attackPointTolerance + 0.35f;

        return leftDistance <= checkDistance || rightDistance <= checkDistance;
    }

    public void ClearTargetReservations()
    {
        meleeTargetReservations.Clear();
    }

    private Vector3 GetBestAttackPoint(BattleUnitBase monster, BattleUnitBase target)
    {
        if (TryGetTargetAttackPoints(target, out Vector3 leftPoint, out Vector3 rightPoint))
        {
            float leftDistance = GetGroundDistance(monster.transform.position, leftPoint);
            float rightDistance = GetGroundDistance(monster.transform.position, rightPoint);

            if (leftDistance <= rightDistance)
                return leftPoint;

            return rightPoint;
        }

        Vector3 direction = monster.transform.position - target.transform.position;
        direction.z = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.right;

        direction.Normalize();

        Vector3 fallbackPoint = target.transform.position + direction * fallbackMeleeDistance;
        fallbackPoint.z = monster.transform.position.z;

        return fallbackPoint;
    }

    private Vector3 GetThrowPoint(BattleUnitBase monster, BattleUnitBase target)
    {
        Vector3 direction = monster.transform.position - target.transform.position;
        direction.z = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.right;

        direction.Normalize();

        float wantedDistance = Mathf.Max(
            0.1f,
            lancerRange - lancerRangeSafetyPadding
        );

        Vector3 point = target.transform.position + direction * wantedDistance;
        point.z = monster.transform.position.z;

        return point;
    }

    private bool TryGetTargetAttackPoints(
        BattleUnitBase target,
        out Vector3 leftPoint,
        out Vector3 rightPoint)
    {
        leftPoint = Vector3.zero;
        rightPoint = Vector3.zero;

        if (target == null)
            return false;

        BattleMeleeAttackPoints attackPoints =
            target.GetComponentInChildren<BattleMeleeAttackPoints>(true);

        if (attackPoints == null)
            return false;

        return attackPoints.TryGetPoints(out leftPoint, out rightPoint);
    }

    private bool TryBuildPath(
        Vector3 from,
        Vector3 to,
        out List<Vector3> pathPoints,
        out float pathLength)
    {
        pathPoints = null;
        pathLength = 0f;

        bool startOnNavMesh = TrySampleNavMesh(from, out Vector3 start);
        bool endOnNavMesh = TrySampleNavMesh(to, out Vector3 end);

        if (!startOnNavMesh)
            return false;

        if (!endOnNavMesh)
            return false;

        NavMeshPath navPath = new NavMeshPath();

        bool pathExists = NavMesh.CalculatePath(
            start,
            end,
            NavMesh.AllAreas,
            navPath
        );

        if (!pathExists)
            return false;

        if (navPath.status == NavMeshPathStatus.PathInvalid)
            return false;

        if (navPath.corners == null || navPath.corners.Length < 2)
            return false;

        pathPoints = new List<Vector3>();

        for (int i = 0; i < navPath.corners.Length; i++)
        {
            Vector3 point = navPath.corners[i];
            point.z = from.z;
            pathPoints.Add(point);
        }

        pathLength = GetPathLength(pathPoints);

        return true;
    }

    private bool TrySampleNavMesh(Vector3 position, out Vector3 result)
    {
        if (NavMesh.SamplePosition(
                position,
                out NavMeshHit hit,
                navMeshSampleRadius,
                NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }

        result = position;
        return false;
    }

    private IEnumerator MoveAlongPath(
        BattleUnitBase unit,
        List<Vector3> path,
        float maxMoveDistance)
    {
        if (unit == null)
            yield break;

        DisableNavMeshAgentForManualMove(unit);
        DisableAnimatorRootMotion(unit);

        if (path == null || path.Count < 2)
            yield break;

        if (maxMoveDistance <= 0f)
            yield break;

        float movedDistance = 0f;

        SetWalking(unit, true);

        for (int i = 1; i < path.Count; i++)
        {
            Vector3 targetPoint = path[i];
            targetPoint.z = unit.transform.position.z;

            while (unit != null)
            {
                DisableNavMeshAgentForManualMove(unit);

                Vector3 currentPosition = unit.transform.position;

                Vector3 direction = targetPoint - currentPosition;
                direction.z = 0f;

                float distanceToPoint = direction.magnitude;

                if (distanceToPoint <= movePointTolerance)
                    break;

                float remainingMoveDistance = maxMoveDistance - movedDistance;

                if (remainingMoveDistance <= 0f)
                {
                    SetWalking(unit, false);
                    yield break;
                }

                float step = moveSpeed * Time.deltaTime;

                if (step > remainingMoveDistance)
                    step = remainingMoveDistance;

                if (step > distanceToPoint)
                    step = distanceToPoint;

                Vector3 nextPosition = currentPosition + direction.normalized * step;
                nextPosition.z = currentPosition.z;

                SetUnitWorldPosition(unit, nextPosition);

                movedDistance += step;

                UnitSideView sideView = unit.GetComponent<UnitSideView>();

                if (sideView != null)
                    sideView.LookAt(targetPoint);

                yield return null;
            }
        }

        SetWalking(unit, false);
    }

    private IEnumerator MoveDirectly(
        BattleUnitBase unit,
        Vector3 targetPoint,
        float maxMoveDistance)
    {
        if (unit == null)
            yield break;

        DisableNavMeshAgentForManualMove(unit);
        DisableAnimatorRootMotion(unit);

        if (maxMoveDistance <= 0f)
            yield break;

        Vector3 startPosition = unit.transform.position;
        targetPoint.z = startPosition.z;

        float movedDistance = 0f;

        SetWalking(unit, true);

        while (unit != null)
        {
            DisableNavMeshAgentForManualMove(unit);

            Vector3 currentPosition = unit.transform.position;

            Vector3 direction = targetPoint - currentPosition;
            direction.z = 0f;

            float distanceToPoint = direction.magnitude;

            if (distanceToPoint <= movePointTolerance)
                break;

            float remainingMoveDistance = maxMoveDistance - movedDistance;

            if (remainingMoveDistance <= 0f)
                break;

            float step = moveSpeed * Time.deltaTime;

            if (step > remainingMoveDistance)
                step = remainingMoveDistance;

            if (step > distanceToPoint)
                step = distanceToPoint;

            Vector3 nextPosition = currentPosition + direction.normalized * step;
            nextPosition.z = currentPosition.z;

            SetUnitWorldPosition(unit, nextPosition);

            movedDistance += step;

            UnitSideView sideView = unit.GetComponent<UnitSideView>();

            if (sideView != null)
                sideView.LookAt(targetPoint);

            yield return null;
        }

        SetWalking(unit, false);
    }

    private IEnumerator DoMeleeAttack(BattleUnitBase monster, BattleUnitBase target)
    {
        if (monster == null || target == null)
            yield break;

        UnitSideView monsterView = monster.GetComponent<UnitSideView>();

        if (monsterView != null)
            monsterView.LookAt(target.transform.position);

        UnitSideView targetView = target.GetComponent<UnitSideView>();

        if (targetView != null)
            targetView.LookAt(monster.transform.position);

        SetAttacking(monster, true);

        if (meleeAttackDelay > 0f)
            yield return new WaitForSeconds(meleeAttackDelay);
        else
            yield return null;

        if (monster == null || target == null || target.IsDead())
        {
            SetAttacking(monster, false);
            yield break;
        }

        int damage = BattleDamageCalculator.CalculateDamage(
            monster,
            target,
            BattleDamageKind.Melee
        );

        target.TakeDamage(damage);

        SetAttacking(monster, false);

        if (meleeFinishDelay > 0f)
            yield return new WaitForSeconds(meleeFinishDelay);
    }

    private IEnumerator DoSpearAttack(BattleUnitBase monster, BattleUnitBase target)
    {
        if (monster == null || target == null)
            yield break;

        UnitSideView monsterView = monster.GetComponent<UnitSideView>();

        if (monsterView != null)
            monsterView.LookAt(target.transform.position);

        UnitSideView targetView = target.GetComponent<UnitSideView>();

        if (targetView != null)
            targetView.LookAt(monster.transform.position);

        SetAttacking(monster, true);

        List<Vector3> arc = BuildArc(
            GetShotStart(monster),
            GetShotEnd(monster, target)
        );

        yield return SpawnSpearAndWait(arc);

        if (monster == null || target == null || target.IsDead())
        {
            SetAttacking(monster, false);
            yield break;
        }

        int damage = BattleDamageCalculator.CalculateDamage(
            monster,
            target,
            BattleDamageKind.Ranged
        );

        target.TakeDamage(damage);

        SetAttacking(monster, false);
    }

    private IEnumerator SpawnSpearAndWait(List<Vector3> arc)
    {
        if (arc == null || arc.Count < 2)
            yield break;

        if (spearProjectilePrefab == null)
            yield break;

        bool arrived = false;

        GameObject spearObject = Instantiate(spearProjectilePrefab);

        BattleArrowProjectile projectile =
            spearObject.GetComponent<BattleArrowProjectile>();

        if (projectile == null)
            projectile = spearObject.AddComponent<BattleArrowProjectile>();

        projectile.Play(
            arc,
            spearFlightDuration,
            spearProjectileZ,
            spearProjectileAngleOffset,
            rotateSpearProjectileToPath,
            () => arrived = true
        );

        while (!arrived)
            yield return null;
    }

    private Vector3 GetShotStart(BattleUnitBase attackerUnit)
    {
        if (attackerUnit == null)
            return Vector3.zero;

        BattleShotOrigin shotOrigin =
            attackerUnit.GetComponentInChildren<BattleShotOrigin>(true);

        Vector3 start;

        if (shotOrigin != null)
            start = shotOrigin.GetPosition();
        else
            start = attackerUnit.transform.position;

        start += spearStartOffset;
        start.z = attackerUnit.transform.position.z;

        return start;
    }

    private Vector3 GetShotEnd(BattleUnitBase attackerUnit, BattleUnitBase targetUnit)
    {
        if (attackerUnit == null || targetUnit == null)
            return Vector3.zero;

        Vector3 end = targetUnit.transform.position + spearEndOffset;
        end.z = attackerUnit.transform.position.z;

        return end;
    }

    private List<Vector3> BuildArc(Vector3 start, Vector3 end)
    {
        List<Vector3> points = new();

        int pointCount = Mathf.Max(2, arcPointCount);

        float groundDistance = GetGroundDistance(start, end);

        float arcHeight = Mathf.Clamp(
            groundDistance * arcHeightPerWorldUnit,
            minArcHeight,
            maxArcHeight
        );

        for (int i = 0; i < pointCount; i++)
        {
            float t = i / (float)(pointCount - 1);

            Vector3 point = Vector3.Lerp(start, end, t);

            float arc = 4f * t * (1f - t);
            point.y += arcHeight * arc;

            points.Add(point);
        }

        return points;
    }

    private BattleUnitBase FindNearestAlivePlayer(BattleUnitBase monster)
    {
        BattleUnitBase[] allUnits = FindObjectsByType<BattleUnitBase>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );

        BattleUnitBase bestTarget = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < allUnits.Length; i++)
        {
            BattleUnitBase unit = allUnits[i];

            if (unit == null)
                continue;

            if (!unit.IsPlayerUnit)
                continue;

            if (unit.IsDead())
                continue;

            float distance = GetGroundDistance(
                monster.transform.position,
                unit.transform.position
            );

            if (bestTarget == null || distance < bestDistance)
            {
                bestTarget = unit;
                bestDistance = distance;
            }
        }

        return bestTarget;
    }

    private MonsterClass GetMonsterClass(BattleUnitBase monster)
    {
        if (monster is MonsterBattleUnit monsterUnit && monsterUnit.Data != null)
            return monsterUnit.Data.monsterClass;

        return MonsterClass.Warrior;
    }

    private float GetMoveDistance(BattleUnitBase monster)
    {
        if (monster == null || monster.Stats == null)
            return 0f;

        return Mathf.Max(0f, monster.Stats.Movement);
    }

    private bool IsTargetInRange(BattleUnitBase attacker, BattleUnitBase target, float range)
    {
        if (attacker == null || target == null)
            return false;

        float distance = GetGroundDistance(
            attacker.transform.position,
            target.transform.position
        );

        return distance <= range + attackRangeTolerance;
    }

    private bool IsUnitAtPoint(BattleUnitBase unit, Vector3 point, float tolerance)
    {
        if (unit == null)
            return false;

        Vector3 unitPosition = unit.transform.position;
        unitPosition.z = 0f;

        point.z = 0f;

        return Vector3.Distance(unitPosition, point) <= tolerance;
    }

    private float GetPathLength(List<Vector3> path)
    {
        if (path == null || path.Count < 2)
            return 0f;

        float length = 0f;

        for (int i = 1; i < path.Count; i++)
            length += GetGroundDistance(path[i - 1], path[i]);

        return length;
    }

    private float GetGroundDistance(Vector3 from, Vector3 to)
    {
        Vector2 from2D = new Vector2(from.x, from.y);
        Vector2 to2D = new Vector2(to.x, to.y);

        return Vector2.Distance(from2D, to2D);
    }

    private void DisableNavMeshAgentForManualMove(BattleUnitBase unit)
    {
        if (unit == null)
            return;

        NavMeshAgent agent = unit.GetComponent<NavMeshAgent>();

        if (agent == null)
            return;

        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        agent.enabled = false;
    }

    private void DisableAnimatorRootMotion(BattleUnitBase unit)
    {
        Animator animator = GetAnimator(unit);

        if (animator == null)
            return;

        animator.applyRootMotion = false;
    }

    private void SetUnitWorldPosition(BattleUnitBase unit, Vector3 position)
    {
        if (unit == null)
            return;

        position.z = unit.transform.position.z;
        unit.transform.position = position;
    }

    private void SetMonsterMode(BattleUnitBase monster, bool warrior, bool lancer)
    {
        Animator animator = GetAnimator(monster);

        if (animator == null)
            return;

        if (!string.IsNullOrEmpty(warriorBoolName))
            animator.SetBool(warriorBoolName, warrior);

        if (!string.IsNullOrEmpty(lancerBoolName))
            animator.SetBool(lancerBoolName, lancer);
    }

    private void SetWalking(BattleUnitBase monster, bool value)
    {
        Animator animator = GetAnimator(monster);

        if (animator == null)
            return;

        if (!string.IsNullOrEmpty(walkBoolName))
            animator.SetBool(walkBoolName, value);
    }

    private void SetAttacking(BattleUnitBase monster, bool value)
    {
        Animator animator = GetAnimator(monster);

        if (animator == null)
            return;

        if (!string.IsNullOrEmpty(attackBoolName))
            animator.SetBool(attackBoolName, value);
    }

    private Animator GetAnimator(BattleUnitBase unit)
    {
        if (unit == null)
            return null;

        return unit.GetComponentInChildren<Animator>(true);
    }

    private void Finish(BattleUnitBase monster, Action onFinished)
    {
        if (monster != null)
        {
            SetWalking(monster, false);
            SetAttacking(monster, false);
            monster.ClearRemainingMoveDistance();
        }

        if (navMeshRuntimeRebuilder != null)
            navMeshRuntimeRebuilder.RebuildWithAllUnitsBlocked();

        isActing = false;
        onFinished?.Invoke();
    }
}