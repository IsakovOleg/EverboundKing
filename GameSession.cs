using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class GameSession : MonoBehaviour
{
    public static GameSession Instance;

    [Header("Resources")]
    public int gold;
    public int food;
    public int material;
    public int moral;

    [Header("Progress")]
    public int month;
    public List<int> usedCityEventIds = new();

    [Header("Characters")]
    [SerializeField] private List<GameCharacter> hiredCharacterList = new();

    public IReadOnlyList<GameCharacter> HiredCharacterList => hiredCharacterList;
    public int HiredCharactersCount => hiredCharacterList.Count;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            return;
        }

        Destroy(gameObject);
    }

    private void Update()
    {
        CheckExitInput();
    }

    private void CheckExitInput()
    {
        if (Keyboard.current == null)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        QuitGame();
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0)
            return false;

        if (gold < amount)
            return false;

        gold -= amount;
        return true;
    }

    public void AddResources(int goldAmount, int foodAmount, int materialAmount)
    {
        gold += goldAmount;
        food += foodAmount;
        material += materialAmount;
    }

    public void AddHiredCharacter(GameCharacter character)
    {
        if (character == null)
            return;

        if (hiredCharacterList.Contains(character))
            return;

        hiredCharacterList.Add(character);
    }

    public void RemoveHiredCharacter(GameCharacter character)
    {
        if (character == null)
            return;

        hiredCharacterList.Remove(character);
    }

    public void ClearHiredCharacters()
    {
        hiredCharacterList.Clear();
    }

    public void ResetSession()
    {
        gold = 400;
        food = 300;
        material = 200;
        moral = 0;
        month = 0;

        usedCityEventIds.Clear();
        hiredCharacterList.Clear();
    }
}