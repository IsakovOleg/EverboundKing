using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class FightManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject placementPanel;
    [SerializeField] private Transform panelParent;
    [SerializeField] private FightPanelButton panelPrefab;
    [SerializeField] private GameObject battlePanel;

    [Header("Object To Disable After Placement")]
    [SerializeField] private GameObject objectToDisableAfterPlacement;

    [Header("Preview Sorting")]
    [SerializeField] private string previewSortingLayerName = "Characters";
    [SerializeField] private int previewSortingOrder = 0;

    [Header("Enemy Spawner")]
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private int currentLevel = 1;

    [Header("Turn Queue")]
    [SerializeField] private TurnQueueController turnQueueController;

    [Header("Battle")]
    [SerializeField] private Camera fightCamera;
    [SerializeField] private GameObject maleCharacterPrefab;
    [SerializeField] private GameObject femaleCharacterPrefab;
    [SerializeField] private Transform charactersParent;

    [Header("Placement Area")]
    [SerializeField] private Collider2D placementArea;

    [Header("Placement Collision")]
    [SerializeField] private LayerMask placementBlockMask;
    [SerializeField] private int capsuleInsideCheckPoints = 20;

    [Header("Cursor Preview")]
    [SerializeField] private Vector3 previewOffset = new Vector3(0.3f, 0.3f, 0f);
    [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 0.8f, 0f);

    private readonly List<FightPanelButton> spawnedPanels = new();
    private readonly Dictionary<string, FightPanelButton> panelsByCharacterId = new();
    private readonly HashSet<string> placedCharacterIds = new();

    private readonly List<CharacterBattleUnit> spawnedCharacters = new();

    private GameCharacter selectedCharacter;
    private GameObject previewInstance;

    private int selectedFrame = -1;
    private bool battleStarted;

    private void Start()
    {
        RefreshPanels();
    }

    private void Update()
    {
        UpdatePreviewPosition();
        HandleCancelInput();
        HandlePlaceInput();
    }

    private void OnDisable()
    {
        ShowCursor();
    }

    private void OnDestroy()
    {
        ShowCursor();
    }

    public void RefreshPanels()
    {
        ClearPanels();

        if (GameSession.Instance == null)
            return;

        if (placementPanel != null)
            placementPanel.SetActive(true);

        if (battlePanel != null)
            battlePanel.SetActive(false);

        if (objectToDisableAfterPlacement != null)
            objectToDisableAfterPlacement.SetActive(true);

        if (panelParent == null)
            return;

        if (panelPrefab == null)
            return;

        IReadOnlyList<GameCharacter> characters = GameSession.Instance.HiredCharacterList;

        for (int i = 0; i < characters.Count; i++)
        {
            GameCharacter character = characters[i];

            if (character == null)
                continue;

            FightPanelButton newPanel = Instantiate(panelPrefab, panelParent);
            newPanel.Setup(character, SelectCharacter);

            spawnedPanels.Add(newPanel);
            panelsByCharacterId[character.id] = newPanel;
        }

        UpdatePanelsAfterPlacementChange();
    }

    private void ClearPanels()
    {
        for (int i = 0; i < spawnedPanels.Count; i++)
        {
            if (spawnedPanels[i] != null)
                Destroy(spawnedPanels[i].gameObject);
        }

        spawnedPanels.Clear();
        panelsByCharacterId.Clear();
        placedCharacterIds.Clear();
        spawnedCharacters.Clear();

        selectedCharacter = null;
        selectedFrame = -1;
        battleStarted = false;

        DestroyPreview();
        ShowCursor();

        if (battlePanel != null)
            battlePanel.SetActive(false);
    }

    private void SelectCharacter(GameCharacter character)
    {
        if (character == null)
            return;

        if (placedCharacterIds.Contains(character.id))
            return;

        selectedCharacter = character;
        selectedFrame = Time.frameCount;

        if (placementPanel != null)
            placementPanel.SetActive(false);

        if (battlePanel != null)
            battlePanel.SetActive(false);

        CreatePreview();
        HideCursor();
    }

    private void HandleCancelInput()
    {
        if (selectedCharacter == null)
            return;

        if (Mouse.current == null)
            return;

        if (!Mouse.current.rightButton.wasPressedThisFrame)
            return;

        CancelPlacement();
    }

    private void HandlePlaceInput()
    {
        if (selectedCharacter == null)
            return;

        if (Mouse.current == null)
            return;

        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (Time.frameCount == selectedFrame)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (fightCamera == null)
            fightCamera = Camera.main;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = fightCamera.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        if (!CanPlaceSelectedCharacter(mouseWorldPos))
            return;

        PlaceCharacter(mouseWorldPos);
    }

    private bool CanPlaceSelectedCharacter(Vector3 worldPos)
    {
        if (selectedCharacter == null)
            return false;

        GameObject prefab = GetCharacterPrefabByGender(selectedCharacter);

        if (prefab == null)
            return false;

        if (!TryGetCapsuleDataFromPrefab(
                prefab,
                out Vector2 localCenter,
                out Vector2 capsuleSize,
                out CapsuleDirection2D capsuleDirection,
                out float angle))
        {
            return false;
        }

        Vector3 spawnPosition = worldPos + spawnOffset;
        Vector2 capsuleWorldCenter = (Vector2)spawnPosition + localCenter;

        if (!IsCapsuleFullyInsidePlacementArea(capsuleWorldCenter, capsuleSize, capsuleDirection, angle))
            return false;

        if (IsCapsuleBlocked(capsuleWorldCenter, capsuleSize, capsuleDirection, angle))
            return false;

        return true;
    }

    private bool TryGetCapsuleDataFromPrefab(
        GameObject prefab,
        out Vector2 localCenter,
        out Vector2 size,
        out CapsuleDirection2D direction,
        out float angle)
    {
        localCenter = Vector2.zero;
        size = Vector2.zero;
        direction = CapsuleDirection2D.Vertical;
        angle = 0f;

        UnitPlacementCollider placementCollider =
            prefab.GetComponentInChildren<UnitPlacementCollider>(true);

        if (placementCollider == null)
            return false;

        CapsuleCollider2D capsule = placementCollider.GetComponent<CapsuleCollider2D>();

        if (capsule == null)
            return false;

        Vector3 worldCenterOnPrefab = capsule.transform.TransformPoint(capsule.offset);
        localCenter = prefab.transform.InverseTransformPoint(worldCenterOnPrefab);

        Vector3 rightPoint = capsule.transform.TransformPoint(
            capsule.offset + Vector2.right * capsule.size.x * 0.5f
        );

        Vector3 leftPoint = capsule.transform.TransformPoint(
            capsule.offset - Vector2.right * capsule.size.x * 0.5f
        );

        Vector3 upPoint = capsule.transform.TransformPoint(
            capsule.offset + Vector2.up * capsule.size.y * 0.5f
        );

        Vector3 downPoint = capsule.transform.TransformPoint(
            capsule.offset - Vector2.up * capsule.size.y * 0.5f
        );

        float worldWidth = Vector2.Distance(leftPoint, rightPoint);
        float worldHeight = Vector2.Distance(downPoint, upPoint);

        size = new Vector2(worldWidth, worldHeight);
        direction = capsule.direction;

        angle = capsule.transform.eulerAngles.z - prefab.transform.eulerAngles.z;

        return size.x > 0f && size.y > 0f;
    }

    private bool IsCapsuleFullyInsidePlacementArea(
        Vector2 center,
        Vector2 size,
        CapsuleDirection2D direction,
        float angle)
    {
        if (placementArea == null)
            return true;

        if (!placementArea.OverlapPoint(center))
            return false;

        List<Vector2> points = GetCapsuleCheckPoints(
            center,
            size,
            direction,
            angle,
            capsuleInsideCheckPoints
        );

        for (int i = 0; i < points.Count; i++)
        {
            if (!placementArea.OverlapPoint(points[i]))
                return false;
        }

        return true;
    }

    private bool IsCapsuleBlocked(
        Vector2 center,
        Vector2 size,
        CapsuleDirection2D direction,
        float angle)
    {
        Collider2D hit = Physics2D.OverlapCapsule(
            center,
            size,
            direction,
            angle,
            placementBlockMask
        );

        return hit != null;
    }

    private List<Vector2> GetCapsuleCheckPoints(
        Vector2 center,
        Vector2 size,
        CapsuleDirection2D direction,
        float angle,
        int pointsCount)
    {
        List<Vector2> points = new();

        pointsCount = Mathf.Max(8, pointsCount);

        float radius;
        float straightLength;

        if (direction == CapsuleDirection2D.Vertical)
        {
            radius = size.x * 0.5f;
            straightLength = Mathf.Max(0f, size.y - size.x);

            Vector2 topCenter = new Vector2(0f, straightLength * 0.5f);
            Vector2 bottomCenter = new Vector2(0f, -straightLength * 0.5f);

            int half = pointsCount / 2;

            for (int i = 0; i <= half; i++)
            {
                float t = i / (float)half;
                float a = Mathf.Lerp(0f, Mathf.PI, t);

                Vector2 local = topCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                points.Add(RotatePoint(local, angle) + center);
            }

            for (int i = 0; i <= half; i++)
            {
                float t = i / (float)half;
                float a = Mathf.Lerp(Mathf.PI, Mathf.PI * 2f, t);

                Vector2 local = bottomCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                points.Add(RotatePoint(local, angle) + center);
            }
        }
        else
        {
            radius = size.y * 0.5f;
            straightLength = Mathf.Max(0f, size.x - size.y);

            Vector2 rightCenter = new Vector2(straightLength * 0.5f, 0f);
            Vector2 leftCenter = new Vector2(-straightLength * 0.5f, 0f);

            int half = pointsCount / 2;

            for (int i = 0; i <= half; i++)
            {
                float t = i / (float)half;
                float a = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, t);

                Vector2 local = rightCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                points.Add(RotatePoint(local, angle) + center);
            }

            for (int i = 0; i <= half; i++)
            {
                float t = i / (float)half;
                float a = Mathf.Lerp(Mathf.PI * 0.5f, Mathf.PI * 1.5f, t);

                Vector2 local = leftCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                points.Add(RotatePoint(local, angle) + center);
            }
        }

        return points;
    }

    private Vector2 RotatePoint(Vector2 point, float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;

        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);

        float x = point.x * cos - point.y * sin;
        float y = point.x * sin + point.y * cos;

        return new Vector2(x, y);
    }

    private void CancelPlacement()
    {
        selectedCharacter = null;
        selectedFrame = -1;

        DestroyPreview();
        ShowCursor();

        UpdatePanelsAfterPlacementChange();
    }

    private void PlaceCharacter(Vector3 worldPos)
    {
        if (selectedCharacter == null)
            return;

        if (placedCharacterIds.Contains(selectedCharacter.id))
            return;

        GameObject prefab = GetCharacterPrefabByGender(selectedCharacter);

        if (prefab == null)
            return;

        if (GlobalCharacterAssembler.Instance == null)
            return;

        Vector3 spawnPosition = worldPos + spawnOffset;

        GameObject newCharacter;

        if (charactersParent != null)
            newCharacter = Instantiate(prefab, spawnPosition, Quaternion.identity, charactersParent);
        else
            newCharacter = Instantiate(prefab, spawnPosition, Quaternion.identity);

        GlobalCharacterAssembler.Instance.ApplyCharacterToTarget(
            selectedCharacter,
            newCharacter.transform
        );

        CharacterBattleUnit characterBattleUnit =
            newCharacter.GetComponent<CharacterBattleUnit>();

        if (characterBattleUnit == null)
            characterBattleUnit = newCharacter.AddComponent<CharacterBattleUnit>();

        characterBattleUnit.Setup(selectedCharacter);
        spawnedCharacters.Add(characterBattleUnit);

        placedCharacterIds.Add(selectedCharacter.id);

        RemovePlacedCharacterPanel(selectedCharacter.id);

        selectedCharacter = null;
        selectedFrame = -1;

        DestroyPreview();
        ShowCursor();

        UpdatePanelsAfterPlacementChange();
    }

    private void UpdatePanelsAfterPlacementChange()
    {
        bool allCharactersPlaced = spawnedPanels.Count == 0;

        if (placementPanel != null)
            placementPanel.SetActive(!allCharactersPlaced);

        if (battlePanel != null)
            battlePanel.SetActive(allCharactersPlaced);

        if (allCharactersPlaced)
        {
            if (objectToDisableAfterPlacement != null)
                objectToDisableAfterPlacement.SetActive(false);

            ShowCursor();

            if (!battleStarted)
                StartBattle();
        }
    }

    private void StartBattle()
    {
        battleStarted = true;

        List<BattleUnitBase> allUnits = new();

        for (int i = 0; i < spawnedCharacters.Count; i++)
        {
            if (spawnedCharacters[i] != null)
                allUnits.Add(spawnedCharacters[i]);
        }

        if (enemySpawner != null)
        {
            IReadOnlyList<MonsterBattleUnit> monsters =
                enemySpawner.SpawnEnemiesForLevel(currentLevel);

            for (int i = 0; i < monsters.Count; i++)
            {
                if (monsters[i] != null)
                    allUnits.Add(monsters[i]);
            }
        }

        if (turnQueueController != null)
            turnQueueController.BuildQueue(allUnits);
    }

    private GameObject GetCharacterPrefabByGender(GameCharacter character)
    {
        if (character == null)
            return null;

        switch (character.gender)
        {
            case CharacterGender.Male:
                return maleCharacterPrefab;

            case CharacterGender.Female:
                return femaleCharacterPrefab;
        }

        return maleCharacterPrefab;
    }

    private void CreatePreview()
    {
        DestroyPreview();

        if (selectedCharacter == null)
            return;

        GameObject prefab = GetCharacterPrefabByGender(selectedCharacter);

        if (prefab == null)
            return;

        if (GlobalCharacterAssembler.Instance == null)
            return;

        previewInstance = Instantiate(prefab, Vector3.zero, Quaternion.identity);

        GlobalCharacterAssembler.Instance.ApplyCharacterToTarget(
            selectedCharacter,
            previewInstance.transform
        );

        PreparePreviewObject(previewInstance);
    }

    private void PreparePreviewObject(GameObject root)
    {
        ApplyPreviewSortingGroup(root);
        DisablePreviewColliders(root);
        DisablePreviewScripts(root);
    }

    private void ApplyPreviewSortingGroup(GameObject root)
    {
        if (root == null)
            return;

        SortingGroup sortingGroup = root.GetComponent<SortingGroup>();

        if (sortingGroup == null)
            sortingGroup = root.AddComponent<SortingGroup>();

        sortingGroup.sortingLayerName = previewSortingLayerName;
        sortingGroup.sortingOrder = previewSortingOrder;

        SortingGroup[] childSortingGroups =
            root.GetComponentsInChildren<SortingGroup>(true);

        for (int i = 0; i < childSortingGroups.Length; i++)
        {
            if (childSortingGroups[i] == null)
                continue;

            childSortingGroups[i].sortingLayerName = previewSortingLayerName;
            childSortingGroups[i].sortingOrder = previewSortingOrder;
        }
    }

    private void DisablePreviewColliders(GameObject root)
    {
        Collider2D[] colliders2D = root.GetComponentsInChildren<Collider2D>(true);

        for (int i = 0; i < colliders2D.Length; i++)
            colliders2D[i].enabled = false;

        Collider[] colliders3D = root.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < colliders3D.Length; i++)
            colliders3D[i].enabled = false;
    }

    private void DisablePreviewScripts(GameObject root)
    {
        MonoBehaviour[] scripts = root.GetComponentsInChildren<MonoBehaviour>(true);

        for (int i = 0; i < scripts.Length; i++)
            scripts[i].enabled = false;
    }

    private void UpdatePreviewPosition()
    {
        if (previewInstance == null)
            return;

        if (Mouse.current == null)
            return;

        if (fightCamera == null)
            fightCamera = Camera.main;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = fightCamera.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        previewInstance.transform.position = mouseWorldPos + previewOffset;
    }

    private void DestroyPreview()
    {
        if (previewInstance != null)
            Destroy(previewInstance);

        previewInstance = null;
    }

    private void RemovePlacedCharacterPanel(string characterId)
    {
        if (string.IsNullOrEmpty(characterId))
            return;

        if (!panelsByCharacterId.TryGetValue(characterId, out FightPanelButton panel))
            return;

        panelsByCharacterId.Remove(characterId);
        spawnedPanels.Remove(panel);

        if (panel != null)
            Destroy(panel.gameObject);
    }

    private void HideCursor()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;
    }

    private void ShowCursor()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}