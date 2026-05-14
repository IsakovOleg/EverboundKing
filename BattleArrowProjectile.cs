using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleArrowProjectile : MonoBehaviour
{
    private List<Vector3> pathPoints;
    private float flightDuration;
    private float projectileZ;
    private float angleOffset;
    private bool rotateToPath;

    private Action onArrived;

    public void Play(
        List<Vector3> path,
        float duration,
        float z,
        float rotationOffset,
        bool rotate,
        Action arrivedCallback)
    {
        pathPoints = path;
        flightDuration = Mathf.Max(0.01f, duration);
        projectileZ = z;
        angleOffset = rotationOffset;
        rotateToPath = rotate;
        onArrived = arrivedCallback;

        StopAllCoroutines();
        StartCoroutine(FlyRoutine());
    }

    private IEnumerator FlyRoutine()
    {
        if (pathPoints == null || pathPoints.Count < 2)
        {
            Finish();
            yield break;
        }

        float totalLength = GetPathLength(pathPoints);

        if (totalLength <= 0.001f)
        {
            Finish();
            yield break;
        }

        float timer = 0f;

        while (timer < flightDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / flightDuration);
            float targetDistance = totalLength * t;

            Vector3 position = GetPointAtDistance(
                pathPoints,
                targetDistance,
                out Vector3 direction
            );

            position.z = projectileZ;
            transform.position = position;

            if (rotateToPath && direction.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle + angleOffset);
            }

            yield return null;
        }

        Finish();
    }

    private void Finish()
    {
        Action callback = onArrived;
        onArrived = null;

        callback?.Invoke();

        Destroy(gameObject);
    }

    private float GetPathLength(List<Vector3> points)
    {
        float length = 0f;

        for (int i = 1; i < points.Count; i++)
            length += Vector3.Distance(points[i - 1], points[i]);

        return length;
    }

    private Vector3 GetPointAtDistance(
        List<Vector3> points,
        float targetDistance,
        out Vector3 direction)
    {
        direction = Vector3.right;

        float passedDistance = 0f;

        for (int i = 1; i < points.Count; i++)
        {
            Vector3 from = points[i - 1];
            Vector3 to = points[i];

            float segmentDistance = Vector3.Distance(from, to);

            if (segmentDistance <= 0.0001f)
                continue;

            if (passedDistance + segmentDistance >= targetDistance)
            {
                float remaining = targetDistance - passedDistance;
                float t = Mathf.Clamp01(remaining / segmentDistance);

                direction = (to - from).normalized;

                return Vector3.Lerp(from, to, t);
            }

            passedDistance += segmentDistance;
        }

        direction = (points[^1] - points[^2]).normalized;

        return points[^1];
    }
}