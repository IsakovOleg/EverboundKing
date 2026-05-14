using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FightPanelButton : MonoBehaviour
{
    [Header("Visual Roots")]
    [SerializeField] private Transform maleVisualRoot;
    [SerializeField] private Transform femaleVisualRoot;

    [Header("Name")]
    [SerializeField] private TMP_Text nameText;

    [Header("Class Icon")]
    [SerializeField] private Image classIconImage;
    [SerializeField] private Sprite warriorIcon;
    [SerializeField] private Sprite archerIcon;
    [SerializeField] private Sprite mageIcon;
    [SerializeField] private Sprite priestIcon;

    [Header("Button")]
    [SerializeField] private Button selectButton;

    private GameCharacter currentData;
    private Action<GameCharacter> onSelect;

    public void Setup(GameCharacter data, Action<GameCharacter> selectCallback)
    {
        if (data == null)
            return;

        currentData = data;
        onSelect = selectCallback;

        if (GlobalCharacterAssembler.Instance == null)
            return;

        Transform visualRoot = GetVisualRootByGender();

        if (visualRoot == null)
            return;

        SetActiveVisualRoot(visualRoot);

        GlobalCharacterAssembler.Instance.ApplyCharacterToTarget(
            currentData,
            visualRoot
        );

        UpdateName();
        UpdateClassIcon();

        if (selectButton == null)
            return;

        selectButton.onClick.RemoveAllListeners();
        selectButton.onClick.AddListener(OnClickSelect);
    }

    public GameCharacter GetData()
    {
        return currentData;
    }

    private Transform GetVisualRootByGender()
    {
        if (currentData == null)
            return null;

        switch (currentData.gender)
        {
            case CharacterGender.Male:
                return maleVisualRoot;

            case CharacterGender.Female:
                return femaleVisualRoot;
        }

        return maleVisualRoot;
    }

    private void SetActiveVisualRoot(Transform activeRoot)
    {
        if (maleVisualRoot != null)
            maleVisualRoot.gameObject.SetActive(maleVisualRoot == activeRoot);

        if (femaleVisualRoot != null)
            femaleVisualRoot.gameObject.SetActive(femaleVisualRoot == activeRoot);
    }

    private void OnClickSelect()
    {
        onSelect?.Invoke(currentData);
    }

    private void UpdateName()
    {
        if (nameText == null || currentData == null)
            return;

        nameText.text = string.IsNullOrEmpty(currentData.characterName)
            ? "Безымянный"
            : currentData.characterName;
    }

    private void UpdateClassIcon()
    {
        if (classIconImage == null || currentData == null)
            return;

        classIconImage.sprite = GetIconByClass(currentData.characterClass);
        classIconImage.enabled = classIconImage.sprite != null;
    }

    private Sprite GetIconByClass(CharacterClass characterClass)
    {
        switch (characterClass)
        {
            case CharacterClass.Warrior:
                return warriorIcon;

            case CharacterClass.Archer:
                return archerIcon;

            case CharacterClass.Mage:
                return mageIcon;

            case CharacterClass.Priest:
                return priestIcon;
        }

        return null;
    }
}