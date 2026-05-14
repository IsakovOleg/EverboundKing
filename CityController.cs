using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CityController : MonoBehaviour
{
    public static CityController Instance { get; private set; }

    [Serializable]
    private class LocationView
    {
        public Collider2D collider;
        public Image outlineImage;
    }

    private class CityEventData
    {
        public string title;
        public string description;

        public string acceptText;
        public int acceptGold;
        public int acceptFood;
        public int acceptMoral;
        public int acceptMaterial;

        public string rejectText;
        public int rejectGold;
        public int rejectFood;
        public int rejectMoral;
        public int rejectMaterial;

        public CityEventData(
            string title,
            string description,
            string acceptText,
            int acceptGold,
            int acceptFood,
            int acceptMoral,
            int acceptMaterial,
            string rejectText,
            int rejectGold,
            int rejectFood,
            int rejectMoral,
            int rejectMaterial)
        {
            this.title = title;
            this.description = description;

            this.acceptText = acceptText;
            this.acceptGold = acceptGold;
            this.acceptFood = acceptFood;
            this.acceptMoral = acceptMoral;
            this.acceptMaterial = acceptMaterial;

            this.rejectText = rejectText;
            this.rejectGold = rejectGold;
            this.rejectFood = rejectFood;
            this.rejectMoral = rejectMoral;
            this.rejectMaterial = rejectMaterial;
        }
    }

    [Header("Windows")]
    [SerializeField] private TavernManager tavern;
    [SerializeField] private MageTowerManager mageTower;
    [SerializeField] private ChurchManager church;
    [SerializeField] private BarracksManager barracks;

    [Header("Top Bar")]
    [SerializeField] private Text goldText;
    [SerializeField] private Text foodText;
    [SerializeField] private Text moralText;
    [SerializeField] private Text materialText;

    [Header("Scene Loading")]
    [SerializeField] private LevelLoader levelLoader;
    [SerializeField] private string newGameSceneName = "GameScene";
    [SerializeField] private string menuSceneName = "Menu";
    [SerializeField] private int returnToMenuMonth = 3;

    [Header("Camera")]
    [SerializeField] private Camera mainCamera;

    [Header("Outline Alpha")]
    [SerializeField] private float hiddenAlpha = 0f;
    [SerializeField] private float visibleAlpha = 1f;

    [Header("Hints")]
    [SerializeField] private GameObject noArmyHintPanel;
    [SerializeField] private GameObject emptyLocationHintPanel;
    [SerializeField] private float hintShowTime = 2.5f;

    [Header("City Event UI")]
    [SerializeField] private GameObject eventPanel;
    [SerializeField] private TextMeshProUGUI eventTitleText;
    [SerializeField] private TextMeshProUGUI eventDescriptionText;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;
    [SerializeField] private TextMeshProUGUI acceptButtonText;
    [SerializeField] private TextMeshProUGUI rejectButtonText;

    [Header("City Locations")]
    [SerializeField] private LocationView guild;
    [SerializeField] private LocationView barracksLocation;
    [SerializeField] private LocationView clock;
    [SerializeField] private LocationView battlefield;
    [SerializeField] private LocationView square;
    [SerializeField] private LocationView mageTowerLocation;
    [SerializeField] private LocationView graveyard;
    [SerializeField] private LocationView forge;
    [SerializeField] private LocationView market;
    [SerializeField] private LocationView mine;
    [SerializeField] private LocationView witchHouse;
    [SerializeField] private LocationView tavernLocation;
    [SerializeField] private LocationView churchLocation;
    [SerializeField] private LocationView castle;

    private bool isCityWindowOpen;
    private bool isEventOpen;
    private bool eventWasShownThisScene;
    private bool skipCityClickThisFrame;

    private Coroutine noArmyHintCoroutine;
    private Coroutine emptyLocationHintCoroutine;

    private Dictionary<int, CityEventData> cityEvents;
    private CityEventData currentEvent;
    private int currentEventId = -1;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        if (mainCamera == null)
            mainCamera = Camera.main;

        CreateCityEvents();
    }

    private void Start()
    {
        RefreshResourceBar();
        HideAllOutlines();
        HideAllHints();

        if (eventPanel != null)
            eventPanel.SetActive(false);

        SetupEventButtons();

        if (TryReturnToMenuAfterCycles())
            return;

        TryOpenEventOnSceneStart();
    }

    private void Update()
    {
        CheckRightMouseCloseWindow();
        CheckCityLocationHoverAndClick();
    }

    private bool TryReturnToMenuAfterCycles()
    {
        if (GameSession.Instance == null)
            return false;

        if (GameSession.Instance.month < returnToMenuMonth)
            return false;

        CloseAllWindows();
        HideAllHints();
        HideAllOutlines();

        if (eventPanel != null)
            eventPanel.SetActive(false);

        if (levelLoader != null)
            levelLoader.LoadLevel(menuSceneName);

        return true;
    }

    private void CreateCityEvents()
    {
        cityEvents = new Dictionary<int, CityEventData>();

        cityEvents.Add(0, new CityEventData(
            "Беженцы у ворот",
            "К воротам крепости пришла группа измученных беженцев. Среди них есть дети, старики и несколько раненых солдат. Они просят укрытия.",
            "Принять",
            -20, -15, 14, 0,
            "Отклонить",
            5, 0, -12, 0
        ));

        cityEvents.Add(1, new CityEventData(
            "Праздник на площади",
            "Жители предлагают устроить праздник, чтобы поднять настроение города и отвлечь людей от тревожных слухов.",
            "Провести праздник",
            -25, -10, 18, 0,
            "Отказаться",
            0, 5, -7, 0
        ));

        cityEvents.Add(2, new CityEventData(
            "Бунт в городе",
            "На площади начался бунт. Люди требуют еды и защиты. Стража ждёт вашего приказа.",
            "Успокоить людей",
            -10, -20, 12, 0,
            "Разогнать",
            0, 0, -20, 5
        ));

        cityEvents.Add(3, new CityEventData(
            "Просьба кузнеца",
            "Кузнец просит выделить материалы для ремонта оружия городской стражи. Он уверяет, что это повысит безопасность города.",
            "Выдать материалы",
            0, 0, 8, -20,
            "Отказать",
            0, 0, -8, 5
        ));

        cityEvents.Add(4, new CityEventData(
            "Странник у башни магов",
            "К башне магов пришёл странник в рваной мантии. Он обещает провести защитный ритуал для города, но просит плату.",
            "Заплатить",
            -30, 0, 10, 10,
            "Прогнать",
            0, 0, -6, 0
        ));
    }

    private void SetupEventButtons()
    {
        if (acceptButton != null)
        {
            acceptButton.onClick.RemoveAllListeners();
            acceptButton.onClick.AddListener(AcceptCurrentEvent);
        }

        if (rejectButton != null)
        {
            rejectButton.onClick.RemoveAllListeners();
            rejectButton.onClick.AddListener(RejectCurrentEvent);
        }
    }

    private void TryOpenEventOnSceneStart()
    {
        if (eventWasShownThisScene)
            return;

        if (GameSession.Instance == null)
            return;

        if (GameSession.Instance.month < 2)
            return;

        OpenRandomCityEvent();
    }

    private void OpenRandomCityEvent()
    {
        if (GameSession.Instance == null)
            return;

        if (cityEvents == null || cityEvents.Count == 0)
            return;

        if (GameSession.Instance.usedCityEventIds == null)
            GameSession.Instance.usedCityEventIds = new List<int>();

        List<int> availableEventIds = new List<int>();

        foreach (int eventId in cityEvents.Keys)
        {
            if (!GameSession.Instance.usedCityEventIds.Contains(eventId))
                availableEventIds.Add(eventId);
        }

        if (availableEventIds.Count == 0)
            return;

        CloseAllWindows();
        HideAllHints();
        HideAllOutlines();

        int randomIndex = UnityEngine.Random.Range(0, availableEventIds.Count);

        currentEventId = availableEventIds[randomIndex];
        currentEvent = cityEvents[currentEventId];

        if (eventTitleText != null)
            eventTitleText.text = currentEvent.title;

        if (eventDescriptionText != null)
            eventDescriptionText.text = currentEvent.description;

        if (acceptButtonText != null)
            acceptButtonText.text = currentEvent.acceptText;

        if (rejectButtonText != null)
            rejectButtonText.text = currentEvent.rejectText;

        if (eventPanel != null)
            eventPanel.SetActive(true);

        isEventOpen = true;
        isCityWindowOpen = false;
        eventWasShownThisScene = true;
    }

    private void AcceptCurrentEvent()
    {
        if (currentEvent == null)
            return;

        ApplyEventResult(
            currentEvent.acceptGold,
            currentEvent.acceptFood,
            currentEvent.acceptMoral,
            currentEvent.acceptMaterial
        );

        CloseCurrentEvent();
    }

    private void RejectCurrentEvent()
    {
        if (currentEvent == null)
            return;

        ApplyEventResult(
            currentEvent.rejectGold,
            currentEvent.rejectFood,
            currentEvent.rejectMoral,
            currentEvent.rejectMaterial
        );

        CloseCurrentEvent();
    }

    private void ApplyEventResult(
        int goldChange,
        int foodChange,
        int moralChange,
        int materialChange)
    {
        if (GameSession.Instance == null)
            return;

        GameSession.Instance.gold += goldChange;
        GameSession.Instance.food += foodChange;
        GameSession.Instance.moral += moralChange;
        GameSession.Instance.material += materialChange;

        if (GameSession.Instance.gold < 0)
            GameSession.Instance.gold = 0;

        if (GameSession.Instance.food < 0)
            GameSession.Instance.food = 0;

        if (GameSession.Instance.moral < 0)
            GameSession.Instance.moral = 0;

        if (GameSession.Instance.material < 0)
            GameSession.Instance.material = 0;

        RefreshResourceBar();
    }

    private void CloseCurrentEvent()
    {
        if (GameSession.Instance != null)
        {
            if (GameSession.Instance.usedCityEventIds == null)
                GameSession.Instance.usedCityEventIds = new List<int>();

            if (currentEventId >= 0 &&
                !GameSession.Instance.usedCityEventIds.Contains(currentEventId))
            {
                GameSession.Instance.usedCityEventIds.Add(currentEventId);
            }
        }

        if (eventPanel != null)
            eventPanel.SetActive(false);

        isEventOpen = false;
        isCityWindowOpen = false;

        currentEvent = null;
        currentEventId = -1;

        HideAllOutlines();
        HideAllHints();

        skipCityClickThisFrame = true;
    }

    private void CheckRightMouseCloseWindow()
    {
        if (Mouse.current == null)
            return;

        if (isEventOpen)
            return;

        if (HasOpenedCityWindow() && Mouse.current.rightButton.wasPressedThisFrame)
        {
            CloseAllWindows();
            HideAllOutlines();
            HideAllHints();
        }
    }

    private void CheckCityLocationHoverAndClick()
    {
        if (skipCityClickThisFrame)
        {
            skipCityClickThisFrame = false;
            HideAllOutlines();
            return;
        }

        if (Mouse.current == null)
            return;

        if (mainCamera == null)
            return;

        if (isEventOpen)
        {
            HideAllOutlines();
            HideAllHints();
            return;
        }

        if (HasOpenedCityWindow())
        {
            HideAllOutlines();
            return;
        }

        Vector2 mouseWorldPosition = GetMouseWorldPosition();
        bool clicked = Mouse.current.leftButton.wasPressedThisFrame;

        CheckLocation(guild, "Guild", mouseWorldPosition, clicked, Guild);
        CheckLocation(barracksLocation, "Barracks", mouseWorldPosition, clicked, BarracksLocation);
        CheckLocation(clock, "Clock", mouseWorldPosition, clicked, Clock);
        CheckLocation(battlefield, "Battlefield", mouseWorldPosition, clicked, Battlefield);
        CheckLocation(square, "Square", mouseWorldPosition, clicked, Square);
        CheckLocation(mageTowerLocation, "MageTower", mouseWorldPosition, clicked, MageTowerLocation);
        CheckLocation(graveyard, "Graveyard", mouseWorldPosition, clicked, Graveyard);
        CheckLocation(forge, "Forge", mouseWorldPosition, clicked, Forge);
        CheckLocation(market, "Market", mouseWorldPosition, clicked, Market);
        CheckLocation(mine, "Mine", mouseWorldPosition, clicked, Mine);
        CheckLocation(witchHouse, "WitchHouse", mouseWorldPosition, clicked, WitchHouse);
        CheckLocation(tavernLocation, "Tavern", mouseWorldPosition, clicked, TavernLocation);
        CheckLocation(churchLocation, "Church", mouseWorldPosition, clicked, ChurchLocation);
        CheckLocation(castle, "Castle", mouseWorldPosition, clicked, Castle);
    }

    private bool HasOpenedCityWindow()
    {
        if (tavern != null && tavern.IsOpened)
            return true;

        if (mageTower != null && mageTower.IsOpened)
            return true;

        if (church != null && church.IsOpened)
            return true;

        if (barracks != null && barracks.IsOpened)
            return true;

        return false;
    }

    private Vector2 GetMouseWorldPosition()
    {
        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();

        Ray ray = mainCamera.ScreenPointToRay(mouseScreenPosition);
        Plane plane = new Plane(Vector3.forward, Vector3.zero);

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 worldPosition = ray.GetPoint(distance);
            return worldPosition;
        }

        return Vector2.zero;
    }

    private void CheckLocation(
        LocationView location,
        string locationName,
        Vector2 mouseWorldPosition,
        bool clicked,
        Action clickAction)
    {
        if (location == null || location.collider == null)
            return;

        bool mouseInside = location.collider.OverlapPoint(mouseWorldPosition);

        if (location.outlineImage != null)
            SetImageAlpha(location.outlineImage, mouseInside ? visibleAlpha : hiddenAlpha);

        if (mouseInside && clicked)
            clickAction?.Invoke();
    }

    private void SetImageAlpha(Image image, float alpha)
    {
        if (image == null)
            return;

        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private void HideAllOutlines()
    {
        HideOutline(guild);
        HideOutline(barracksLocation);
        HideOutline(clock);
        HideOutline(battlefield);
        HideOutline(square);
        HideOutline(mageTowerLocation);
        HideOutline(graveyard);
        HideOutline(forge);
        HideOutline(market);
        HideOutline(mine);
        HideOutline(witchHouse);
        HideOutline(tavernLocation);
        HideOutline(churchLocation);
        HideOutline(castle);
    }

    private void HideOutline(LocationView location)
    {
        if (location == null || location.outlineImage == null)
            return;

        SetImageAlpha(location.outlineImage, hiddenAlpha);
    }

    private void HideAllHints()
    {
        if (noArmyHintCoroutine != null)
        {
            StopCoroutine(noArmyHintCoroutine);
            noArmyHintCoroutine = null;
        }

        if (emptyLocationHintCoroutine != null)
        {
            StopCoroutine(emptyLocationHintCoroutine);
            emptyLocationHintCoroutine = null;
        }

        if (noArmyHintPanel != null)
            noArmyHintPanel.SetActive(false);

        if (emptyLocationHintPanel != null)
            emptyLocationHintPanel.SetActive(false);
    }

    private void ShowNoArmyHint()
    {
        if (noArmyHintPanel == null)
            return;

        if (noArmyHintCoroutine != null)
            StopCoroutine(noArmyHintCoroutine);

        if (emptyLocationHintCoroutine != null)
        {
            StopCoroutine(emptyLocationHintCoroutine);
            emptyLocationHintCoroutine = null;
        }

        if (emptyLocationHintPanel != null)
            emptyLocationHintPanel.SetActive(false);

        noArmyHintCoroutine = StartCoroutine(ShowHintForSeconds(noArmyHintPanel));
    }

    private void ShowEmptyLocationHint()
    {
        if (emptyLocationHintPanel == null)
            return;

        if (emptyLocationHintCoroutine != null)
            StopCoroutine(emptyLocationHintCoroutine);

        if (noArmyHintCoroutine != null)
        {
            StopCoroutine(noArmyHintCoroutine);
            noArmyHintCoroutine = null;
        }

        if (noArmyHintPanel != null)
            noArmyHintPanel.SetActive(false);

        emptyLocationHintCoroutine = StartCoroutine(ShowHintForSeconds(emptyLocationHintPanel));
    }

    private IEnumerator ShowHintForSeconds(GameObject hintPanel)
    {
        hintPanel.SetActive(true);

        yield return new WaitForSeconds(hintShowTime);

        hintPanel.SetActive(false);
    }

    private void CloseAllWindows()
    {
        if (tavern != null)
            tavern.CloseWindow();

        if (mageTower != null)
            mageTower.CloseWindow();

        if (church != null)
            church.CloseWindow();

        if (barracks != null)
            barracks.CloseWindow();

        isCityWindowOpen = false;
    }

    public void RefreshResourceBar()
    {
        if (GameSession.Instance == null)
            return;

        if (goldText != null)
            goldText.text = GameSession.Instance.gold.ToString();

        if (foodText != null)
            foodText.text = GameSession.Instance.food.ToString();

        if (moralText != null)
            moralText.text = GameSession.Instance.moral.ToString();

        if (materialText != null)
            materialText.text = GameSession.Instance.material.ToString();
    }

    public void OnTavernButton()
    {
        CloseAllWindows();
        HideAllHints();

        if (tavern != null)
        {
            tavern.OpenWindow();
            isCityWindowOpen = tavern.IsOpened;

            if (tavern.IsOpened)
                HideAllOutlines();
        }
    }

    public void OnMageTowerButton()
    {
        CloseAllWindows();
        HideAllHints();

        if (mageTower != null)
        {
            mageTower.OpenWindow();
            isCityWindowOpen = mageTower.IsOpened;

            if (mageTower.IsOpened)
                HideAllOutlines();
        }
    }

    public void OnChurchButton()
    {
        CloseAllWindows();
        HideAllHints();

        if (church != null)
        {
            church.OpenWindow();
            isCityWindowOpen = church.IsOpened;

            if (church.IsOpened)
                HideAllOutlines();
        }
    }

    public void OnBarracksButton()
    {
        CloseAllWindows();
        HideAllHints();

        if (barracks != null)
        {
            barracks.OpenWindow();
            isCityWindowOpen = barracks.IsOpened;

            if (barracks.IsOpened)
                HideAllOutlines();
        }
    }

    public void OnBattleButton()
    {
        HideAllHints();

        if (GameSession.Instance == null)
            return;

        if (GameSession.Instance.HiredCharacterList == null ||
            GameSession.Instance.HiredCharacterList.Count <= 0)
        {
            ShowNoArmyHint();
            return;
        }

        if (levelLoader != null)
            levelLoader.LoadLevel(newGameSceneName);
    }

    public void OnCloseTavern()
    {
        if (tavern != null)
            tavern.CloseWindow();

        isCityWindowOpen = false;
        HideAllOutlines();
        HideAllHints();
    }

    public void OnCloseMageTower()
    {
        if (mageTower != null)
            mageTower.CloseWindow();

        isCityWindowOpen = false;
        HideAllOutlines();
        HideAllHints();
    }

    public void OnCloseChurch()
    {
        if (church != null)
            church.CloseWindow();

        isCityWindowOpen = false;
        HideAllOutlines();
        HideAllHints();
    }

    public void OnCloseBarracks()
    {
        if (barracks != null)
            barracks.CloseWindow();

        isCityWindowOpen = false;
        HideAllOutlines();
        HideAllHints();
    }

    private void Guild()
    {
        ShowEmptyLocationHint();
    }

    private void BarracksLocation()
    {
        OnBarracksButton();
    }

    private void Clock()
    {
        ShowEmptyLocationHint();
    }

    private void Battlefield()
    {
        OnBattleButton();
    }

    private void Square()
    {
        ShowEmptyLocationHint();
    }

    private void MageTowerLocation()
    {
        ShowEmptyLocationHint();
    }

    private void Graveyard()
    {
        ShowEmptyLocationHint();
    }

    private void Forge()
    {
        ShowEmptyLocationHint();
    }

    private void Market()
    {
        ShowEmptyLocationHint();
    }

    private void Mine()
    {
        ShowEmptyLocationHint();
    }

    private void WitchHouse()
    {
        ShowEmptyLocationHint();
    }

    private void TavernLocation()
    {
        OnTavernButton();
    }

    private void ChurchLocation()
    {
        OnChurchButton();
    }

    private void Castle()
    {
        ShowEmptyLocationHint();
    }
}