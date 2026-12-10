using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class gameplayController : MonoBehaviour
{
    private enum GameState { WaitingForCustomer, ReadingOrder, Packing, ParcelResult, DayComplete, GameOver }

    [Header("Game Systems")]
    [SerializeField] private orderGenerator generator;
    [SerializeField] private orderScreenController orderScreen;
    [SerializeField] private playerUpgrades upgrades;
    [SerializeField] private itemArrival arrival;
    [SerializeField] private orderRequirements currentOrder;

    [Header("Station Controllers")]
    [SerializeField] private boxStationController boxController;
    [SerializeField] private protectionStationController protectionController;
    [SerializeField] private tapeStationController tapeController;
    [SerializeField] private postageStationController postageController;

    [Header("Main Interface")]
    [SerializeField] private GameObject conveyorArea;
    [SerializeField] private Button itemButton;
    [SerializeField] private GameObject orderPanel;
    [SerializeField] private Button beginPackingButton;
    [SerializeField] private Button orderTicketButton;
    [SerializeField] private CanvasGroup packingInput;
    [SerializeField] private TMP_Text gameplayHUD;

    [Header("Station Panels")]
    [SerializeField] private GameObject packingStationPanel;
    [SerializeField] private GameObject boxStationPanel;
    [SerializeField] private GameObject protectionStationPanel;
    [SerializeField] private GameObject tapeStationPanel;
    [SerializeField] private GameObject postageStationPanel;

    [Header("Parcel Results")]
    [SerializeField] private GameObject parcelResultPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultMessage;
    [SerializeField] private Button continueButton;

    [Header("Day Results")]
    [SerializeField] private GameObject dayEndPanel;
    [SerializeField] private TMP_Text dayEndTitle;
    [SerializeField] private TMP_Text dayEndMessage;
    [SerializeField] private Button dayActionButton;
    [SerializeField] private TMP_Text dayActionText;

    [Header("Upgrade Shop")]
    [SerializeField] private stationUpgradeShop upgradeShop;
    [Header("Mobile Feedback")]
    [SerializeField] private hapticFeedback haptics;

    [Header("Pause and Saving")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private TMP_Text saveStatusText;
    [SerializeField, Min(1f)] private float autosaveInterval = 10f;

    [Header("Game Balance")]
    [SerializeField, Range(1, 12)] private int firstDayCustomers = 3;
    [SerializeField, Min(1f)] private float firstDaySeconds = 120f;
    [SerializeField, Min(1)] private int maximumStrikes = 3;
    [SerializeField, Min(1)] private int rewardPerStation = 3;

    [Header("Current Progress")]
    [SerializeField] private int day = 1;
    [SerializeField] private int money;
    [SerializeField] private int completedCustomers;
    [SerializeField] private int customerQuota;
    [SerializeField] private int strikes;
    [SerializeField] private float timeRemaining;
    [SerializeField] private GameState currentState;
    [SerializeField] private bool isPaused;

    private int lastDisplayedSecond = -1;
    private int lastScoreMask, lastReward;
    private string failureReason = "";
    private string loadNotice = "";
    private float autosaveElapsed;
    private bool initialized, applicationPaused, applicationUnfocused;
    private bool lastSaveSucceeded;
    private boxDragHandler[] boxDragHandlers;

    private void Awake()
    {
        itemButton.onClick.AddListener(openCustomerOrder);
        beginPackingButton.onClick.AddListener(beginPacking);
        orderTicketButton.onClick.AddListener(toggleOrderTicket);
        continueButton.onClick.AddListener(continueAfterParcel);
        dayActionButton.onClick.AddListener(handleDayAction);
        pauseButton.onClick.AddListener(pauseGame);
        resumeButton.onClick.AddListener(resumeGame);
        boxDragHandlers = boxStationPanel.GetComponentsInChildren<boxDragHandler>(true);
    }

    private void Start()
    {
        Time.timeScale = 1f;
        isPaused = false;
        pausePanel.SetActive(false);
        initialized = true;
        Debug.Log("Pack Up save location: " + PackUpSaveSystem.SavePath);

        if (PackUpSaveSystem.TryLoad(out PackUpSaveData data, out loadNotice))
        {
            lastSaveSucceeded = true;
            restoreCheckpoint(data);
            // Give the player time to orient themselves before the timer runs.
            if (isWorking()) pauseGame();
            else if (loadNotice.StartsWith("Recovered")) pauseGame();
        }
        else
        {
            day = 1;
            money = 0;
            setDefaultUpgrades();
            beginDay();
            if (loadNotice.StartsWith("No valid")) pauseGame();
        }
    }

    private void Update()
    {
        if (!initialized || isPaused || !isWorking()) return;
        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
        if (Mathf.CeilToInt(timeRemaining) != lastDisplayedSecond) refreshHUD();
        if (timeRemaining <= 0f)
        {
            showDayEnd(false, "Time expired!");
            return;
        }
        autosaveElapsed += Time.deltaTime;
        if (autosaveElapsed >= autosaveInterval) saveCheckpoint();
    }

    private bool isWorking() => currentState == GameState.WaitingForCustomer ||
    currentState == GameState.ReadingOrder || currentState == GameState.Packing;

    private void beginDay()
    {
        completedCustomers = 0;
        strikes = 0;
        lastScoreMask = lastReward = 0;
        failureReason = "";
        customerQuota = Mathf.Min(firstDayCustomers + day - 1, 12);
        timeRemaining = Mathf.Max(firstDaySeconds * 0.625f,
                                  firstDaySeconds + 12f * (customerQuota - firstDayCustomers) - 3f * (day - 1));
        prepareNextCustomer();
    }

    private void closePackingPanels()
    {
        packingInput.blocksRaycasts = true;
        packingStationPanel.SetActive(false);
        boxStationPanel.SetActive(false);
        protectionStationPanel.SetActive(false);
        tapeStationPanel.SetActive(false);
        postageStationPanel.SetActive(false);
        parcelResultPanel.SetActive(false);
    }

    private void prepareNextCustomer(bool generateNew = true, bool persist = true)
    {
        currentState = GameState.WaitingForCustomer;
        closePackingPanels();
        dayEndPanel.SetActive(false);
        orderPanel.SetActive(false);
        orderTicketButton.gameObject.SetActive(false);
        beginPackingButton.gameObject.SetActive(true);
        if (generateNew) generator.generateOrder();
        orderScreen.DisplayRequirements();
        conveyorArea.SetActive(true);
        arrival.showItem();
        gameplayHUD.gameObject.SetActive(true);
        refreshHUD();
        bringPauseForward();
        if (persist) saveCheckpoint();
    }

    private void openCustomerOrder()
    {
        if (isPaused || currentState != GameState.WaitingForCustomer) return;
        currentState = GameState.ReadingOrder;
        arrival.hideItem();
        beginPackingButton.gameObject.SetActive(true);
        orderPanel.SetActive(true);
    }

    private void beginPacking()
    {
        if (isPaused || currentState != GameState.ReadingOrder) return;
        currentState = GameState.Packing;
        orderPanel.SetActive(false);
        beginPackingButton.gameObject.SetActive(false);
        conveyorArea.SetActive(false);
        closePackingPanels();
        boxController.resetStation();
        packingStationPanel.SetActive(true);
        orderTicketButton.gameObject.SetActive(true);
        bringPauseForward();
    }

    private void toggleOrderTicket()
    {
        if (isPaused || currentState != GameState.Packing) return;
        bool showOrder = !orderPanel.activeSelf;
        if (showOrder) cancelActiveGestures();
        orderPanel.SetActive(showOrder);
        packingInput.blocksRaycasts = !showOrder;
    }

    public void completeParcel()
    {
        if (isPaused || currentState != GameState.Packing || !postageStationPanel.activeInHierarchy) return;
        currentState = GameState.ParcelResult;
        // One bit per station; retain exactly the scored result for a relaunch.
        lastScoreMask = (boxController.boxStationCorrect ? 1 : 0) |
        (protectionController.protectionStationCorrect ? 2 : 0) |
        (tapeController.tapeStationCorrect ? 4 : 0) |
        (postageController.postageStationCorrect ? 8 : 0);
        int correctStations = countCorrectStations();
        lastReward = correctStations * rewardPerStation;
        money += lastReward;
        completedCustomers++;
        if (correctStations != 4) strikes++;
        // Commit the completed parcel before showing the reward screen.
        saveCheckpoint();
        showParcelResult();
        if (correctStations == 4 && haptics != null) haptics.playPerfectParcel();
        Debug.Log("Parcel completed: " + correctStations * 25 + "% | Reward: " + lastReward + " | Total money: " + money);
    }

    private int countCorrectStations()
    {
        int count = 0;
        for (int i = 0; i < 4; i++) if ((lastScoreMask & (1 << i)) != 0) count++;
        return count;
    }

    private void showParcelResult()
    {
        currentState = GameState.ParcelResult;
        int count = countCorrectStations();
        resultTitle.text = count == 4 ? "PERFECT PARCEL!" : "PARCEL COMPLETE!";
        resultMessage.text = "Accuracy: " + count * 25 + "%\n\n" +
        "Box: " + getResultText((lastScoreMask & 1) != 0) + "\n" +
        "Protection: " + getResultText((lastScoreMask & 2) != 0) + "\n" +
        "Tape: " + getResultText((lastScoreMask & 4) != 0) + "\n" +
        "Postage and labels: " + getResultText((lastScoreMask & 8) != 0) + "\n\n" +
        "Reward: +" + lastReward + " coins\nTotal money: " + money + " coins\n" +
        (count == 4 ? "No strikes added" : "1 strike added");
        orderPanel.SetActive(false);
        orderTicketButton.gameObject.SetActive(false);
        packingInput.blocksRaycasts = true;
        arrival.hideItem();
        conveyorArea.SetActive(false);
        closePackingPanels();
        dayEndPanel.SetActive(false);
        gameplayHUD.gameObject.SetActive(false);
        parcelResultPanel.SetActive(true);
        packingStationPanel.SetActive(true);
        bringPauseForward();
    }

    private string getResultText(bool correct) => correct ? "<color=#35683B>Correct</color>" : "<color=#B94C42>Incorrect</color>";

    private void continueAfterParcel()
    {
        if (isPaused || currentState != GameState.ParcelResult) return;
        if (strikes >= maximumStrikes) showDayEnd(false, "Too many incorrect parcels!");
        else if (completedCustomers >= customerQuota) showDayEnd(true, "Customer quota completed!");
        else prepareNextCustomer();
    }

    private void showDayEnd(bool success, string reason, bool persist = true)
    {
        currentState = success ? GameState.DayComplete : GameState.GameOver;
        failureReason = success ? "" : reason;
        closePackingPanels();
        arrival.hideItem();
        conveyorArea.SetActive(false);
        orderPanel.SetActive(false);
        orderTicketButton.gameObject.SetActive(false);
        gameplayHUD.gameObject.SetActive(false);
        dayEndTitle.text = success ? "DAY " + day + " COMPLETE!" : "GAME OVER";
        dayEndMessage.text = reason + "\n\nDay reached: " + day +
        "\nCustomers: " + completedCustomers + " / " + customerQuota +
        "\nTotal money: " + money + " coins\nStrikes: " + strikes + " / " + maximumStrikes;
        dayActionText.text = success ? "NEXT DAY" : "RETRY";
        setDayEndMessageLayout(success);
        upgradeShop.gameObject.SetActive(success);
        if (success) refreshShopSummary();
        dayEndPanel.transform.SetAsLastSibling();
        dayEndPanel.SetActive(true);
        bringPauseForward();
        if (persist) saveCheckpoint();
    }

    private void handleDayAction()
    {
        if (isPaused) return;
        if (currentState == GameState.DayComplete) { day++; beginDay(); }
        else if (currentState == GameState.GameOver) restartRun();
    }

    private void setDefaultUpgrades()
    {
        upgrades.boxStationLevel = upgrades.protectionStationLevel =
        upgrades.tapeStationLevel = upgrades.postageStationLevel = 1;
    }

    private void restartRun()
    {
        day = 1;
        money = 0;
        setDefaultUpgrades();
        beginDay();
    }

    private void refreshHUD()
    {
        int seconds = Mathf.CeilToInt(timeRemaining);
        lastDisplayedSecond = seconds;
        gameplayHUD.text = "Day " + day + " | " + (seconds / 60).ToString("00") + ":" +
        (seconds % 60).ToString("00") + "\n" + completedCustomers + "/" + customerQuota +
        " | " + money + " coins\nStrikes: " + strikes + "/" + maximumStrikes;
    }

    public int getMoney() => money;
    public int getUpgradeLevel(int stationIndex)
    {
        switch (stationIndex)
        {
            case 0: return upgrades.boxStationLevel;
            case 1: return upgrades.protectionStationLevel;
            case 2: return upgrades.tapeStationLevel;
            case 3: return upgrades.postageStationLevel;
            default: return 0;
        }
    }
    public int getUpgradeCost(int stationIndex)
    {
        switch (getUpgradeLevel(stationIndex))
        {
            case 1: return 20;
            case 2: return 45;
            case 3: return 90;
            default: return 0;
        }
    }
    public bool tryPurchaseStationUpgrade(int stationIndex)
    {
        if (isPaused || currentState != GameState.DayComplete) return false;
        int level = getUpgradeLevel(stationIndex), cost = getUpgradeCost(stationIndex);
        if (level < 1 || level >= 4 || cost <= 0 || money < cost) return false;
        money -= cost;
        switch (stationIndex)
        {
            case 0: upgrades.boxStationLevel++; break;
            case 1: upgrades.protectionStationLevel++; break;
            case 2: upgrades.tapeStationLevel++; break;
            case 3: upgrades.postageStationLevel++; break;
        }
        saveCheckpoint();
        refreshShopSummary();
        Debug.Log("Station " + stationIndex + " upgraded to level " + getUpgradeLevel(stationIndex) + " | Cost: " + cost + " | Money remaining: " + money);
        return true;
    }

    private void refreshShopSummary()
    {
        dayEndMessage.text = "Money: " + money + " coins\nCustomers: " + completedCustomers + "/" +
        customerQuota + " | Strikes: " + strikes + "/" + maximumStrikes;
    }
    private void setDayEndMessageLayout(bool success)
    {
        RectTransform rect = dayEndMessage.rectTransform;
        rect.anchorMin = success ? new Vector2(0.08f, 0.66f) : new Vector2(0.10f, 0.25f);
        rect.anchorMax = success ? new Vector2(0.92f, 0.81f) : new Vector2(0.90f, 0.78f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // Checkpoints store logical state rather than serializing the UI hierarchy.
    private void saveCheckpoint()
    {
        if (!initialized) return;
        int stage = currentState == GameState.ParcelResult ? 2 :
        currentState == GameState.DayComplete ? 3 : currentState == GameState.GameOver ? 4 : 1;
        PackUpSaveData data = new PackUpSaveData
        {
            version = 1, stage = stage, day = day, money = money,
            completedCustomers = completedCustomers, customerQuota = customerQuota,
            strikes = strikes, timeRemaining = timeRemaining,
            boxLevel = upgrades.boxStationLevel, protectionLevel = upgrades.protectionStationLevel,
            tapeLevel = upgrades.tapeStationLevel, postageLevel = upgrades.postageStationLevel,
            lastScoreMask = lastScoreMask, lastReward = lastReward, failureReason = failureReason,
            box = currentOrder.box, protection = currentOrder.protection,
            tape = currentOrder.tape, postage = currentOrder.postage
        };
        lastSaveSucceeded = PackUpSaveSystem.TrySave(data);
        autosaveElapsed = 0f;
        refreshSaveStatus();
    }

    private void restoreCheckpoint(PackUpSaveData data)
    {
        day = data.day; money = data.money; completedCustomers = data.completedCustomers;
        customerQuota = data.customerQuota; strikes = data.strikes; timeRemaining = data.timeRemaining;
        upgrades.boxStationLevel = data.boxLevel; upgrades.protectionStationLevel = data.protectionLevel;
        upgrades.tapeStationLevel = data.tapeLevel; upgrades.postageStationLevel = data.postageLevel;
        currentOrder.box = data.box; currentOrder.protection = data.protection;
        currentOrder.tape = data.tape; currentOrder.postage = data.postage;
        lastScoreMask = data.lastScoreMask; lastReward = data.lastReward;
        failureReason = data.failureReason;
        if (data.stage == 2) showParcelResult();
        else if (data.stage == 3) showDayEnd(true, "Customer quota completed!", false);
        else if (data.stage == 4) showDayEnd(false, string.IsNullOrEmpty(failureReason) ? "Run ended." : failureReason, false);
        else prepareNextCustomer(false, false);
    }

    private void cancelActiveGestures()
    {
        foreach (boxDragHandler handler in boxDragHandlers)
            if (handler.isActiveAndEnabled) handler.cancelPendingGesture();
            if (tapeController.isActiveAndEnabled) tapeController.cancelPendingGesture();
    }

    private void bringPauseForward()
    {
        pauseButton.transform.SetAsLastSibling();
        pausePanel.transform.SetAsLastSibling();
    }

    private void refreshSaveStatus()
    {
        saveStatusText.text = (lastSaveSucceeded ? "Progress saved successfully." : "Save failed. Older checkpoint may remain.") +
        (string.IsNullOrEmpty(loadNotice) ? "" : "\n" + loadNotice);
    }

    public void pauseGame()
    {
        if (!initialized || isPaused) return;
        isPaused = true;
        cancelActiveGestures();
        Time.timeScale = 0f;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        bringPauseForward();
        pausePanel.SetActive(true);
        saveCheckpoint();
    }

    public void resumeGame()
    {
        if (!isPaused || applicationPaused || applicationUnfocused) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        isPaused = false;
        loadNotice = "";
    }

    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        if (paused && initialized) pauseGame();
    }
    private void OnApplicationFocus(bool hasFocus)
    {
        #if !UNITY_EDITOR
        applicationUnfocused = !hasFocus;
        if (!hasFocus && initialized) pauseGame();
        #endif
    }
    private void OnApplicationQuit()
    {
        if (initialized) saveCheckpoint();
    }
    private void OnDestroy()
    {
        if (isPaused) Time.timeScale = 1f;
        itemButton.onClick.RemoveListener(openCustomerOrder);
        beginPackingButton.onClick.RemoveListener(beginPacking);
        orderTicketButton.onClick.RemoveListener(toggleOrderTicket);
        continueButton.onClick.RemoveListener(continueAfterParcel);
        dayActionButton.onClick.RemoveListener(handleDayAction);
        pauseButton.onClick.RemoveListener(pauseGame);
        resumeButton.onClick.RemoveListener(resumeGame);
    }
}
