using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class boxStationController : MonoBehaviour
{
    [Header("Order Data")]
    [SerializeField] private orderRequirements orderRequirements;
    [SerializeField] private playerUpgrades playerUpgrades;

    [Header("Station Panels")]
    [SerializeField] private GameObject boxStationPanel;
    [SerializeField] private GameObject protectionStationPanel;

    [Header("Box Options - Smallest to Largest")]
    [SerializeField] private Button[] boxOptionButtons;

    [Header("Work Area")]
    [SerializeField] private Image placedBox;
    [SerializeField] private Button nextStationButton;

    [Header("Result Popup")]
    [SerializeField] private GameObject boxResultPopup;
    [SerializeField] private TMP_Text resultText;

    [Header("Station Results")]
    public bool boxStationCorrect;

    private string selectedBoxSize;
    private bool dragInProgress;
    private bool stationCompleted;

    private void Awake()
    {
        nextStationButton.onClick.AddListener(goToNextStation);

        resetStation();
    }

    private void OnEnable()
    {
        refreshAvailableBoxes();
    }

    public void refreshAvailableBoxes()
    {
        int availableOptions = Mathf.Clamp(
            playerUpgrades.boxStationLevel, 1, 4);

        for (int i = 0; i < boxOptionButtons.Length; i++)
        {
            boxOptionButtons[i].interactable =
            i < availableOptions;
        }
    }

    public bool beginBoxDrag()
    {
        // Prevent simultaneous drags and completed station input.
        if (dragInProgress || stationCompleted)
        {
            return false;
        }

        dragInProgress = true;
        selectedBoxSize = null;

        nextStationButton.gameObject.SetActive(false);

        return true;
    }

    public void placeBox(string boxSize)
    {
        dragInProgress = false;
        selectedBoxSize = boxSize;

        nextStationButton.gameObject.SetActive(true);
    }

    public void cancelBoxPlacement()
    {
        dragInProgress = false;
        selectedBoxSize = null;

        nextStationButton.gameObject.SetActive(false);
    }

    public void resetStation()
    {
        selectedBoxSize = null;
        dragInProgress = false;
        stationCompleted = false;
        boxStationCorrect = false;

        placedBox.gameObject.SetActive(false);
        boxResultPopup.SetActive(false);
        nextStationButton.gameObject.SetActive(false);

        protectionStationPanel.SetActive(false);
        boxStationPanel.SetActive(true);

        refreshAvailableBoxes();
    }

    public void goToNextStation()
    {
        if (string.IsNullOrEmpty(selectedBoxSize)
            || dragInProgress
            || stationCompleted)
        {
            return;
        }

        switch (selectedBoxSize)
        {
            case "small":
                boxStationCorrect =
                orderRequirements.box.smallBox;
                break;

            case "medium":
                boxStationCorrect =
                orderRequirements.box.mediumBox;
                break;

            case "large":
                boxStationCorrect =
                orderRequirements.box.largeBox;
                break;

            case "extraLarge":
                boxStationCorrect =
                orderRequirements.box.extraLargeBox;
                break;

            default:
                boxStationCorrect = false;
                break;
        }

        stationCompleted = true;

        Debug.Log("Box selected: " + selectedBoxSize);
        Debug.Log("Box correct: " + boxStationCorrect);

        // Store feedback for debugging.
        // Full results will be displayed after postage.
        resultText.text = boxStationCorrect
        ? "Correct box"
        : "Incorrect box";

        nextStationButton.gameObject.SetActive(false);
        boxStationPanel.SetActive(false);
        protectionStationPanel.SetActive(true);
    }

    private void OnDestroy()
    {
        if (nextStationButton != null)
        {
            nextStationButton.onClick.RemoveListener(
                goToNextStation);
        }
    }
}
