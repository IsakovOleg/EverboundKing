using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BattleSelectionController : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera fightCamera;

    [Header("Selection")]
    [SerializeField] private LayerMask selectableMask;
    [SerializeField] private bool clearSelectionOnEmptyRightClick = true;
    [SerializeField] private float mousePickRadius = 0.25f;

    [Header("Info Popup")]
    [SerializeField] private BattleUnitInfoPopupUI infoPopup;

    [Header("Text Fallback")]
    [SerializeField] private TMP_Text unitInfoText;

    private BattleUnitBase selectedUnit;
    private bool unitInfoInputBlocked;
    private int ignoreInfoInputFrame = -1;

    private void Start()
    {
        if (fightCamera == null)
            fightCamera = Camera.main;

        ClearInfo();
    }

    private void Update()
    {
        HandleSelectionInput();
    }

    public void SetUnitInfoInputBlocked(bool blocked)
    {
        bool wasBlocked = unitInfoInputBlocked;

        unitInfoInputBlocked = blocked;

        if (unitInfoInputBlocked)
        {
            ClearSelection();
            return;
        }

        if (wasBlocked)
            ignoreInfoInputFrame = Time.frameCount;
    }

    public bool IsUnitInfoInputBlocked()
    {
        return unitInfoInputBlocked;
    }

    public BattleUnitBase GetUnitUnderMouse()
    {
        if (Mouse.current == null)
            return null;

        if (fightCamera == null)
            fightCamera = Camera.main;

        if (fightCamera == null)
            return null;

        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPosition = fightCamera.ScreenToWorldPoint(mouseScreenPosition);
        mouseWorldPosition.z = 0f;

        return FindUnitUnderMouse(mouseWorldPosition);
    }

    public void SelectUnitFromUI(BattleUnitBase unit)
    {
        if (unit == null)
        {
            ClearSelection();
            return;
        }

        if (unitInfoInputBlocked)
            return;

        if (Time.frameCount == ignoreInfoInputFrame)
            return;

        SelectUnit(unit);
    }

    private void HandleSelectionInput()
    {
        if (unitInfoInputBlocked)
            return;

        if (Time.frameCount == ignoreInfoInputFrame)
            return;

        if (Mouse.current == null)
            return;

        if (!Mouse.current.rightButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        BattleUnitBase unit = GetUnitUnderMouse();

        if (unit != null)
        {
            ToggleUnitInfo(unit);
        }
        else if (clearSelectionOnEmptyRightClick)
        {
            ClearSelection();
        }
    }

    private BattleUnitBase FindUnitUnderMouse(Vector3 worldPosition)
    {
        int mask = selectableMask.value;

        if (mask == 0)
            mask = Physics2D.AllLayers;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            worldPosition,
            mousePickRadius,
            mask
        );

        if (hits == null || hits.Length == 0)
            return null;

        BattleUnitBase bestUnit = null;
        int bestSortingOrder = int.MinValue;
        float bestDistance = float.MaxValue;

        Vector2 mousePosition2D = new Vector2(worldPosition.x, worldPosition.y);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];

            if (hit == null)
                continue;

            BattleUnitBase unit = hit.GetComponentInParent<BattleUnitBase>();

            if (unit == null)
                continue;

            int sortingOrder = GetHighestSortingOrder(unit.gameObject);

            float distance = Vector2.Distance(
                mousePosition2D,
                hit.ClosestPoint(mousePosition2D)
            );

            if (bestUnit == null ||
                sortingOrder > bestSortingOrder ||
                sortingOrder == bestSortingOrder && distance < bestDistance)
            {
                bestUnit = unit;
                bestSortingOrder = sortingOrder;
                bestDistance = distance;
            }
        }

        return bestUnit;
    }

    private int GetHighestSortingOrder(GameObject root)
    {
        int result = 0;

        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (i == 0 || renderers[i].sortingOrder > result)
                result = renderers[i].sortingOrder;
        }

        return result;
    }

    private void ToggleUnitInfo(BattleUnitBase unit)
    {
        if (unit == null)
        {
            ClearSelection();
            return;
        }

        if (selectedUnit == unit && infoPopup != null && infoPopup.IsShowingFor(unit))
        {
            ClearSelection();
            return;
        }

        SelectUnit(unit);
    }

    private void SelectUnit(BattleUnitBase unit)
    {
        selectedUnit = unit;

        string info = BuildUnitInfoText(selectedUnit);

        if (infoPopup != null)
            infoPopup.Show(selectedUnit, info);

        if (unitInfoText != null)
            unitInfoText.text = info;
    }

    private void ClearSelection()
    {
        selectedUnit = null;
        ClearInfo();
    }

    private void ClearInfo()
    {
        if (infoPopup != null)
            infoPopup.Hide();

        if (unitInfoText != null)
            unitInfoText.text = "ПКМ по герою или монстру — показать информацию";
    }

    private string BuildUnitInfoText(BattleUnitBase unit)
    {
        if (unit == null || unit.Stats == null)
            return "";

        IBattleStats stats = unit.Stats;

        StringBuilder stringBuilder = new StringBuilder();

        stringBuilder.AppendLine(stats.DisplayName);
        stringBuilder.AppendLine();
        stringBuilder.AppendLine("HP: " + stats.CurrentHp + " / " + stats.MaxHp);
        stringBuilder.AppendLine("Уровень: " + stats.Level);
        stringBuilder.AppendLine();
        stringBuilder.AppendLine("Характеристики:");
        stringBuilder.AppendLine("Сила: " + stats.Strength);
        stringBuilder.AppendLine("Ловкость: " + stats.Dexterity);
        stringBuilder.AppendLine("Интеллект: " + stats.Intelligence);
        stringBuilder.AppendLine("Броня: " + stats.Armor);

        return stringBuilder.ToString();
    }
}