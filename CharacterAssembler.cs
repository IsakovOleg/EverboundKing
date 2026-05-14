using System;
using System.Collections.Generic;
using UnityEngine;

public class GlobalCharacterAssembler : MonoBehaviour
{
    public static GlobalCharacterAssembler Instance { get; private set; }

    [Header("Body Catalogs")]
    [SerializeField] private CharacterBodyGeneratorCatalog_SO maleCatalog;
    [SerializeField] private CharacterBodyGeneratorCatalog_SO femaleCatalog;

    [Header("All Armors")]
    [SerializeField] private List<ArmorCostume_SO> allArmors = new();

    [Header("All Weapons")]
    [SerializeField] private List<Weapon_SO> allWeapons = new();

    [Header("Armor Renderer Names")]
    [SerializeField]
    private string[] armorRendererObjectNames =
    {
        "Helmet",
        "Skirt",
        "ShoulderPad_L",
        "ShoulderPad_R",
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public GameCharacter CreateRandomCharacter(CharacterClass characterClass, CharacterGender gender)
    {
        CharacterBodyGeneratorCatalog_SO selectedCatalog = GetCatalogByGender(gender);
        GeneratedCharacterBuild build = GenerateRandomBuild(selectedCatalog);

        ArmorCostume_SO armor = GetRandomArmorForClass(characterClass);
        Weapon_SO weapon = GetRandomWeaponForClass(characterClass);

        string randomName = FantasyNameLibrary.GetRandomName(gender);

        if (build != null)
            build.equippedArmor = armor;

        return new GameCharacter(
            randomName,
            characterClass,
            gender,
            build,
            armor,
            weapon
        );
    }

    public GameCharacter CreateRandomCharacterWithoutArmor(CharacterClass characterClass, CharacterGender gender)
    {
        CharacterBodyGeneratorCatalog_SO selectedCatalog = GetCatalogByGender(gender);
        GeneratedCharacterBuild build = GenerateRandomBuild(selectedCatalog);

        Weapon_SO weapon = GetRandomWeaponForClass(characterClass);
        string randomName = FantasyNameLibrary.GetRandomName(gender);

        if (build != null)
            build.equippedArmor = null;

        return new GameCharacter(
            randomName,
            characterClass,
            gender,
            build,
            null,
            weapon
        );
    }

    public void RegenerateCharacterBody(GameCharacter character, Transform targetRoot)
    {
        if (character == null || targetRoot == null)
            return;

        CharacterBodyGeneratorCatalog_SO selectedCatalog = GetCatalogByGender(character.gender);
        GeneratedCharacterBuild newBuild = GenerateRandomBuild(selectedCatalog);

        if (newBuild == null)
            return;

        newBuild.equippedArmor = character.equippedArmor;
        character.build = newBuild;

        ApplyCharacterToTarget(character, targetRoot);
    }

    public void ApplyCharacterToTarget(GameCharacter character, Transform targetRoot)
    {
        if (character == null || targetRoot == null)
            return;

        Dictionary<SlotId, SpriteRenderer> renderers = CacheRenderersByExactName(targetRoot);

        ClearAllSprites(renderers);
        ClearArmorSpritesByNames(targetRoot);

        ApplyBuild(character.build, renderers);

        if (character.equippedArmor != null)
            ApplyArmor(character.equippedArmor, character.build, character.gender, renderers);

        if (character.equippedWeapon != null)
            ApplyWeapon(character.equippedWeapon, character.gender, renderers);

        ApplyAnimatorState(character, targetRoot);
    }

    public ArmorCostume_SO GetRandomArmorForClass(CharacterClass characterClass)
    {
        List<ArmorCostume_SO> pool = new();

        for (int i = 0; i < allArmors.Count; i++)
        {
            ArmorCostume_SO armor = allArmors[i];

            if (armor == null)
                continue;

            if (armor.characterClass != characterClass)
                continue;

            pool.Add(armor);
        }

        if (pool.Count == 0)
            return null;

        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    public Weapon_SO GetRandomWeaponForClass(CharacterClass characterClass)
    {
        List<Weapon_SO> pool = new();

        for (int i = 0; i < allWeapons.Count; i++)
        {
            Weapon_SO weapon = allWeapons[i];

            if (weapon == null)
                continue;

            if (!weapon.CanBeUsedByClass(characterClass))
                continue;

            pool.Add(weapon);
        }

        if (pool.Count == 0)
            return null;

        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    private CharacterBodyGeneratorCatalog_SO GetCatalogByGender(CharacterGender gender)
    {
        switch (gender)
        {
            case CharacterGender.Female:
                return femaleCatalog;

            case CharacterGender.Male:
            default:
                return maleCatalog;
        }
    }

    private GeneratedCharacterBuild GenerateRandomBuild(CharacterBodyGeneratorCatalog_SO selectedCatalog)
    {
        if (selectedCatalog == null)
            return null;

        GeneratedCharacterBuild build = new GeneratedCharacterBuild();

        build.tone = UnityEngine.Random.Range(0, 2) == 0
            ? BodyTone.S
            : BodyTone.T;

        ApplyRandomGroupSetIfExists(selectedCatalog, PartGroup.ArmsUpper, build);
        ApplyRandomGroupSetIfExists(selectedCatalog, PartGroup.LegsUpper, build);
        ApplyRandomSinglePartsIfExists(selectedCatalog, build);

        CharacterHead_SO head = PickHeadIfExists(selectedCatalog, build.tone);

        if (head != null)
        {
            build.chosenHead = head;

            if (head.eye != null)
                build.chosenEye = head.eye;

            if (head.compatibleHairs != null && head.compatibleHairs.Count > 0)
                build.chosenHair = head.GetRandomHair();
        }

        return build;
    }

    private void ApplyBuild(GeneratedCharacterBuild build, Dictionary<SlotId, SpriteRenderer> renderers)
    {
        if (build == null)
            return;

        foreach (var kv in build.chosenParts)
        {
            if (kv.Value != null)
                SetSprite(renderers, kv.Key, kv.Value.sprite);
        }

        if (build.chosenHead != null)
            SetSprite(renderers, SlotId.Head, build.chosenHead.headSprite);

        if (build.chosenEye != null)
            SetSprite(renderers, SlotId.Eye, build.chosenEye.sprite);

        if (build.chosenHair != null)
            SetSprite(renderers, SlotId.Hair, build.chosenHair.sprite);
    }

    private void ApplyArmor(
        ArmorCostume_SO armor,
        GeneratedCharacterBuild build,
        CharacterGender gender,
        Dictionary<SlotId, SpriteRenderer> renderers)
    {
        if (armor == null)
            return;

        List<ArmorPiece> pieces = armor.GetPieces(gender);

        if (pieces == null || pieces.Count == 0)
            return;

        bool hasHelmet = false;

        for (int i = 0; i < pieces.Count; i++)
        {
            ArmorPiece piece = pieces[i];

            if (piece == null)
                continue;

            if (piece.slot == SlotId.Helmet)
                hasHelmet = true;

            SetSprite(renderers, piece.slot, piece.sprite);
        }

        if (hasHelmet)
            SetSprite(renderers, SlotId.Hair, null);
    }

    private void ApplyWeapon(
        Weapon_SO weapon,
        CharacterGender gender,
        Dictionary<SlotId, SpriteRenderer> renderers)
    {
        if (weapon == null)
            return;

        if (weapon.weaponPieces != null)
        {
            for (int i = 0; i < weapon.weaponPieces.Count; i++)
            {
                WeaponPiece piece = weapon.weaponPieces[i];

                if (piece == null)
                    continue;

                SetSprite(renderers, piece.slot, piece.sprite);
            }
        }

        List<WeaponHandReplacementPiece> handPieces = weapon.GetHandReplacementPieces(gender);

        if (handPieces == null)
            return;

        for (int i = 0; i < handPieces.Count; i++)
        {
            WeaponHandReplacementPiece piece = handPieces[i];

            if (piece == null)
                continue;

            SetSprite(renderers, piece.slot, piece.sprite);
        }
    }

    private void ApplyAnimatorState(GameCharacter character, Transform targetRoot)
    {
        if (character == null || targetRoot == null)
            return;

        BattleUnitAnimatorState animatorState =
            targetRoot.GetComponentInChildren<BattleUnitAnimatorState>(true);

        if (animatorState == null)
            return;

        animatorState.SetupIdleByClass(character.characterClass);
    }

    private void ApplyRandomGroupSetIfExists(
        CharacterBodyGeneratorCatalog_SO selectedCatalog,
        PartGroup group,
        GeneratedCharacterBuild build)
    {
        CharacterPartGroupSet_SO set = PickGroupSet(selectedCatalog, group, build.tone);

        if (set == null)
            return;

        build.chosenSets[group] = set;

        for (int i = 0; i < set.parts.Count; i++)
        {
            CharacterBodyPart_SO part = set.parts[i];

            if (part == null)
                continue;

            if (part.tone != build.tone)
                continue;

            build.chosenParts[part.slot] = part;
            build.LockSlot(part.slot);
        }
    }

    private CharacterPartGroupSet_SO PickGroupSet(
        CharacterBodyGeneratorCatalog_SO selectedCatalog,
        PartGroup group,
        BodyTone tone)
    {
        if (selectedCatalog.groupSets == null || selectedCatalog.groupSets.Count == 0)
            return null;

        List<CharacterPartGroupSet_SO> pool = new();

        for (int i = 0; i < selectedCatalog.groupSets.Count; i++)
        {
            CharacterPartGroupSet_SO set = selectedCatalog.groupSets[i];

            if (set == null)
                continue;

            if (set.group != group)
                continue;

            if (set.tone != tone)
                continue;

            pool.Add(set);
        }

        if (pool.Count == 0)
            return null;

        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    private void ApplyRandomSinglePartsIfExists(
        CharacterBodyGeneratorCatalog_SO selectedCatalog,
        GeneratedCharacterBuild build)
    {
        if (selectedCatalog.parts == null || selectedCatalog.parts.Count == 0)
            return;

        Dictionary<SlotId, List<CharacterBodyPart_SO>> poolBySlot = new();

        for (int i = 0; i < selectedCatalog.parts.Count; i++)
        {
            CharacterBodyPart_SO part = selectedCatalog.parts[i];

            if (part == null)
                continue;

            if (part.tone != build.tone)
                continue;

            if (build.IsLocked(part.slot))
                continue;

            if (!poolBySlot.TryGetValue(part.slot, out List<CharacterBodyPart_SO> list))
            {
                list = new List<CharacterBodyPart_SO>();
                poolBySlot[part.slot] = list;
            }

            list.Add(part);
        }

        foreach (var kv in poolBySlot)
        {
            if (kv.Value.Count == 0)
                continue;

            CharacterBodyPart_SO picked =
                kv.Value[UnityEngine.Random.Range(0, kv.Value.Count)];

            build.chosenParts[kv.Key] = picked;
        }
    }

    private CharacterHead_SO PickHeadIfExists(
        CharacterBodyGeneratorCatalog_SO selectedCatalog,
        BodyTone tone)
    {
        if (selectedCatalog.heads == null || selectedCatalog.heads.Count == 0)
            return null;

        List<CharacterHead_SO> pool = new();

        for (int i = 0; i < selectedCatalog.heads.Count; i++)
        {
            CharacterHead_SO head = selectedCatalog.heads[i];

            if (head == null)
                continue;

            if (head.tone != tone)
                continue;

            pool.Add(head);
        }

        if (pool.Count == 0)
            return null;

        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    private Dictionary<SlotId, SpriteRenderer> CacheRenderersByExactName(Transform root)
    {
        Dictionary<SlotId, SpriteRenderer> renderers = new();

        SpriteRenderer[] spriteRenderers = root.GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            string objectName = spriteRenderers[i].gameObject.name;

            if (!Enum.TryParse(objectName, true, out SlotId slot))
                continue;

            if (!renderers.ContainsKey(slot))
                renderers.Add(slot, spriteRenderers[i]);
        }

        return renderers;
    }

    private void SetSprite(
        Dictionary<SlotId, SpriteRenderer> renderers,
        SlotId slot,
        Sprite sprite)
    {
        if (renderers.TryGetValue(slot, out SpriteRenderer spriteRenderer))
            spriteRenderer.sprite = sprite;
    }

    private void ClearAllSprites(Dictionary<SlotId, SpriteRenderer> renderers)
    {
        foreach (var kv in renderers)
            kv.Value.sprite = null;
    }

    private void ClearArmorSpritesByNames(Transform root)
    {
        HashSet<string> armorRendererNames = new(
            armorRendererObjectNames,
            StringComparer.OrdinalIgnoreCase
        );

        SpriteRenderer[] spriteRenderers = root.GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (armorRendererNames.Contains(spriteRenderers[i].gameObject.name))
                spriteRenderers[i].sprite = null;
        }
    }
}