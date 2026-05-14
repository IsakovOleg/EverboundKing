using System;
using System.Collections.Generic;
using UnityEngine;

public enum GoblinClass
{
    Warrior,
    Shaman,
    Lancer
}

[Serializable]
public class GoblinClassData
{
    public GoblinClass goblinClass;
    public GameObject prefab;
    public GoblinGeneratorCatalog_SO catalog;
}

public class MonsterFactory : MonoBehaviour
{
    public static MonsterFactory Instance { get; private set; }

    [SerializeField] private List<GoblinClassData> goblinClasses = new();

    private Dictionary<GoblinClass, GoblinClassData> goblinClassMap = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildDictionary();
    }

    public GameObject CreateGoblin(GoblinClass goblinClass, Vector3 position, Transform parent = null)
    {
        if (!goblinClassMap.TryGetValue(goblinClass, out GoblinClassData data))
            return null;

        GameObject goblin = Instantiate(data.prefab, position, Quaternion.identity, parent);

        Dictionary<GoblinSlotId, SpriteRenderer> slotRenderers = CacheRenderers(goblin);
        HashSet<GoblinSlotId> filledSlots = new();

        ClearAll(slotRenderers);

        ApplyRandomGroup(GoblinPartGroup.LegsUpper, data.catalog, slotRenderers, filledSlots);
        ApplyRandomGroup(GoblinPartGroup.Ears, data.catalog, slotRenderers, filledSlots);

        ApplyRandomSingleParts(data.catalog, slotRenderers, filledSlots);

        return goblin;
    }

    private void BuildDictionary()
    {
        goblinClassMap.Clear();

        foreach (GoblinClassData data in goblinClasses)
        {
            if (data == null)
                continue;

            if (data.prefab == null)
                continue;

            if (data.catalog == null)
                continue;

            if (!goblinClassMap.ContainsKey(data.goblinClass))
                goblinClassMap.Add(data.goblinClass, data);
        }
    }

    private Dictionary<GoblinSlotId, SpriteRenderer> CacheRenderers(GameObject monster)
    {
        Dictionary<GoblinSlotId, SpriteRenderer> result = new();

        SpriteRenderer[] renderers = monster.GetComponentsInChildren<SpriteRenderer>(true);

        foreach (SpriteRenderer spriteRenderer in renderers)
        {
            if (Enum.TryParse(spriteRenderer.gameObject.name, out GoblinSlotId slot))
            {
                if (!result.ContainsKey(slot))
                    result.Add(slot, spriteRenderer);
            }
        }

        return result;
    }

    private void ClearAll(Dictionary<GoblinSlotId, SpriteRenderer> slotRenderers)
    {
        foreach (var pair in slotRenderers)
            pair.Value.sprite = null;
    }

    private void ApplyRandomGroup(
        GoblinPartGroup group,
        GoblinGeneratorCatalog_SO catalog,
        Dictionary<GoblinSlotId, SpriteRenderer> slotRenderers,
        HashSet<GoblinSlotId> filledSlots)
    {
        List<GoblinPartGroupSet_SO> variants = new();

        foreach (GoblinPartGroupSet_SO set in catalog.groupSets)
        {
            if (set != null && set.group == group)
                variants.Add(set);
        }

        if (variants.Count == 0)
            return;

        GoblinPartGroupSet_SO chosenSet =
            variants[UnityEngine.Random.Range(0, variants.Count)];

        foreach (GoblinBodyPart_SO part in chosenSet.parts)
        {
            if (part == null)
                continue;

            if (slotRenderers.TryGetValue(part.slot, out SpriteRenderer spriteRenderer))
            {
                spriteRenderer.sprite = part.sprite;
                filledSlots.Add(part.slot);
            }
        }
    }

    private void ApplyRandomSingleParts(
        GoblinGeneratorCatalog_SO catalog,
        Dictionary<GoblinSlotId, SpriteRenderer> slotRenderers,
        HashSet<GoblinSlotId> filledSlots)
    {
        List<GoblinBodyPart_SO> shuffledParts = new(catalog.parts);

        Shuffle(shuffledParts);

        foreach (GoblinBodyPart_SO part in shuffledParts)
        {
            if (part == null)
                continue;

            if (filledSlots.Contains(part.slot))
                continue;

            if (slotRenderers.TryGetValue(part.slot, out SpriteRenderer spriteRenderer) &&
                spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = part.sprite;
                filledSlots.Add(part.slot);
            }
        }
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, list.Count);

            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}