using System.Reflection;
using UnityEngine;

public class BattleNavMeshRuntimeRebuilder : MonoBehaviour
{
    [Header("NavMesh Surface Component")]
    [SerializeField] private MonoBehaviour navMeshSurfaceComponent;

    private UnitNavMeshBlocker[] blockers;
    private MethodInfo buildNavMeshMethod;

    private void Awake()
    {
        FindSurfaceIfNeeded();
        CacheBuildMethod();
    }

    private void FindSurfaceIfNeeded()
    {
        if (navMeshSurfaceComponent != null && HasBuildNavMeshMethod(navMeshSurfaceComponent))
            return;

        MonoBehaviour[] components = GetComponents<MonoBehaviour>();

        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null)
                continue;

            if (components[i] == this)
                continue;

            if (HasBuildNavMeshMethod(components[i]))
            {
                navMeshSurfaceComponent = components[i];
                return;
            }
        }

        components = GetComponentsInParent<MonoBehaviour>(true);

        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null)
                continue;

            if (components[i] == this)
                continue;

            if (HasBuildNavMeshMethod(components[i]))
            {
                navMeshSurfaceComponent = components[i];
                return;
            }
        }

        components = GetComponentsInChildren<MonoBehaviour>(true);

        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null)
                continue;

            if (components[i] == this)
                continue;

            if (HasBuildNavMeshMethod(components[i]))
            {
                navMeshSurfaceComponent = components[i];
                return;
            }
        }
    }

    private bool HasBuildNavMeshMethod(MonoBehaviour component)
    {
        if (component == null)
            return false;

        MethodInfo method = component
            .GetType()
            .GetMethod(
                "BuildNavMesh",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

        return method != null;
    }

    private void CacheBuildMethod()
    {
        buildNavMeshMethod = null;

        if (navMeshSurfaceComponent == null)
            return;

        buildNavMeshMethod = navMeshSurfaceComponent
            .GetType()
            .GetMethod(
                "BuildNavMesh",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );
    }

    public void RefreshBlockers()
    {
        blockers = FindObjectsByType<UnitNavMeshBlocker>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
    }

    public void RebuildForMovingUnit(BattleUnitBase movingUnit)
    {
        FindSurfaceIfNeeded();
        CacheBuildMethod();

        RefreshBlockers();

        for (int i = 0; i < blockers.Length; i++)
        {
            if (blockers[i] == null)
                continue;

            BattleUnitBase owner = blockers[i].GetComponentInParent<BattleUnitBase>();

            bool isMovingUnit = owner == movingUnit;

            blockers[i].SetBlocked(!isMovingUnit);
        }

        Rebuild();
    }

    public void RebuildWithAllUnitsBlocked()
    {
        FindSurfaceIfNeeded();
        CacheBuildMethod();

        RefreshBlockers();

        for (int i = 0; i < blockers.Length; i++)
        {
            if (blockers[i] != null)
                blockers[i].SetBlocked(true);
        }

        Rebuild();
    }

    private void Rebuild()
    {
        if (navMeshSurfaceComponent == null)
            return;

        if (buildNavMeshMethod == null)
            CacheBuildMethod();

        if (buildNavMeshMethod == null)
            return;

        buildNavMeshMethod.Invoke(navMeshSurfaceComponent, null);
    }
}