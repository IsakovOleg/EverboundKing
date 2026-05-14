using System.Collections.Generic;
using UnityEngine;

public class BarracksManager : MonoBehaviour
{
    public static BarracksManager Instance { get; private set; }

    [Header("UI Root")]
    [SerializeField] private GameObject barracksWindowRoot;

    [Header("Spawn Parent")]
    [SerializeField] private Transform panelParent;

    [Header("Display Prefab")]
    [SerializeField] private BarracksCharacterPanel barracksCharacterPrefab;

    private readonly List<BarracksCharacterPanel> spawnedPanels = new();

    private bool isOpened;

    public bool IsOpened => isOpened;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (barracksWindowRoot != null)
            barracksWindowRoot.SetActive(false);

        isOpened = false;
    }

    public void OpenWindow()
    {
        if (barracksWindowRoot == null)
            return;

        barracksWindowRoot.SetActive(true);
        isOpened = true;
        RefreshView();
    }

    public void CloseWindow()
    {
        if (barracksWindowRoot == null)
            return;

        barracksWindowRoot.SetActive(false);
        isOpened = false;
    }

    public void ToggleWindow()
    {
        if (isOpened)
            CloseWindow();
        else
            OpenWindow();
    }

    public void RefreshView()
    {
        if (panelParent == null || barracksCharacterPrefab == null)
            return;

        if (GameSession.Instance == null)
        {
            Debug.LogError("BarracksManager: GameSession.Instance == null");
            return;
        }

        ClearSpawnedPanels();

        IReadOnlyList<GameCharacter> hiredCharacters = GameSession.Instance.HiredCharacterList;

        for (int i = 0; i < hiredCharacters.Count; i++)
        {
            GameCharacter character = hiredCharacters[i];

            if (character == null)
                continue;

            BarracksCharacterPanel newPanel = Instantiate(barracksCharacterPrefab, panelParent);
            newPanel.Setup(character);
            spawnedPanels.Add(newPanel);
        }
    }

    private void ClearSpawnedPanels()
    {
        for (int i = 0; i < spawnedPanels.Count; i++)
        {
            if (spawnedPanels[i] != null)
                Destroy(spawnedPanels[i].gameObject);
        }

        spawnedPanels.Clear();
    }
}