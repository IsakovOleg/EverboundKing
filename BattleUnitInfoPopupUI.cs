using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleUnitInfoPopupUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private RectTransform root;
    [SerializeField] private TMP_Text infoText;

    [Header("Canvas")]
    [SerializeField] private Canvas canvas;

    [Header("Camera")]
    [SerializeField] private Camera worldCamera;

    [Header("Position")]
    [SerializeField] private Vector2 pixelOffset = new Vector2(80f, 20f);

    private BattleUnitBase targetUnit;

    private void Awake()
    {
        if (root == null)
            root = transform as RectTransform;

        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (worldCamera == null)
            worldCamera = Camera.main;

        PrepareRoot();
        Hide();
    }

    public void Show(BattleUnitBase unit, string text)
    {
        targetUnit = unit;

        PrepareRoot();

        if (root != null)
            root.gameObject.SetActive(true);

        if (infoText != null)
            infoText.text = text;

        Canvas.ForceUpdateCanvases();

        if (root != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);

        SetPositionNearUnitOnce(unit);
    }

    public void Hide()
    {
        targetUnit = null;

        if (root != null)
            root.gameObject.SetActive(false);
    }

    public bool IsShowingFor(BattleUnitBase unit)
    {
        if (unit == null)
            return false;

        if (!IsVisible())
            return false;

        return targetUnit == unit;
    }

    public bool IsVisible()
    {
        return root != null && root.gameObject.activeSelf;
    }

    private void PrepareRoot()
    {
        if (root == null)
            return;

        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0f, 0.5f);
    }

    private void SetPositionNearUnitOnce(BattleUnitBase unit)
    {
        if (unit == null)
            return;

        if (root == null)
            return;

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (worldCamera == null)
            return;

        Vector2 screenPosition =
            RectTransformUtility.WorldToScreenPoint(
                worldCamera,
                unit.transform.position
            );

        screenPosition += pixelOffset;

        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            root.position = screenPosition;
            return;
        }

        RectTransform canvasRect = canvas.transform as RectTransform;

        if (canvasRect == null)
            return;

        Camera canvasCamera = canvas.worldCamera;

        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            canvasRect,
            screenPosition,
            canvasCamera,
            out Vector3 worldPoint
        );

        root.position = worldPoint;
    }
}