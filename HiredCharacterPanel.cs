using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HiredCharacterPanel : MonoBehaviour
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

    [Header("Price")]
    [SerializeField] private TMP_Text priceText;

    private RecruitmentManagerBase ownerManager;
    private GameCharacter currentCharacter;
    private bool isHired;
    private int hirePrice;

    public void Init(RecruitmentManagerBase manager, GameCharacter character, int price)
    {
        ownerManager = manager;
        currentCharacter = character;
        hirePrice = price;

        RefreshVisual();
        UpdateNameText();
        UpdateGenderText();
        UpdateClassIcon();
        UpdatePriceText();
    }

    public void HireCharacter()
    {
        if (isHired || currentCharacter == null)
            return;

        if (BarracksManager.Instance == null)
        {
            Debug.LogError("BarracksManager.Instance == null");
            return;
        }

        if (GameSession.Instance == null)
        {
            Debug.LogError("GameSession.Instance == null");
            return;
        }

        if (!GameSession.Instance.TrySpendGold(hirePrice))
        {
            Debug.Log("Недостаточно золота для найма");
            return;
        }

        GameSession.Instance.AddHiredCharacter(currentCharacter);

        if (CityController.Instance != null)
            CityController.Instance.RefreshResourceBar();

        isHired = true;

        if (ownerManager != null)
            ownerManager.RemoveCandidate(this, currentCharacter.characterClass);
        else
            Destroy(gameObject);
    }

    public void RefreshVisual()
    {
        if (currentCharacter == null)
            return;

        Transform activeRoot = GetVisualRootByGender(currentCharacter.gender);
        Transform inactiveRoot = GetInactiveVisualRootByGender(currentCharacter.gender);

        if (inactiveRoot != null)
            inactiveRoot.gameObject.SetActive(false);

        if (activeRoot == null)
        {
            Debug.LogWarning("Active visual root is null");
            return;
        }

        activeRoot.gameObject.SetActive(true);

        if (GlobalCharacterAssembler.Instance == null)
        {
            Debug.LogError("GlobalCharacterAssembler.Instance == null");
            return;
        }

        GlobalCharacterAssembler.Instance.ApplyCharacterToTarget(currentCharacter, activeRoot);
    }

    public GameCharacter GetCharacter()
    {
        return currentCharacter;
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

    private void UpdateNameText()
    {
        if (nameText == null || currentCharacter == null)
            return;

        nameText.text = string.IsNullOrEmpty(currentCharacter.characterName)
            ? "Безымянный"
            : currentCharacter.characterName;
    }

    private void UpdateGenderText()
    {
        if (genderText == null || currentCharacter == null)
            return;

        genderText.text = currentCharacter.gender == CharacterGender.Female ? "Ж" : "М";
    }

    private void UpdatePriceText()
    {
        if (priceText == null)
            return;

        priceText.text = hirePrice.ToString();
    }

    private void UpdateClassIcon()
    {
        if (classIconImage == null || currentCharacter == null)
            return;

        classIconImage.sprite = GetIconByClass(currentCharacter.characterClass);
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