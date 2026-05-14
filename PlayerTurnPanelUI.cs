using System;
using UnityEngine;
using UnityEngine.UI;

public class PlayerTurnPanelUI : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private GameObject root;

    [Header("Portrait From Queue")]
    [SerializeField] private RawImage portraitRawImage;
    [SerializeField] private Button portraitButton;

    [Header("Class Icon")]
    [SerializeField] private Image classIconImage;
    [SerializeField] private Sprite warriorClassIcon;
    [SerializeField] private Sprite archerClassIcon;
    [SerializeField] private Sprite mageClassIcon;
    [SerializeField] private Sprite priestClassIcon;

    [Header("HP")]
    [SerializeField] private Slider hpSlider;

    [Header("Action Buttons")]
    [SerializeField] private Button moveButton;
    [SerializeField] private Button attackButton;

    [Header("Attack Icon")]
    [SerializeField] private Image attackIconImage;
    [SerializeField] private Sprite warriorAttackIcon;
    [SerializeField] private Sprite archerAttackIcon;
    [SerializeField] private Sprite mageAttackIcon;
    [SerializeField] private Sprite priestAttackIcon;

    [Header("End Turn")]
    [SerializeField] private Button endTurnButton;

    private BattleUnitBase currentUnit;

    private Action onMove;
    private Action onAttack;
    private Action onEndTurn;
    private Action onPortraitClick;

    private bool buttonsInitialized;

    private void Awake()
    {
        InitializeButtons();
        Hide();
    }

    public void ShowForUnit(
        BattleUnitBase unit,
        Action moveCallback,
        Action attackCallback,
        Action endTurnCallback,
        Action portraitClickCallback,
        Texture portraitTexture)
    {
        currentUnit = unit;

        onMove = moveCallback;
        onAttack = attackCallback;
        onEndTurn = endTurnCallback;
        onPortraitClick = portraitClickCallback;

        if (root != null)
            root.SetActive(true);

        UpdatePortrait(portraitTexture);
        UpdateClassIcon();
        UpdateAttackIcon();
        UpdateHp();

        InitializeButtons();
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);

        if (portraitRawImage != null)
            portraitRawImage.texture = null;

        if (classIconImage != null)
        {
            classIconImage.sprite = null;
            classIconImage.enabled = false;
        }

        if (attackIconImage != null)
        {
            attackIconImage.sprite = null;
            attackIconImage.enabled = false;
        }

        currentUnit = null;

        onMove = null;
        onAttack = null;
        onEndTurn = null;
        onPortraitClick = null;
    }

    public void UpdateHp()
    {
        if (hpSlider == null)
            return;

        if (currentUnit == null || currentUnit.Stats == null)
        {
            hpSlider.minValue = 0f;
            hpSlider.maxValue = 1f;
            hpSlider.value = 0f;
            return;
        }

        int maxHp = Mathf.Max(1, currentUnit.Stats.MaxHp);
        int currentHp = Mathf.Clamp(currentUnit.Stats.CurrentHp, 0, maxHp);

        hpSlider.wholeNumbers = true;
        hpSlider.interactable = false;

        hpSlider.minValue = 0f;
        hpSlider.maxValue = maxHp;
        hpSlider.value = currentHp;
    }

    private void InitializeButtons()
    {
        if (buttonsInitialized)
            return;

        if (moveButton != null)
        {
            moveButton.onClick.RemoveAllListeners();
            moveButton.onClick.AddListener(OnClickMove);
        }

        if (attackButton != null)
        {
            attackButton.onClick.RemoveAllListeners();
            attackButton.onClick.AddListener(OnClickAttack);
        }

        if (endTurnButton != null)
        {
            endTurnButton.onClick.RemoveAllListeners();
            endTurnButton.onClick.AddListener(OnClickEndTurn);
        }

        if (portraitButton != null)
        {
            portraitButton.onClick.RemoveAllListeners();
            portraitButton.onClick.AddListener(OnClickPortrait);
        }

        buttonsInitialized = true;
    }

    private void UpdatePortrait(Texture portraitTexture)
    {
        if (portraitRawImage == null)
            return;

        portraitRawImage.color = Color.white;
        portraitRawImage.texture = portraitTexture;
    }

    private void UpdateClassIcon()
    {
        if (classIconImage == null)
            return;

        Sprite icon = GetClassIconByCurrentUnit();

        classIconImage.sprite = icon;
        classIconImage.enabled = icon != null;
    }

    private void UpdateAttackIcon()
    {
        if (attackIconImage == null)
            return;

        Sprite icon = GetAttackIconByCurrentUnit();

        attackIconImage.sprite = icon;
        attackIconImage.enabled = icon != null;
    }

    private Sprite GetClassIconByCurrentUnit()
    {
        CharacterClass? characterClass = GetCurrentCharacterClass();

        if (characterClass == null)
            return null;

        switch (characterClass.Value)
        {
            case CharacterClass.Warrior:
                return warriorClassIcon;

            case CharacterClass.Archer:
                return archerClassIcon;

            case CharacterClass.Mage:
                return mageClassIcon;

            case CharacterClass.Priest:
                return priestClassIcon;
        }

        return null;
    }

    private Sprite GetAttackIconByCurrentUnit()
    {
        CharacterClass? characterClass = GetCurrentCharacterClass();

        if (characterClass == null)
            return null;

        switch (characterClass.Value)
        {
            case CharacterClass.Warrior:
                return warriorAttackIcon;

            case CharacterClass.Archer:
                return archerAttackIcon;

            case CharacterClass.Mage:
                return mageAttackIcon;

            case CharacterClass.Priest:
                return priestAttackIcon;
        }

        return null;
    }

    private CharacterClass? GetCurrentCharacterClass()
    {
        if (currentUnit is not CharacterBattleUnit characterUnit)
            return null;

        if (characterUnit.Data == null)
            return null;

        return characterUnit.Data.characterClass;
    }

    private void OnClickMove()
    {
        onMove?.Invoke();
    }

    private void OnClickAttack()
    {
        onAttack?.Invoke();
    }

    private void OnClickEndTurn()
    {
        onEndTurn?.Invoke();
    }

    private void OnClickPortrait()
    {
        if (currentUnit == null)
            return;

        onPortraitClick?.Invoke();
    }
}