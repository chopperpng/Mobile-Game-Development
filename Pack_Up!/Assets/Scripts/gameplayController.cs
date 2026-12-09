using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class gameplayController : MonoBehaviour
{
    private enum GameState
    {
        WaitingForCustomer,
        ReadingOrder,
        Packing,
        ParcelResult,
        DayComplete,
        GameOver
    }

    [Header("Game Systems")]
    [SerializeField] private orderGenerator generator;
    [SerializeField] private orderScreenController orderScreen;
    [SerializeField] private playerUpgrades upgrades;
    [SerializeField] private itemArrival arrival;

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

    [Header("Game Balance")]
    [SerializeField, Range(1, 12)]
    private int firstDayCustomers = 3;

    [SerializeField, Min(1f)]
    private float firstDaySeconds = 120f;

    [SerializeField, Min(1)]
    private int maximumStrikes = 3;

    [SerializeField, Min(1)]
    private int rewardPerStation = 3;

    [Header("Current Progress")]
    [SerializeField] private int day = 1;
    [SerializeField] private int money;
    [SerializeField] private int completedCustomers;
    [SerializeField] private int customerQuota;
    [SerializeField] private int strikes;
    [SerializeField] private float timeRemaining;

    [SerializeField] private GameState currentState;

    private int lastDisplayedSecond = -1;

    private void Awake()
    {
        itemButton.onClick.AddListener(openCustomerOrder);

        beginPackingButton.onClick.AddListener(beginPacking);

        orderTicketButton.onClick.AddListener(toggleOrderTicket);

        continueButton.onClick.AddListener(continueAfterParcel);

        dayActionButton.onClick.AddListener(handleDayAction);
    }

    private void Start()
    {
        day = 1;
        money = 0;

        beginDay();
    }

    private void Update()
    {
        if (!isWorking())
        {
            return;
        }

        timeRemaining = Mathf.Max(
            0f,
            timeRemaining - Time.deltaTime);

        int displayedSecond =
        Mathf.CeilToInt(timeRemaining);

        if (displayedSecond != lastDisplayedSecond)
        {
            refreshHUD();
        }

        if (timeRemaining <= 0f)
        {
            showDayEnd(false, "Time expired!");
        }
    }

    private bool isWorking()
    {
        return currentState == GameState.WaitingForCustomer
        || currentState == GameState.ReadingOrder
        || currentState == GameState.Packing;
    }

    private void beginDay()
    {
        completedCustomers = 0;
        strikes = 0;

        // Add one customer each day, up to a maximum of 12.
        customerQuota = Mathf.Min(
            firstDayCustomers + day - 1, 12);

        // Allow extra time for additional customers,
        // but gradually increase the pressure.
        timeRemaining = Mathf.Max(
            firstDaySeconds * 0.625f,
            firstDaySeconds
            + 12f * (customerQuota - firstDayCustomers)
            - 3f * (day - 1));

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

    private void prepareNextCustomer()
    {
        currentState = GameState.WaitingForCustomer;

        closePackingPanels();

        dayEndPanel.SetActive(false);
        orderPanel.SetActive(false);

        orderTicketButton.gameObject.SetActive(false);

        beginPackingButton.gameObject.SetActive(true);

        // Generate new requirements and refresh their text.
        generator.generateOrder();
        orderScreen.DisplayRequirements();

        conveyorArea.SetActive(true);
        arrival.showItem();

        gameplayHUD.gameObject.SetActive(true);

        refreshHUD();
    }

    private void openCustomerOrder()
    {
        if (currentState != GameState.WaitingForCustomer)
        {
            return;
        }

        currentState = GameState.ReadingOrder;

        arrival.hideItem();

        beginPackingButton.gameObject.SetActive(true);

        orderPanel.SetActive(true);
    }

    private void beginPacking()
    {
        if (currentState != GameState.ReadingOrder)
        {
            return;
        }

        currentState = GameState.Packing;

        orderPanel.SetActive(false);

        beginPackingButton.gameObject.SetActive(false);

        conveyorArea.SetActive(false);

        // Ensure no previous station remains open.
        closePackingPanels();

        // Reset box selection before opening packing.
        boxController.resetStation();

        packingStationPanel.SetActive(true);

        orderTicketButton.gameObject.SetActive(true);
    }

    private void toggleOrderTicket()
    {
        if (currentState != GameState.Packing)
        {
            return;
        }

        bool showOrder = !orderPanel.activeSelf;

        orderPanel.SetActive(showOrder);

        // Prevent interacting with the station behind the ticket.
        packingInput.blocksRaycasts = !showOrder;
    }

    public void completeParcel()
    {
        // Prevent duplicate grading and reward payments.
        if (currentState != GameState.Packing ||
            !postageStationPanel.activeInHierarchy)
        {
            return;
        }

        currentState = GameState.ParcelResult;

        // Read the results stored by each station.
        bool boxCorrect = boxController.boxStationCorrect;

        bool protectionCorrect =
        protectionController.protectionStationCorrect;

        bool tapeCorrect =
        tapeController.tapeStationCorrect;

        bool postageCorrect =
        postageController.postageStationCorrect;

        int correctStations = 0;

        if (boxCorrect) correctStations++;
        if (protectionCorrect) correctStations++;
        if (tapeCorrect) correctStations++;
        if (postageCorrect) correctStations++;

        int accuracy = correctStations * 25;

        int reward =
        correctStations * rewardPerStation;

        money += reward;
        completedCustomers++;

        bool perfectParcel = correctStations == 4;

        if (!perfectParcel)
        {
            strikes++;
        }

        // Show detailed feedback for this parcel.
        resultTitle.text = perfectParcel
        ? "PERFECT PARCEL!"
        : "PARCEL COMPLETE!";

        resultMessage.text =
        "Accuracy: " + accuracy + "%\n\n" +

        "Box: " + getResultText(boxCorrect) + "\n" +

        "Protection: " +
        getResultText(protectionCorrect) + "\n" +

        "Tape: " + getResultText(tapeCorrect) + "\n" +

        "Postage and labels: " +
        getResultText(postageCorrect) + "\n\n" +

        "Reward: +" + reward + " coins\n" +

        "Total money: " + money + " coins\n" +

        (perfectParcel
        ? "No strikes added"
        : "1 strike added");

        // Close the final station and customer ticket.
        orderPanel.SetActive(false);

        orderTicketButton.gameObject.SetActive(false);

        packingInput.blocksRaycasts = true;

        postageStationPanel.SetActive(false);

        gameplayHUD.gameObject.SetActive(false);

        parcelResultPanel.SetActive(true);

        if (perfectParcel && haptics != null)
        {
            haptics.playPerfectParcel();
        }

        Debug.Log(
            "Parcel completed: " + accuracy +
            "% | Reward: " + reward +
            " | Total money: " + money);
    }

    private string getResultText(bool correct)
    {
        if (correct)
        {
            return "<color=#35683B>Correct</color>";
        }

        return "<color=#B94C42>Incorrect</color>";
    }

    private void continueAfterParcel()
    {
        if (currentState != GameState.ParcelResult)
        {
            return;
        }

        // Failure takes priority over meeting the quota.
        if (strikes >= maximumStrikes)
        {
            showDayEnd(false, "Too many incorrect parcels!");
        }
        else if (completedCustomers >= customerQuota)
        {
            showDayEnd(true, "Customer quota completed!");
        }
        else
        {
            prepareNextCustomer();
        }
    }

    private void showDayEnd(bool success, string reason)
    {
        currentState = success
        ? GameState.DayComplete
        : GameState.GameOver;

        closePackingPanels();

        arrival.hideItem();

        conveyorArea.SetActive(false);
        orderPanel.SetActive(false);

        orderTicketButton.gameObject.SetActive(false);

        gameplayHUD.gameObject.SetActive(false);

        dayEndTitle.text = success
        ? "DAY " + day + " COMPLETE!"
        : "GAME OVER";

        dayEndMessage.text =
        reason + "\n\n" +

        "Day reached: " + day + "\n" +

        "Customers: " + completedCustomers +
        " / " + customerQuota + "\n" +

        "Total money: " + money + " coins\n" +

        "Strikes: " + strikes +
        " / " + maximumStrikes;

        dayActionText.text = success
        ? "NEXT DAY"
        : "RETRY";

        setDayEndMessageLayout(success);

        // Only successful days allow upgrade purchases.
        upgradeShop.gameObject.SetActive(success);

        if (success)
        {
            refreshShopSummary();
        }

        dayEndPanel.SetActive(true);
    }

    private void handleDayAction()
    {
        if (currentState == GameState.DayComplete)
        {
            day++;
            beginDay();
        }
        else if (currentState == GameState.GameOver)
        {
            restartRun();
        }
    }

    private void restartRun()
    {
        day = 1;
        money = 0;

        upgrades.boxStationLevel = 1;
        upgrades.protectionStationLevel = 1;
        upgrades.tapeStationLevel = 1;
        upgrades.postageStationLevel = 1;

        beginDay();
    }

    private void refreshHUD()
    {
        int seconds = Mathf.CeilToInt(timeRemaining);

        lastDisplayedSecond = seconds;

        int minutes = seconds / 60;
        int remainingSeconds = seconds % 60;

        gameplayHUD.text =
        "Day " + day + " | " +
        minutes.ToString("00") + ":" +
        remainingSeconds.ToString("00") + "\n" +

        completedCustomers + "/" +
        customerQuota + " | " +
        money + " coins\n" +

        "Strikes: " + strikes +
        "/" + maximumStrikes;
    }

    private void OnDestroy()
    {
        itemButton.onClick.RemoveListener(openCustomerOrder);

        beginPackingButton.onClick.RemoveListener(beginPacking);

        orderTicketButton.onClick.RemoveListener(toggleOrderTicket);

        continueButton.onClick.RemoveListener(continueAfterParcel);

        dayActionButton.onClick.RemoveListener(handleDayAction);
    }

    public int getMoney()
    {
        return money;
    }

    public int getUpgradeLevel(int stationIndex)
    {
        switch (stationIndex)
        {
            case 0:
                return upgrades.boxStationLevel;

            case 1:
                return upgrades.protectionStationLevel;

            case 2:
                return upgrades.tapeStationLevel;

            case 3:
                return upgrades.postageStationLevel;

            default:
                return 0;
        }
    }

    public int getUpgradeCost(int stationIndex)
    {
        switch (getUpgradeLevel(stationIndex))
        {
            case 1:
                return 20;

            case 2:
                return 45;

            case 3:
                return 90;

            default:
                return 0;
        }
    }

    public bool tryPurchaseStationUpgrade(
        int stationIndex)
    {
        // Upgrades may only be purchased after
        // successfully completing a day.

        if (currentState != GameState.DayComplete)
        {
            return false;
        }

        int currentLevel =
        getUpgradeLevel(stationIndex);

        // Reject invalid station indices and max levels.

        if (currentLevel < 1 || currentLevel >= 4)
        {
            return false;
        }

        int cost = getUpgradeCost(stationIndex);

        // Always validate money inside the game controller.
        // A disabled UI button alone is not enough.

        if (cost <= 0 || money < cost)
        {
            return false;
        }

        money -= cost;

        switch (stationIndex)
        {
            case 0:
                upgrades.boxStationLevel++;
                break;

            case 1:
                upgrades.protectionStationLevel++;
                break;

            case 2:
                upgrades.tapeStationLevel++;
                break;

            case 3:
                upgrades.postageStationLevel++;
                break;
        }

        refreshShopSummary();

        Debug.Log(
            "Station " + stationIndex +
            " upgraded to level " +
            getUpgradeLevel(stationIndex) +
            " | Cost: " + cost +
            " | Money remaining: " + money);

        return true;
    }

    private void refreshShopSummary()
    {
        dayEndMessage.text =
        "Money: " + money + " coins\n" +

        "Customers: " + completedCustomers +
        "/" + customerQuota +

        " | Strikes: " + strikes +
        "/" + maximumStrikes;
    }

    private void setDayEndMessageLayout(bool success)
    {
        RectTransform messageRect =
        dayEndMessage.rectTransform;

        if (success)
        {
            messageRect.anchorMin =
            new Vector2(0.08f, 0.66f);

            messageRect.anchorMax =
            new Vector2(0.92f, 0.81f);
        }
        else
        {
            // Use the centre of the screen when
            // the upgrade shop is not visible.

            messageRect.anchorMin =
            new Vector2(0.10f, 0.25f);

            messageRect.anchorMax =
            new Vector2(0.90f, 0.78f);
        }

        messageRect.offsetMin = Vector2.zero;
        messageRect.offsetMax = Vector2.zero;
    }
}
