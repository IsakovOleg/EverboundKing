using System;
using System.Collections.Generic;
using UnityEngine;

public class TurnQueueVisual : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Transform contentRoot;
    [SerializeField] private TurnQueueItemUI itemPrefab;

    [Header("Portrait")]
    [SerializeField] private QueuePortraitRig portraitRigPrefab;
    [SerializeField] private Transform portraitRigsRoot;

    [Header("Rig Placement")]
    [SerializeField] private Vector3 firstRigPosition = new Vector3(1000f, 1000f, 0f);
    [SerializeField] private float rigSpacing = 20f;

    private readonly List<TurnQueueItemUI> spawnedItems = new();
    private readonly Dictionary<BattleUnitBase, TurnQueueItemUI> itemsByUnit = new();
    private readonly List<BattleUnitBase> lastOrder = new();

    private Action<BattleUnitBase> onItemClicked;
    private bool queueBuilt;

    public void BuildQueueOnce(
        List<BattleUnitBase> units,
        Action<BattleUnitBase> clickCallback)
    {
        if (queueBuilt)
            return;

        Clear();

        onItemClicked = clickCallback;

        if (units == null)
            return;

        if (contentRoot == null)
            return;

        if (itemPrefab == null)
            return;

        if (portraitRigPrefab == null)
            return;

        int visualIndex = 0;

        for (int i = 0; i < units.Count; i++)
        {
            BattleUnitBase unit = units[i];

            if (unit == null)
                continue;

            TurnQueueItemUI item = Instantiate(itemPrefab, contentRoot);

            QueuePortraitRig rig;

            if (portraitRigsRoot != null)
                rig = Instantiate(portraitRigPrefab, portraitRigsRoot);
            else
                rig = Instantiate(portraitRigPrefab);

            rig.transform.position =
                firstRigPosition + new Vector3(visualIndex * rigSpacing, 0f, 0f);

            rig.transform.rotation = Quaternion.identity;
            rig.transform.localScale = Vector3.one;

            DisableAnimators(rig.gameObject);

            item.Setup(unit, rig, OnQueueItemClicked);
            item.SetSelected(false);
            item.UpdateHp();

            spawnedItems.Add(item);
            itemsByUnit[unit] = item;
            lastOrder.Add(unit);

            visualIndex++;
        }

        queueBuilt = true;
    }

    private void DisableAnimators(GameObject root)
    {
        if (root == null)
            return;

        Animator[] animators = root.GetComponentsInChildren<Animator>(true);

        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null)
                continue;

            animators[i].enabled = false;
        }
    }

    public void ApplyOrder(List<BattleUnitBase> units)
    {
        if (!queueBuilt)
            return;

        if (units == null)
            return;

        RefreshHpBars();

        if (IsSameOrder(units))
            return;

        lastOrder.Clear();

        int visualIndex = 0;

        for (int i = 0; i < units.Count; i++)
        {
            BattleUnitBase unit = units[i];

            if (unit == null)
                continue;

            if (!itemsByUnit.TryGetValue(unit, out TurnQueueItemUI item))
                continue;

            if (item == null)
                continue;

            if (item.transform.GetSiblingIndex() != visualIndex)
                item.transform.SetSiblingIndex(visualIndex);

            item.UpdateHp();

            lastOrder.Add(unit);
            visualIndex++;
        }
    }

    public void RefreshHpBars()
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            TurnQueueItemUI item = spawnedItems[i];

            if (item == null)
                continue;

            item.UpdateHp();
        }
    }

    public void SetSelectedUnit(BattleUnitBase selectedUnit)
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            TurnQueueItemUI item = spawnedItems[i];

            if (item == null)
                continue;

            item.SetSelected(item.BoundUnit == selectedUnit);
            item.UpdateHp();
        }
    }

    public Texture GetPortraitTexture(BattleUnitBase unit)
    {
        if (unit == null)
            return null;

        if (!itemsByUnit.TryGetValue(unit, out TurnQueueItemUI item))
            return null;

        if (item == null)
            return null;

        return item.PortraitTexture;
    }

    public void Clear()
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            if (spawnedItems[i] != null)
            {
                spawnedItems[i].Cleanup();
                Destroy(spawnedItems[i].gameObject);
            }
        }

        spawnedItems.Clear();
        itemsByUnit.Clear();
        lastOrder.Clear();

        onItemClicked = null;
        queueBuilt = false;
    }

    private bool IsSameOrder(List<BattleUnitBase> units)
    {
        if (units == null)
            return false;

        int validCount = 0;

        for (int i = 0; i < units.Count; i++)
        {
            BattleUnitBase unit = units[i];

            if (unit == null)
                continue;

            if (!itemsByUnit.ContainsKey(unit))
                continue;

            validCount++;
        }

        if (validCount != lastOrder.Count)
            return false;

        int orderIndex = 0;

        for (int i = 0; i < units.Count; i++)
        {
            BattleUnitBase unit = units[i];

            if (unit == null)
                continue;

            if (!itemsByUnit.ContainsKey(unit))
                continue;

            if (lastOrder[orderIndex] != unit)
                return false;

            orderIndex++;
        }

        return true;
    }

    private void OnQueueItemClicked(BattleUnitBase clickedUnit)
    {
        if (clickedUnit == null)
            return;

        onItemClicked?.Invoke(clickedUnit);
    }
}