using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class RecruitmentManagerBase : MonoBehaviour
{
    [Serializable]
    public class ClassPrefab
    {
        public CharacterClass characterClass;
        public HiredCharacterPanel prefab;
    }

    [Serializable]
    public class ClassHirePrice
    {
        public CharacterClass characterClass;
        public int price;
    }

    [Header("UI")]
    [SerializeField] private GameObject windowRoot;
    [SerializeField] private Transform panelParent;

    [Header("Prefabs")]
    [SerializeField] private List<ClassPrefab> classPrefabs = new();

    [Header("Hire Prices")]
    [SerializeField] private List<ClassHirePrice> classHirePrices = new();

    private readonly Dictionary<CharacterClass, List<HiredCharacterPanel>> spawnedByClass = new();
    private readonly HashSet<CharacterClass> generatedClasses = new();

    private bool isOpened;
    private bool isInitialized;

    public bool IsOpened => isOpened;

    protected abstract CharacterClass[] AvailableClasses { get; }
    protected abstract int GetSpawnCountForClass(CharacterClass characterClass);

    protected virtual void Awake()
    {
        InitializeIfNeeded();
    }

    protected virtual void Start()
    {
        InitializeIfNeeded();
    }

    private void InitializeIfNeeded()
    {
        if (isInitialized)
            return;

        isInitialized = true;

        PrepareClassLists();
        ClearOldPanelsFromParent();

        if (windowRoot != null)
            windowRoot.SetActive(false);

        isOpened = false;

        Debug.Log(name + " | Recruitment initialized");
    }

    public void OpenWindow()
    {
        InitializeIfNeeded();

        Debug.Log(name + " | OPEN WINDOW START");

        if (windowRoot == null)
        {
            Debug.LogError(name + " | windowRoot IS NULL");
            isOpened = false;
            return;
        }

        windowRoot.SetActive(true);
        windowRoot.transform.SetAsLastSibling();

        isOpened = true;

        Debug.Log(name + " | windowRoot activeSelf: " + windowRoot.activeSelf);
        Debug.Log(name + " | windowRoot activeInHierarchy: " + windowRoot.activeInHierarchy);

        if (panelParent == null)
        {
            Debug.LogError(name + " | panelParent IS NULL");
            return;
        }

        ShowAllAvailableClasses();

        Debug.Log(name + " | OPEN WINDOW END");
    }

    public void CloseWindow()
    {
        InitializeIfNeeded();

        if (windowRoot != null)
            windowRoot.SetActive(false);

        isOpened = false;
    }

    public void ToggleWindow()
    {
        if (isOpened)
            CloseWindow();
        else
            OpenWindow();
    }

    private void PrepareClassLists()
    {
        spawnedByClass.Clear();

        for (int i = 0; i < AvailableClasses.Length; i++)
        {
            CharacterClass characterClass = AvailableClasses[i];

            if (!spawnedByClass.ContainsKey(characterClass))
                spawnedByClass.Add(characterClass, new List<HiredCharacterPanel>());
        }
    }

    private void ShowAllAvailableClasses()
    {
        HideAllPanelsInParent();

        for (int i = 0; i < AvailableClasses.Length; i++)
        {
            CharacterClass characterClass = AvailableClasses[i];

            if (!spawnedByClass.ContainsKey(characterClass))
                spawnedByClass.Add(characterClass, new List<HiredCharacterPanel>());

            if (!generatedClasses.Contains(characterClass))
            {
                SpawnCharactersForClass(characterClass);
                generatedClasses.Add(characterClass);
            }

            ShowPanelsForClass(characterClass);
        }
    }

    private void ShowPanelsForClass(CharacterClass characterClass)
    {
        if (!spawnedByClass.TryGetValue(characterClass, out List<HiredCharacterPanel> panels))
            return;

        for (int i = panels.Count - 1; i >= 0; i--)
        {
            if (panels[i] == null)
            {
                panels.RemoveAt(i);
                continue;
            }

            panels[i].gameObject.SetActive(true);
        }
    }

    private void HideAllPanelsInParent()
    {
        if (panelParent == null)
            return;

        HiredCharacterPanel[] panels =
            panelParent.GetComponentsInChildren<HiredCharacterPanel>(true);

        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
                panels[i].gameObject.SetActive(false);
        }
    }

    private void ClearOldPanelsFromParent()
    {
        if (panelParent == null)
            return;

        HiredCharacterPanel[] panels =
            panelParent.GetComponentsInChildren<HiredCharacterPanel>(true);

        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
                Destroy(panels[i].gameObject);
        }

        foreach (var pair in spawnedByClass)
            pair.Value.Clear();

        generatedClasses.Clear();
    }

    private void SpawnCharactersForClass(CharacterClass characterClass)
    {
        HiredCharacterPanel prefab = GetPrefabByClass(characterClass);

        if (prefab == null)
        {
            Debug.LogWarning(name + " | prefab is null for class: " + characterClass);
            return;
        }

        if (GlobalCharacterAssembler.Instance == null)
        {
            Debug.LogWarning(name + " | GlobalCharacterAssembler.Instance is null");
            return;
        }

        if (!spawnedByClass.ContainsKey(characterClass))
            spawnedByClass.Add(characterClass, new List<HiredCharacterPanel>());

        int spawnCount = GetSpawnCountForClass(characterClass);
        int price = GetHirePriceByClass(characterClass);

        for (int i = 0; i < spawnCount; i++)
        {
            HiredCharacterPanel panel = Instantiate(prefab, panelParent);

            CharacterGender gender = UnityEngine.Random.Range(0, 2) == 0
                ? CharacterGender.Male
                : CharacterGender.Female;

            GameCharacter character =
                GlobalCharacterAssembler.Instance.CreateRandomCharacter(characterClass, gender);

            panel.Init(this, character, price);

            spawnedByClass[characterClass].Add(panel);
        }
    }

    private HiredCharacterPanel GetPrefabByClass(CharacterClass characterClass)
    {
        for (int i = 0; i < classPrefabs.Count; i++)
        {
            if (classPrefabs[i] == null)
                continue;

            if (classPrefabs[i].characterClass == characterClass)
                return classPrefabs[i].prefab;
        }

        return null;
    }

    private int GetHirePriceByClass(CharacterClass characterClass)
    {
        for (int i = 0; i < classHirePrices.Count; i++)
        {
            if (classHirePrices[i] == null)
                continue;

            if (classHirePrices[i].characterClass == characterClass)
                return classHirePrices[i].price;
        }

        return 0;
    }

    public void RemoveCandidate(HiredCharacterPanel panel, CharacterClass characterClass)
    {
        if (panel == null)
            return;

        if (spawnedByClass.TryGetValue(characterClass, out List<HiredCharacterPanel> list))
            list.Remove(panel);

        Destroy(panel.gameObject);
    }
}