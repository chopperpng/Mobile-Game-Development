using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class protectionStationController : MonoBehaviour
{
    [Header("Order Data")]
    [SerializeField] private orderRequirements orderRequirements;
    [SerializeField] private playerUpgrades playerUpgrades;

    [Header("Station Panels")]
    [SerializeField] private GameObject tapeStationPanel;

    [Header("Protection Options")]
    [SerializeField] private Button[] protectionOptionButtons;

    [Header("Parcel Preview")]
    [SerializeField] private Image placedBox;
    [SerializeField] private Image boxPreview;
    [SerializeField] private Image protectionFill;

    [Header("Station UI")]
    [SerializeField] private TMP_Text selectionText;
    [SerializeField] private Button nextStationButton;

    [Header("Station Results")]
    public bool protectionStationCorrect;

    // -1 means no choice has been made yet.
    private int selectedProtection = -1;
    private bool stationCompleted;

    private readonly string[] protectionNames =
    {
        "No Protection",
        "Packing Peanuts",
        "Bubble Wrap",
        "Foam Protection"
    };

    private void OnEnable()
    {
        resetStation();
        updateBoxPreview();
    }

    public void refreshAvailableProtection()
    {
        int availableOptions = Mathf.Clamp(
            playerUpgrades.protectionStationLevel, 1, 4);

        for (int i = 0;
             i < protectionOptionButtons.Length;
        i++)
             {
                 protectionOptionButtons[i].interactable =
                 i < availableOptions;
             }
    }

    private void updateBoxPreview()
    {
        // Retain the size selected in the box station.
        boxPreview.rectTransform.sizeDelta =
        placedBox.rectTransform.sizeDelta;
    }

    public void selectProtection(int protectionIndex)
    {
        // Do not accept input after leaving the station.
        if (!isActiveAndEnabled || stationCompleted)
        {
            return;
        }

        int availableOptions = Mathf.Clamp(
            playerUpgrades.protectionStationLevel, 1, 4);

        // Prevent invalid or locked material selections.
        if (protectionIndex < 0 ||
            protectionIndex >= availableOptions ||
            protectionIndex >= protectionNames.Length)
        {
            return;
        }

        selectedProtection = protectionIndex;

        updateProtectionPreview();

        selectionText.text =
        "Applied: " + protectionNames[selectedProtection];

        nextStationButton.interactable = true;
    }

    private void updateProtectionPreview()
    {
        protectionFill.gameObject.SetActive(
            selectedProtection > 0);

        switch (selectedProtection)
        {
            case 1:
                // Packing peanuts.
                protectionFill.color =
                new Color32(245, 235, 213, 255);
                break;

            case 2:
                // Bubble wrap.
                protectionFill.color =
                new Color32(181, 214, 230, 255);
                break;

            case 3:
                // Foam protection.
                protectionFill.color =
                new Color32(215, 217, 220, 255);
                break;
        }
    }

    public void goToNextStation()
    {
        if (!isActiveAndEnabled ||
            selectedProtection < 0 ||
            stationCompleted)
        {
            return;
        }

        switch (selectedProtection)
        {
            case 0:
                protectionStationCorrect =
                orderRequirements.protection.noProtection;
                break;

            case 1:
                protectionStationCorrect =
                orderRequirements.protection.packingPeanuts;
                break;

            case 2:
                protectionStationCorrect =
                orderRequirements.protection.bubbleWrap;
                break;

            case 3:
                protectionStationCorrect =
                orderRequirements.protection.foamProtection;
                break;

            default:
                protectionStationCorrect = false;
                break;
        }

        stationCompleted = true;

        nextStationButton.interactable = false;

        Debug.Log("Protection selected: " +
        protectionNames[selectedProtection]);

        Debug.Log("Protection correct: " +
        protectionStationCorrect);

        gameObject.SetActive(false);
        tapeStationPanel.SetActive(true);
    }

    public void resetStation()
    {
        selectedProtection = -1;
        stationCompleted = false;
        protectionStationCorrect = false;

        protectionFill.gameObject.SetActive(false);

        selectionText.text =
        "Select a protection material";

        nextStationButton.interactable = false;

        refreshAvailableProtection();
    }
}
