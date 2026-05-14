using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BattleMoveController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private BattleMovementSettings movementSettings;

    [Header("Runtime NavMesh")]
    [SerializeField] private BattleNavMeshRuntimeRebuilder navMeshRebuilder;

    [Header("Move Path Preview")]
    [SerializeField] private LineRenderer movePathLine;
    [SerializeField] private Material movePathMaterial;
    [SerializeField] private float movePathWidth = 0.06f;
    [SerializeField] private Vector3 moveLineStartOffset = Vector3.zero;
    [SerializeField] private float fallbackMovementDistance = 4f;
    [SerializeField] private float sampleMouseDistance = 2f;
    [SerializeField] private float sampleUnitDistance = 2f;
    [SerializeField] private float sampleExternalTargetDistance = 0.45f;
    [SerializeField] private float lineZ = -1f;
    [SerializeField] private float movePreviewUpdateDistance = 0.05f;

    [Header("Move Path End Point")]
    [SerializeField] private GameObject movePathEndPointPrefab;
    [SerializeField] private GameObject unreachableMovePathEndPointPrefab;
    [SerializeField] private Vector3 movePathEndPointOffset = Vector3.zero;
    [SerializeField] private float movePathEndPointZ = -1.05f;

    [Header("Line End Cut")]
    [SerializeField] private float lineEndGapDistance = 0.18f;
    [SerializeField] private bool trimShortLastDashPiece = true;
    [SerializeField] private float dashPatternWorldLength = 0.35f;
    [SerializeField] private float minLastDashPieceLength = 0.12f;
    [SerializeField] private float minLineLengthAfterDashTrim = 0.2f;

    [Header("Line Start From Selection Circle")]
    [SerializeField] private bool startLineFromSelectionCircle = true;
    [SerializeField] private Vector2 selectionCircleRadius = new Vector2(0.55f, 0.22f);
    [SerializeField] private Vector3 selectionCircleCenterOffset = Vector3.zero;

    [Header("Smooth Visual Path")]
    [SerializeField] private bool useChaikinSmoothing = true;
    [SerializeField] private int chaikinIterations = 3;
    [SerializeField] private float chaikinCut = 0.32f;
    [SerializeField] private float chaikinMinPointDistance = 0.03f;

    [Header("Move Execution")]
    [SerializeField] private float unitMoveSpeed = 3f;
    [SerializeField] private bool endTurnAfterMove = false;

    private bool isMovePathPreviewActive;
    private bool isUnitMoving;

    private BattleUnitBase activeMoveUnit;

    private NavMeshPath movePreviewPath;
    private readonly List<Vector3> currentMovePreviewPoints = new();
    private Vector3 lastMovePreviewMousePosition;

    private float currentMaxMoveDistance;

    private Coroutine moveCoroutine;

    private Action<BattleUnitBase> onMoveStarted;
    private Action<BattleUnitBase, float> onMoveFinished;

    private GameObject movePathEndPointInstance;
    private GameObject unreachableMovePathEndPointInstance;

    public bool IsUnitMoving => isUnitMoving;
    public bool IsMovePathPreviewActive => isMovePathPreviewActive;
    public bool EndTurnAfterMove => endTurnAfterMove;

    private void Start()
    {
        movePreviewPath = new NavMeshPath();

        PrepareMovePathLine();
        ClearMovePathLine();
    }

    private void Update()
    {
        UpdateMovePathPreview();
    }

    private void PrepareMovePathLine()
    {
        if (movePathLine == null)
            return;

        movePathLine.useWorldSpace = true;
        movePathLine.textureMode = LineTextureMode.Tile;
        movePathLine.alignment = LineAlignment.View;

        if (movePathMaterial != null)
            movePathLine.material = movePathMaterial;

        movePathLine.startColor = Color.white;
        movePathLine.endColor = Color.white;

        movePathLine.startWidth = movePathWidth;
        movePathLine.endWidth = movePathWidth;

        movePathLine.positionCount = 0;
    }

    public float GetFullMoveDistance(BattleUnitBase unit)
    {
        if (unit == null || unit.Stats == null)
            return fallbackMovementDistance;

        if (movementSettings == null)
            return fallbackMovementDistance;

        float distance = movementSettings.GetMoveDistance(unit);

        if (distance <= 0f)
            return fallbackMovementDistance;

        return distance;
    }

    public void BeginMovePathPreview(
        BattleUnitBase unit,
        float maxMoveDistance,
        Action<BattleUnitBase> moveStartedCallback,
        Action<BattleUnitBase, float> moveFinishedCallback)
    {
        if (unit == null)
            return;

        if (isUnitMoving)
            return;

        if (movePathLine == null)
            return;

        if (maxMoveDistance <= 0.01f)
            return;

        if (movePreviewPath == null)
            movePreviewPath = new NavMeshPath();

        if (navMeshRebuilder != null)
            navMeshRebuilder.RebuildForMovingUnit(unit);

        activeMoveUnit = unit;
        currentMaxMoveDistance = maxMoveDistance;

        onMoveStarted = moveStartedCallback;
        onMoveFinished = moveFinishedCallback;

        isMovePathPreviewActive = true;
        lastMovePreviewMousePosition = Vector3.positiveInfinity;

        ClearMovePathLine();
    }

    public void CancelMovePathPreview()
    {
        ClearPreviewOnly();

        if (!isUnitMoving && navMeshRebuilder != null)
            navMeshRebuilder.RebuildWithAllUnitsBlocked();

        activeMoveUnit = null;
        currentMaxMoveDistance = 0f;

        onMoveStarted = null;
        onMoveFinished = null;
    }

    public void StopMovement()
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }

        isUnitMoving = false;

        ClearPreviewOnly();

        if (navMeshRebuilder != null)
            navMeshRebuilder.RebuildWithAllUnitsBlocked();

        activeMoveUnit = null;
        currentMaxMoveDistance = 0f;

        onMoveStarted = null;
        onMoveFinished = null;
    }

    private void ClearPreviewOnly()
    {
        isMovePathPreviewActive = false;
        currentMovePreviewPoints.Clear();
        ClearMovePathLine();
    }

    private void UpdateMovePathPreview()
    {
        if (!isMovePathPreviewActive)
            return;

        if (isUnitMoving)
            return;

        if (activeMoveUnit == null)
        {
            CancelMovePathPreview();
            return;
        }

        bool rightMousePressed =
            Mouse.current != null &&
            Mouse.current.rightButton.wasPressedThisFrame;

        bool escapePressed =
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame;

        if (rightMousePressed || escapePressed)
        {
            CancelMovePathPreview();
            return;
        }

        bool leftMousePressed =
            Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame;

        if (leftMousePressed)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            ConfirmMoveByCurrentPreview();
            return;
        }

        Vector3 mouseWorldPosition = GetMouseWorldPositionForActiveUnit();

        if (Vector3.Distance(mouseWorldPosition, lastMovePreviewMousePosition) < movePreviewUpdateDistance)
            return;

        lastMovePreviewMousePosition = mouseWorldPosition;

        if (TryBuildMovePreviewPath(mouseWorldPosition, out List<Vector3> points))
            DrawMovePathLine(points);
        else
            ClearMovePathLine();
    }

    private void ConfirmMoveByCurrentPreview()
    {
        if (activeMoveUnit == null)
            return;

        if (currentMovePreviewPoints == null || currentMovePreviewPoints.Count < 2)
            return;

        List<Vector3> pathPoints = new List<Vector3>(currentMovePreviewPoints);

        pathPoints[0] = activeMoveUnit.transform.position;

        float spentDistance = GetPathLength(pathPoints);

        ClearPreviewOnly();

        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(MoveUnitByPath(activeMoveUnit, pathPoints, spentDistance));
    }

    private IEnumerator MoveUnitByPath(BattleUnitBase unit, List<Vector3> pathPoints, float spentDistance)
    {
        if (unit == null || pathPoints == null || pathPoints.Count < 2)
            yield break;

        isUnitMoving = true;

        BattleUnitAnimatorState animationState =
            unit.GetComponentInChildren<BattleUnitAnimatorState>();

        if (animationState != null)
            animationState.SetWalking(true);

        onMoveStarted?.Invoke(unit);

        float originalZ = unit.transform.position.z;

        for (int i = 1; i < pathPoints.Count; i++)
        {
            Vector3 target = pathPoints[i];
            target.z = originalZ;

            while (unit != null && Vector3.Distance(unit.transform.position, target) > 0.01f)
            {
                unit.transform.position = Vector3.MoveTowards(
                    unit.transform.position,
                    target,
                    unitMoveSpeed * Time.deltaTime
                );

                yield return null;
            }

            if (unit != null)
                unit.transform.position = target;
        }

        if (animationState != null)
            animationState.SetWalking(false);

        isUnitMoving = false;
        moveCoroutine = null;

        BattleUnitBase movedUnit = unit;
        Action<BattleUnitBase, float> finishedCallback = onMoveFinished;

        activeMoveUnit = null;
        currentMaxMoveDistance = 0f;

        onMoveStarted = null;
        onMoveFinished = null;

        if (navMeshRebuilder != null)
            navMeshRebuilder.RebuildWithAllUnitsBlocked();

        finishedCallback?.Invoke(movedUnit, spentDistance);
    }

    private Vector3 GetMouseWorldPositionForActiveUnit()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null || activeMoveUnit == null)
            return Vector3.zero;

        if (Mouse.current == null)
            return activeMoveUnit.transform.position;

        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();

        Vector3 mousePosition = new Vector3(
            mouseScreenPosition.x,
            mouseScreenPosition.y,
            Mathf.Abs(mainCamera.transform.position.z - activeMoveUnit.transform.position.z)
        );

        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(mousePosition);
        worldPosition.z = activeMoveUnit.transform.position.z;

        return worldPosition;
    }

    private bool TryBuildMovePreviewPath(Vector3 targetPosition, out List<Vector3> points)
    {
        points = new List<Vector3>();

        if (activeMoveUnit == null)
            return false;

        if (movePreviewPath == null)
            movePreviewPath = new NavMeshPath();

        if (!TryGetPointOnNavMesh(activeMoveUnit.transform.position, sampleUnitDistance, out Vector3 startPoint))
            return false;

        if (!TryGetPointOnNavMesh(targetPosition, sampleMouseDistance, out Vector3 targetPoint))
            return false;

        bool pathFound = NavMesh.CalculatePath(
            startPoint,
            targetPoint,
            NavMesh.AllAreas,
            movePreviewPath
        );

        if (!pathFound)
            return false;

        if (movePreviewPath.status != NavMeshPathStatus.PathComplete)
            return false;

        if (movePreviewPath.corners == null || movePreviewPath.corners.Length < 2)
            return false;

        points = CutPathByDistance(movePreviewPath.corners, currentMaxMoveDistance);

        return points.Count >= 2;
    }

    private bool TryGetPointOnNavMesh(Vector3 point, float searchDistance, out Vector3 result)
    {
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, searchDistance, NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }

        result = point;
        return false;
    }

    private List<Vector3> CutPathByDistance(Vector3[] corners, float maxDistance)
    {
        List<Vector3> rawPoints = new List<Vector3>();

        if (corners == null || corners.Length == 0 || activeMoveUnit == null)
            return rawPoints;

        float unitZ = activeMoveUnit.transform.position.z;

        Vector3 firstPoint = corners[0];
        firstPoint.z = unitZ;
        rawPoints.Add(firstPoint);

        float passedDistance = 0f;

        for (int i = 1; i < corners.Length; i++)
        {
            Vector3 from = corners[i - 1];
            Vector3 to = corners[i];

            from.z = unitZ;
            to.z = unitZ;

            float segmentDistance = Vector3.Distance(from, to);

            if (segmentDistance <= 0.0001f)
                continue;

            if (passedDistance + segmentDistance <= maxDistance)
            {
                AddPointIfFar(rawPoints, to);
                passedDistance += segmentDistance;
            }
            else
            {
                float remainingDistance = maxDistance - passedDistance;

                if (remainingDistance > 0f)
                {
                    Vector3 direction = (to - from).normalized;
                    Vector3 finalPoint = from + direction * remainingDistance;
                    finalPoint.z = unitZ;

                    AddPointIfFar(rawPoints, finalPoint);
                }

                break;
            }
        }

        if (!startLineFromSelectionCircle)
            return rawPoints;

        return RemovePointsInsideSelectionCircle(rawPoints);
    }

    private List<Vector3> RemovePointsInsideSelectionCircle(List<Vector3> rawPoints)
    {
        List<Vector3> visiblePoints = new List<Vector3>();

        if (rawPoints == null || rawPoints.Count < 2 || activeMoveUnit == null)
            return visiblePoints;

        Vector3 center = GetSelectionCircleCenter();

        bool lineStarted = false;

        for (int i = 1; i < rawPoints.Count; i++)
        {
            Vector3 from = rawPoints[i - 1];
            Vector3 to = rawPoints[i];

            bool fromInside = IsPointInsideSelectionEllipse(from, center);
            bool toInside = IsPointInsideSelectionEllipse(to, center);

            if (!lineStarted)
            {
                if (fromInside && toInside)
                    continue;

                if (fromInside && !toInside)
                {
                    Vector3 edgePoint = GetEllipseBoundaryPointOnSegment(center, from, to);

                    AddPointIfFar(visiblePoints, edgePoint);
                    AddPointIfFar(visiblePoints, to);

                    lineStarted = true;
                    continue;
                }

                if (!fromInside)
                {
                    Vector3 edgePoint = GetPointOnEllipseEdge(
                        center,
                        from - center,
                        selectionCircleRadius
                    );

                    AddPointIfFar(visiblePoints, edgePoint);
                    AddPointIfFar(visiblePoints, from);

                    if (!toInside)
                    {
                        AddPointIfFar(visiblePoints, to);
                    }
                    else
                    {
                        Vector3 enterPoint = GetEllipseBoundaryPointOnSegment(center, from, to);
                        AddPointIfFar(visiblePoints, enterPoint);
                        break;
                    }

                    lineStarted = true;
                }
            }
            else
            {
                if (toInside)
                {
                    if (!fromInside)
                    {
                        Vector3 enterPoint = GetEllipseBoundaryPointOnSegment(center, from, to);
                        AddPointIfFar(visiblePoints, enterPoint);
                    }

                    break;
                }

                AddPointIfFar(visiblePoints, to);
            }
        }

        if (visiblePoints.Count < 2)
            visiblePoints.Clear();

        return visiblePoints;
    }

    private Vector3 GetSelectionCircleCenter()
    {
        if (activeMoveUnit == null)
            return Vector3.zero;

        Vector3 center = activeMoveUnit.transform.position + moveLineStartOffset + selectionCircleCenterOffset;
        center.z = activeMoveUnit.transform.position.z;

        return center;
    }

    private bool IsPointInsideSelectionEllipse(Vector3 point, Vector3 center)
    {
        float radiusX = Mathf.Max(0.01f, selectionCircleRadius.x);
        float radiusY = Mathf.Max(0.01f, selectionCircleRadius.y);

        float dx = point.x - center.x;
        float dy = point.y - center.y;

        float value =
            (dx * dx) / (radiusX * radiusX) +
            (dy * dy) / (radiusY * radiusY);

        return value < 0.999f;
    }

    private Vector3 GetPointOnEllipseEdge(Vector3 center, Vector3 direction, Vector2 radius)
    {
        float radiusX = Mathf.Max(0.01f, radius.x);
        float radiusY = Mathf.Max(0.01f, radius.y);

        Vector2 dir = new Vector2(direction.x, direction.y);

        if (dir.sqrMagnitude < 0.0001f)
            return center;

        dir.Normalize();

        float denominator = Mathf.Sqrt(
            (dir.x * dir.x) / (radiusX * radiusX) +
            (dir.y * dir.y) / (radiusY * radiusY)
        );

        if (denominator <= 0.0001f)
            return center;

        Vector2 edgeOffset = dir / denominator;

        return center + new Vector3(edgeOffset.x, edgeOffset.y, 0f);
    }

    private Vector3 GetEllipseBoundaryPointOnSegment(Vector3 center, Vector3 from, Vector3 to)
    {
        float radiusX = Mathf.Max(0.01f, selectionCircleRadius.x);
        float radiusY = Mathf.Max(0.01f, selectionCircleRadius.y);

        Vector2 localFrom = new Vector2(
            (from.x - center.x) / radiusX,
            (from.y - center.y) / radiusY
        );

        Vector2 localTo = new Vector2(
            (to.x - center.x) / radiusX,
            (to.y - center.y) / radiusY
        );

        Vector2 direction = localTo - localFrom;

        float a = Vector2.Dot(direction, direction);
        float b = 2f * Vector2.Dot(localFrom, direction);
        float c = Vector2.Dot(localFrom, localFrom) - 1f;

        if (a <= 0.0001f)
            return GetPointOnEllipseEdge(center, to - center, selectionCircleRadius);

        float discriminant = b * b - 4f * a * c;

        if (discriminant < 0f)
            return GetPointOnEllipseEdge(center, to - center, selectionCircleRadius);

        float sqrt = Mathf.Sqrt(discriminant);

        float t1 = (-b - sqrt) / (2f * a);
        float t2 = (-b + sqrt) / (2f * a);

        float t = -1f;

        if (t1 >= 0f && t1 <= 1f)
            t = t1;
        else if (t2 >= 0f && t2 <= 1f)
            t = t2;

        if (t < 0f)
            return GetPointOnEllipseEdge(center, to - center, selectionCircleRadius);

        Vector3 result = Vector3.Lerp(from, to, t);

        if (activeMoveUnit != null)
            result.z = activeMoveUnit.transform.position.z;

        return result;
    }

    public bool TryBuildPathForExternalTarget(
        BattleUnitBase unit,
        Vector3 targetPosition,
        float maxMoveDistance,
        out List<Vector3> points,
        out float pathLength,
        bool rebuildNavMesh = true)
    {
        points = new List<Vector3>();
        pathLength = 0f;

        if (unit == null)
            return false;

        if (maxMoveDistance <= 0.01f)
            return false;

        if (movePreviewPath == null)
            movePreviewPath = new NavMeshPath();

        activeMoveUnit = unit;
        currentMaxMoveDistance = maxMoveDistance;

        if (rebuildNavMesh && navMeshRebuilder != null)
            navMeshRebuilder.RebuildForMovingUnit(unit);

        if (!TryGetPointOnNavMesh(unit.transform.position, sampleUnitDistance, out Vector3 startPoint))
            return false;

        if (!TryGetPointOnNavMesh(targetPosition, sampleExternalTargetDistance, out Vector3 targetPoint))
            return false;

        bool pathFound = NavMesh.CalculatePath(
            startPoint,
            targetPoint,
            NavMesh.AllAreas,
            movePreviewPath
        );

        if (!pathFound)
            return false;

        if (movePreviewPath.status != NavMeshPathStatus.PathComplete)
            return false;

        if (movePreviewPath.corners == null || movePreviewPath.corners.Length < 2)
            return false;

        for (int i = 0; i < movePreviewPath.corners.Length; i++)
        {
            Vector3 point = movePreviewPath.corners[i];
            point.z = unit.transform.position.z;
            points.Add(point);
        }

        points[0] = unit.transform.position;

        pathLength = GetPathLength(points);

        if (pathLength > maxMoveDistance + 0.05f)
            return false;

        return points.Count >= 2;
    }

    public bool TryBuildPathPreviewForExternalTarget(
        BattleUnitBase unit,
        Vector3 targetPosition,
        float maxMoveDistance,
        out List<Vector3> previewPoints,
        out float fullPathLength,
        out bool canReach,
        bool rebuildNavMesh = true)
    {
        previewPoints = new List<Vector3>();
        fullPathLength = 0f;
        canReach = false;

        if (unit == null)
            return false;

        if (maxMoveDistance <= 0.01f)
            return false;

        if (movePreviewPath == null)
            movePreviewPath = new NavMeshPath();

        activeMoveUnit = unit;
        currentMaxMoveDistance = maxMoveDistance;

        if (rebuildNavMesh && navMeshRebuilder != null)
            navMeshRebuilder.RebuildForMovingUnit(unit);

        if (!TryGetPointOnNavMesh(unit.transform.position, sampleUnitDistance, out Vector3 startPoint))
            return false;

        if (!TryGetPointOnNavMesh(targetPosition, sampleExternalTargetDistance, out Vector3 targetPoint))
            return false;

        bool pathFound = NavMesh.CalculatePath(
            startPoint,
            targetPoint,
            NavMesh.AllAreas,
            movePreviewPath
        );

        if (!pathFound)
            return false;

        if (movePreviewPath.status != NavMeshPathStatus.PathComplete)
            return false;

        if (movePreviewPath.corners == null || movePreviewPath.corners.Length < 2)
            return false;

        List<Vector3> fullPath = new List<Vector3>();

        for (int i = 0; i < movePreviewPath.corners.Length; i++)
        {
            Vector3 point = movePreviewPath.corners[i];
            point.z = unit.transform.position.z;
            fullPath.Add(point);
        }

        fullPath[0] = unit.transform.position;

        fullPathLength = GetPathLength(fullPath);

        canReach = fullPathLength <= maxMoveDistance + 0.05f;

        if (canReach)
        {
            previewPoints = fullPath;
            return previewPoints.Count >= 2;
        }

        previewPoints = CutMovementPathByDistance(fullPath, maxMoveDistance);

        return previewPoints.Count >= 2;
    }

    private List<Vector3> CutMovementPathByDistance(List<Vector3> points, float maxDistance)
    {
        List<Vector3> result = new List<Vector3>();

        if (points == null || points.Count < 2)
            return result;

        if (maxDistance <= 0.01f)
            return result;

        result.Add(points[0]);

        float passedDistance = 0f;

        for (int i = 1; i < points.Count; i++)
        {
            Vector3 from = points[i - 1];
            Vector3 to = points[i];

            float segmentDistance = Vector3.Distance(from, to);

            if (segmentDistance <= 0.0001f)
                continue;

            if (passedDistance + segmentDistance <= maxDistance)
            {
                AddPointIfFar(result, to);
                passedDistance += segmentDistance;
            }
            else
            {
                float remainingDistance = maxDistance - passedDistance;

                if (remainingDistance > 0f)
                {
                    Vector3 direction = (to - from).normalized;
                    Vector3 finalPoint = from + direction * remainingDistance;
                    finalPoint.z = points[0].z;

                    AddPointIfFar(result, finalPoint);
                }

                break;
            }
        }

        return result;
    }

    public void ShowExternalPathPreview(BattleUnitBase unit, List<Vector3> movementPath)
    {
        ShowExternalPathPreview(unit, movementPath, true);
    }

    public void ShowExternalPathPreview(BattleUnitBase unit, List<Vector3> movementPath, bool reachable)
    {
        if (unit == null || movementPath == null || movementPath.Count < 2)
        {
            ClearExternalPathPreview(false);
            return;
        }

        activeMoveUnit = unit;

        List<Vector3> visualPath = movementPath;

        if (startLineFromSelectionCircle)
            visualPath = RemovePointsInsideSelectionCircle(movementPath);

        DrawMovePathLine(visualPath, reachable);
    }

    public void ClearExternalPathPreview(bool rebuildAllBlocked = false)
    {
        currentMovePreviewPoints.Clear();
        ClearMovePathLine();

        if (rebuildAllBlocked && !isUnitMoving && navMeshRebuilder != null)
            navMeshRebuilder.RebuildWithAllUnitsBlocked();
    }

    public void MoveUnitByExternalPath(
        BattleUnitBase unit,
        List<Vector3> pathPoints,
        float spentDistance,
        Action<BattleUnitBase, float> moveFinishedCallback)
    {
        if (unit == null)
            return;

        if (pathPoints == null || pathPoints.Count < 2)
            return;

        if (isUnitMoving)
            return;

        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        List<Vector3> movementPath = new List<Vector3>(pathPoints);
        movementPath[0] = unit.transform.position;

        ClearPreviewOnly();

        activeMoveUnit = unit;
        currentMaxMoveDistance = 0f;

        onMoveStarted = null;
        onMoveFinished = moveFinishedCallback;

        if (navMeshRebuilder != null)
            navMeshRebuilder.RebuildForMovingUnit(unit);

        moveCoroutine = StartCoroutine(MoveUnitByPath(unit, movementPath, spentDistance));
    }

    private void DrawMovePathLine(List<Vector3> points)
    {
        DrawMovePathLine(points, true);
    }

    private void DrawMovePathLine(List<Vector3> points, bool reachable)
    {
        if (movePathLine == null)
            return;

        if (points == null || points.Count < 2)
        {
            ClearMovePathLine();
            return;
        }

        if (movePathMaterial != null)
            movePathLine.material = movePathMaterial;

        movePathLine.startColor = Color.white;
        movePathLine.endColor = Color.white;

        movePathLine.startWidth = movePathWidth;
        movePathLine.endWidth = movePathWidth;

        currentMovePreviewPoints.Clear();
        currentMovePreviewPoints.AddRange(points);

        Vector3 realEndPoint = points[points.Count - 1];

        List<Vector3> linePoints = CutLineBeforeEndPoint(points, lineEndGapDistance);

        if (useChaikinSmoothing)
            linePoints = GetChaikinSmoothedPath(linePoints);

        if (trimShortLastDashPiece)
            linePoints = TrimShortLastDashPiece(linePoints);

        if (linePoints != null && linePoints.Count >= 2)
        {
            movePathLine.positionCount = linePoints.Count;

            for (int i = 0; i < linePoints.Count; i++)
            {
                Vector3 point = linePoints[i];
                point.z = lineZ;
                movePathLine.SetPosition(i, point);
            }
        }
        else
        {
            movePathLine.positionCount = 0;
        }

        ShowMovePathEndPoint(realEndPoint, reachable);
    }

    private List<Vector3> CutLineBeforeEndPoint(List<Vector3> points, float gapDistance)
    {
        List<Vector3> result = new List<Vector3>();

        if (points == null || points.Count < 2)
            return result;

        float gap = Mathf.Max(0f, gapDistance);

        if (gap <= 0.001f)
        {
            result.AddRange(points);
            return result;
        }

        float totalLength = GetPathLength(points);

        if (totalLength <= gap)
            return result;

        float targetLength = totalLength - gap;

        return CutPathToLength(points, targetLength);
    }

    private List<Vector3> TrimShortLastDashPiece(List<Vector3> points)
    {
        if (points == null || points.Count < 2)
            return points;

        float patternLength = Mathf.Max(0.001f, dashPatternWorldLength);
        float minPieceLength = Mathf.Max(0f, minLastDashPieceLength);

        if (minPieceLength <= 0.001f)
            return points;

        float pathLength = GetPathLength(points);

        if (pathLength <= minLineLengthAfterDashTrim)
            return points;

        float lastPieceLength = pathLength % patternLength;

        if (lastPieceLength <= 0.001f)
            return points;

        if (lastPieceLength >= minPieceLength)
            return points;

        float targetLength = pathLength - lastPieceLength;

        if (targetLength < minLineLengthAfterDashTrim)
            return points;

        return CutPathToLength(points, targetLength);
    }

    private List<Vector3> CutPathToLength(List<Vector3> points, float targetLength)
    {
        List<Vector3> result = new List<Vector3>();

        if (points == null || points.Count < 2)
            return result;

        if (targetLength <= 0.001f)
            return result;

        result.Add(points[0]);

        float passedDistance = 0f;

        for (int i = 1; i < points.Count; i++)
        {
            Vector3 from = points[i - 1];
            Vector3 to = points[i];

            float segmentDistance = Vector3.Distance(from, to);

            if (segmentDistance <= 0.0001f)
                continue;

            if (passedDistance + segmentDistance < targetLength)
            {
                AddPointIfFar(result, to);
                passedDistance += segmentDistance;
            }
            else
            {
                float remaining = targetLength - passedDistance;

                if (remaining > 0f)
                {
                    Vector3 direction = (to - from).normalized;
                    Vector3 finalLinePoint = from + direction * remaining;
                    finalLinePoint.z = from.z;

                    AddPointIfFar(result, finalLinePoint);
                }

                break;
            }
        }

        return result;
    }

    private List<Vector3> GetChaikinSmoothedPath(List<Vector3> points)
    {
        List<Vector3> result = RemoveTooCloseVisualPoints(points);

        if (result == null || result.Count < 3)
            return result;

        int iterations = Mathf.Clamp(chaikinIterations, 1, 6);
        float cut = Mathf.Clamp(chaikinCut, 0.05f, 0.45f);

        for (int iteration = 0; iteration < iterations; iteration++)
        {
            List<Vector3> newPoints = new List<Vector3>();

            AddPointIfFar(newPoints, result[0]);

            for (int i = 0; i < result.Count - 1; i++)
            {
                Vector3 currentPoint = result[i];
                Vector3 nextPoint = result[i + 1];

                Vector3 pointA = Vector3.Lerp(currentPoint, nextPoint, cut);
                Vector3 pointB = Vector3.Lerp(currentPoint, nextPoint, 1f - cut);

                pointA.z = currentPoint.z;
                pointB.z = currentPoint.z;

                AddPointIfFar(newPoints, pointA);
                AddPointIfFar(newPoints, pointB);
            }

            AddPointIfFar(newPoints, result[result.Count - 1]);

            result = newPoints;
        }

        return result;
    }

    private List<Vector3> RemoveTooCloseVisualPoints(List<Vector3> points)
    {
        List<Vector3> result = new List<Vector3>();

        if (points == null || points.Count == 0)
            return result;

        float minDistance = Mathf.Max(0.001f, chaikinMinPointDistance);

        AddPointIfFar(result, points[0]);

        for (int i = 1; i < points.Count; i++)
        {
            Vector3 lastPoint = result[result.Count - 1];

            if (Vector3.Distance(lastPoint, points[i]) >= minDistance)
                AddPointIfFar(result, points[i]);
        }

        return result;
    }

    private float GetPathLength(List<Vector3> points)
    {
        if (points == null || points.Count < 2)
            return 0f;

        float length = 0f;

        for (int i = 1; i < points.Count; i++)
            length += Vector3.Distance(points[i - 1], points[i]);

        return length;
    }

    private void ShowMovePathEndPoint(Vector3 position, bool reachable)
    {
        GameObject targetPrefab = reachable
            ? movePathEndPointPrefab
            : unreachableMovePathEndPointPrefab;

        if (targetPrefab == null && !reachable)
            targetPrefab = movePathEndPointPrefab;

        if (targetPrefab == null)
            return;

        HideMovePathEndPoint();

        GameObject targetInstance;

        if (!reachable && unreachableMovePathEndPointPrefab != null)
        {
            if (unreachableMovePathEndPointInstance == null)
                unreachableMovePathEndPointInstance = Instantiate(unreachableMovePathEndPointPrefab);

            targetInstance = unreachableMovePathEndPointInstance;
        }
        else
        {
            if (movePathEndPointInstance == null)
                movePathEndPointInstance = Instantiate(movePathEndPointPrefab);

            targetInstance = movePathEndPointInstance;
        }

        Vector3 finalPosition = position + movePathEndPointOffset;
        finalPosition.z = movePathEndPointZ;

        targetInstance.transform.position = finalPosition;

        if (!targetInstance.activeSelf)
            targetInstance.SetActive(true);
    }

    private void HideMovePathEndPoint()
    {
        if (movePathEndPointInstance != null)
            movePathEndPointInstance.SetActive(false);

        if (unreachableMovePathEndPointInstance != null)
            unreachableMovePathEndPointInstance.SetActive(false);
    }

    private void ClearMovePathLine()
    {
        if (movePathLine != null)
            movePathLine.positionCount = 0;

        HideMovePathEndPoint();
    }

    private void AddPointIfFar(List<Vector3> points, Vector3 point)
    {
        if (points == null)
            return;

        if (points.Count == 0)
        {
            points.Add(point);
            return;
        }

        Vector3 lastPoint = points[points.Count - 1];

        if (Vector3.Distance(lastPoint, point) > 0.001f)
            points.Add(point);
    }
}