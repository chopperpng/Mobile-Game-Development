using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class postageStationController : MonoBehaviour
{
    [Header("Order Data")]
    [SerializeField] private orderRequirements orderRequirements;
    [SerializeField] private playerUpgrades playerUpgrades;

    [Header("Previous Station")]
    [SerializeField] private tapeStationController tapeController;

    [Header("Game Flow")]
    [SerializeField]
    private gameplayController gameController;

    [Header("Station Panels")]
    [SerializeField] private GameObject parcelResultPanel;

    [Header("Postage Options")]
    [SerializeField] private Button standardPostageButton;
    [SerializeField] private Button expressPostageButton;
    [SerializeField] private Button fragileLabelButton;
    [SerializeField] private Button thisWayUpLabelButton;

    [Header("Parcel Preview")]
    [SerializeField] private RectTransform postageBoxPreview;
    [SerializeField] private RectTransform tapeLayer;

    [SerializeField] private Image postageStamp;
    [SerializeField] private TMP_Text stampText;

    [SerializeField] private GameObject fragileLabel;
    [SerializeField] private GameObject thisWayUpLabel;

    [Header("Station UI")]
    [SerializeField] private TMP_Text selectionText;
    [SerializeField] private Button submitParcelButton;

    [Header("Station Results")]
    public bool postageTypeCorrect;
    public bool labelsCorrect;
    public bool postageStationCorrect;

    // -1 means no postage has been selected.
    // 0 means Standard.
    // 1 means Express.
    private int selectedPostage = -1;

    private bool fragileSelected;
    private bool thisWayUpSelected;

    private bool stationCompleted;

    private const int stripCapacity = 6;

    private Image[] carriedTape =
    new Image[stripCapacity];

    private void Awake()
    {
        createTapeVisuals();
    }

    private void OnEnable()
    {
        resetStation();
        updateParcelPreview();
    }

    private int getStationLevel()
    {
        return Mathf.Clamp(
            playerUpgrades.postageStationLevel,
            1, 4);
    }

    public void refreshAvailableOptions()
    {
        int level = getStationLevel();

        standardPostageButton.interactable = true;

        expressPostageButton.interactable =
        level >= 2;

        fragileLabelButton.interactable =
        level >= 3;

        thisWayUpLabelButton.interactable =
        level >= 4;
    }

    private void createTapeVisuals()
    {
        // Create six reusable tape Images once.
        // Their geometry is copied from the tape station.

        for (int i = 0; i < stripCapacity; i++)
        {
            GameObject strip = new GameObject(
                "carriedTapeStrip" + (i + 1),
                                              typeof(RectTransform),
                                              typeof(CanvasRenderer),
                                              typeof(Image));

            strip.layer = tapeLayer.gameObject.layer;

            strip.transform.SetParent(
                tapeLayer, false);

            RectTransform stripRect =
            strip.GetComponent<RectTransform>();

            stripRect.anchorMin =
            new Vector2(0.5f, 0.5f);

            stripRect.anchorMax =
            new Vector2(0.5f, 0.5f);

            stripRect.pivot =
            new Vector2(0.5f, 0.5f);

            stripRect.anchoredPosition = Vector2.zero;
            stripRect.sizeDelta = Vector2.zero;
            stripRect.localRotation = Quaternion.identity;
            stripRect.localScale = Vector3.one;

            Image stripImage =
            strip.GetComponent<Image>();

            stripImage.raycastTarget = false;
            stripImage.maskable = true;

            carriedTape[i] = stripImage;

            strip.SetActive(false);
        }
    }

    private void updateParcelPreview()
    {
        // Match the dimensions of the previous box.

        postageBoxPreview.sizeDelta =
        tapeController.getPreviewSize();

        // Copy every applied tape strip exactly.
        // Unused strips are automatically hidden.

        for (int i = 0; i < stripCapacity; i++)
        {
            tapeController.copyAppliedTapeStrip(
                i, carriedTape[i]);
        }
    }

    public void selectPostage(int postageIndex)
    {
        if (!isActiveAndEnabled ||
            stationCompleted)
        {
            return;
        }

        if (postageIndex < 0 ||
            postageIndex > 1)
        {
            return;
        }

        // Express requires station level 2.

        if (postageIndex == 1 &&
            getStationLevel() < 2)
        {
            return;
        }

        selectedPostage = postageIndex;

        refreshUI();
    }

    public void toggleFragileLabel()
    {
        if (!isActiveAndEnabled ||
            stationCompleted ||
            getStationLevel() < 3)
        {
            return;
        }

        fragileSelected = !fragileSelected;

        refreshUI();
    }

    public void toggleThisWayUpLabel()
    {
        if (!isActiveAndEnabled ||
            stationCompleted ||
            getStationLevel() < 4)
        {
            return;
        }

        thisWayUpSelected = !thisWayUpSelected;

        refreshUI();
    }

    private void refreshUI()
    {
        postageStamp.gameObject.SetActive(
            selectedPostage >= 0);

        string postageName = "Not selected";

        if (selectedPostage == 0)
        {
            postageName = "Standard";

            stampText.text = "STANDARD";

            postageStamp.color =
            new Color32(245, 235, 213, 255);
        }
        else if (selectedPostage == 1)
        {
            postageName = "Express";

            stampText.text = "EXPRESS";

            postageStamp.color =
            new Color32(181, 214, 230, 255);
        }

        fragileLabel.SetActive(fragileSelected);

        thisWayUpLabel.SetActive(thisWayUpSelected);

        string labels = "";

        if (fragileSelected)
        {
            labels = "Fragile";
        }

        if (thisWayUpSelected)
        {
            if (labels != "")
            {
                labels += ", ";
            }

            labels += "This Way Up";
        }

        if (labels == "")
        {
            labels = "None";
        }

        selectionText.text =
        "Postage: " + postageName +
        "\nLabels: " + labels;

        submitParcelButton.interactable =
        selectedPostage >= 0 &&
        !stationCompleted;
    }

    public void resetStation()
    {
        selectedPostage = -1;

        fragileSelected = false;
        thisWayUpSelected = false;

        postageTypeCorrect = false;
        labelsCorrect = false;
        postageStationCorrect = false;

        stationCompleted = false;

        refreshAvailableOptions();
        refreshUI();
    }

    public void submitParcel()
    {
        if (!isActiveAndEnabled ||
            stationCompleted ||
            selectedPostage < 0)
        {
            return;
        }

        // Check the chosen postage type.

        postageTypeCorrect =
        (selectedPostage == 0 &&
        orderRequirements.postage.standardPostage)
        ||
        (selectedPostage == 1 &&
        orderRequirements.postage.expressPostage);

        // Both labels must exactly match the order.
        // Extra unwanted labels also count as mistakes.

        bool fragileCorrect =
        fragileSelected ==
        orderRequirements.postage.fragileLabel;

        bool thisWayUpCorrect =
        thisWayUpSelected ==
        orderRequirements.postage.thisWayUpLabel;

        labelsCorrect =
        fragileCorrect && thisWayUpCorrect;

        postageStationCorrect =
        postageTypeCorrect && labelsCorrect;

        stationCompleted = true;

        submitParcelButton.interactable = false;

        Debug.Log(
            "Postage selected: " +
            (selectedPostage == 0
            ? "Standard"
            : "Express"));

        Debug.Log(
            "Postage type correct: " +
            postageTypeCorrect);

        Debug.Log(
            "Fragile label correct: " +
            fragileCorrect);

        Debug.Log(
            "This Way Up label correct: " +
            thisWayUpCorrect);

        Debug.Log(
            "Labels correct: " +
            labelsCorrect);

        Debug.Log(
            "Postage station correct: " +
            postageStationCorrect);

        // Temporary transition to the results screen.
        // Full parcel grading will be implemented next.

        gameController.completeParcel();
    }
}
