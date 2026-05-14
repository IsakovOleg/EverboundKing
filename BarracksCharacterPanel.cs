using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BarracksCharacterPanel : MonoBehaviour
{
    [Header("Visual Roots")]
    [SerializeField] private Transform maleCharacterVisualRoot;
    [SerializeField] private Transform femaleCharacterVisualRoot;

    [Header("Name")]
    [SerializeField] private TMP_Text nameText;

    [Header("Gender Text Optional")]
    [SerializeField] private TMP_Text genderText;

    [Header("Class Icon")]
    [SerializeField] private Image classIconImage;
    [SerializeField] private Sprite warriorIcon;
    [SerializeField] private Sprite archerIcon;
    [SerializeField] private Sprite mageIcon;
    [SerializeField] private Sprite priestIcon;

    private GameCharacter currentData;

    public void Setup(GameCharacter data)
    {
        if (data == null)
        {
            Debug.LogError("BarracksCharacterPanel.Setup: data == null");
            return;
        }

        currentData = data;

        Transform activeRoot = GetVisualRootByGender(currentData.gender);
        Transform inactiveRoot = GetInactiveVisualRootByGender(currentData.gender);

        if (inactiveRoot != null)
            inactiveRoot.gameObject.SetActive(false);

        if (activeRoot == null)
        {
            Debug.LogError("BarracksCharacterPanel: activeRoot == null");
            return;
        }

        activeRoot.gameObject.SetActive(true);

        if (GlobalCharacterAssembler.Instance == null)
        {
            Debug.LogError("BarracksCharacterPanel: GlobalCharacterAssembler.Instance == null");
            return;
        }

        GlobalCharacterAssembler.Instance.ApplyCharacterToTarget(currentData, activeRoot);

        UpdateName();
        UpdateGenderText();
        UpdateClassIcon();
    }

    public GameCharacter GetData()
    {
        return currentData;
    }

    private Transform GetVisualRootByGender(CharacterGender gender)
    {
        return gender == CharacterGender.Female
            ? femaleCharacterVisualRoot
            : maleCharacterVisualRoot;
    }

    private Transform GetInactiveVisualRootByGender(CharacterGender gender)
    {
        return gender == CharacterGender.Female
            ? maleCharacterVisualRoot
            : femaleCharacterVisualRoot;
    }

    private void UpdateName()
    {
        if (nameText == null || currentData == null)
            return;

        nameText.text = string.IsNullOrEmpty(currentData.characterName)
            ? "Безымянный"
            : currentData.characterName;
    }

    private void UpdateGenderText()
    {
        if (genderText == null || currentData == null)
            return;

        genderText.text = currentData.gender == CharacterGender.Female ? "Ж" : "М";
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
            case CharacterClass.Warrior: return warriorIcon;
            case CharacterClass.Archer: return archerIcon;
            case CharacterClass.Mage: return mageIcon;
            case CharacterClass.Priest: return priestIcon;
        }

        return null;
    }
}