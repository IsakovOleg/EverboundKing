using System;
using UnityEngine;
using UnityEngine.UI;

public class TurnQueueItemUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private RawImage portraitRawImage;

    [Header("HP")]
    [SerializeField] private Slider hpSlider;

    [Header("Selected Highlight")]
    [SerializeField] private Image selectedSpriteImage;

    [Header("Button")]
    [SerializeField] private Button clickButton;

    private Texture portraitTexture;
    private Action<BattleUnitBase> onClick;

    public BattleUnitBase BoundUnit { get; private set; }
    public Texture PortraitTexture => portraitTexture;

    public void Setup(
        BattleUnitBase unit,
        QueuePortraitRig rig,
        Action<BattleUnitBase> clickCallback)
    {
        BoundUnit = unit;
        onClick = clickCallback;

        if (portraitRawImage == null)
            return;

        if (rig == null)
            return;

        portraitTexture = rig.BuildPortraitSnapshot(unit);

        Destroy(rig.gameObject);

        portraitRawImage.color = Color.white;
        portraitRawImage.texture = portraitTexture;

        UpdateHp();

        PrepareSelectedSprite();
        SetSelected(false);

        if (clickButton != null)
        {
            clickButton.onClick.RemoveAllListeners();
            clickButton.onClick.AddListener(OnClick);
        }
    }

    public void UpdateHp()
    {
        if (hpSlider == null)
            return;

        if (BoundUnit == null || BoundUnit.Stats == null)
        {
            hpSlider.minValue = 0f;
            hpSlider.maxValue = 1f;
            hpSlider.value = 0f;
            return;
        }

        int maxHp = Mathf.Max(1, BoundUnit.Stats.MaxHp);
        int currentHp = Mathf.Clamp(BoundUnit.Stats.CurrentHp, 0, maxHp);

        hpSlider.wholeNumbers = true;
        hpSlider.interactable = false;

        hpSlider.minValue = 0f;
        hpSlider.maxValue = maxHp;
        hpSlider.value = currentHp;
    }

    public void SetSelected(bool selected)
    {
        if (selectedSpriteImage == null)
            return;

        float targetAlpha = selected ? 1f : 0f;

        Color color = selectedSpriteImage.color;

        if (Mathf.Approximately(color.a, targetAlpha))
            return;

        color.a = targetAlpha;
        selectedSpriteImage.color = color;
    }

    public void Cleanup()
    {
        if (clickButton != null)
            clickButton.onClick.RemoveAllListeners();

        if (portraitRawImage != null)
            portraitRawImage.texture = null;

        if (hpSlider != null)
        {
            hpSlider.minValue = 0f;
            hpSlider.maxValue = 1f;
            hpSlider.value = 0f;
        }

        if (portraitTexture != null)
        {
            Destroy(portraitTexture);
            portraitTexture = null;
        }

        BoundUnit = null;
        onClick = null;
    }

    private void PrepareSelectedSprite()
    {
        if (selectedSpriteImage == null)
            return;

        selectedSpriteImage.enabled = true;
        selectedSpriteImage.raycastTarget = false;

        Color color = selectedSpriteImage.color;
        color.a = 0f;
        selectedSpriteImage.color = color;
    }

    private void OnClick()
    {
        if (BoundUnit == null)
            return;

        onClick?.Invoke(BoundUnit);
    }

    private void OnDestroy()
    {
        Cleanup();
    }
}